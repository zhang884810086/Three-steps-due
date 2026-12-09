window.__ModuleLoader__.load({
  id: '@local/sanbuqi-workbench',
  factory(require) {
    const React = require('react');
    const { useState, useEffect, useRef } = React;
    const h = React.createElement;

    /* ------------------------------------------------------------------ */
    /* Shared store (one per client bundle; launcher and overlay share it) */
    /* ------------------------------------------------------------------ */
    const store = {
      open: false,
      tab: 'balance',
      data: null,
      loading: false,
      error: null,
      job: null,
      listeners: new Set(),
    };
    function emit() {
      for (const l of store.listeners) l();
    }
    function set(partial) {
      Object.assign(store, partial);
      emit();
    }
    function useStore(select) {
      const [value, setValue] = useState(() => select(store));
      useEffect(() => {
        const listener = () => setValue(select(store));
        store.listeners.add(listener);
        return () => store.listeners.delete(listener);
      }, []);
      return value;
    }

    async function call(pathname, opts) {
      const res = await fetch(`/sanbuqi-workbench/api-v5${pathname}`, opts);
      let body = null;
      try {
        body = await res.json();
      } catch {
        /* non-json */
      }
      if (!res.ok) {
        throw new Error((body && body.error) || `请求失败 (${res.status})`);
      }
      return body;
    }

    async function loadData() {
      set({ loading: true, error: null });
      try {
        const data = await call('/overview');
        set({ data, loading: false });
      } catch (e) {
        set({ loading: false, error: String((e && e.message) || e) });
      }
    }

    function openWorkbench(tab) {
      set({ open: true, tab: tab || 'balance' });
      loadData();
    }

    async function toggleMap(id, enabled) {
      try {
        await call('/catalog', {
          method: 'POST',
          headers: { 'content-type': 'application/json' },
          body: JSON.stringify({ id, enabled }),
        });
        await loadData();
      } catch (e) {
        set({ error: String((e && e.message) || e) });
      }
    }

    async function runTask(task, params, tab) {
      try {
        const res = await call('/run', {
          method: 'POST',
          headers: { 'content-type': 'application/json' },
          body: JSON.stringify({ task, params }),
        });
        set({ job: { id: res.jobId, status: 'running', output: '', summary: null }, tab });
      } catch (e) {
        set({ error: String((e && e.message) || e) });
      }
    }

    async function pollJob() {
      if (!store.job) return;
      try {
        const prev = store.job && store.job.status;
        const job = await call(`/job/${store.job.id}`);
        set({ job });
        if (prev === 'running' && job.status !== 'running') {
          loadData();
        }
      } catch {
        /* keep last state */
      }
    }

    async function cancelJob() {
      if (!store.job) return;
      try {
        await call(`/job/${store.job.id}/cancel`, { method: 'POST' });
        pollJob();
      } catch {
        /* ignore */
      }
    }

    /* ------------------------------------------------------------------ */
    /* Styles                                                              */
    /* ------------------------------------------------------------------ */
    const CSS = `
      .sbq-root { position: fixed; inset: 0; z-index: 1000; display: flex; align-items: center; justify-content: center; pointer-events: auto; }
      .sbq-backdrop { position: absolute; inset: 0; background: rgba(8,12,20,0.45); }
      .sbq-panel { position: relative; width: min(1060px, 94vw); height: min(720px, 86vh); display: flex; flex-direction: column; background: var(--dsw-alias-bg-layer-1); border: 1px solid var(--dsw-alias-border-l2); border-radius: 14px; box-shadow: 0 24px 64px rgba(0,0,0,0.35); overflow: hidden; }
      .sbq-header { display: flex; align-items: center; gap: 12px; padding: 12px 16px; border-bottom: 1px solid var(--dsw-alias-border-l1); }
      .sbq-title { font-size: 15px; font-weight: 600; color: var(--dsw-alias-label-primary); }
      .sbq-sub { font-size: 12px; color: var(--dsw-alias-label-secondary); }
      .sbq-tabs { display: flex; gap: 4px; margin-left: auto; }
      .sbq-tab { border: 1px solid transparent; background: transparent; color: var(--dsw-alias-label-secondary); font-size: 13px; padding: 6px 12px; border-radius: 8px; cursor: pointer; }
      .sbq-tab:hover { background: var(--dsw-alias-bg-layer-2); }
      .sbq-tab.active { color: var(--dsw-alias-label-primary); background: var(--dsw-alias-bg-layer-2); border-color: var(--dsw-alias-border-l1); font-weight: 600; }
      .sbq-close { margin-left: 4px; border: 1px solid var(--dsw-alias-border-l1); background: transparent; color: var(--dsw-alias-label-secondary); width: 28px; height: 28px; border-radius: 8px; cursor: pointer; font-size: 16px; line-height: 1; }
      .sbq-close:hover { background: var(--dsw-alias-bg-layer-2); color: var(--dsw-alias-label-primary); }
      .sbq-body { flex: 1; overflow: auto; padding: 16px; }
      .sbq-row { display: flex; gap: 12px; flex-wrap: wrap; }
      .sbq-card { background: var(--dsw-alias-bg-layer-2); border: 1px solid var(--dsw-alias-border-l1); border-radius: 10px; padding: 12px; min-width: 200px; flex: 1; }
      .sbq-card h4 { margin: 0 0 8px; font-size: 12px; font-weight: 600; color: var(--dsw-alias-label-secondary); text-transform: uppercase; letter-spacing: 0.02em; }
      .sbq-stat { font-size: 22px; font-weight: 700; color: var(--dsw-alias-label-primary); }
      .sbq-muted { color: var(--dsw-alias-label-secondary); font-size: 12px; }
      .sbq-table { width: 100%; border-collapse: collapse; font-size: 13px; }
      .sbq-table th, .sbq-table td { text-align: left; padding: 7px 10px; border-bottom: 1px solid var(--dsw-alias-border-l1); }
      .sbq-table th { color: var(--dsw-alias-label-secondary); font-weight: 600; font-size: 12px; }
      .sbq-table td { color: var(--dsw-alias-label-primary); }
      .sbq-btn { display: inline-flex; align-items: center; gap: 6px; border: 1px solid var(--dsw-alias-border-l2); background: var(--dsw-alias-bg-layer-2); color: var(--dsw-alias-label-primary); font-size: 13px; padding: 7px 12px; border-radius: 8px; cursor: pointer; }
      .sbq-btn:hover { border-color: var(--dsw-alias-brand-primary); }
      .sbq-btn.primary { background: var(--dsw-alias-brand-primary); border-color: var(--dsw-alias-brand-primary); color: #fff; }
      .sbq-btn:disabled { opacity: 0.5; cursor: default; }
      .sbq-input { width: 72px; background: var(--dsw-alias-bg-base); border: 1px solid var(--dsw-alias-border-l2); color: var(--dsw-alias-label-primary); border-radius: 7px; padding: 6px 8px; font-size: 13px; }
      .sbq-label { font-size: 12px; color: var(--dsw-alias-label-secondary); }
      .sbq-badge { display: inline-block; padding: 2px 8px; border-radius: 999px; font-size: 11px; font-weight: 600; }
      .sbq-badge.ok { background: color-mix(in srgb, var(--dsw-alias-state-success-primary) 18%, transparent); color: var(--dsw-alias-state-success-primary); }
      .sbq-badge.fail { background: color-mix(in srgb, var(--dsw-alias-state-error-primary) 18%, transparent); color: var(--dsw-alias-state-error-primary); }
      .sbq-badge.warn { background: color-mix(in srgb, var(--dsw-alias-state-warn-primary) 18%, transparent); color: var(--dsw-alias-state-warn-primary); }
      .sbq-console { background: #0d1420; color: #d7e2f2; font-family: ui-monospace, SFMono-Regular, Consolas, monospace; font-size: 12px; line-height: 1.5; padding: 12px; border-radius: 8px; white-space: pre-wrap; word-break: break-word; max-height: 300px; overflow: auto; }
      .sbq-mapgrid { font-family: ui-monospace, Consolas, monospace; font-size: 11px; line-height: 1.25; letter-spacing: 0; white-space: pre; color: var(--dsw-alias-label-primary); }
      .sbq-cell-wall { color: var(--dsw-alias-label-secondary); opacity: 0.55; }
      .sbq-cell-open { color: var(--dsw-alias-label-secondary); opacity: 0.35; }
      .sbq-cell-start { color: var(--dsw-alias-state-success-primary); font-weight: 700; }
      .sbq-cell-slide { color: #4da3ff; }
      .sbq-cell-hint { color: var(--dsw-alias-state-warn-primary); }
      .sbq-map-list { display: grid; grid-template-columns: repeat(auto-fill, minmax(300px, 1fr)); gap: 10px; }
      .sbq-mapcard { border: 1px solid var(--dsw-alias-border-l1); background: var(--dsw-alias-bg-layer-2); border-radius: 10px; padding: 10px; }
      .sbq-mapcard-head { display: flex; align-items: center; gap: 8px; }
      .sbq-mapcard-title { font-weight: 600; font-size: 13px; color: var(--dsw-alias-label-primary); }
      .sbq-errlist { color: var(--dsw-alias-state-error-primary); font-size: 12px; margin: 4px 0 0; padding-left: 16px; }
      .sbq-switch { position: relative; width: 34px; height: 20px; background: var(--dsw-alias-state-idle-primary); border-radius: 999px; border: none; cursor: pointer; transition: background 0.15s; }
      .sbq-switch[aria-checked="true"] { background: var(--dsw-alias-state-success-primary); }
      .sbq-switch::after { content: ""; position: absolute; top: 2px; left: 2px; width: 16px; height: 16px; border-radius: 50%; background: #fff; transition: left 0.15s; }
      .sbq-switch[aria-checked="true"]::after { left: 16px; }
      .sbq-launcher { display: flex; align-items: center; gap: 8px; border: 1px solid transparent; background: transparent; color: var(--dsw-alias-label-secondary); padding: 7px 9px; border-radius: 8px; cursor: pointer; }
      .sbq-launcher:hover { background: var(--dsw-alias-bg-layer-2); color: var(--dsw-alias-label-primary); }
      .sbq-launcher svg { display: block; }
      .sbq-launcher-label { font-size: 13px; }
      .sbq-error { border: 1px solid var(--dsw-alias-border-l1); background: var(--dsw-alias-bg-layer-2); color: var(--dsw-alias-state-error-primary); padding: 10px 12px; border-radius: 8px; font-size: 13px; margin-bottom: 12px; }
      .sbq-empty { color: var(--dsw-alias-label-secondary); font-size: 13px; padding: 24px; text-align: center; }
      .sbq-hint { font-size: 12px; color: var(--dsw-alias-label-secondary); margin-top: 8px; }
    `;

    /* ------------------------------------------------------------------ */
    /* Launcher button (sidebar.footer.action)                             */
    /* ------------------------------------------------------------------ */
    function LauncherIcon() {
      return h(
        'svg',
        { width: 18, height: 18, viewBox: '0 0 36 36', 'aria-hidden': true },
        h('g', { fill: 'currentColor' },
          h('rect', { x: 7, y: 8, width: 17, height: 3.4, rx: 1.7 }),
          h('rect', { x: 9.5, y: 16.3, width: 17, height: 3.4, rx: 1.7 }),
          h('rect', { x: 12, y: 24.6, width: 17, height: 3.4, rx: 1.7 }),
          h('circle', { cx: 6.4, cy: 6.4, r: 1.9 }),
        ),
      );
    }

    function Launcher(props) {
      const wide = !!(props && props.wide);
      return h(
        'button',
        {
          className: 'sbq-launcher',
          title: '三步棋工作台',
          'aria-label': '打开三步棋工作台',
          onClick: () => openWorkbench('balance'),
        },
        h(LauncherIcon),
        wide ? h('span', { className: 'sbq-launcher-label' }, '三步棋') : null,
      );
    }

    /* ------------------------------------------------------------------ */
    /* Small pieces                                                        */
    /* ------------------------------------------------------------------ */
    function Badge(props) {
      return h('span', { className: `sbq-badge ${props.kind}` }, props.children);
    }

    function Card(props) {
      return h('div', { className: 'sbq-card' }, h('h4', null, props.title), props.children);
    }

    function fmt(n) {
      return n == null ? '—' : String(n);
    }

    function timeAgo(ms) {
      if (!ms) return '—';
      const s = Math.round((Date.now() - ms) / 1000);
      if (s < 60) return `${s} 秒前`;
      if (s < 3600) return `${Math.round(s / 60)} 分钟前`;
      if (s < 86400) return `${Math.round(s / 3600)} 小时前`;
      return `${Math.round(s / 86400)} 天前`;
    }

    /* ------------------------------------------------------------------ */
    /* Balance panel                                                       */
    /* ------------------------------------------------------------------ */
    function BalancePanel(props) {
      const data = props.data;
      const rules = (data && data.rules) || {};
      const docs = (data && data.docs) || { params: [], strategies: [] };
      const sim = data && data.simulation;

      const params = docs.params.map((p) => {
        const actual = p.key ? rules[p.key] : null;
        const docNum = parseFloatNum(p.docValue);
        const drift = p.key && actual != null && docNum != null && Math.abs(actual - docNum) > 1e-9;
        return { ...p, actual, docNum, drift };
      });

      return h(
        'div',
        null,
        h('h3', { style: { marginTop: 0, color: 'var(--dsw-alias-label-primary)' } }, '平衡性实验室'),
        h('p', { className: 'sbq-muted' }, '当前 rules.json 参数与文档基线对比，可运行仿真验证策略表现。'),

        h('table', { className: 'sbq-table' },
          h('thead', null,
            h('tr', null,
              h('th', null, '参数'),
              h('th', null, '当前值'),
              h('th', null, '文档基线'),
              h('th', null, '范围'),
              h('th', null, '影响'),
            ),
          ),
          h('tbody', null,
            params.map((p) =>
              h('tr', { key: p.label },
                h('td', null, p.label),
                h('td', null, p.actual != null ? String(p.actual) : '—'),
                h('td', null, p.docValue || '—'),
                h('td', null, p.range || '—'),
                h('td', null, p.impact || '—'),
              ),
            ),
          ),
        ),

        h('div', { style: { marginTop: 18, display: 'flex', gap: 12, alignItems: 'center', flexWrap: 'wrap' } },
          h('span', { className: 'sbq-label' }, '仿真种子'),
          h('input', {
            className: 'sbq-input', type: 'number', min: 1, max: 50, defaultValue: 8,
            ref: (node) => { props.seedsRef.current = node; },
          }),
          h('span', { className: 'sbq-label' }, '步数上限'),
          h('input', {
            className: 'sbq-input', type: 'number', min: 1, max: 20000, defaultValue: 2000,
            ref: (node) => { props.stepsRef.current = node; },
          }),
          h('button', {
            className: 'sbq-btn primary',
            disabled: props.running,
            onClick: () => {
              const seeds = props.seedsRef.current ? Number(props.seedsRef.current.value) : 8;
              const steps = props.stepsRef.current ? Number(props.stepsRef.current.value) : 2000;
              runTask('simulate', { seeds, steps }, 'balance');
            },
          }, props.running ? '运行中…' : '运行仿真'),
          h('span', { className: 'sbq-muted' }, sim && sim.at ? `上次：${timeAgo(sim.at)}` : '尚未运行过'),
        ),

        sim && sim.perPolicy ? h('div', null,
          h('h4', { style: { color: 'var(--dsw-alias-label-secondary)', marginBottom: 6 } }, '策略表现（本次仿真）'),
          h('table', { className: 'sbq-table' },
            h('thead', null,
              h('tr', null,
                h('th', null, '策略'),
                h('th', null, '局数'),
                h('th', null, '平均步数'),
                h('th', null, '平均分'),
                h('th', null, '最高分'),
                h('th', null, '最高步数'),
                h('th', null, '存活到上限'),
              ),
            ),
            h('tbody', null,
              Object.entries(sim.perPolicy).map(([k, v]) =>
                h('tr', { key: k },
                  h('td', null, k),
                  h('td', null, fmt(v.n)),
                  h('td', null, fmt(v.avgSteps)),
                  h('td', null, fmt(v.avgScore)),
                  h('td', null, fmt(v.maxScore)),
                  h('td', null, fmt(v.maxSteps)),
                  h('td', null, `${v.survived}/${v.n}`),
                ),
              ),
            ),
          ),
          sim.deathCauses && Object.keys(sim.deathCauses).length
            ? h('p', { className: 'sbq-hint' }, `死亡原因：${Object.entries(sim.deathCauses).map(([k, v]) => `${k} ×${v}`).join('，')}`)
            : null,
        ) : null,

        docs.strategies && docs.strategies.length ? h('div', null,
          h('h4', { style: { color: 'var(--dsw-alias-label-secondary)', marginTop: 16, marginBottom: 6 } }, '文档基线（历史参考）'),
          h('table', { className: 'sbq-table' },
            h('thead', null,
              h('tr', null,
                h('th', null, '策略'),
                h('th', null, '平均存活'),
                h('th', null, '最高分'),
                h('th', null, '最高存活'),
                h('th', null, '胜率'),
              ),
            ),
            h('tbody', null,
              docs.strategies.map((s) =>
                h('tr', { key: s.name },
                  h('td', null, s.name),
                  h('td', null, s.avgSurvive),
                  h('td', null, s.maxScore),
                  h('td', null, s.maxSurvive),
                  h('td', null, s.winRate),
                ),
              ),
            ),
          ),
        ) : null,
      );
    }

    function parseFloatNum(text) {
      const m = String(text == null ? '' : text).match(/-?\d+(?:\.\d+)?/);
      return m ? Number(m[0]) : null;
    }

    /* ------------------------------------------------------------------ */
    /* Build / test panel                                                  */
    /* ------------------------------------------------------------------ */
    function BuildPanel(props) {
      const data = props.data;
      const running = props.running;
      const tests = (data && data.tests) || {};
      const builds = (data && data.builds) || [];
      const lastJobs = (data && data.lastJobs) || {};

      const btn = (label, task, primary) =>
        h('button', {
          className: primary ? 'sbq-btn primary' : 'sbq-btn',
          disabled: running,
          onClick: () => runTask(task, {}, 'build'),
        }, label);

      return h('div', null,
        h('h3', { style: { marginTop: 0, color: 'var(--dsw-alias-label-primary)' } }, '构建与测试'),
        h('p', { className: 'sbq-muted' }, '运行 Unity 单元测试与构建；下方为最近一次结果，控制台实时输出日志。'),

        h('div', { className: 'sbq-row', style: { marginBottom: 14 } },
          btn('运行单元测试 (EditMode+PlayMode)', 'verify-tests', true),
          btn('完整验证 (含构建)', 'verify', false),
          btn('构建 Windows', 'build-windows', false),
        ),

        h('div', { className: 'sbq-row', style: { marginBottom: 14 } },
          h(Card, { title: 'EditMode 测试' },
            tests.editMode
              ? h('div', null,
                  h('div', { className: 'sbq-stat', style: { fontSize: 18 } }, `${tests.editMode.passed} 通过 / ${tests.editMode.failed} 失败`),
                  h(Badge, { kind: tests.editMode.result === 'Passed' ? 'ok' : 'fail' }, tests.editMode.result),
                  h('div', { className: 'sbq-muted' }, timeAgo(tests.editMode.at)),
                )
              : h('div', { className: 'sbq-muted' }, '暂无结果'),
          ),
          h(Card, { title: 'PlayMode 测试' },
            tests.playMode
              ? h('div', null,
                  h('div', { className: 'sbq-stat', style: { fontSize: 18 } }, `${tests.playMode.passed} 通过 / ${tests.playMode.failed} 失败`),
                  h(Badge, { kind: tests.playMode.result === 'Passed' ? 'ok' : 'fail' }, tests.playMode.result),
                  h('div', { className: 'sbq-muted' }, timeAgo(tests.playMode.at)),
                )
              : h('div', { className: 'sbq-muted' }, '暂无结果'),
          ),
          h(Card, { title: '最近构建' },
            builds.length
              ? h('div', null,
                  h('div', { className: 'sbq-stat', style: { fontSize: 18 } }, builds[0].name),
                  builds[0].exe
                    ? h('div', { className: 'sbq-muted' }, `${builds[0].exe.name} · ${timeAgo(builds[0].exe.at)}`)
                    : null,
                )
              : h('div', { className: 'sbq-muted' }, '暂无构建产物'),
          ),
        ),

        h('div', { className: 'sbq-row' },
          h(Card, { title: '构建产物' },
            builds.length
              ? h('ul', { style: { margin: 0, paddingLeft: 18 } },
                  builds.map((b) =>
                    h('li', { key: b.name, className: 'sbq-muted' },
                      `${b.name}${b.exe ? ` — ${b.exe.name} (${timeAgo(b.exe.at)})` : ''}`,
                    ),
                  ),
                )
              : h('div', { className: 'sbq-muted' }, '无'),
          ),
        ),
      );
    }

    /* ------------------------------------------------------------------ */
    /* Map library panel                                                   */
    /* ------------------------------------------------------------------ */
    function cellClass(c) {
      if (c === 'S') return 'sbq-cell-start';
      if (c === '~') return 'sbq-cell-slide';
      if (c === 'o') return 'sbq-cell-hint';
      if (c === 'x') return 'sbq-cell-hint';
      if (c === '#') return 'sbq-cell-wall';
      return 'sbq-cell-open';
    }
    function cellText(c) {
      if (c === '#') return '█';
      if (c === '.') return '·';
      if (c === 'S') return 'S';
      if (c === '~') return '~';
      if (c === 'o') return 'o';
      if (c === 'x') return 'x';
      return c;
    }

    function MapGrid(props) {
      const rows = props.rows || [];
      return h('div', { className: 'sbq-mapgrid' },
        rows.map((row, i) =>
          h('div', { key: i },
            Array.from(row).map((c, j) =>
              h('span', { key: j, className: cellClass(c) }, cellText(c)),
            ),
          ),
        ),
      );
    }

    function MapCard(props) {
      const m = props.map;
      const [expanded, setExpanded] = useState(false);
      const v = m.validation || {};
      return h('div', { className: 'sbq-mapcard' },
        h('div', { className: 'sbq-mapcard-head' },
          h('button', {
            className: 'sbq-switch',
            role: 'switch',
            'aria-checked': m.enabled,
            'aria-label': `启用 ${m.name}`,
            onClick: () => toggleMap(m.id, !m.enabled),
          }),
          h('span', { className: 'sbq-mapcard-title' }, `${m.name} `),
          h('span', { className: 'sbq-muted' }, `${m.id} · ${v.info.width}×${v.info.height}`),
          h('span', { style: { marginLeft: 'auto' } },
            m.parseError
              ? h(Badge, { kind: 'fail' }, '解析失败')
              : v.ok
                ? h(Badge, { kind: 'ok' }, '通过')
                : h(Badge, { kind: 'fail' }, `${v.errors.length} 项问题`),
          ),
        ),
        (m.parseError || (v.errors && v.errors.length))
          ? h('ul', { className: 'sbq-errlist' },
              (v.errors || []).map((e) => h('li', { key: e }, e)),
              m.parseError ? h('li', { key: 'parse' }, m.parseError) : null,
            )
          : null,
        h('div', { style: { marginTop: 8 } },
          h('button', {
            className: 'sbq-btn',
            onClick: () => setExpanded(!expanded),
          }, expanded ? '收起' : '查看棋盘'),
        ),
        expanded ? h('div', { style: { marginTop: 8, overflow: 'auto' } }, h(MapGrid, { rows: m.rows })) : null,
      );
    }

    function MapPanel(props) {
      const data = props.data;
      const maps = (data && data.maps) || [];
      const enabledCount = maps.filter((m) => m.enabled).length;
      return h('div', null,
        h('h3', { style: { marginTop: 0, color: 'var(--dsw-alias-label-primary)' } }, '地图库'),
        h('p', { className: 'sbq-muted' }, `共 ${maps.length} 张地图，已启用 ${enabledCount} 张。开关写入 catalog.json，校验规则与 MapValidator 一致。`),
        maps.length
          ? h('div', { className: 'sbq-map-list' },
              maps.map((m) => h(MapCard, { key: m.id, map: m })),
            )
          : h('div', { className: 'sbq-empty' }, '未找到地图'),
      );
    }

    /* ------------------------------------------------------------------ */
    /* Job console                                                         */
    /* ------------------------------------------------------------------ */
    function JobConsole() {
      const job = useStore((s) => s.job);
      if (!job) return null;
      const statusLabel =
        job.status === 'running' ? '运行中' : job.status === 'ok' ? '完成' : '失败';
      const kind = job.status === 'running' ? 'warn' : job.status === 'ok' ? 'ok' : 'fail';
      return h('div', { style: { marginTop: 16 } },
        h('div', { style: { display: 'flex', alignItems: 'center', gap: 10, marginBottom: 8 } },
          h('strong', { style: { color: 'var(--dsw-alias-label-primary)', fontSize: 13 } }, `任务 ${job.id}`),
          h(Badge, { kind }, statusLabel),
          job.exitCode != null ? h('span', { className: 'sbq-muted' }, `退出码 ${job.exitCode}`) : null,
          h('span', { style: { marginLeft: 'auto' } },
            job.status === 'running'
              ? h('button', { className: 'sbq-btn', onClick: cancelJob }, '停止')
              : h('button', { className: 'sbq-btn', onClick: () => set({ job: null }) }, '关闭'),
          ),
        ),
        h('pre', { className: 'sbq-console' }, job.output || '（暂无输出）'),
      );
    }

    /* ------------------------------------------------------------------ */
    /* Workbench overlay                                                   */
    /* ------------------------------------------------------------------ */
    function Workbench() {
      const open = useStore((s) => s.open);
      const tab = useStore((s) => s.tab);
      const data = useStore((s) => s.data);
      const loading = useStore((s) => s.loading);
      const error = useStore((s) => s.error);
      const job = useStore((s) => s.job);
      const seedsRef = useRef(null);
      const stepsRef = useRef(null);

      useEffect(() => {
        function onKey(e) {
          if (e.key === 'Escape') set({ open: false });
        }
        if (open) {
          window.addEventListener('keydown', onKey);
          return () => window.removeEventListener('keydown', onKey);
        }
        return undefined;
      }, [open]);

      useEffect(() => {
        if (!(open && job && job.status === 'running')) return undefined;
        const t = setInterval(pollJob, 1200);
        return () => clearInterval(t);
      }, [open, job && job.status]);

      if (!open) return null;
      const running = !!(job && job.status === 'running');

      const tabDefs = [
        { id: 'balance', label: '平衡性' },
        { id: 'build', label: '构建与测试' },
        { id: 'maps', label: '地图库' },
      ];

      return h(
        'div',
        { className: 'sbq-root' },
        h('style', null, CSS),
        h('div', { className: 'sbq-backdrop', onClick: () => set({ open: false }) }),
        h('div', { className: 'sbq-panel', role: 'dialog', 'aria-modal': 'true', 'aria-label': '三步棋工作台' },
          h('div', { className: 'sbq-header' },
            h('span', { className: 'sbq-title' }, '三步棋工作台'),
            data && data.root ? h('span', { className: 'sbq-sub' }, data.root) : null,
            h('div', { className: 'sbq-tabs' },
              tabDefs.map((t) =>
                h('button', {
                  key: t.id,
                  className: `sbq-tab${tab === t.id ? ' active' : ''}`,
                  onClick: () => set({ tab: t.id }),
                }, t.label),
              ),
            ),
            h('button', { className: 'sbq-close', 'aria-label': '关闭', onClick: () => set({ open: false }) }, '×'),
          ),
          h('div', { className: 'sbq-body' },
            error ? h('div', { className: 'sbq-error' }, error) : null,
            loading && !data ? h('div', { className: 'sbq-empty' }, '加载中…') : null,
            data
              ? h('div', null,
                  tab === 'balance' ? h(BalancePanel, { data, running, seedsRef, stepsRef }) : null,
                  tab === 'build' ? h(BuildPanel, { data, running }) : null,
                  tab === 'maps' ? h(MapPanel, { data }) : null,
                  h(JobConsole),
                )
              : null,
          ),
        ),
      );
    }

    /* ------------------------------------------------------------------ */
    /* Registration                                                        */
    /* ------------------------------------------------------------------ */
    return {
      inject: ['slots'],
      apply(ctx) {
        ctx.slots.inject('sidebar.footer.action', () =>
          ctx.slots.register({ name: 'sidebar.footer.action', id: 'sanbuqi-workbench', order: 5 }, Launcher),
        );
        ctx.slots.inject('shell.overlay', () =>
          ctx.slots.register({ name: 'shell.overlay', id: 'sanbuqi-workbench', order: 100 }, Workbench),
        );
      },
    };
  },
});
