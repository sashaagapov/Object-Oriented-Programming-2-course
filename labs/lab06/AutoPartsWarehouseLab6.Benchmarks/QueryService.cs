using System.Collections.Concurrent;
using AutoPartsWarehouse.Models;
using Microsoft.EntityFrameworkCore;

namespace AutoPartsWarehouseLab6.Benchmarks;

/// <summary>Бізнес-запит QuantityInStock &lt;= MinimumStock у п'яти способах виконання.</summary>
public static class QueryService
{
    /// <summary>Новий DbContext; кожен потік працює зі своїм, бо DbContext не потокобезпечний.</summary>
    public static WarehouseContext NewContext(string connectionString)
    {
        var options = new DbContextOptionsBuilder<WarehouseContext>()
            .UseSqlite(connectionString)
            .Options;
        return new WarehouseContext(options);
    }

    /// <summary>Межі Id і кількість рядків таблиці AutoParts.</summary>
    public static (int MinId, int MaxId, int RowCount) GetIdRange(string connectionString)
    {
        using var context = NewContext(connectionString);
        var count = context.AutoParts.Count();
        if (count == 0) return (0, -1, 0);
        return (context.AutoParts.Min(p => p.Id), context.AutoParts.Max(p => p.Id), count);
    }

    /// <summary>Найменший і найбільший Id; для порожньої таблиці — (0, -1).</summary>
    private static (int MinId, int MaxId) MinMaxId(string connectionString)
    {
        using var context = NewContext(connectionString);
        if (!context.AutoParts.Any()) return (0, -1);
        return (context.AutoParts.Min(p => p.Id), context.AutoParts.Max(p => p.Id));
    }

    /// <summary>Ділить діапазон Id на degree приблизно рівних частин.</summary>
    private static List<(int Lo, int Hi)> Partitions(int minId, int maxId, int degree)
    {
        var partitions = new List<(int Lo, int Hi)>();
        if (maxId < minId) return partitions;

        var total = maxId - minId + 1;
        var size = (int)Math.Ceiling(total / (double)degree);
        for (var lo = minId; lo <= maxId; lo += size)
        {
            var hi = Math.Min(lo + size - 1, maxId);
            partitions.Add((lo, hi));
        }
        return partitions;
    }

    /// <summary>Id критичних запчастин в одному діапазоні; потік фіксується в threads для підрахунку.</summary>
    private static List<int> LowStockIdsInRange(string connectionString, int lo, int hi, ConcurrentDictionary<int, bool>? threads)
    {
        threads?.TryAdd(Environment.CurrentManagedThreadId, true);
        using var context = NewContext(connectionString);
        return context.AutoParts
            // Без відстеження й лише Id: нічого зайвого не читаємо.
            .AsNoTracking()
            .Where(part => part.Id >= lo && part.Id <= hi && part.QuantityInStock <= part.MinimumStock)
            .Select(part => part.Id)
            .ToList();
    }

    /// <summary>Послідовно: один запит до всієї таблиці.</summary>
    public static List<int> SequentialSingleQuery(string connectionString, ConcurrentDictionary<int, bool>? threads = null)
    {
        threads?.TryAdd(Environment.CurrentManagedThreadId, true);
        using var context = NewContext(connectionString);
        return context.AutoParts
            .AsNoTracking()
            .Where(part => part.QuantityInStock <= part.MinimumStock)
            .Select(part => part.Id)
            .ToList();
    }

    /// <summary>Послідовно: ті самі запити за діапазонами Id, що й у паралельних способах.</summary>
    public static List<int> SequentialRanges(string connectionString, int degree, ConcurrentDictionary<int, bool>? threads = null)
    {
        var (minId, maxId) = MinMaxId(connectionString);
        var result = new List<int>();
        foreach (var (lo, hi) in Partitions(minId, maxId, degree))
            result.AddRange(LowStockIdsInRange(connectionString, lo, hi, threads));
        return result;
    }

    /// <summary>Паралельно: окремий Thread на діапазон Id.</summary>
    public static List<int> ManualThreads(string connectionString, int degree, ConcurrentDictionary<int, bool>? threads = null)
    {
        var (minId, maxId) = MinMaxId(connectionString);
        var partitions = Partitions(minId, maxId, degree);
        var results = new List<int>[partitions.Count];
        var workers = new Thread[partitions.Count];

        for (var i = 0; i < partitions.Count; i++)
        {
            // Копія лічильника, щоб кожна лямбда мала власний індекс.
            var index = i;
            var (lo, hi) = partitions[i];
            workers[i] = new Thread(() => { results[index] = LowStockIdsInRange(connectionString, lo, hi, threads); });
            workers[i].Start();
        }

        // Чекаємо завершення всіх потоків.
        foreach (var worker in workers) worker.Join();

        return results.SelectMany(r => r).ToList();
    }

    /// <summary>Паралельно: Parallel.ForEach із MaxDegreeOfParallelism.</summary>
    public static List<int> Tpl(string connectionString, int degree, ConcurrentDictionary<int, bool>? threads = null)
    {
        var (minId, maxId) = MinMaxId(connectionString);
        var partitions = Partitions(minId, maxId, degree);
        // ConcurrentBag: потокобезпечне збирання результатів із різних потоків.
        var bag = new ConcurrentBag<int>();

        Parallel.ForEach(
            partitions,
            new ParallelOptions { MaxDegreeOfParallelism = degree },
            partition =>
            {
                foreach (var id in LowStockIdsInRange(connectionString, partition.Lo, partition.Hi, threads))
                    bag.Add(id);
            });

        return bag.ToList();
    }

    /// <summary>Паралельно: PLINQ із WithDegreeOfParallelism.</summary>
    public static List<int> Plinq(string connectionString, int degree, ConcurrentDictionary<int, bool>? threads = null)
    {
        var (minId, maxId) = MinMaxId(connectionString);
        var partitions = Partitions(minId, maxId, degree);
        // ForceParallelism змушує PLINQ справді розпаралелити запит; ступінь не перевищує кількість діапазонів.
        return partitions
            .AsParallel()
            .WithDegreeOfParallelism(Math.Max(1, Math.Min(degree, partitions.Count)))
            .WithExecutionMode(ParallelExecutionMode.ForceParallelism)
            .SelectMany(partition => LowStockIdsInRange(connectionString, partition.Lo, partition.Hi, threads))
            .ToList();
    }
}
