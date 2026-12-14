import http from 'node:http';
import fs from 'node:fs/promises';
import os from 'node:os';
import path from 'node:path';
import { spawn } from 'node:child_process';
import { fileURLToPath } from 'node:url';

const here = path.dirname(fileURLToPath(import.meta.url));
const benchDir = path.join(here, '..', 'AutoPartsWarehouseLab6.Benchmarks');
const port = Number(process.env.PORT ?? 5601);

const dataFlag = process.argv.indexOf('--data');
const savedDir = path.resolve(dataFlag > -1 ? process.argv[dataFlag + 1] : path.join(benchDir, 'bench-data'));

// A live run happens in a temporary copy of the build output, so it never touches the saved results.csv.
// The benchmark program finds its data folder as <exe>/../../../bench-data, hence the a/b/c nesting.
const liveRoot = path.join(os.tmpdir(), 'lab6-dashboard-live');
const liveExeDir = path.join(liveRoot, 'a', 'b', 'c');
const liveDir = path.join(liveRoot, 'bench-data');
const dirs = { saved: savedDir, live: liveDir };

async function readOptional(file) {
  try {
    const [text, stat] = await Promise.all([fs.readFile(file, 'utf8'), fs.stat(file)]);
    return { text, modified: stat.mtime.toISOString() };
  } catch {
    return null;
  }
}

async function results(source) {
  const dir = dirs[source] ?? savedDir;
  const csv = await readOptional(path.join(dir, 'results.csv'));
  const environment = await readOptional(path.join(dir, 'results-environment.txt'));
  return { available: csv !== null, source, csv, environment };
}

// Independent check: count rows straight in the SQLite files with the built-in node:sqlite, without any C# code.
async function verify(source) {
  const { DatabaseSync } = await import('node:sqlite');
  const dir = dirs[source] ?? savedDir;
  const out = [];
  for (const file of ['lab6-bench-small.db', 'lab6-bench-large.db']) {
    const full = path.join(dir, file);
    try {
      await fs.access(full);
    } catch {
      continue;
    }
    const db = new DatabaseSync(full, { readOnly: true });
    const row = db.prepare('SELECT COUNT(*) AS rows, SUM(QuantityInStock <= MinimumStock) AS lowStock FROM AutoParts').get();
    db.close();
    out.push({ file, rows: Number(row.rows), lowStock: Number(row.lowStock) });
  }
  return out;
}

let job = null;

function run(command, args, cwd, log) {
  return new Promise((resolve, reject) => {
    const child = spawn(command, args, { cwd });
    const feed = (chunk) => String(chunk).split(/\r?\n/).filter(Boolean).forEach((line) => log(line));
    child.stdout.on('data', feed);
    child.stderr.on('data', feed);
    child.on('error', reject);
    child.on('close', (code) => (code === 0 ? resolve() : reject(new Error(`${command} ${args.join(' ')} завершився з кодом ${code}`))));
  });
}

async function startJob() {
  job = { state: 'running', stage: 'Збірка проєкту', lines: [], startedAt: Date.now(), finishedAt: null };
  const current = job;
  const log = (line) => current.lines.push(line);
  try {
    current.stage = 'Збірка проєкту (Release)';
    await run('dotnet', ['build', '-c', 'Release', '-v', 'q'], benchDir, log);

    await fs.rm(liveRoot, { recursive: true, force: true });
    await fs.mkdir(path.dirname(liveExeDir), { recursive: true });
    await fs.cp(path.join(benchDir, 'bin', 'Release', 'net8.0'), liveExeDir, { recursive: true });
    await fs.mkdir(liveDir, { recursive: true });

    const dll = path.join(liveExeDir, 'AutoPartsWarehouseLab6.Benchmarks.dll');
    current.stage = 'Генерація бази на 20 записів';
    await run('dotnet', [dll, 'generate-small'], liveExeDir, log);
    current.stage = 'Генерація бази на 100 000 записів';
    await run('dotnet', [dll, 'generate-large'], liveExeDir, log);
    current.stage = 'Вимірювання: 5 способів × 2 набори';
    await run('dotnet', [dll, 'benchmark'], liveExeDir, log);

    current.state = 'done';
    current.stage = 'Готово';
  } catch (error) {
    current.state = 'failed';
    current.stage = 'Помилка';
    log(error.message);
  }
  current.finishedAt = Date.now();
}

function json(res, status, body) {
  res.writeHead(status, { 'Content-Type': 'application/json; charset=utf-8', 'Cache-Control': 'no-store' });
  res.end(JSON.stringify(body));
}

const allowedHosts = new Set([`127.0.0.1:${port}`, `localhost:${port}`]);

const server = http.createServer(async (req, res) => {
  const url = new URL(req.url, 'http://localhost');
  try {
    if (url.pathname === '/api/results') return json(res, 200, await results(url.searchParams.get('source')));

    if (url.pathname === '/api/verify') {
      try {
        return json(res, 200, { ok: true, databases: await verify(url.searchParams.get('source')) });
      } catch (error) {
        return json(res, 200, { ok: false, error: `Перевірка потребує Node.js 22.13+ (node:sqlite): ${error.message}` });
      }
    }

    if (url.pathname === '/api/run' && req.method === 'POST') {
      if (!allowedHosts.has(req.headers.host) || req.headers['x-dashboard'] !== '1') return json(res, 403, { error: 'forbidden' });
      if (job?.state === 'running') return json(res, 409, { error: 'Вимірювання вже виконується' });
      startJob();
      return json(res, 202, { started: true });
    }

    if (url.pathname === '/api/run/status') {
      if (!job) return json(res, 200, { state: 'idle', lines: [], next: 0 });
      const since = Number(url.searchParams.get('since') ?? 0);
      return json(res, 200, {
        state: job.state,
        stage: job.stage,
        elapsedMs: (job.finishedAt ?? Date.now()) - job.startedAt,
        lines: job.lines.slice(since),
        next: job.lines.length,
      });
    }

    if (url.pathname === '/' || url.pathname === '/index.html') {
      const html = await fs.readFile(path.join(here, 'index.html'), 'utf8');
      res.writeHead(200, { 'Content-Type': 'text/html; charset=utf-8', 'Cache-Control': 'no-store' });
      return res.end(html);
    }

    res.writeHead(404, { 'Content-Type': 'text/plain; charset=utf-8' });
    res.end('Not found');
  } catch (error) {
    json(res, 500, { error: error.message });
  }
});

server.on('error', (error) => {
  console.error(error.code === 'EADDRINUSE' ? `Port ${port} is busy. Use another port, for example: PORT=5602 node server.mjs` : error.message);
  process.exit(1);
});

server.listen(port, '127.0.0.1', () => {
  console.log(`Lab 6 dashboard: http://127.0.0.1:${port}`);
  console.log(`Saved results: ${savedDir}`);
  console.log(`Live runs use a temporary copy in: ${liveRoot}`);
});
