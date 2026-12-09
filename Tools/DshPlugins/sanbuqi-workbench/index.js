import { promises as fs, readFileSync, existsSync } from 'node:fs';
import path from 'node:path';

const API_PREFIX = '/sanbuqi-workbench/api-v5';
const MAX_BYTES = 4 * 1024 * 1024;
const TAIL = 160 * 1024;

const PARAM_KEYS = {
  '初始血量': 'initialHealth',
  '初始 L': 'initialLimit',
  '最大 L': 'maximumLimit',
  '结清消耗': 'settleCost',
  '光点流通': 'lightCount',
  '饥饿极限': 'hungerSteps',
  '光点刷新（早期）': 'initialRefreshMs',
  '光点刷新（后期）': 'fastRefreshMs',
};

function send(res, status, data) {
  const body = JSON.stringify(data);
  res.writeHead(status, {
    'content-type': 'application/json; charset=utf-8',
    'cache-control': 'no-store',
  });
  res.end(body);
}

function readBody(req) {
  return new Promise((resolve, reject) => {
    const chunks = [];
    let size = 0;
    req.on('data', (c) => {
      size += c.length;
      if (size > 1_000_000) {
        reject(new Error('请求体过大'));
        req.destroy();
        return;
      }
      chunks.push(c);
    });
    req.on('end', () => {
      const raw = Buffer.concat(chunks).toString('utf8');
      if (!raw) return resolve({});
      try {
        resolve(JSON.parse(raw));
      } catch (e) {
        reject(e);
      }
    });
    req.on('error', reject);
  });
}

function tailOf(text, n = TAIL) {
  return text.length > n ? text.slice(-n) : text;
}

function parseNumber(text) {
  if (text == null) return null;
  const m = String(text).match(/-?\d+(?:\.\d+)?/);
  return m ? Number(m[0]) : null;
}

function parseMarkdownTables(md) {
  const tables = [];
  let current = null;
  for (const line of md.split(/\r?\n/)) {
    if (line.trim().startsWith('|')) {
      const cells = line.trim().split('|').slice(1, -1).map((s) => s.trim());
      if (cells.every((c) => /^:?-{2,}:?$/.test(c))) continue;
      if (!current) {
        current = { rows: [] };
        tables.push(current);
      }
      current.rows.push(cells);
    } else {
      current = null;
    }
  }
  return tables;
}

function parseBalanceDoc(md) {
  const tables = parseMarkdownTables(md);
  const params = [];
  const strategies = [];
  for (const table of tables) {
    const header = table.rows[0];
    if (!header) continue;
    if (header[0] === '参数') {
      for (const row of table.rows.slice(1)) {
        params.push({
          label: row[0] || '',
          key: PARAM_KEYS[row[0]] || null,
          docValue: row[1] || '',
          range: row[2] || '',
          impact: row[3] || '',
          note: row[4] || '',
        });
      }
    } else if (header[0] === '策略') {
      for (const row of table.rows.slice(1)) {
        strategies.push({
          name: row[0] || '',
          avgSurvive: row[1] || '',
          maxScore: row[2] || '',
          maxSurvive: row[3] || '',
          winRate: row[4] || '',
        });
      }
    }
  }
  return { params, strategies };
}

function isValidCell(c) {
  return c === '#' || c === '.' || c === 'S' || c === '~' || c === 'o' || c === 'x';
}

