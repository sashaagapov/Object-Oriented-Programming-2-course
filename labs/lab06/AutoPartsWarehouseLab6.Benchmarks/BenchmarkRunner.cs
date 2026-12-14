using System.Collections.Concurrent;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace AutoPartsWarehouseLab6.Benchmarks;

/// <summary>Запускає способи на базі, міряє час (медіана), перевіряє правильність і виводить таблицю та CSV.</summary>
public static class BenchmarkRunner
{
    // Ступінь паралелізму: на скільки діапазонів і потоків ділимо роботу.
    public const int DegreeOfParallelism = 4;
    // Скільки разів міряємо кожен спосіб; береться медіана.
    private const int Repetitions = 9;

    public const string SingleQuery = "Sequential (1 запит)";
    public const string SequentialRanges = "Sequential (4 діапазони)";
    // Порядок способів у таблиці; перші два — база для порівняння прискорення.
    public static readonly string[] StrategyNames =
        { SingleQuery, SequentialRanges, "Manual Threads", "TPL", "Multi-core / PLINQ" };

    /// <summary>Результат одного способу: медіана, усі виміри, кількість Id, правильні повтори та використані потоки.</summary>
    public sealed record StrategyOutcome(string Name, double MedianMs, List<double> AllMs, int ResultCount, int CorrectRepetitions, int ThreadsUsed);

    /// <summary>Результати всіх способів на одному наборі даних.</summary>
    public sealed record DatasetOutcome(string Label, int RowCount, int LowStockRows, List<StrategyOutcome> Strategies)
    {
        public bool AllStrategiesAgree => Strategies.All(s => s.CorrectRepetitions == Repetitions);
        public double MedianOf(string name) => Strategies.First(s => s.Name == name).MedianMs;
    }

    /// <summary>Виконує вибраний спосіб і повертає Id критичних запчастин.</summary>
    public static List<int> Run(string strategy, string connectionString, ConcurrentDictionary<int, bool>? threads = null) => strategy switch
    {
        SingleQuery => QueryService.SequentialSingleQuery(connectionString, threads),
        SequentialRanges => QueryService.SequentialRanges(connectionString, DegreeOfParallelism, threads),
        "Manual Threads" => QueryService.ManualThreads(connectionString, DegreeOfParallelism, threads),
        "TPL" => QueryService.Tpl(connectionString, DegreeOfParallelism, threads),
        "Multi-core / PLINQ" => QueryService.Plinq(connectionString, DegreeOfParallelism, threads),
        _ => throw new ArgumentOutOfRangeException(nameof(strategy)),
    };

    /// <summary>Медіана: середній елемент або середнє двох середніх.</summary>
    private static double Median(List<double> values)
    {
        var sorted = values.OrderBy(v => v).ToList();
        var n = sorted.Count;
        return n % 2 == 1 ? sorted[n / 2] : (sorted[n / 2 - 1] + sorted[n / 2]) / 2.0;
    }

    /// <summary>Результат без дублікатів і з тим самим набором Id, що й еталон.</summary>
    public static bool IsCorrect(List<int> result, HashSet<int> reference)
        => result.Count == reference.Count && result.ToHashSet().SetEquals(reference);

    /// <summary>Вимірює всі способи: розігрів, 9 повторів, медіана, перевірка кожного повтору.</summary>
    public static DatasetOutcome RunDataset(string label, string dbPath)
    {
        var connectionString = DataGenerator.ConnectionString(dbPath);
        var rowCount = QueryService.GetIdRange(connectionString).RowCount;
        // Еталон — результат простого одного запиту; з ним звіряється кожен повтор.
        var reference = QueryService.SequentialSingleQuery(connectionString).ToHashSet();

        var outcomes = new List<StrategyOutcome>();
        foreach (var strategy in StrategyNames)
        {
            // Розігрів (JIT, кеші, пул з’єднань): ці виклики не враховуються.
            for (var warmup = 0; warmup < 3; warmup++)
                Run(strategy, connectionString);

            var timings = new List<double>();
            var correct = 0;
            for (var rep = 0; rep < Repetitions; rep++)
            {
                // Перед кожним виміром прибираємо сміття, щоб збирання пам’яті не потрапило в час.
                GC.Collect();
                GC.WaitForPendingFinalizers();
                var stopwatch = Stopwatch.StartNew();
                var result = Run(strategy, connectionString);
                stopwatch.Stop();
                timings.Add(stopwatch.Elapsed.TotalMilliseconds);
                if (IsCorrect(result, reference)) correct++;
            }

            // Окремий запуск лише для підрахунку різних потоків, без впливу на виміри.
            var threads = new ConcurrentDictionary<int, bool>();
            Run(strategy, connectionString, threads);

            outcomes.Add(new StrategyOutcome(strategy, Median(timings), timings, reference.Count, correct, threads.Count));
        }

        return new DatasetOutcome(label, rowCount, reference.Count, outcomes);
    }

