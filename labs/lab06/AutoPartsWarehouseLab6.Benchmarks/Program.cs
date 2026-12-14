using AutoPartsWarehouseLab6.Benchmarks;

// Папка bench-data лежить у каталозі проєкту: від bin/<конфігурація>/<net8.0> піднімаємося на три рівні.
var baseDir = AppDomain.CurrentDomain.BaseDirectory;
var dataDir = Path.GetFullPath(Path.Combine(baseDir, "..", "..", "..", "bench-data"));
Directory.CreateDirectory(dataDir);
var smallDbPath = Path.Combine(dataDir, "lab6-bench-small.db");
var largeDbPath = Path.Combine(dataDir, "lab6-bench-large.db");
var csvPath = Path.Combine(dataDir, "results.csv");
var environmentPath = Path.Combine(dataDir, "results-environment.txt");

// Команда — перший аргумент; без аргументів показуємо довідку.
var command = args.Length > 0 ? args[0] : "help";

switch (command)
{
    // Створює базу з 20 записами (малий набір).
    case "generate-small":
        {
            var result = DataGenerator.Generate(smallDbPath, 20);
            Console.WriteLine($"Створено {result.DbPath}: {result.TotalRows} запчастин ({result.SeedRows} із даних застосунку + {result.AddedRows} додано програмно), {result.LowStockRows} з критичним залишком.");
            break;
        }

    // Створює базу зі 100 000 записів (великий набір).
    case "generate-large":
        {
            var result = DataGenerator.Generate(largeDbPath, 100_000);
            Console.WriteLine($"Створено {result.DbPath}: {result.TotalRows} запчастин ({result.SeedRows} із даних застосунку + {result.AddedRows} додано програмно), {result.LowStockRows} з критичним залишком.");
            break;
        }

    // Вимірює всі способи на обох базах і зберігає результати в CSV.
    case "benchmark":
        {
            if (!File.Exists(smallDbPath) || !File.Exists(largeDbPath))
            {
                Console.WriteLine("Немає згенерованих баз. Спочатку виконайте: generate-small та generate-large.");
                return 1;
            }

            // Спершу розігріваємо пул потоків, потім міряємо малий і великий набір.
            BenchmarkRunner.WarmUpThreadPool();
            BenchmarkRunner.PrintEnvironment();
            var small = BenchmarkRunner.RunDataset("20 записів", smallDbPath);
            var large = BenchmarkRunner.RunDataset("100000 записів", largeDbPath);
            BenchmarkRunner.PrintTable(small, large);
            BenchmarkRunner.WriteCsv(csvPath, small, large);
            BenchmarkRunner.WriteEnvironment(environmentPath);
            Console.WriteLine();
            Console.WriteLine($"Результати збережено у {csvPath}, параметри середовища - у {environmentPath}");

            // Код повернення 1, якщо хоч один спосіб дав інший набір Id, ніж еталон.
            if (!small.AllStrategiesAgree || !large.AllStrategiesAgree)
            {
                Console.WriteLine("ПОМИЛКА: стратегії повернули різні результати - дивіться вище.");
                return 1;
            }
            break;
        }

    // Перевірки коректності: однакові результати, порожня таблиця, відтворюваність.
    case "selftest":
        return SelfTest.Run(dataDir);
    // Невідома команда: виводимо довідку.
    default:
        Console.WriteLine("Використання:");
        Console.WriteLine("  dotnet run -- generate-small    створити тестову базу з 20 запчастинами");
        Console.WriteLine("  dotnet run -- generate-large    створити тестову базу з ~100000 запчастинами");
        Console.WriteLine("  dotnet run -- benchmark         порівняти способи вибірки на обох базах (20 і ~100000)");
        Console.WriteLine("  dotnet run -- selftest          перевірки коректності (однакові результати, порожня таблиця, відсутність дублікатів)");
        return 1;
}

return 0;