function validateMap(map, rules) {
  const errors = [];
  const warnings = [];
  let info = { width: 0, height: 0, open: 0, starts: 0, longest: 0, connected: false };

  if (!map || typeof map !== 'object') {
    return { ok: false, errors: ['地图文件无法解析'], warnings, info };
  }
  if (!map.id || !map.name) errors.push('缺少 id 或 name');
  if (!(map.version >= 1)) errors.push('version 必须 ≥ 1');
  if (!Array.isArray(map.rows) || map.rows.length < 1 || map.rows.length > 64) {
    errors.push('行数须在 1–64 之间');
  } else if (!map.rows[0] || map.rows[0].length > 64) {
    errors.push('列宽须 ≤ 64');
  }

  const height = Array.isArray(map.rows) ? map.rows.length : 0;
  const width = height && map.rows[0] ? map.rows[0].length : 0;
  const start = map.start && typeof map.start === 'object' ? map.start : null;
  const isOpen = (x, y) =>
    y >= 1 && x >= 1 && y <= height && x <= width && map.rows[y - 1][x - 1] !== '#';

  let open = 0;
  let starts = 0;
  let longest = 0;
  let startConsistent = true;

  if (width && height) {
    for (let y = 0; y < height; y += 1) {
      const row = map.rows[y];
      if (typeof row !== 'string' || row.length !== width) {
        errors.push('地图行宽不一致');
        break;
      }
      let run = 0;
      for (let x = 0; x < width; x += 1) {
        const c = row[x];
        if (!isValidCell(c)) errors.push(`非法字符 “${c}”`);
        if (c === 'S') {
          starts += 1;
          if (!(start && start.x === x + 1 && start.y === y + 1)) startConsistent = false;
        }
        if (c !== '#') open += 1;
        run = c === '#' ? 0 : run + 1;
        if (run > longest) longest = run;
      }
    }
    for (let x = 0; x < width; x += 1) {
      let run = 0;
      for (let y = 0; y < height; y += 1) {
        run = isOpen(x + 1, y + 1) ? run + 1 : 0;
        if (run > longest) longest = run;
      }
    }
  }

  if (starts !== 1) errors.push('起点必须恰好 1 个');
  if (start && width && height) {
    if (!startConsistent) errors.push('S 字符位置与 start 字段不一致');
    if (!isOpen(start.x, start.y)) errors.push('起点不在空地上');
  } else if (!start) {
    errors.push('缺少 start 字段');
  }

  const lightCount = rules && Number.isFinite(rules.lightCount) ? rules.lightCount : 8;
  if (open <= lightCount) errors.push(`空地数(${open}) 须大于光点容量(${lightCount})`);

  let connected = false;
  if (start && width && height && isOpen(start.x, start.y)) {
    const seen = new Set();
    const stack = [[start.x, start.y]];
    while (stack.length) {
      const [x, y] = stack.pop();
      const key = `${x},${y}`;
      if (!isOpen(x, y) || seen.has(key)) continue;
      seen.add(key);
      stack.push([x + 1, y], [x - 1, y], [x, y + 1], [x, y - 1]);
    }
    connected = seen.size === open;
    if (!connected) errors.push(`空地不连通（可达 ${seen.size}/${open}）`);
  }

  const official = /^map-\d+$/.test(String(map.id || ''));
  if (official) {
    if (width !== 21 || height !== 21) errors.push('正式地图应为 21×21');
    if (!(start && start.x === 11 && start.y === 11)) errors.push('正式地图起点应为 (11,11)');
    if (longest < 7) errors.push('正式地图应有至少 7 格直线');
  }

  info = { width, height, open, starts, longest, connected };
  return { ok: errors.length === 0, errors: [...new Set(errors)], warnings, info };
}

function parseSimCsv(text) {
  const lines = String(text || '').split(/\r?\n/).filter((l) => l && !l.startsWith('map,policy'));
  const games = [];
  for (const line of lines) {
    const parts = line.split(',');
    if (parts.length < 9) continue;
    const [map, policy, seed, steps, score, health, collected, settles, cause] = parts;
    const stepsN = Number(steps);
    const scoreN = Number(score);
    if (!Number.isFinite(stepsN)) continue;
    games.push({
      map,
      policy,
      seed: Number(seed),
      steps: stepsN,
      score: scoreN,
      health: Number(health),
      collected: Number(collected),
      settles: Number(settles),
      cause,
    });
  }
  if (!games.length) return null;

  const policies = ['random', 'nearest', 'dodge', 'settle'];
  const perPolicy = {};
  for (const p of policies) {
    const g = games.filter((x) => x.policy === p);
    if (!g.length) continue;
    const sum = (f) => g.reduce((a, x) => a + f(x), 0);
    perPolicy[p] = {
      n: g.length,
      avgSteps: Math.round((sum((x) => x.steps) / g.length) * 10) / 10,
      avgScore: Math.round((sum((x) => x.score) / g.length) * 10) / 10,
      maxSteps: Math.max(...g.map((x) => x.steps)),
      maxScore: Math.max(...g.map((x) => x.score)),
      survived: g.filter((x) => x.cause === 'limit').length,
    };
  }

  const perMap = [];
  const mapOrder = [...new Set(games.map((x) => x.map))];
  for (const m of mapOrder) {
    const g = games.filter((x) => x.map === m);
    const sum = (f) => g.reduce((a, x) => a + f(x), 0);
    perMap.push({
      id: m,
      n: g.length,
      avgSteps: Math.round((sum((x) => x.steps) / g.length) * 10) / 10,
      avgScore: Math.round((sum((x) => x.score) / g.length) * 10) / 10,
      maxScore: Math.max(...g.map((x) => x.score)),
    });
  }

  const deathCauses = {};
  for (const x of games) {
    if (x.cause === 'limit') continue;
    deathCauses[x.cause] = (deathCauses[x.cause] || 0) + 1;
  }

  return { total: games.length, perPolicy, perMap, deathCauses };
}

