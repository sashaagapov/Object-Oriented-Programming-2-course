# Lab 6 Performance Dashboard

A small local page for presenting the lab 6 benchmark: it can run the benchmark live, shows time, speedup and stability of the five query strategies, and checks the result counts directly in the SQLite files. The page UI is in Ukrainian. It does not change the application, the algorithms or the saved results.

## Run

Requires Node.js 22.13 or newer (the SQLite check uses the built-in `node:sqlite`) and the .NET 8 SDK. No packages to install. From `labs/lab06/demo-dashboard/`:

```bash
node server.mjs
```

Open <http://127.0.0.1:5601>. If port 5601 is busy, run `PORT=5602 node server.mjs` and open <http://127.0.0.1:5602>.

## What the buttons do

- **Run benchmark** builds the benchmark project in Release, copies the build output to a temporary folder, generates the 20-row and 100 000-row databases there and runs the real `benchmark` command. The page shows the current stage, a timer and the program output, then switches to the new numbers. A run takes about 10 seconds. The saved `bench-data/results.csv` is not touched.
- **Show saved results / Show the latest run** switches between the saved `results.csv` and the run you just made. The summary table shows medians for both datasets from the selected run and computes speedup on 100 000 rows against the median of four sequential range queries.
- **Check in SQLite** counts all rows and low-stock rows directly in the `.db` files with `SELECT COUNT(*) AS rows, SUM(QuantityInStock <= MinimumStock) AS lowStock FROM AutoParts`. It checks counts only. The C# benchmark separately compares the complete ID set from every measured repetition with the sequential reference, including duplicate detection.
- The generated `.db` files are excluded from Git. On a fresh checkout, the saved CSV is visible, but SQLite verification reports that a database has not yet been generated. Run the live benchmark to generate temporary databases for verification.
- The toggles choose the dataset, the speedup baseline (four sequential range queries, or one SQL query) and the strategy shown in the stability chart.

## Updating the saved results

The saved numbers come from `../AutoPartsWarehouseLab6.Benchmarks/bench-data/results.csv` and `results-environment.txt`. To refresh them, run the benchmark from the console (see `../README.md`) and reload the page.

## Verifying the data in VS Code

1. Open `../AutoPartsWarehouseLab6.Benchmarks/bench-data/results.csv`. Times and correctness counts on the page come from this file; summary speedup is calculated from medians in the same file (the "Rainbow CSV" extension makes it readable).
2. In the VS Code terminal, from `AutoPartsWarehouseLab6.Benchmarks/`, run the correctness tests: `dotnet run -c Release -- selftest`.
3. Check the database independently of the C# code: open `bench-data/lab6-bench-large.db` with a SQLite extension (or `sqlite3` in the terminal) and run `SELECT COUNT(*), SUM(QuantityInStock <= MinimumStock) FROM AutoParts;`. The expected result is 100000 rows and 40001 low-stock rows. The same query is behind the "Check in SQLite" button.
4. Read the query itself in `QueryService.cs`: `SequentialSingleQuery` is one query, the other four strategies run the same filter over Id ranges.
