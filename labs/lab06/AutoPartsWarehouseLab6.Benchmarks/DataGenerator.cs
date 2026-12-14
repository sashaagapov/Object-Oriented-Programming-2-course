using AutoPartsWarehouse.Models;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace AutoPartsWarehouseLab6.Benchmarks;

/// <summary>Створює копію бази застосунку й програмно доповнює таблицю AutoParts до потрібної кількості записів.</summary>
public static class DataGenerator
{
    // Фіксований seed: щоразу генеруються однакові дані, тож вимірювання відтворювані.
    private const int Seed = 20260601;

    // Назви й виробники, з яких випадково складаються нові запчастини.
    private static readonly string[] PartTypes =
    {
        "Гальмівні колодки", "Масляний фільтр", "Повітряний фільтр", "Паливний фільтр",
        "Свічка запалювання", "Амортизатор", "Пружина підвіски", "Приводний ремінь",
        "Радіатор охолодження", "Термостат", "Водяна помпа", "Стартер",
        "Генератор", "Акумулятор", "Гальмівний диск", "Сайлентблок",
        "Рульова тяга", "Шарова опора", "Датчик кисню", "Свічка накалювання",
    };

    private static readonly string[] Manufacturers =
    {
        "Bosch", "Denso", "NGK", "Mann Filter", "Febi Bilstein", "Mahle",
        "Valeo", "TRW", "ACDelco", "Hella", "Sachs", "Monroe", "Delphi", "Continental",
    };

    /// <summary>Рядок підключення з пулом з'єднань (без пулу паралельні способи давали нестабільні затримки).</summary>
    public static string ConnectionString(string dbPath) => $"Data Source={dbPath};Pooling=True";

    /// <summary>Контекст EF Core для бази за шляхом до файлу.</summary>
    private static WarehouseContext NewContext(string dbPath)
    {
        var options = new DbContextOptionsBuilder<WarehouseContext>()
            .UseSqlite(ConnectionString(dbPath))
            .Options;
        return new WarehouseContext(options);
    }

    /// <summary>Закриває пул з'єднань і видаляє файли бази (.db, -shm, -wal).</summary>
    public static void DeleteDatabaseFiles(string dbPath)
    {
        SqliteConnection.ClearAllPools();
        foreach (var suffix in new[] { "", "-shm", "-wal" })
        {
            var file = dbPath + suffix;
            if (File.Exists(file)) File.Delete(file);
        }
    }

    /// <summary>Створює базу з міграціями без жодного запису.</summary>
    public static void CreateEmpty(string dbPath)
    {
        DeleteDatabaseFiles(dbPath);
        using var context = NewContext(dbPath);
        context.Database.Migrate();
    }

    /// <summary>Створює базу з даними застосунку й додає записи до targetRowCount.</summary>
    public static GenerationResult Generate(string dbPath, int targetRowCount)
    {
        DeleteDatabaseFiles(dbPath);

        using var context = NewContext(dbPath);
        context.Database.Migrate();
        SeedData.Initialize(context);

        // Записи застосунку (SeedData) лишаємо як є й додаємо лише бракуючі до цілі.
        var existing = context.AutoParts.Count();
        var toAdd = Math.Max(0, targetRowCount - existing);

        var random = new Random(Seed);
        // Вимикаємо автовизначення змін: масове додавання працює швидше.
        context.ChangeTracker.AutoDetectChangesEnabled = false;

        // Зберігаємо пачками по 5000 в одній транзакції й очищаємо трекер, щоб не накопичувати пам’ять.
        const int batchSize = 5000;
        using var transaction = context.Database.BeginTransaction();
        for (var i = 0; i < toAdd; i++)
        {
            var partType = PartTypes[random.Next(PartTypes.Length)];
            var manufacturer = Manufacturers[random.Next(Manufacturers.Length)];
            var name = $"{partType} #{existing + i + 1:D6}";
            var minimumStock = random.Next(1, 20);

            int quantity;
            // Близько 40% записів мають критичний залишок (не більше мінімального), решта — із запасом.
            if (random.NextDouble() < 0.4)
            {
                quantity = random.Next(0, minimumStock + 1);
            }
            else
            {
                quantity = minimumStock + random.Next(1, 200);
            }

            context.AutoParts.Add(new AutoPart
            {
                Name = name,
                Manufacturer = manufacturer,
                QuantityInStock = quantity,
                MinimumStock = minimumStock,
            });

            if ((i + 1) % batchSize == 0 || i == toAdd - 1)
            {
                context.SaveChanges();
                context.ChangeTracker.Clear();
            }
        }
        transaction.Commit();

        context.ChangeTracker.AutoDetectChangesEnabled = true;
        var total = context.AutoParts.Count();
        var lowStock = context.AutoParts.Count(part => part.QuantityInStock <= part.MinimumStock);
        return new GenerationResult(total, existing, toAdd, lowStock, dbPath);
    }

    /// <summary>Підсумок генерації: усього рядків, із застосунку, додано, з критичним залишком і шлях до бази.</summary>
    public readonly record struct GenerationResult(int TotalRows, int SeedRows, int AddedRows, int LowStockRows, string DbPath);
}