function parseVerifySummary(output) {
  const summary = { tests: {}, buildOk: null };
  const re = /^(EditMode|PlayMode) result=(\w+) passed=(\d+) failed=(\d+)/;
  for (const line of String(output || '').split(/\r?\n/)) {
    const m = line.match(re);
    if (m) {
      summary.tests[m[1]] = {
        result: m[2],
        passed: Number(m[3]),
        failed: Number(m[4]),
      };
    }
    if (line.includes('Windows 构建通过')) summary.buildOk = true;
    if (line.includes('构建失败')) summary.buildOk = false;
  }
  return summary;
}

function parseTestXml(xmlText) {
  const m = String(xmlText || '').match(/<test-run\b[^>]*\bresult="([^"]+)"[^>]*>/);
  if (!m) return null;
  const passed = String(xmlText).match(/\bpassed="(\d+)"/);
  const failed = String(xmlText).match(/\bfailed="(\d+)"/);
  return {
    result: m[1],
    passed: passed ? Number(passed[1]) : 0,
    failed: failed ? Number(failed[1]) : 0,
  };
}

function readGitBranch(root) {
  try {
    const head = readFileSync(path.join(root, '.git', 'HEAD'), 'utf8');
    const m = head.match(/ref:\s*refs\/heads\/(.+)/);
    return m ? m[1].trim() : null;
  } catch {
    return null;
  }
}

export const inject = ['webServer', 'subprocess'];

