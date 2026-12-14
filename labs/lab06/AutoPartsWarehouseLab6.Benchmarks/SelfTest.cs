using Microsoft.EntityFrameworkCore;

namespace AutoPartsWarehouseLab6.Benchmarks;

/// <summary>Автоматичні перевірки коректності (selftest).</summary>
public static class SelfTest
{
    /// <summary>Виконує перевірки; повертає 0, якщо всі пройшли.</summary>
    public static int Run(string dataDir)
    {
        var failures = new List<string>();
        // Друкує результат кожної перевірки й запам’ятовує невдалі.
        void Check(bool condition, string description)
        {
            Console.WriteLine($"[{(condition ? "OK" : "FAIL")}] {description}");
            if (!condition) failures.Add(description);
        }

        // Робоча база ЛР5 не повинна змінюватися: запам’ятовуємо час її зміни до перевірок.
        var lab05DbPath = Path.GetFullPath(Path.Combine(dataDir, "..", "..", "..", "lab05",
            "AutoPartsWarehouseLab5", "AutoPartsWarehouseLab5.db"));
        var lab05Exists = File.Exists(lab05DbPath);
        var lab05MTimeBefore = lab05Exists ? File.GetLastWriteTimeUtc(lab05DbPath) : (DateTime?)null;

        var emptyDbPath = Path.Combine(dataDir, "lab6-bench-selftest-empty.db");
        DataGenerator.CreateEmpty(emptyDbPath);
        var emptyOutcome = Verify.AllStrategies(emptyDbPath);
        Check(emptyOutcome.Correct, "Порожня таблиця: усі способи погоджуються, без дублікатів і без винятків");
        Check(emptyOutcome.ResultCount == 0, "Порожня таблиця: 0 запчастин для поповнення");

        var smallDbPath = Path.Combine(dataDir, "lab6-bench-selftest-small.db");
        var small = DataGenerator.Generate(smallDbPath, 20);
        Check(small.TotalRows == 20 && small.SeedRows > 0 && small.SeedRows + small.AddedRows == 20,
            $"20 записів: {small.SeedRows} записів із даних застосунку + {small.AddedRows} програмно додано");
        var smallOutcome = Verify.AllStrategies(smallDbPath);
        Check(smallOutcome.Correct, "20 записів: усі способи повертають однаковий набір Id без дублікатів");

        var mediumDbPath = Path.Combine(dataDir, "lab6-bench-selftest-medium.db");
        DataGenerator.Generate(mediumDbPath, 2000);
        var mediumOutcome = Verify.AllStrategies(mediumDbPath);
        Check(mediumOutcome.Correct, "2000 записів: усі способи повертають однаковий набір Id без дублікатів");
        Check(mediumOutcome.ResultCount > 0, "2000 записів: запит знаходить запчастини для поповнення");

        DataGenerator.Generate(smallDbPath, 20);
        var again = DataGenerator.Generate(smallDbPath, 20);
        var rowCountAfterRegen = QueryService.GetIdRange(DataGenerator.ConnectionString(smallDbPath)).RowCount;
        Check(rowCountAfterRegen == 20 && again.SeedRows == small.SeedRows,
            $"Повторна генерація 20 записів не накопичує дублікатів (отримано {rowCountAfterRegen}) і зберігає початкові дані застосунку");

        var firstRun = Fingerprint(mediumDbPath);
        DataGenerator.Generate(mediumDbPath, 2000);
        Check(firstRun == Fingerprint(mediumDbPath), "Однаковий seed дає однакові дані (відтворюваність)");

        Check(!lab05Exists || File.GetLastWriteTimeUtc(lab05DbPath) == lab05MTimeBefore,
            "Робоча база ЛР5 (AutoPartsWarehouseLab5.db) не змінена під час роботи ЛР6" +
            (lab05Exists ? "" : " (файл відсутній - перевірку часу зміни пропущено)"));

        // Прибираємо тимчасові бази разом із пулом з’єднань.
        foreach (var path in new[] { emptyDbPath, smallDbPath, mediumDbPath })
            DataGenerator.DeleteDatabaseFiles(path);

        Console.WriteLine();
        Console.WriteLine(failures.Count == 0
            ? "Усі перевірки коректності пройшли."
            : $"ПОМИЛКИ ({failures.Count}): {string.Join("; ", failures)}");
        return failures.Count == 0 ? 0 : 1;
    }

    /// <summary>Відбиток даних таблиці (SHA-256): однакові дані дають однаковий хеш.</summary>
    private static string Fingerprint(string dbPath)
    {
        using var context = QueryService.NewContext(DataGenerator.ConnectionString(dbPath));
        var rows = context.AutoParts.AsNoTracking().OrderBy(p => p.Id)
            .Select(p => p.Name + "|" + p.Manufacturer + "|" + p.QuantityInStock + "|" + p.MinimumStock)
            .ToList();
        return Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(
            System.Text.Encoding.UTF8.GetBytes(string.Join("\n", rows))));
    }
}

/// <summary>Допоміжна перевірка: усі способи дають той самий набір Id, що й еталон.</summary>
internal static class Verify
{
    public sealed record Outcome(bool Correct, int ResultCount);

    /// <summary>Звіряє результат кожного способу з еталонним запитом.</summary>
    public static Outcome AllStrategies(string dbPath)
    {
        var connectionString = DataGenerator.ConnectionString(dbPath);
        var reference = QueryService.SequentialSingleQuery(connectionString).ToHashSet();
        var correct = BenchmarkRunner.StrategyNames.All(strategy =>
            BenchmarkRunner.IsCorrect(BenchmarkRunner.Run(strategy, connectionString), reference));
        return new Outcome(correct, reference.Count);
    }
}