    /// <summary>Піднімає мінімум потоків пулу до ступеня паралелізму.</summary>
    public static void WarmUpThreadPool()
    {
        ThreadPool.SetMinThreads(DegreeOfParallelism + 2, DegreeOfParallelism + 2);
    }

    /// <summary>Рядки з параметрами середовища для консолі й файлу.</summary>
    public static IEnumerable<string> EnvironmentLines()
    {
        yield return "Середовище вимірювання:";
        yield return $"  .NET: {RuntimeInformation.FrameworkDescription}";
        yield return $"  ОС: {RuntimeInformation.OSDescription} ({RuntimeInformation.OSArchitecture})";
        yield return $"  Логічних процесорів: {Environment.ProcessorCount}";
        yield return $"  Ступінь паралелізму (DOP): {DegreeOfParallelism}";
        yield return $"  Повторів на стратегію: {Repetitions} (+ 3 розігрівальних виклики, не враховуються)";
        yield return $"  Метрика: медіана. Прискорення = медіана Sequential (4 діапазони) / медіана способу.";
    }

    /// <summary>Виводить параметри середовища в консоль.</summary>
    public static void PrintEnvironment()
    {
        foreach (var line in EnvironmentLines()) Console.WriteLine(line);
        Console.WriteLine();
    }

    /// <summary>Прискорення відносно Sequential (4 діапазони): ті самі запити, але по черзі.</summary>
    private static double Speedup(DatasetOutcome dataset, StrategyOutcome strategy)
        => dataset.MedianOf(SequentialRanges) / strategy.MedianMs;

    /// <summary>Виводить таблицю: медіани, прискорення, потоки, перевірку правильності та кількість знайдених.</summary>
    public static void PrintTable(DatasetOutcome small, DatasetOutcome large)
    {
        Console.WriteLine($"{"Спосіб",-26} | {small.Label + ", мс",16} | {"х",7} | {large.Label + ", мс",18} | {"х",7} | Потоків");
        Console.WriteLine(new string('-', 96));
        foreach (var name in StrategyNames)
        {
            var s = small.Strategies.First(x => x.Name == name);
            var l = large.Strategies.First(x => x.Name == name);
            Console.WriteLine($"{name,-26} | {s.MedianMs,16:F2} | {Speedup(small, s),6:F2}x | {l.MedianMs,18:F2} | {Speedup(large, l),6:F2}x | {l.ThreadsUsed,7}");
        }
        Console.WriteLine();
        Console.WriteLine("х = прискорення відносно Sequential (4 діапазони): ті самі SQL-запити, але по черзі.");
        Console.WriteLine($"Правильність результатів (кожен повтор кожного способу звірено з еталонним набором Id): " +
                          $"{small.Label} -> {(small.AllStrategiesAgree ? "OK" : "РОЗБІЖНІСТЬ!")}, " +
                          $"{large.Label} -> {(large.AllStrategiesAgree ? "OK" : "РОЗБІЖНІСТЬ!")}");
        Console.WriteLine($"Знайдено запчастин для поповнення: {small.Label} = {small.LowStockRows} з {small.RowCount}, " +
                          $"{large.Label} = {large.LowStockRows} з {large.RowCount}");
    }

    /// <summary>Записує результати в CSV: медіани, усі виміри, прискорення й кількість правильних повторів.</summary>
    public static void WriteCsv(string csvPath, DatasetOutcome small, DatasetOutcome large)
    {
        using var writer = new StreamWriter(csvPath, append: false);
        writer.WriteLine("Strategy,DatasetLabel,RowCount,LowStockRows,MedianMs,AllTimingsMs,SpeedupVsSequentialRanges,SpeedupVsSingleQuery,ThreadsUsed,CorrectRepetitions");
        foreach (var dataset in new[] { small, large })
        {
            foreach (var s in dataset.Strategies)
            {
                var vsRanges = Speedup(dataset, s);
                var vsSingle = dataset.MedianOf(SingleQuery) / s.MedianMs;
                var allTimings = string.Join(";", s.AllMs.Select(v => v.ToString("F3")));
                writer.WriteLine($"{s.Name},{dataset.Label},{dataset.RowCount},{dataset.LowStockRows},{s.MedianMs:F3},{allTimings},{vsRanges:F3},{vsSingle:F3},{s.ThreadsUsed},{s.CorrectRepetitions}/{Repetitions}");
            }
        }
    }

    /// <summary>Зберігає параметри середовища в текстовий файл.</summary>
    public static void WriteEnvironment(string path)
        => File.WriteAllLines(path, EnvironmentLines());
}