export function apply(ctx, config = {}) {
  const jobs = new Map();
  let seq = 0;

  const resolveRoot = () => {
    const norm = (p) => String(p || '').replace(/\\/g, '/');
    const candidates = [];
    if (config.projectRoot && String(config.projectRoot).trim()) {
      candidates.push(String(config.projectRoot).trim());
    }
    if (process.env.SANBUQI_ROOT) candidates.push(process.env.SANBUQI_ROOT);

    const reg = ctx.get('workspaceRegistry');
    if (reg && typeof reg.list === 'function') {
      try {
        for (const ws of reg.list()) {
          if (ws && ws.path) candidates.push(ws.path);
        }
      } catch {
        /* ignore */
      }
    }
    const wd = ctx.get('workingDirectory');
    if (wd && wd.defaultDirectory) candidates.push(wd.defaultDirectory);
    candidates.push(process.cwd());

    const isProject = (p) => {
      try {
        return existsSync(path.join(p, 'Justfile')) && existsSync(path.join(p, 'version.json'));
      } catch {
        return false;
      }
    };
    for (const c of candidates) {
      if (c && isProject(c)) return norm(c);
    }
    return norm(candidates.find(Boolean) || process.cwd());
  };

  const contentDir = () => path.join(resolveRoot(), 'Unity', 'Assets', 'SanBuQi', 'Content');
  const outDir = () => path.join(resolveRoot(), 'TestResults', 'sanbuqi-workbench');

  async function readJsonSafe(p) {
    const raw = await fs.readFile(p, 'utf8');
    return JSON.parse(raw.replace(/^\uFEFF/, ''));
  }

  async function latestTestResult(root, platform) {
    const dir = path.join(root, 'TestResults');
    try {
      const files = await fs.readdir(dir);
      const candidates = files
        .filter((f) => f.startsWith(`${platform}-`) && f.endsWith('.xml'))
        .sort()
        .reverse();
      for (const f of candidates) {
        try {
          const xml = await fs.readFile(path.join(dir, f), 'utf8');
          const r = parseTestXml(xml);
          if (r) {
            const stat = await fs.stat(path.join(dir, f));
            return { file: f, at: stat.mtimeMs, ...r };
          }
        } catch {
          /* try next */
        }
      }
    } catch {
      /* ignore */
    }
    return null;
  }

  async function listBuilds(root) {
    const builds = [];
    const base = path.join(root, 'Builds');
    try {
      const entries = await fs.readdir(base, { withFileTypes: true });
      for (const e of entries) {
        if (!e.isDirectory()) continue;
        const p = path.join(base, e.name);
        let exe = null;
        try {
          const inner = await fs.readdir(p);
          const exeName = inner.find((f) => f.toLowerCase().endsWith('.exe'));
          if (exeName) {
            const st = await fs.stat(path.join(p, exeName));
            exe = { name: exeName, at: st.mtimeMs, size: st.size };
          }
        } catch {
          /* ignore */
        }
        const st = await fs.stat(p).catch(() => null);
        builds.push({ name: e.name, at: st ? st.mtimeMs : null, exe });
      }
    } catch {
      /* ignore */
    }
    builds.sort((a, b) => (b.at || 0) - (a.at || 0));
    return builds;
  }

  async function loadPersisted(key) {
    try {
      return JSON.parse(await fs.readFile(path.join(outDir(), key), 'utf8'));
    } catch {
      return null;
    }
  }

  async function overview() {
    const root = resolveRoot();
    const result = {
      root,
      version: null,
      catalog: null,
      rules: null,
      maps: [],
      docs: { params: [], strategies: [] },
      tests: { editMode: null, playMode: null },
      builds: [],
      simulation: null,
      lastJobs: {},
      branch: readGitBranch(root),
    };
    try {
      result.version = await readJsonSafe(path.join(root, 'version.json'));
    } catch {
      /* ignore */
    }
    try {
      result.catalog = await readJsonSafe(path.join(contentDir(), 'catalog.json'));
    } catch {
      result.catalog = { enabledMapIds: [] };
    }
    try {
      result.rules = await readJsonSafe(path.join(contentDir(), 'rules.json'));
    } catch {
      /* ignore */
    }

    const enabled = new Set((result.catalog && result.catalog.enabledMapIds) || []);
    const mapsDir = path.join(contentDir(), 'Maps');
    try {
      const files = (await fs.readdir(mapsDir)).filter((f) => f.endsWith('.json')).sort();
      for (const f of files) {
        let map = null;
        let error = null;
        try {
          map = await readJsonSafe(path.join(mapsDir, f));
        } catch (e) {
          error = String((e && e.message) || e);
        }
        const id = (map && map.id) || f.replace(/\.json$/, '');
        const validation = validateMap(map, result.rules || {});
        result.maps.push({
          file: f,
          id,
          name: (map && map.name) || '',
          version: (map && map.version) || 0,
          difficulty: (map && map.difficulty) || 'standard',
          enabled: enabled.has(id),
          parseError: error,
          rows: map && Array.isArray(map.rows) ? map.rows : [],
          start: map && map.start,
          validation,
        });
      }
    } catch {
      /* ignore */
    }

    try {
      const md = await fs.readFile(path.join(root, 'Docs', 'Design', '平衡性指标.md'), 'utf8');
      result.docs = parseBalanceDoc(md);
    } catch {
      /* ignore */
    }

    result.tests.editMode = await latestTestResult(root, 'EditMode');
    result.tests.playMode = await latestTestResult(root, 'PlayMode');
    result.builds = await listBuilds(root);
    result.simulation = await loadPersisted('last-sim.json');
    result.lastJobs = {
      verify: await loadPersisted('last-verify.json'),
      buildWindows: await loadPersisted('last-build-windows.json'),
    };
    return result;
  }

  function runningJob() {
    return [...jobs.values()].find((j) => j.status === 'running') || null;
  }

  async function resolveShell() {
    for (const name of ['pwsh', 'powershell.exe', 'powershell']) {
      try {
        return await ctx.subprocess.resolveExecutable(name, process.env);
      } catch {
        /* try next */
      }
    }
    const abs = 'C:\\WINDOWS\\System32\\WindowsPowerShell\\v1.0\\powershell.exe';
    if (existsSync(abs)) return abs;
    throw new Error('未找到 PowerShell');
  }

  function pwshRun(exe, script, args) {
    const quoted = `'${String(script).replace(/'/g, "''")}'`;
    const tail = (args || []).map((a) => String(a)).join(' ');
    const command = `[Console]::OutputEncoding=[System.Text.Encoding]::UTF8; & ${quoted}${tail ? ` ${tail}` : ''}`;
    return [exe, '-NoProfile', '-ExecutionPolicy', 'Bypass', '-Command', command];
  }

  function spawnJob(task, argv, cwd) {
    const id = `job-${Date.now().toString(36)}-${(seq += 1)}`;
    const handle = ctx.subprocess.spawn({
      argv,
      cwd,
      stdio: { stdin: 'ignore', stdout: { maxBytes: MAX_BYTES }, stderr: { maxBytes: MAX_BYTES } },
      graceMs: 10000,
      env: process.env,
    });
    const job = {
      id,
      task,
      status: 'running',
      startedAt: Date.now(),
      finishedAt: null,
      exitCode: null,
      output: '',
      summary: null,
      handle,
      offset: { stdout: 0, stderr: 0 },
    };
    jobs.set(id, job);

    handle.done
      .then(async (outcome) => {
        readMore(job);
        job.exitCode = outcome.exitCode;
        job.status = outcome.exitCode === 0 ? 'ok' : 'failed';
        job.finishedAt = Date.now();
        try {
          job.summary = await summarize(task, handle, cwd);
          if (job.summary) await persistSummary(task, job.summary);
        } catch {
          /* ignore */
        }
      })
      .catch((e) => {
        readMore(job);
        job.status = 'failed';
        job.finishedAt = Date.now();
        job.output = tailOf(`${job.output}\n${String((e && e.stack) || e)}`);
      });
    return job;
  }

  function readMore(job) {
    const handle = job.handle;
    for (const streamName of ['stdout', 'stderr']) {
      const reader = handle.collected && handle.collected[streamName];
      if (!reader) continue;
      const read = reader.readFrom(job.offset[streamName] || 0);
      if (read && read.text) {
        job.offset[streamName] = read.nextOffset;
        job.output = tailOf(`${job.output}${read.text}`);
      }
    }
  }

  async function summarize(task, handle, cwd) {
    if (task === 'simulate') {
      const reader = handle.collected && handle.collected.stdout;
      const full = reader ? reader.readFrom(0).text : '';
      const parsed = parseSimCsv(full);
      return parsed ? { at: Date.now(), ...parsed } : null;
    }
    if (task === 'verify' || task === 'verify-tests') {
      const reader = handle.collected && handle.collected.stdout;
      const full = reader ? reader.readFrom(0).text : '';
      return { at: Date.now(), ...parseVerifySummary(full) };
    }
    if (task === 'build-windows') {
      return { at: Date.now(), ok: handle.exitCode === 0 };
    }
    return null;
  }

  async function persistSummary(task, summary) {
    await fs.mkdir(outDir(), { recursive: true });
    const name =
      task === 'simulate'
        ? 'last-sim.json'
        : task === 'verify' || task === 'verify-tests'
          ? 'last-verify.json'
          : 'last-build-windows.json';
    await fs.writeFile(path.join(outDir(), name), JSON.stringify(summary, null, 2), 'utf8');
  }

  function jobView(job) {
    readMore(job);
    return {
      id: job.id,
      task: job.task,
      status: job.status,
      startedAt: job.startedAt,
      finishedAt: job.finishedAt,
      exitCode: job.exitCode,
      output: tailOf(job.output),
      summary: job.summary,
    };
  }

  const route = {
    kind: 'prefix',
    path: API_PREFIX,
    handler: async (req, res) => {
      const url = new URL(req.url || '/', 'http://127.0.0.1');
      const rest = url.pathname.slice(API_PREFIX.length);
      const method = req.method || 'GET';

      try {
        if (method === 'GET' && rest === '/overview') {
          return send(res, 200, await overview());
        }

        if (method === 'POST' && rest === '/catalog') {
          const body = await readBody(req);
          const { id, enabled } = body || {};
          if (typeof id !== 'string' || typeof enabled !== 'boolean') {
            return send(res, 400, { error: '缺少 id 或 enabled' });
          }
          const mapPath = path.join(contentDir(), 'Maps', `${id}.json`);
          try {
            await fs.access(mapPath);
          } catch {
            return send(res, 404, { error: '地图不存在' });
          }
          const catalogPath = path.join(contentDir(), 'catalog.json');
          const catalog = await readJsonSafe(catalogPath);
          const set = new Set(catalog.enabledMapIds || []);
          if (enabled) set.add(id);
          else set.delete(id);
          catalog.enabledMapIds = [...set];
          const tmp = `${catalogPath}.tmp-${Date.now()}`;
          await fs.writeFile(tmp, `${JSON.stringify(catalog, null, 2)}\n`, 'utf8');
          await fs.rename(tmp, catalogPath);
          return send(res, 200, { ok: true, enabledMapIds: catalog.enabledMapIds });
        }

        if (method === 'POST' && rest === '/run') {
          const running = runningJob();
          if (running) {
            return send(res, 409, { error: '已有任务运行中，请稍后再试。', jobId: running.id });
          }
          const body = await readBody(req);
          const { task, params } = body || {};
          const root = resolveRoot();
          let argv;
          const cwd = root;
          if (task === 'simulate') {
            const seeds = Math.max(1, Math.min(50, Number(params && params.seeds) || 8));
            const steps = Math.max(1, Math.min(20000, Number(params && params.steps) || 2000));
            const exe = await resolveShell();
            argv = pwshRun(
              exe,
              path.join(root, 'Tools', 'Simulation', 'Run.ps1'),
              ['-Seeds', String(seeds), '-Steps', String(steps)],
            );
          } else if (task === 'verify' || task === 'verify-tests') {
            const exe = await resolveShell();
            argv = pwshRun(
              exe,
              path.join(root, 'Tools', 'Verify.ps1'),
              task === 'verify-tests' ? ['-SkipBuild'] : [],
            );
          } else if (task === 'build-windows') {
            const exe = await resolveShell();
            argv = pwshRun(exe, path.join(root, 'Tools', 'Platform', 'windows.ps1'), []);
          } else {
            return send(res, 400, { error: '未知任务类型' });
          }
          const job = spawnJob(task, argv, cwd);
          return send(res, 200, { ok: true, jobId: job.id });
        }

        const jobMatch = rest.match(/^\/job\/([^/]+)$/);
        if (method === 'GET' && jobMatch) {
          const job = jobs.get(jobMatch[1]);
          if (!job) return send(res, 404, { error: '任务不存在' });
          return send(res, 200, jobView(job));
        }

        const cancelMatch = rest.match(/^\/job\/([^/]+)\/cancel$/);
        if (method === 'POST' && cancelMatch) {
          const job = jobs.get(cancelMatch[1]);
          if (!job) return send(res, 404, { error: '任务不存在' });
          if (job.status === 'running') {
            try {
              job.handle.terminate();
            } catch {
              /* ignore */
            }
          }
          return send(res, 200, jobView(job));
        }

        return send(res, 404, { error: '未找到接口' });
      } catch (e) {
        return send(res, 500, { error: String((e && e.message) || e) });
      }
    },
  };

  const disposeRoute = ctx.webServer.register(route);

  return () => {
    try {
      disposeRoute();
    } catch {
      /* ignore */
    }
    for (const job of jobs.values()) {
      if (job.status === 'running') {
        try {
          job.handle.terminate();
        } catch {
          /* ignore */
        }
      }
    }
  };
}
