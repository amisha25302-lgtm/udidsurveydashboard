/* =============================================================================
   State Nodal Dashboard · Divyangjan Survey & UDID Status
   Plain JavaScript, no libraries. Talks to the ASP.NET Core API under /api.
   ============================================================================= */
(() => {
  'use strict';

  // ------------------------------------------------------------------ helpers
  const $ = (s, el = document) => el.querySelector(s);
  const $$ = (s, el = document) => [...el.querySelectorAll(s)];
  const esc = v => String(v ?? '').replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
  const n = v => v == null ? '—' : Number(v).toLocaleString('en-IN');
  const pctOf = (a, b) => b ? (a * 100 / b) : 0;
  const p1 = v => `${(Math.round(v * 10) / 10).toFixed(1)}%`;
  const MONTHS = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec'];
  const dt = (v, time) => {
    if (!v) return '—';
    const d = new Date(v);
    const s = `${String(d.getDate()).padStart(2, '0')}-${MONTHS[d.getMonth()]}-${d.getFullYear()}`;
    return time ? `${s} ${String(d.getHours()).padStart(2, '0')}:${String(d.getMinutes()).padStart(2, '0')}` : s;
  };

  const STATUS = {
    'Pending Verification': { cls: 'warn', color: 'var(--warn)', icon: '!', short: 'Pending' },
    'Verified': { cls: 'good', color: 'var(--good)', icon: '✓', short: 'Verified' },
    'Returned for Correction': { cls: 'serious', color: 'var(--serious)', icon: '↩', short: 'Returned' },
    'Rejected': { cls: 'crit', color: 'var(--crit)', icon: '✕', short: 'Rejected' },
  };

  // ------------------------------------------------------------------ state
  let meta = null;
  let summary = null;
  let page = 'overview';
  const state = {
    f: { scope: 'verified' },
    page: 1, size: 25, sort: 'entryDate', dir: 'desc',
    geoSort: { key: 'allEntries', dir: 'desc' },
    offSort: { key: 'entries', dir: 'desc' },
  };

  // ------------------------------------------------------------------ filter definitions
  const yesNo = (y, nn) => [['yes', y], ['no', nn]];
  const FILTERS = [
    { key: 'district', label: 'District', primary: true, opts: () => meta.districts.map(d => d.name) },
    { key: 'subArea', label: 'Block / Urban body', primary: true, opts: () => (meta.districts.find(d => d.name === state.f.district)?.subAreas || []).map(s => [s.name, `${s.name} · ${s.kind}`]), empty: 'Select district first' },
    { key: 'areaType', label: 'Area type', primary: true, opts: () => ['Rural', 'Urban'] },
    { key: 'gender', label: 'Gender', primary: true, opts: () => ['Male', 'Female', 'Transgender'] },
    { key: 'disabilityType', label: 'Type of disability', primary: true, opts: () => meta.disabilityTypes },
    { key: 'udid', label: 'UDID card', primary: true, opts: () => [['yes', 'Has UDID card'], ['no', 'No UDID card'], ['applied', 'No UDID · applied'], ['notapplied', 'No UDID · not applied']] },
    { key: 'from', label: 'Entry date from', type: 'date' },
    { key: 'to', label: 'Entry date to', type: 'date' },
    { key: 'status', label: 'Verification status', opts: () => meta.statuses, note: 'Switches to All entries' },
    { key: 'ageGroup', label: 'Age group', opts: () => meta.ageGroups.map(a => [a, a === '0-17' ? 'Children (0-17)' : a === '60+' ? 'Elderly (60+)' : a]) },
    { key: 'pctBand', label: 'Disability %', opts: () => meta.percentageBands },
    { key: 'cause', label: 'Since when', opts: () => meta.causes },
    { key: 'certificate', label: 'Disability certificate', opts: () => yesNo('Issued', 'Not issued') },
    { key: 'bpl', label: 'BPL status', opts: () => yesNo('BPL', 'Non-BPL') },
    { key: 'education', label: 'Education', opts: () => meta.educationLevels },
    { key: 'employment', label: 'Employment', opts: () => ['Government', 'Private', 'Not employed'] },
    { key: 'benefit', label: 'Department benefit', opts: () => yesNo('Taking benefit', 'No benefit') },
    { key: 'scheme', label: 'Scheme', opts: () => meta.schemes },
    { key: 'aadhaar', label: 'Aadhaar given', opts: () => yesNo('Given', 'Not given') },
    { key: 'entryMode', label: 'Entry mode', opts: () => ['Online', 'Offline'] },
    { key: 'quality', label: 'Action point / data check', opts: () => QUALITY.map(q => [q.key, q.label]) },
  ];
  const HIDDEN_FILTERS = { localBody: 'GP / Zone / Ward', q: 'Search' };

  const QUALITY = [
    { key: 'certNoUdid', label: 'Certificate but no UDID', icon: 'i', cls: 'info', sub: 'Easiest to convert: documents exist' },
    { key: 'eligibleNoPension', label: 'Eligible, no pension', icon: '!', cls: 'warn', sub: 'Adult, BPL, 40%+, no disability pension' },
    { key: 'pendingOver7', label: 'Pending over 7 days', icon: '!', cls: 'warn', sub: 'AD / DD verification overdue', scopeAll: true },
    { key: 'pctMismatch', label: 'Certificate % ≠ UDID %', icon: '!', cls: 'warn', sub: 'Percentage differs between documents' },
    { key: 'typeMismatch', label: 'Type differs', icon: '!', cls: 'warn', sub: 'Disability type on UDID differs' },
    { key: 'noMobile', label: 'No mobile number', icon: 'i', cls: 'info', sub: 'Cannot be contacted for camps' },
  ];

  const optLabel = (key, val) => {
    const f = FILTERS.find(x => x.key === key);
    if (!f || !f.opts) return val;
    const o = f.opts().find(o => (Array.isArray(o) ? o[0] : o) === val);
    return o ? (Array.isArray(o) ? o[1] : o) : val;
  };

  // ------------------------------------------------------------------ URL <-> state
  function readUrl() {
    const p = new URLSearchParams(location.search);
    for (const [k, v] of p) {
      if (k === 'page') state.page = +v || 1;
      else if (k === 'size') state.size = +v || 25;
      else if (k === 'sort') state.sort = v;
      else if (k === 'dir') state.dir = v;
      else if (v) state.f[k] = v;
    }
    if (!state.f.scope) state.f.scope = 'verified';
  }
  function filterQs() {
    const p = new URLSearchParams();
    for (const [k, v] of Object.entries(state.f)) if (v) p.set(k, v);
    return p;
  }
  function writeUrl() {
    const p = filterQs();
    if (state.page > 1) p.set('page', state.page);
    if (state.size !== 25) p.set('size', state.size);
    if (state.sort !== 'entryDate' || state.dir !== 'desc') { p.set('sort', state.sort); p.set('dir', state.dir); }
    history.replaceState(null, '', `${location.pathname}${p.toString() ? '?' + p : ''}${location.hash}`);
  }

  function setFilter(key, val, { reload = true } = {}) {
    if (val === '' || val == null) delete state.f[key]; else state.f[key] = val;
    if (key === 'district') { delete state.f.subArea; delete state.f.localBody; }
    if (key === 'subArea') delete state.f.localBody;
    if (key === 'status' && val) state.f.scope = 'all';
    if (key === 'scope' && val === 'verified') delete state.f.status;
    if (key === 'quality' && QUALITY.find(q => q.key === val)?.scopeAll) state.f.scope = 'all';
    state.page = 1;
    if (reload) refresh();
  }

  // ------------------------------------------------------------------ fetch
  let ctrl = null;
  async function api(path, signal) {
    const r = await fetch(path, { signal, headers: { Accept: 'application/json' } });
    if (!r.ok) throw new Error(`${r.status} ${r.statusText}`);
    return r.json();
  }

  let timer = null;
  function refresh() {
    clearTimeout(timer);
    timer = setTimeout(load, 120);
    syncControls();
  }

  async function load() {
    ctrl?.abort();
    ctrl = new AbortController();
    writeUrl();
    $('#loading').hidden = false;
    const qs = filterQs().toString();
    try {
      const [s, recs] = await Promise.all([
        api(`/api/summary?${qs}`, ctrl.signal),
        api(`/api/records?${qs}&page=${state.page}&size=${state.size}&sort=${state.sort}&dir=${state.dir}`, ctrl.signal),
      ]);
      summary = s;
      renderSummary(s);
      renderRegister(recs);
    } catch (e) {
      if (e.name !== 'AbortError') {
        console.error(e);
        $('#kpis').innerHTML = `<div class="card empty">Could not load data (${esc(e.message)}). Check that the server is running.</div>`;
      }
    } finally {
      $('#loading').hidden = true;
    }
  }

  async function loadRecordsOnly() {
    writeUrl();
    const qs = filterQs().toString();
    renderRegister(await api(`/api/records?${qs}&page=${state.page}&size=${state.size}&sort=${state.sort}&dir=${state.dir}`));
  }

  // ------------------------------------------------------------------ filter controls
  function buildFilters() {
    const grid = $('#filtersGrid');
    grid.innerHTML = FILTERS.map(f => `
      <div class="f ${f.primary ? '' : 'more'}">
        <label for="f-${f.key}">${esc(f.label)}</label>
        ${f.type === 'date'
          ? `<input type="date" id="f-${f.key}" data-key="${f.key}" min="${meta.surveyStart.slice(0, 10)}" max="${meta.today.slice(0, 10)}">`
          : `<select id="f-${f.key}" data-key="${f.key}"></select>`}
      </div>`).join('');
    grid.addEventListener('change', e => {
      const k = e.target.dataset.key;
      if (k) setFilter(k, e.target.value);
    });
  }

  function syncControls() {
    for (const f of FILTERS) {
      const el = $(`#f-${f.key}`);
      if (!el) continue;
      const v = state.f[f.key] || '';
      if (el.tagName === 'SELECT') {
        const opts = f.opts();
        const first = opts.length || !f.empty ? 'All' : f.empty;
        el.innerHTML = `<option value="">${esc(first)}</option>` + opts.map(o => {
          const [val, lab] = Array.isArray(o) ? o : [o, o];
          return `<option value="${esc(val)}">${esc(lab)}</option>`;
        }).join('');
        el.disabled = !opts.length;
      }
      el.value = v;
      el.classList.toggle('set', !!v);
    }
    $$('.scope button').forEach(b => b.setAttribute('aria-checked', String(b.dataset.scope === state.f.scope)));
    if ($('#q') !== document.activeElement) $('#q').value = state.f.q || '';
    $('#pageSize').value = String(state.size);

    // chips
    const chips = [];
    for (const [k, v] of Object.entries(state.f)) {
      if (!v || k === 'scope') continue;
      const label = FILTERS.find(f => f.key === k)?.label || HIDDEN_FILTERS[k] || k;
      const value = (k === 'from' || k === 'to') ? dt(v) : optLabel(k, v);
      chips.push(`<span class="chip"><b>${esc(label)}:</b> ${esc(value)}<button data-clear="${k}" aria-label="Remove ${esc(label)} filter">✕</button></span>`);
    }
    $('#chips').innerHTML = chips.join('');
    renderFilterNote(chips);
    const count = chips.length;
    $('#filterCount').hidden = !count;
    $('#filterCount').textContent = count;
  }

  // ------------------------------------------------------------------ tooltip
  const tip = $('#tip');
  function showTip(html, x, y) {
    tip.innerHTML = html;
    tip.hidden = false;
    const r = tip.getBoundingClientRect();
    let left = x + 14, top = y + 14;
    if (left + r.width > innerWidth - 8) left = x - r.width - 14;
    if (top + r.height > innerHeight - 8) top = y - r.height - 14;
    // the page may be scaled with CSS zoom: positions are measured on screen, so divide by the scale
    const z = parseFloat(getComputedStyle(document.documentElement).zoom) || 1;
    tip.style.left = `${Math.max(8, left) / z}px`;
    tip.style.top = `${Math.max(8, top) / z}px`;
  }
  const hideTip = () => { tip.hidden = true; };
  document.addEventListener('mousemove', e => {
    const t = e.target.closest?.('[data-tip]');
    if (t) showTip(t.dataset.tip, e.clientX, e.clientY);
    else if (!e.target.closest?.('.trend')) hideTip();
  });
  const tipRow = (label, value, color) =>
    `<div class="tr"><span>${color ? `<i class="sw" style="background:${color};margin:0"></i>` : ''}${esc(label)}</span><em>${value}</em></div>`;

  // ------------------------------------------------------------------ summary render
  function renderSummary(s) {
    renderKpis(s);
    renderMap(s);
    renderOverview(s);
    if (page === 'overview') renderTrend(s.trend);

    renderCoverageKpis(s);
    renderGeo(s);
    renderPriority(s, '#priority', 10);

    renderSectionKpis(s);
    stackBars('#byType', s.byType, 'disabilityType');
    stackBars('#byPct', s.byPctBand, 'pctBand');
    stackBars('#byCause', s.byCause, 'cause');
    stackBars('#byGender', s.byGender, 'gender');
    stackBars('#byArea', s.byArea, 'areaType');
    stackBars('#byAge', s.byAge, 'ageGroup', { labels: { '0-17': 'Children 0-17', '60+': 'Elderly 60+' } });
    stackBars('#byBpl', s.byBpl, 'bpl', { values: { 'BPL': 'yes', 'Non-BPL': 'no' } });
    stackBars('#byEducation', s.byEducation, 'education');
    singleBars('#bySchemes', s.bySchemes, 'scheme', s.kpis.total);
    renderBenefitGeo(s);

    renderPipeline(s.pipeline);
    renderVerGeo(s);
    renderOfficers(s.officers);
    renderActions(s);
    renderReports(s);
    $('#navActions').textContent = s.pipeline.pendingOver7 ? n(s.pipeline.pendingOver7) : '';
    $('#navActions').title = 'Entries pending verification for more than 7 days';
  }

  function kpi({ label, value, sub, meter, meterColor, filter, title, accent }) {
    const tag = filter ? 'button' : 'div';
    const data = filter ? ` data-kpi-filter='${esc(JSON.stringify(filter))}'` : '';
    return `<${tag} class="kpi${accent ? ' accent-' + accent : ''}"${data}${title ? ` title="${esc(title)}"` : ''}>
      <span class="k-label">${label}</span>
      <span class="k-value">${value}</span>
      ${meter != null
        ? `<span class="meter"><span style="width:${Math.min(100, meter)}%;background:${meterColor}"></span></span>`
        : '<span class="meter blank" aria-hidden="true"></span>'}
      <span class="k-sub">${sub || '&nbsp;'}</span>
    </${tag}>`;
  }

  // ---------- overview: 4 headline numbers
  function renderKpis(s) {
    const k = s.kpis, t = k.total, cov = pctOf(k.withUdid, t);
    $('#kpis').innerHTML = [
      kpi({ label: 'Divyangjan surveyed', value: n(t), sub: `${n(k.rural)} rural · ${n(k.urban)} urban` }),
      kpi({ label: 'UDID coverage', value: p1(cov), meter: cov, meterColor: 'var(--s1)', sub: `${n(k.withUdid)} have a UDID card`, filter: { udid: 'yes' }, accent: 'blue' }),
      kpi({ label: 'Without UDID card', value: n(k.withoutUdid), sub: `${n(k.appliedAwaiting)} applied · ${n(k.notApplied)} not applied`, filter: { udid: 'no' }, accent: 'orange' }),
      kpi({ label: 'Pending verification', value: n(s.pipeline.pending), sub: `${n(s.pipeline.pendingOver7)} waiting over 7 days`, filter: { status: 'Pending Verification' } }),
    ].join('');
  }

  // ---------- state map (choropleth)
  const MAP_METRICS = {
    coverage: { label: 'UDID coverage', short: 'Coverage', val: r => r.total ? pctOf(r.udid, r.total) : null, fmt: p1, ramp: 'green', worstFirst: 'asc' },
    noUdid: { label: 'Without UDID', short: 'Without UDID', val: r => r.noUdid, fmt: n, ramp: 'orange', worstFirst: 'desc' },
    surveyed: { label: 'Total beneficiaries', short: 'Beneficiaries', val: r => r.allEntries, fmt: n, ramp: 'blue', worstFirst: 'desc' },
    benefit: { label: 'Benefit coverage', short: 'Benefits', val: r => r.total ? pctOf(r.benefit, r.total) : null, fmt: p1, ramp: 'blue', worstFirst: 'asc' },
    pending: { label: 'Pending verification', short: 'Pending', val: r => r.pending, fmt: n, ramp: 'orange', worstFirst: 'desc' },
  };
  // Sequential ramps, light to dark (one hue each).
  const RAMPS = {
    blue: ['#dbeafc', '#9dc8f7', '#519ced', '#1b64be', '#0e3d7e'],
    green: ['#e6f5e3', '#a9dca2', '#5fba6a', '#24894a', '#0b5a2e'],   // UDID coverage: light = low, dark = high
    orange: ['#fde4d5', '#f9b48f', '#f47230', '#c8521a', '#8a3410'],
  };
  const SHORT_NAMES = {
    'Gaurela-Pendra-Marwahi': 'GPM', 'Manendragarh-Chirmiri-Bharatpur': 'MCB', 'Mohla-Manpur-Ambagarh Chowki': 'MMAC',
    'Khairagarh-Chhuikhadan-Gandai': 'KCG', 'Sarangarh-Bilaigarh': 'Sarangarh', 'Baloda Bazar-Bhatapara': 'Baloda Bazar',
    'Balrampur-Ramanujganj': 'Balrampur', 'Janjgir-Champa': 'Janjgir',
  };
  let mapGeo = null;
  let mapMetric = localStorage.getItem('udid.mapMetric') || 'coverage';
  if (!MAP_METRICS[mapMetric]) mapMetric = 'coverage';

  async function loadMapShapes() {
    try { mapGeo = await (await fetch('data/chhattisgarh-districts.json')).json(); }
    catch { mapGeo = null; }
  }

  // Draws the district map into one card. Used on the Overview and on District Coverage.
  // With zoom, the map zooms to the selected district and fades the others.
  function drawMap(ids, s, { zoom = false } = {}) {
    const el = $(ids.map);
    if (!el) return;
    $(ids.metric).innerHTML = Object.entries(MAP_METRICS).map(([k, m]) =>
      `<button role="radio" data-map-metric="${k}" aria-checked="${k === mapMetric}">${m.short}</button>`).join('');
    if (!mapGeo) { el.innerHTML = '<div class="empty">Map could not be loaded.</div>'; return; }

    const M = MAP_METRICS[mapMetric], ramp = RAMPS[M.ramp];
    const rows = Object.fromEntries(s.mapDistricts.map(r => [r.label, r]));
    const vals = s.mapDistricts.map(M.val).filter(v => v != null);
    const lo = Math.min(...vals), hi = Math.max(...vals);
    const step = (hi - lo) / ramp.length || 1;
    const bin = v => v == null ? -1 : Math.min(ramp.length - 1, Math.floor((v - lo) / step));
    const focus = zoom && state.f.district ? mapGeo.districts.find(d => d.name === state.f.district) : null;

    const paths = mapGeo.districts.map(d => {
      const r = rows[d.name] || { label: d.name, allEntries: 0, total: 0, udid: 0, noUdid: 0, applied: 0, benefit: 0, pending: 0 };
      const v = M.val(r), b = bin(v);
      const cls = state.f.district === d.name ? 'sel' : (focus ? 'dim' : '');
      // the selected view's own row is only shown for Benefits; for the others it would repeat a row below
      const tip = `<b>${esc(d.name)}</b>${mapMetric === 'benefit' ? tipRow(M.label, v == null ? '—' : M.fmt(v), b >= 0 ? ramp[b] : null) : ''}` +
        tipRow('Total beneficiaries', n(r.allEntries)) + (state.f.scope === 'all' ? '' : tipRow('Verified', n(r.total))) + tipRow('With UDID', `${n(r.udid)} · ${p1(pctOf(r.udid, r.total))}`) +
        tipRow('Without UDID', n(r.noUdid)) + tipRow('Pending verification', n(r.pending));
      return `<path d="${d.path}" fill="${b >= 0 ? ramp[b] : 'var(--surface-2)'}" class="${cls}"
        data-district="${esc(d.name)}" data-tip="${esc(tip)}" tabindex="0" role="button" aria-label="${esc(d.name)}: ${v == null ? 'no data' : M.fmt(v)}"/>`;
    }).join('');

    // viewBox: whole state, or the focused district with some of its neighbours around it
    let vb = [0, 0, mapGeo.width, mapGeo.height];
    if (focus) {
      const nums = focus.path.match(/-?\d+(\.\d+)?/g).map(Number);
      const xs = nums.filter((_, i) => i % 2 === 0), ys = nums.filter((_, i) => i % 2 === 1);
      let x0 = Math.min(...xs), x1 = Math.max(...xs), y0 = Math.min(...ys), y1 = Math.max(...ys);
      const pad = Math.max(x1 - x0, y1 - y0) * 0.35 + 20;
      vb = [x0 - pad, y0 - pad, x1 - x0 + pad * 2, y1 - y0 + pad * 2];
    }
    const scale = vb[2] / mapGeo.width;
    const labels = mapGeo.districts.map(d => {
      const r = rows[d.name]; const b = r ? bin(M.val(r)) : -1;
      const name = focus && d.name === focus.name ? d.name : (SHORT_NAMES[d.name] || d.name);
      return `<text x="${d.cx}" y="${d.cy}" class="${b >= 3 ? 'on-dark' : ''}${focus && d !== focus ? ' faint' : ''}">${esc(name)}</text>`;
    }).join('');
    el.innerHTML = `<svg viewBox="${vb.map(v => v.toFixed(1)).join(' ')}" role="img" aria-label="${esc(M.label)} by district">
      <g class="districts">${paths}</g><g class="labels" aria-hidden="true" style="font-size:${(12.5 * Math.max(scale, 0.28)).toFixed(2)}px">${labels}</g></svg>`;
    if (zoom) {
      // keep the current zoom while data refreshes; reset it when the base view changes (another district)
      const key = vb.map(v => v.toFixed(1)).join(',');
      if (mapZoom.key !== key) mapZoom = { key, base: vb, k: 1, cx: vb[0] + vb[2] / 2, cy: vb[1] + vb[3] / 2 };
      applyMapZoom();
    }

    $(ids.legend).innerHTML = `<span class="ml-title">${esc(M.label)}</span>` + ramp.map((c, i) => {
      const a0 = lo + step * i, z = i === ramp.length - 1 ? hi : lo + step * (i + 1);
      return `<span class="ml-item"><i style="background:${c}"></i>${M.fmt(a0)}–${M.fmt(z)}</span>`;
    }).join('');
  }

  // ---------- map zoom (District Coverage map): buttons, drag to pan, full screen
  let mapZoom = { key: '', base: [0, 0, 1, 1], k: 1, cx: 0, cy: 0 };
  let mapDragged = false;
  function applyMapZoom() {
    const svg = $('#covMap svg');
    if (!svg) return;
    const [bx, by, bw, bh] = mapZoom.base;
    const w = bw / mapZoom.k, h = bh / mapZoom.k;
    // keep the view inside the base area
    mapZoom.cx = Math.min(Math.max(mapZoom.cx, bx + w / 2), bx + bw - w / 2);
    mapZoom.cy = Math.min(Math.max(mapZoom.cy, by + h / 2), by + bh - h / 2);
    svg.setAttribute('viewBox', `${(mapZoom.cx - w / 2).toFixed(1)} ${(mapZoom.cy - h / 2).toFixed(1)} ${w.toFixed(1)} ${h.toFixed(1)}`);
    // district names stay about 11 px on screen whatever the zoom or card size
    const lab = $('.labels', svg);
    const rect = svg.getBoundingClientRect();
    if (lab && rect.width) {
      // on-screen width of one full-state width; names need roughly 340 px to stay readable
      const shown = Math.min(rect.width, rect.height * w / h);
      const stateWidthOnScreen = shown * mapGeo.width / w;
      lab.style.fontSize = `${(9.5 * w / shown).toFixed(2)}px`;
      const hide = stateWidthOnScreen < 340;
      lab.style.display = hide ? 'none' : '';
      const hint = $('#covLabelHint');
      if (hint) hint.hidden = !hide;
    }
    svg.classList.toggle('zoomed', mapZoom.k > 1);
    const lvl = $('#covZoomLevel');
    lvl.hidden = mapZoom.k === 1;
    lvl.textContent = `${Math.round(mapZoom.k * 100)}% · drag to move`;
    $('[data-zoom="out"]').disabled = mapZoom.k <= 1;
    $('[data-zoom="in"]').disabled = mapZoom.k >= 8;
  }
  function zoomMap(action) {
    if (action === 'full') {
      const card = $('#covMapWrap').closest('.map-card');
      if (document.fullscreenElement) document.exitFullscreen(); else if (card.requestFullscreen) card.requestFullscreen();
      return;
    }
    if (action === 'in') mapZoom.k = Math.min(8, mapZoom.k * 1.5);
    else if (action === 'out') mapZoom.k = Math.max(1, mapZoom.k / 1.5);
    else { mapZoom.k = 1; mapZoom.cx = mapZoom.base[0] + mapZoom.base[2] / 2; mapZoom.cy = mapZoom.base[1] + mapZoom.base[3] / 2; }
    applyMapZoom();
  }
  function wireMapPan() {
    const host = $('#covMap');
    let start = null;
    host.addEventListener('pointerdown', e => {
      if (mapZoom.k === 1 || e.button !== 0) return;
      const svg = $('svg', host);
      start = { x: e.clientX, y: e.clientY, cx: mapZoom.cx, cy: mapZoom.cy, per: (mapZoom.base[2] / mapZoom.k) / svg.getBoundingClientRect().width };
      mapDragged = false;
    });
    addEventListener('pointermove', e => {
      if (!start) return;
      const dx = e.clientX - start.x, dy = e.clientY - start.y;
      if (Math.abs(dx) + Math.abs(dy) > 4) mapDragged = true;
      if (!mapDragged) return;
      mapZoom.cx = start.cx - dx * start.per;
      mapZoom.cy = start.cy - dy * start.per;
      applyMapZoom();
      hideTip();
    });
    addEventListener('pointerup', () => { start = null; setTimeout(() => { mapDragged = false; }, 0); });
    // Ctrl + mouse wheel zooms (a plain wheel keeps scrolling the page)
    host.addEventListener('wheel', e => {
      if (!e.ctrlKey) return;
      e.preventDefault();
      zoomMap(e.deltaY < 0 ? 'in' : 'out');
    }, { passive: false });
    document.addEventListener('fullscreenchange', () => setTimeout(applyMapZoom, 50));
  }

  function renderMap(s) {
    drawMap({ map: '#covMap', metric: '#covMapMetric', legend: '#covMapLegend' }, s, { zoom: true });
    const btn = $('#covMapState');
    if (btn) btn.hidden = !state.f.district;

    // Overview ranking: the 8 districts with the lowest UDID coverage
    const ranked = s.mapDistricts.filter(r => r.total > 0).map(r => ({ ...r, v: pctOf(r.udid, r.total) }))
      .sort((a, b) => a.v - b.v).slice(0, 8);
    $('#ovRank').innerHTML = ranked.map(r => `
      <div class="bar-row" data-district="${esc(r.label)}" role="button" tabindex="0"
           data-tip="${esc(`<b>${esc(r.label)}</b>${tipRow('UDID coverage', p1(r.v), 'var(--s1)')}${tipRow('Without UDID', n(r.noUdid), 'var(--s2)')}${tipRow('Surveyed', n(r.total))}`)}">
        <span class="bar-label">${esc(r.label)}</span>
        <span class="bar-track"><span class="single" style="width:${r.v}%"></span></span>
        <span class="bar-val">${p1(r.v)}<small>${n(r.noUdid)} left</small></span>
      </div>`).join('');
  }

  // ---------- overview: needs-attention list
  function renderOverview(s) {
    const k = s.kpis, q = s.quality;
    const items = [
      { attr: `data-kpi-filter='${esc(JSON.stringify({ udid: 'notapplied' }))}'`, ico: 'crit', icon: '!', label: 'No UDID and not applied', sub: 'Need UDID enrolment', v: k.notApplied },
      { attr: 'data-quality="certNoUdid"', ico: 'info', icon: 'i', label: 'Certificate but no UDID', sub: 'Quick to convert', v: k.certNoUdid },
      { attr: 'data-quality="eligibleNoPension"', ico: 'warn', icon: '!', label: 'Eligible, no pension', sub: 'Adult, BPL, 40%+ disability', v: k.eligibleNoPension },
      { attr: 'data-status="Returned for Correction"', ico: 'warn', icon: '↩', label: 'Returned for correction', sub: 'With field officers', v: q.returned },
      { attr: 'data-quality="pendingOver7"', ico: 'warn', icon: '!', label: 'Pending over 7 days', sub: 'AD / DD verification overdue', v: q.pendingOver7 },
      { attr: 'data-quality="pctMismatch"', ico: 'warn', icon: '!', label: 'Percentage mismatch', sub: 'Certificate % differs from UDID %', v: q.pctMismatch },
    ];
    $('#ovActions').innerHTML = items.map(i => `
      <button ${i.attr} data-go="data">
        <span class="ico ${i.ico}" aria-hidden="true">${i.icon}</span>
        <span class="al-text">${esc(i.label)}<small>${esc(i.sub)}</small></span>
        <span class="al-val">${n(i.v)}</span>
      </button>`).join('');
  }

  // ---------- page KPI rows
  const plural = level => ({ District: 'Districts', 'Block / Urban body': 'Blocks / Urban bodies', 'Gram Panchayat / Zone / Ward': 'GPs / Zones / Wards' }[level] || level);

  function renderCoverageKpis(s) {
    const k = s.kpis;
    const areas = s.geo.filter(r => r.total > 0);
    const low = areas.filter(r => pctOf(r.udid, r.total) < 50).length;
    $('#covKpis').innerHTML = [
      kpi({ label: 'UDID coverage', value: p1(pctOf(k.withUdid, k.total)), meter: pctOf(k.withUdid, k.total), meterColor: 'var(--s1)', sub: `${n(k.withUdid)} of ${n(k.total)}`, accent: 'blue' }),
      kpi({ label: 'Without UDID', value: n(k.withoutUdid), sub: `${n(k.appliedAwaiting)} applied · ${n(k.notApplied)} not applied`, filter: { udid: 'no' }, accent: 'orange' }),
      kpi({ label: 'Certificate, but no UDID', value: n(k.certNoUdid), sub: 'Quickest to convert', filter: { quality: 'certNoUdid' } }),
      kpi({ label: 'Below 50% coverage', value: `${n(low)} <small>of ${n(areas.length)}</small>`, sub: plural(s.geoLevel).toLowerCase() }),
    ].join('');
  }

  function renderSectionKpis(s) {
    const k = s.kpis, t = k.total;
    $('#disKpis').innerHTML = [
      kpi({ label: 'Benchmark disability (40%+)', value: n(k.benchmark), sub: `${p1(pctOf(k.benchmark, t))} of surveyed` }),
      kpi({ label: 'Severe (80%+)', value: n(k.severe), sub: p1(pctOf(k.severe, t)), filter: { pctBand: '80-100%' } }),
      kpi({ label: 'Disability certificate', value: n(k.certHolders), sub: `${p1(pctOf(k.certHolders, t))} hold one`, filter: { certificate: 'yes' } }),
      kpi({ label: 'Neither certificate nor UDID', value: n(k.noCertNoUdid), sub: 'Need medical board assessment' }),
    ].join('');
    $('#demKpis').innerHTML = [
      kpi({ label: 'Women', value: n(k.women), sub: p1(pctOf(k.women, t)), filter: { gender: 'Female' } }),
      kpi({ label: 'Children (0-17)', value: n(k.children), sub: p1(pctOf(k.children, t)), filter: { ageGroup: '0-17' } }),
      kpi({ label: 'Elderly (60+)', value: n(k.elderly), sub: p1(pctOf(k.elderly, t)), filter: { ageGroup: '60+' } }),
      kpi({ label: 'Employed', value: n(k.employed), sub: `${p1(pctOf(k.employed, k.workingAge))} of working age` }),
    ].join('');
    $('#benKpis').innerHTML = [
      kpi({ label: 'Taking any benefit', value: n(k.benefitCovered), meter: pctOf(k.benefitCovered, t), meterColor: 'var(--s1)', sub: `${p1(pctOf(k.benefitCovered, t))} of surveyed`, filter: { benefit: 'yes' }, accent: 'blue' }),
      kpi({ label: 'On disability pension', value: n(k.pension), sub: p1(pctOf(k.pension, t)), filter: { scheme: 'Disability Pension' } }),
      kpi({ label: 'Eligible, no pension', value: n(k.eligibleNoPension), sub: 'Adult, BPL, 40%+ disability', filter: { quality: 'eligibleNoPension' }, accent: 'orange' }),
      kpi({ label: 'BPL with no benefit', value: n(k.bplNoBenefit), sub: `${p1(pctOf(k.bplNoBenefit, k.bpl))} of BPL`, filter: { bpl: 'yes', benefit: 'no' } }),
    ].join('');
  }

  function renderBenefitGeo(s) {
    $('#benGeoTitle').textContent = `Benefit coverage by ${s.geoLevel.toLowerCase()}`;
    const rows = s.geo.filter(r => r.total > 0).map(r => ({ ...r, cov: pctOf(r.benefit, r.total) })).sort((a, b) => a.cov - b.cov);
    $('#benGeo').innerHTML = rows.length ? rows.map(r => `
      <div class="bar-row" data-geo="${esc(r.label)}"
           data-tip="${esc(`<b>${esc(r.label)}</b>${tipRow('Taking benefit', `${n(r.benefit)} · ${p1(r.cov)}`, 'var(--s1)')}${tipRow('BPL', n(r.bpl))}${tipRow('Surveyed', n(r.total))}`)}">
        <span class="bar-label">${esc(r.label)}</span>
        <span class="bar-track"><span class="single" style="width:${r.cov}%"></span></span>
        <span class="bar-val">${p1(r.cov)}</span>
      </div>`).join('') : `<div class="empty">No records.</div>`;
  }

  function renderVerGeo(s) {
    $('#verGeoTitle').textContent = `Status by ${s.geoLevel.toLowerCase()}`;
    const rows = s.geo.filter(r => r.allEntries > 0)
      .map(r => ({ ...r, verified: r.allEntries - r.pending - r.returned - r.rejected }))
      .sort((a, b) => b.pending - a.pending || b.allEntries - a.allEntries);
    $('#verGeo').innerHTML = `<thead><tr><th>Area</th><th class="num">Entries</th><th class="num">Pending</th><th class="num">Returned</th><th>Verified</th></tr></thead>
      <tbody>${rows.map(r => `<tr class="click" data-geo="${esc(r.label)}">
        <td><b>${esc(r.label)}</b></td><td class="num">${n(r.allEntries)}</td>
        <td class="num">${n(r.pending)}</td><td class="num">${n(r.returned)}</td>
        <td><div class="cov-cell"><span class="cov-meter"><span style="width:${pctOf(r.verified, r.allEntries)}%;background:var(--good)"></span></span><b>${p1(pctOf(r.verified, r.allEntries))}</b></div></td>
      </tr>`).join('') || `<tr><td colspan="5" class="empty">No entries.</td></tr>`}</tbody>`;
  }

  function renderReports(s) {
    $('#repCountData').textContent = `${n(s.kpis.total)} records`;
    $('#repCountNoUdid').textContent = `${n(s.kpis.withoutUdid)} records`;
    $('#repCountSummary').textContent = 'No personal details';
  }

  function renderPipeline(p) {
    const stages = [
      ['Pending Verification', p.pending, `${n(p.pendingOver7)} waiting over 7 days`],
      ['Verified', p.verified, `Avg. ${p.avgDaysToVerify.toFixed(1)} days to act`],
      ['Returned for Correction', p.returned, 'Back with field officer'],
      ['Rejected', p.rejected, 'Not counted'],
    ];
    $('#pipeline').innerHTML = `
      <div class="stage" style="cursor:default"><span class="st-label">All entries</span><span class="st-value">${n(p.total)}</span><span class="st-sub">entered by field officers</span></div>
      ${stages.map(([s, v, sub]) => `
        <button class="stage" data-status="${esc(s)}" data-tip="${esc(`<b>${s}</b>${tipRow('Records', n(v))}${tipRow('Share', p1(pctOf(v, p.total)))}`)}">
          <span class="st-label"><span class="ico ${STATUS[s].cls === 'serious' ? 'warn' : STATUS[s].cls}" aria-hidden="true">${STATUS[s].icon}</span>${STATUS[s].short}</span>
          <span class="st-value">${n(v)} <small>${p1(pctOf(v, p.total))}</small></span>
          <span class="st-sub">${sub}</span>
        </button>`).join('')}
      <div class="pipe-bar" aria-hidden="true">
        ${stages.map(([s, v]) => v ? `<span style="flex:${v};background:${STATUS[s].color}"></span>` : '').join('')}
      </div>`;
  }

  // ---------- geography table
  const GEO_COLS = [
    { k: 'label', h: 'Area', f: r => `<b>${esc(r.label)}</b>` },
    { k: 'allEntries', h: 'Total beneficiaries', num: true, title: 'Every Divyangjan entered by field officers in this area, whatever the verification status' },
    { k: 'total', h: 'Verified', num: true, title: 'Approved by AD / DD. UDID figures in this row are counted on these records' },
    { k: 'udid', h: 'With UDID', num: true },
    { k: 'noUdid', h: 'Without UDID', num: true },
    { k: 'coverage', h: 'UDID coverage', f: r => covCell(r.udid, r.total) },
    { k: 'applied', h: 'Applied, awaiting', num: true },
    { k: 'certNoUdid', h: 'Cert., no UDID', num: true, title: 'Holds a disability certificate but no UDID card' },
    { k: 'pending', h: 'Pending', num: true, title: 'Waiting for AD / DD verification' },
  ];
  const covCell = (a, b) => `<div class="cov-cell"><span class="cov-meter"><span style="width:${pctOf(a, b)}%"></span></span><b>${b ? p1(pctOf(a, b)) : '—'}</b></div>`;

  function renderGeo(s) {
    const level = s.geoLevel;
    $('#geoTitle').textContent = `${level}-wise UDID coverage`;
    const crumbs = [`<button data-crumb="state">Chhattisgarh</button>`];
    if (state.f.district) crumbs.push(`<span>›</span><button data-crumb="district">${esc(state.f.district)}</button>`);
    if (state.f.subArea) crumbs.push(`<span>›</span><button data-crumb="subArea">${esc(state.f.subArea)}</button>`);
    if (state.f.localBody) crumbs.push(`<span>›</span><span>${esc(state.f.localBody)}</span>`);
    $('#crumbs').innerHTML = crumbs.join('');

    const rows = s.geo.filter(r => r.allEntries > 0).map(r => ({ ...r, coverage: pctOf(r.udid, r.total) }));
    // with "All entries" the verified column would repeat the total, so it is left out
    const cols = state.f.scope === 'all' ? GEO_COLS.filter(c => c.k !== 'total') : GEO_COLS;
    const { key, dir } = state.geoSort;
    rows.sort((a, b) => {
      const x = a[key], y = b[key];
      const c = typeof x === 'string' ? x.localeCompare(y) : (x ?? -1) - (y ?? -1);
      return dir === 'asc' ? c : -c;
    });
    const tot = { label: `Total (${rows.length})` };
    for (const k of ['allEntries', 'total', 'udid', 'noUdid', 'applied', 'certNoUdid', 'pending']) tot[k] = rows.reduce((a, r) => a + r[k], 0);
    const cell = (c, r) => `<td class="${c.num ? 'num' : ''}">${c.f ? c.f(r) : n(r[c.k])}</td>`;
    $('#geoTable').innerHTML =
      `<thead><tr>${cols.map(c => `<th class="${c.num ? 'num' : ''}"${c.title ? ` title="${esc(c.title)}"` : ''} data-geo-sort="${c.k}" ${key === c.k ? `aria-sort="${dir === 'asc' ? 'ascending' : 'descending'}"` : ''}>${c.h}</th>`).join('')}</tr></thead>
      <tbody>${rows.map(r => `<tr class="click" data-geo="${esc(r.label)}">${cols.map(c => cell(c, r)).join('')}</tr>`).join('')
        || `<tr><td colspan="${cols.length}" class="empty">No records for these filters.</td></tr>`}</tbody>
      ${rows.length > 1 ? `<tfoot><tr>${cols.map(c => c.k === 'label' ? `<td>${tot.label}</td>` : cell(c, tot)).join('')}</tr></tfoot>` : ''}`;
  }

  function drillTo(label) {
    if (summary.geoLevel === 'District') setFilter('district', label);
    else if (summary.geoLevel === 'Block / Urban body') setFilter('subArea', label);
    else setFilter('localBody', state.f.localBody === label ? '' : label);
  }

  function renderPriority(s, sel, limit) {
    if (!$(sel)) return;
    const rows = s.geo.filter(r => r.total >= 10)
      .map(r => ({ ...r, cov: pctOf(r.udid, r.total) }))
      .sort((a, b) => a.cov - b.cov).slice(0, limit);
    if (!rows.length) { $(sel).innerHTML = `<div class="empty">Not enough records in any area.</div>`; return; }
    $(sel).innerHTML = rows.map(r => `
      <div class="bar-row" data-geo="${esc(r.label)}"
           data-tip="${esc(`<b>${esc(r.label)}</b>${tipRow('UDID coverage', p1(r.cov), 'var(--s1)')}${tipRow('Without UDID', n(r.noUdid), 'var(--s2)')}${tipRow('Certificate but no UDID', n(r.certNoUdid))}${tipRow('Surveyed', n(r.total))}`)}">
        <span class="bar-label">${esc(r.label)}</span>
        <span class="bar-track"><span class="single" style="width:${r.cov}%"></span></span>
        <span class="bar-val">${p1(r.cov)}<small>${n(r.noUdid)} left</small></span>
      </div>`).join('');
  }

  // ---------- bars
  function stackBars(sel, rows, key, { labels = {}, values = {}, geo = false } = {}) {
    const el = $(sel);
    const max = Math.max(1, ...rows.map(r => r.total));
    const sum = rows.reduce((a, r) => a + r.total, 0);
    if (!sum) { el.innerHTML = `<div class="empty">No records.</div>`; return; }
    el.innerHTML = rows.map(r => {
      const val = values[r.label] ?? r.label;
      const no = r.total - r.udid;
      const label = labels[r.label] || r.label;
      const active = !geo && state.f[key] === val;
      const t = `<b>${esc(label)}</b>${tipRow('Total', n(r.total))}${tipRow('With UDID', `${n(r.udid)} · ${p1(pctOf(r.udid, r.total))}`, 'var(--s1)')}${tipRow('Without UDID', `${n(no)} · ${p1(pctOf(no, r.total))}`, 'var(--s2)')}${tipRow('Share of all', p1(pctOf(r.total, sum)))}`;
      const target = geo ? `data-geo="${esc(r.label)}"` : `data-key="${key}" data-val="${esc(val)}" aria-pressed="${active}"`;
      return `<div class="bar-row ${active ? 'active' : ''}" ${target} data-tip="${esc(t)}" role="button" tabindex="0">
        <span class="bar-label">${esc(label)}</span>
        <span class="bar-track">
          ${r.udid ? `<span class="seg1" style="width:${r.udid / max * 100}%"></span>` : ''}
          ${no ? `<span class="seg2" style="width:${no / max * 100}%"></span>` : ''}
        </span>
        <span class="bar-val">${n(r.total)}<small>${r.total ? p1(pctOf(r.udid, r.total)) : ''}</small></span>
      </div>`;
    }).join('');
  }

  function singleBars(sel, rows, key, base) {
    const el = $(sel);
    const max = Math.max(1, ...rows.map(r => r.value));
    el.innerHTML = rows.map(r => {
      const active = state.f[key] === r.label;
      return `<div class="bar-row ${active ? 'active' : ''}" data-key="${key}" data-val="${esc(r.label)}" role="button" tabindex="0"
          data-tip="${esc(`<b>${esc(r.label)}</b>${tipRow('Beneficiaries', n(r.value), 'var(--s1)')}${tipRow('Of surveyed', p1(pctOf(r.value, base)))}`)}">
        <span class="bar-label">${esc(r.label)}</span>
        <span class="bar-track">${r.value ? `<span class="single" style="width:${r.value / max * 100}%"></span>` : ''}</span>
        <span class="bar-val">${n(r.value)}<small>${p1(pctOf(r.value, base))}</small></span>
      </div>`;
    }).join('');
  }

  function columns(sel, rows) {
    const el = $(sel);
    if (!rows.length) { el.innerHTML = `<div class="empty">No benefits recorded.</div>`; const old = el.nextElementSibling; if (old && old.classList.contains('col-labels')) old.textContent = ''; return; }
    const max = Math.max(1, ...rows.map(r => r.value));
    el.innerHTML = rows.map(r => `<div class="col" data-tip="${esc(`<b>${r.label}</b>${tipRow('Benefits sanctioned', n(r.value), 'var(--s1)')}`)}">
        <span style="height:${r.value / max * 100}%"></span></div>`).join('');
    let lab = el.nextElementSibling;
    if (!lab || !lab.classList.contains('col-labels')) { lab = document.createElement('div'); lab.className = 'col-labels'; el.after(lab); }
    lab.innerHTML = rows.map((r, i) => `<i>${i % 2 === 0 || rows.length < 8 ? `'${r.label.slice(2)}` : ''}</i>`).join('');
  }

  // ---------- actions / data checks
  function renderActions(s) {
    const k = s.kpis, q = s.quality;
    const tiles = [
      { attr: `data-kpi-filter='${esc(JSON.stringify({ udid: 'notapplied' }))}'`, cls: 'crit', icon: '!', label: 'No UDID, not applied', v: k.notApplied, of: k.total, sub: 'Must be enrolled for UDID' },
      { attr: 'data-quality="certNoUdid"', cls: 'info', icon: 'i', label: 'Certificate but no UDID', v: k.certNoUdid, of: k.total, sub: 'Documents exist, quickest to convert' },
      { attr: 'data-quality="eligibleNoPension"', cls: 'warn', icon: '!', label: 'Eligible, no pension', v: k.eligibleNoPension, of: k.total, sub: 'Adult, BPL, 40%+ disability, no pension' },
      { attr: 'data-quality="pendingOver7"', cls: 'warn', icon: '!', label: 'Pending over 7 days', v: q.pendingOver7, of: s.pipeline.total, sub: 'AD / DD verification overdue' },
      { attr: 'data-status="Returned for Correction"', cls: 'warn', icon: '↩', label: 'Returned for correction', v: q.returned, of: s.pipeline.total, sub: 'With field officers to fix' },
      { attr: 'data-quality="pctMismatch"', cls: 'warn', icon: '!', label: 'Certificate % differs from UDID %', v: q.pctMismatch, of: k.withUdid, sub: 'Check which percentage is correct' },
    ];
    $('#actions').innerHTML = tiles.map(t => `
      <button class="atile" ${t.attr} data-go="data">
        <span class="a-top"><span class="ico ${t.cls}" aria-hidden="true">${t.icon}</span>${esc(t.label)}</span>
        <span class="a-val">${n(t.v)} <small>${p1(pctOf(t.v, t.of))}</small></span>
        <span class="a-sub">${esc(t.sub)}</span>
        <span class="a-go">Open records →</span>
      </button>`).join('');
  }

  // ---------- trend (SVG line chart with crosshair)
  function renderTrend(data) {
    const el = $('#trend');
    const W = el.clientWidth || 800, H = el.clientHeight || 240;
    const m = { t: 10, r: 12, b: 26, l: 36 };
    const iw = W - m.l - m.r, ih = H - m.t - m.b;
    const max = Math.max(4, ...data.map(d => d.entries));
    const step = niceStep(max / 4);
    const top = Math.ceil(max / step) * step;
    const x = i => m.l + (data.length < 2 ? 0 : i * iw / (data.length - 1));
    const y = v => m.t + ih - v / top * ih;
    const path = k => data.map((d, i) => `${i ? 'L' : 'M'}${x(i).toFixed(1)},${y(d[k]).toFixed(1)}`).join('');
    const ticks = [];
    for (let v = 0; v <= top; v += step) ticks.push(v);
    const xt = [];
    const every = Math.max(1, Math.round(data.length / (W < 500 ? 4 : 8)));
    data.forEach((d, i) => { if (i % every === 0) xt.push(i); });

    el.innerHTML = `<svg viewBox="0 0 ${W} ${H}" role="img" aria-label="Daily survey entries">
      ${ticks.map(v => `<line class="gridline" x1="${m.l}" x2="${W - m.r}" y1="${y(v)}" y2="${y(v)}"/><text x="${m.l - 6}" y="${y(v) + 4}" text-anchor="end">${v}</text>`).join('')}
      <line class="axis" x1="${m.l}" x2="${W - m.r}" y1="${y(0)}" y2="${y(0)}"/>
      ${xt.map(i => `<text x="${x(i)}" y="${H - 6}" text-anchor="middle">${dt(data[i].date).slice(0, 6)}</text>`).join('')}
      <path class="area" d="${path('udid')}L${x(data.length - 1)},${y(0)}L${x(0)},${y(0)}Z"/>
      <path class="line l-all" d="${path('entries')}"/>
      <path class="line l-udid" d="${path('udid')}"/>
      <g class="hover" visibility="hidden">
        <line class="xhair" y1="${m.t}" y2="${m.t + ih}"/>
        <circle r="4.5" class="c-all" fill="var(--neutral-series)"/>
        <circle r="4.5" class="c-udid" fill="var(--s1)"/>
      </g>
      <rect x="${m.l}" y="${m.t}" width="${iw}" height="${ih}" fill="transparent" class="hit"/>
    </svg>`;

    const svg = $('svg', el), g = $('.hover', svg), hit = $('.hit', svg);
    const move = e => {
      const rect = svg.getBoundingClientRect();
      const px = (e.touches ? e.touches[0].clientX : e.clientX) - rect.left;
      const i = Math.max(0, Math.min(data.length - 1, Math.round((px * W / rect.width - m.l) / iw * (data.length - 1))));
      const d = data[i];
      g.setAttribute('visibility', 'visible');
      $('.xhair', g).setAttribute('x1', x(i)); $('.xhair', g).setAttribute('x2', x(i));
      $('.c-all', g).setAttribute('cx', x(i)); $('.c-all', g).setAttribute('cy', y(d.entries));
      $('.c-udid', g).setAttribute('cx', x(i)); $('.c-udid', g).setAttribute('cy', y(d.udid));
      const cx = e.touches ? e.touches[0].clientX : e.clientX, cy = e.touches ? e.touches[0].clientY : e.clientY;
      showTip(`<b>${dt(d.date)}</b>${tipRow('All entries', n(d.entries), 'var(--neutral-series)')}${tipRow('With UDID', `${n(d.udid)} · ${p1(pctOf(d.udid, d.entries))}`, 'var(--s1)')}`, cx, cy);
    };
    hit.addEventListener('mousemove', move);
    hit.addEventListener('touchmove', move, { passive: true });
    hit.addEventListener('mouseleave', () => { g.setAttribute('visibility', 'hidden'); hideTip(); });
  }
  function niceStep(raw) {
    const p = Math.pow(10, Math.floor(Math.log10(Math.max(raw, 1))));
    const f = raw / p;
    return (f <= 1 ? 1 : f <= 2 ? 2 : f <= 5 ? 5 : 10) * p;
  }

  // ---------- officers
  const OFF_COLS = [
    { k: 'name', h: 'Field officer' }, { k: 'jurisdiction', h: 'Jurisdiction' },
    { k: 'entries', h: 'Entries', num: true }, { k: 'pending', h: 'Pending', num: true }, { k: 'returned', h: 'Returned', num: true },
  ];
  function renderOfficers(list) {
    const rows = [...list];
    const { key, dir } = state.offSort;
    rows.sort((a, b) => {
      const x = a[key], y = b[key];
      const c = typeof x === 'string' ? x.localeCompare(y) : x - y;
      return dir === 'asc' ? c : -c;
    });
    const shown = rows.slice(0, 100);
    $('#officers').innerHTML = `<thead><tr>${OFF_COLS.map(c => `<th class="${c.num ? 'num' : ''}" data-off-sort="${c.k}" ${key === c.k ? `aria-sort="${dir === 'asc' ? 'ascending' : 'descending'}"` : ''}>${c.h}</th>`).join('')}</tr></thead>
      <tbody>${shown.map(o => `<tr>
        <td><b>${esc(o.name)}</b><br><small>${esc(o.designation)}</small></td>
        <td>${esc(o.jurisdiction)}<br><small>${esc(o.district)}</small></td>
        <td class="num">${n(o.entries)}</td><td class="num">${n(o.pending)}</td><td class="num">${n(o.returned)}</td></tr>`).join('')
        || `<tr><td colspan="5" class="empty">No field officers for these filters.</td></tr>`}</tbody>
      ${rows.length > shown.length ? `<tfoot><tr><td colspan="5">Showing ${shown.length} of ${n(rows.length)} officers. Pick a district to narrow the list.</td></tr></tfoot>` : ''}`;
  }

  // ------------------------------------------------------------------ register (Excel-style grid)
  const yn = v => v ? '<span class="yes">Yes</span>' : '<span class="no">No</span>';
  const statusTag = s => `<span class="tag"><i class="dot" style="background:${STATUS[s]?.color}"></i>${esc(STATUS[s]?.short || s)}</span>`;
  const udidTag = r => r.hasUdid ? `<span class="tag"><i class="dot" style="background:var(--s1)"></i>Has UDID</span>`
    : `<span class="tag"><i class="dot" style="background:var(--s2)"></i>${r.udidStatus === 'Applied (awaiting)' ? 'Applied' : 'Not applied'}</span>`;
  const REG_COLS = [
    { k: 'surveyId', h: 'Survey ID', on: true },
    { k: 'fullName', h: 'Name', on: true, f: r => `<b>${esc(r.fullName)}</b>` },
    { k: 'guardian', h: 'Father / Husband / Guardian', on: false, nosort: true },
    { k: 'gender', h: 'Gender', on: true },
    { k: 'age', h: 'Age', on: true, num: true },
    { k: 'district', h: 'District', on: true },
    { k: 'subArea', h: 'Block / Urban body', on: true },
    { k: 'unit', h: 'GP / Zone', on: false, nosort: true },
    { k: 'villageOrWard', h: 'Village / Ward', on: true, nosort: true },
    { k: 'areaType', h: 'Area', on: false, nosort: true },
    { k: 'mobile', h: 'Mobile', on: false, nosort: true },
    { k: 'disabilityType', h: 'Type of disability', on: true },
    { k: 'pct', h: 'Disability %', on: true, num: true, f: r => r.pct == null ? '<span class="muted">—</span>' : `${r.pct}%` },
    { k: 'disabilitySince', h: 'Since', on: false, nosort: true },
    { k: 'cert', h: 'Certificate', on: false, nosort: true, f: r => yn(r.cert) },
    { k: 'hasUdid', h: 'UDID status', on: true, f: udidTag },
    { k: 'udidNumber', h: 'UDID / Enrolment no.', on: true, nosort: true, f: r => esc(r.udidNumber || r.udidEnrolmentNumber || '') || '<span class="muted">—</span>' },
    { k: 'isBpl', h: 'BPL', on: true, f: r => yn(r.isBpl) },
    { k: 'education', h: 'Education', on: false },
    { k: 'employment', h: 'Employment', on: false },
    { k: 'benefits', h: 'Benefits', on: true, nosort: true, f: r => esc(r.benefits) || '<span class="muted">None</span>' },
    { k: 'status', h: 'Verification', on: true, f: r => statusTag(r.status) },
    { k: 'entryDate', h: 'Entry date', on: true, f: r => dt(r.entryDate, true) },
    { k: 'entryMode', h: 'Mode', on: false, nosort: true },
    { k: 'officer', h: 'Entered by', on: false },
    { k: 'remarks', h: 'AD / DD remarks', on: false, nosort: true },
  ];
  const savedCols = JSON.parse(localStorage.getItem('udid.cols') || 'null');
  if (Array.isArray(savedCols)) REG_COLS.forEach(c => { c.on = savedCols.includes(c.k); });

  function buildColMenu() {
    $('#colMenu').innerHTML = REG_COLS.map(c => `<label><input type="checkbox" data-col="${c.k}" ${c.on ? 'checked' : ''}> ${esc(c.h)}</label>`).join('');
  }

  let lastRecs = null;
  function renderRegister(res) {
    lastRecs = res;
    const cols = REG_COLS.filter(c => c.on);
    $('#regCount').textContent = `${n(res.total)} records`;
    const start = (res.page - 1) * res.size;
    $('#register').innerHTML = `<thead><tr><th class="rownum">#</th>${cols.map(c => `<th class="${c.num ? 'num' : ''}" ${c.nosort ? '' : `data-sort="${c.k}"`} ${state.sort === c.k ? `aria-sort="${state.dir === 'asc' ? 'ascending' : 'descending'}"` : ''}>${c.h}</th>`).join('')}</tr></thead>
      <tbody>${res.rows.map((r, i) => `<tr class="click" data-id="${r.id}">
        <td class="rownum">${start + i + 1}</td>
        ${cols.map(c => `<td class="${c.num ? 'num' : ''}">${c.f ? c.f(r) : esc(r[c.k] ?? '—')}</td>`).join('')}
      </tr>`).join('') || `<tr><td colspan="${cols.length + 1}" class="empty">No records match these filters.</td></tr>`}</tbody>`;

    const from = res.total ? start + 1 : 0, to = Math.min(res.total, start + res.size);
    const pages = [];
    const add = p => pages.push(`<button class="btn ${p === res.page ? 'primary' : ''}" data-pg="${p}">${p}</button>`);
    const lo = Math.max(1, res.page - 2), hi = Math.min(res.pages, res.page + 2);
    if (lo > 1) { add(1); if (lo > 2) pages.push('<span>…</span>'); }
    for (let p = lo; p <= hi; p++) add(p);
    if (hi < res.pages) { if (hi < res.pages - 1) pages.push('<span>…</span>'); add(res.pages); }
    $('#pager').innerHTML = `<span>Showing ${n(from)}–${n(to)} of ${n(res.total)}</span>
      <div class="pg">
        <button class="btn" data-pg="${res.page - 1}" ${res.page <= 1 ? 'disabled' : ''} aria-label="Previous page">‹</button>
        ${pages.join('')}
        <button class="btn" data-pg="${res.page + 1}" ${res.page >= res.pages ? 'disabled' : ''} aria-label="Next page">›</button>
      </div>`;
  }

  // ------------------------------------------------------------------ record drawer
  async function openRecord(id) {
    const b = await api(`/api/records/${id}`);
    const kv = rows => `<div class="kv">${rows.map(([k, v]) => `<div>${esc(k)}</div><div>${v ?? '<span class="muted">—</span>'}</div>`).join('')}</div>`;
    const t = v => v == null || v === '' ? null : esc(v);
    $('#drawerTitle').textContent = b.fullName;
    $('#drawerSub').innerHTML = `${esc(b.surveyId)} · ${statusTag(b.verificationStatus)}`;
    $('#drawerBody').innerHTML = `
      <h3>Personal details</h3>${kv([
        ['1. Full name', t(b.fullName)], [`2. ${b.guardianRelation} name`, t(b.guardianName)], ['3. Gender', t(b.gender)],
        ['4. Date of birth / Age', `${b.dateOfBirth ? dt(b.dateOfBirth) + ' · ' : ''}${b.age} years`],
        ['5. Mobile', t(b.mobile)], ['6. Aadhaar (with consent)', t(b.aadhaarMasked)]])}
      <h3>Address</h3>${kv([
        ['7. Area type', t(b.areaType)], [`8. ${b.areaType === 'Rural' ? 'Village' : 'Ward'}`, t(b.villageOrWard)],
        [`9. ${b.localBodyType}`, t(b.localBody) + (b.zone ? ` · ${esc(b.zone)}` : '')],
        ['10. Block (Janpad)', b.areaType === 'Rural' ? t(b.block) : '<span class="muted">Not applicable (urban)</span>'], ['11. District', t(b.district)]])}
      <h3>BPL, education &amp; employment</h3>${kv([
        [`12. BPL status (${b.bplList})`, yn(b.isBpl)], ['13. BPL number', t(b.bplNumber)],
        ['14. Education', t(b.education)], ['15. Subject / stream', t(b.subjectStream)],
        ['16. Government employee', yn(b.isGovtEmployee)], ['17. Type of govt employment', t(b.govtEmploymentType)], ['18. Government post', t(b.govtPost)],
        ['19. Private job employee', yn(b.isPrivateEmployee)], ['20. Private job role', t(b.privateRole)]])}
      <h3>Disability</h3>${kv([
        ['21. Disability certificate', yn(b.hasDisabilityCertificate)], ['22. Certificate number', t(b.certificateNumber)],
        ['23. Disability % (certificate)', b.certificatePercentage != null ? `${b.certificatePercentage}%` : null],
        ['24. Type of disability', t(b.disabilityType)], ['25. Since when', t(b.disabilitySince)]])}
      <h3>UDID</h3>${kv([
        ['26. UDID card available', yn(b.hasUdid)], ['27. UDID number', t(b.udidNumber)],
        ['28. Disability % (UDID)', b.udidPercentage != null ? `${b.udidPercentage}%` : null],
        ['29. Type of disability (UDID)', t(b.udidDisabilityType)],
        ['31. Applied for UDID', b.hasUdid ? '<span class="muted">Not applicable</span>' : (b.appliedForUdid ? `Yes · ${esc(b.udidEnrolmentNumber)}` : yn(false))]])}
      ${b.hasUdid ? `<div class="udid-photo"><span class="card-img">UDID</span><div><b>30. Photo of UDID card</b><br>${esc(b.udidCardPhoto)}<br><span class="muted">Image is served by the NIC application in production.</span></div></div>` : ''}
      <h3>Department benefits &amp; consent</h3>${kv([
        ['32. Taken any department benefit', yn(b.hasDepartmentBenefit)],
        ['33-34. Scheme and year', b.benefits.length ? b.benefits.map(x => `${esc(x.scheme)}${x.otherDetail ? ` (${esc(x.otherDetail)})` : ''} · ${x.year}`).join('<br>') : null],
        ['35. Consent', yn(b.consent)]])}
      <h3>Part A · Entered by</h3>${kv([
        ['Officer', `${esc(b.entryOfficerName)} · ${esc(b.entryOfficerDesignation)}`], ['Login level', t(b.entryOfficerLevel)],
        ['Mobile', t(b.entryOfficerMobile)], ['Jurisdiction', t(b.entryOfficerJurisdiction)],
        ['Date & time of entry', `${dt(b.entryDateTime, true)} · ${esc(b.entryMode)}`], ['Synced to server', dt(b.syncedAt, true)]])}
      <h3>Part C · Verification (AD / DD)</h3>${kv([
        ['Verified by', b.verifiedBy ? `${esc(b.verifiedBy)} · ${esc(b.verifierDesignation)}` : null],
        ['Status', statusTag(b.verificationStatus)], ['Verification date', b.verificationDate ? dt(b.verificationDate, true) : null],
        ['Remarks', t(b.remarks)]])}`;
    $('#drawer').classList.add('open');
    $('#drawer').setAttribute('aria-hidden', 'false');
    $('#drawerBg').hidden = false;
    $('#drawerClose').focus();
  }
  function closeDrawer() {
    $('#drawer').classList.remove('open');
    $('#drawer').setAttribute('aria-hidden', 'true');
    $('#drawerBg').hidden = true;
  }

  // ------------------------------------------------------------------ events
  function wire() {
    document.addEventListener('click', e => {
      const t = e.target;
      const c = t.closest('[data-clear]');
      if (c) { setFilter(c.dataset.clear, ''); return; }
      const sc = t.closest('[data-scope]');
      if (sc) { setFilter('scope', sc.dataset.scope); return; }
      const ex = t.closest('[data-export]');
      if (ex) {
        const p = filterQs(); p.set('kind', ex.dataset.export);
        location.href = `/api/export/excel?${p}`;
        return;
      }
      // Elements with data-go open another page after applying their filter (always set, never toggle off).
      const goTo = t.closest('[data-go]')?.dataset.go;
      // Filter clicks on analysis pages always SET the filter and open the Excel data page,
      // because the filter bar lives only on that page.
      const target = goTo || (page !== 'data' ? 'data' : null);
      const apply = (k, v) => setFilter(k, !target && state.f[k] === v ? '' : v, { reload: false });
      const done = () => { refresh(); if (target) go(target); };
      const kf = t.closest('[data-kpi-filter]');
      if (kf) {
        for (const [k, v] of Object.entries(JSON.parse(kf.dataset.kpiFilter))) apply(k, v);
        done(); return;
      }
      const st = t.closest('[data-status]');
      if (st) { apply('status', st.dataset.status); done(); return; }
      const q = t.closest('[data-quality]');
      if (q) { apply('quality', q.dataset.quality); done(); return; }
      const em = t.closest('[data-filter-entry]');
      if (em) { apply('entryMode', em.dataset.filterEntry); done(); return; }
      const bar = t.closest('.bar-row[data-key]');
      if (bar) { apply(bar.dataset.key, bar.dataset.val); done(); return; }
      const mm = t.closest('[data-map-metric]');
      if (mm) { mapMetric = mm.dataset.mapMetric; localStorage.setItem('udid.mapMetric', mapMetric); renderMap(summary); return; }
      const zb = t.closest('[data-zoom]');
      if (zb) { zoomMap(zb.dataset.zoom); return; }
      const dist = t.closest('[data-district]');
      if (dist) { if (mapDragged) return; setFilter('district', dist.dataset.district); go('coverage'); return; }
      const geo = t.closest('[data-geo]');
      if (geo) { drillTo(geo.dataset.geo); if (page === 'overview') go('coverage'); return; }
      const cr = t.closest('[data-crumb]');
      if (cr) {
        const lvl = cr.dataset.crumb;
        if (lvl === 'state') setFilter('district', '');
        else if (lvl === 'district') setFilter('subArea', '');
        else setFilter('localBody', '');
        return;
      }
      const gs = t.closest('[data-geo-sort]');
      if (gs) {
        const k = gs.dataset.geoSort;
        state.geoSort = { key: k, dir: state.geoSort.key === k && state.geoSort.dir === 'desc' ? 'asc' : 'desc' };
        renderGeo(summary); return;
      }
      const os = t.closest('[data-off-sort]');
      if (os) {
        const k = os.dataset.offSort;
        state.offSort = { key: k, dir: state.offSort.key === k && state.offSort.dir === 'desc' ? 'asc' : 'desc' };
        renderOfficers(summary.officers); return;
      }
      const rs = t.closest('[data-sort]');
      if (rs) {
        const k = rs.dataset.sort;
        state.dir = state.sort === k && state.dir === 'desc' ? 'asc' : 'desc';
        state.sort = k; state.page = 1;
        loadRecordsOnly(); return;
      }
      const pg = t.closest('[data-pg]');
      if (pg && !pg.disabled) { state.page = +pg.dataset.pg; loadRecordsOnly(); $('#register').scrollIntoView({ block: 'nearest' }); return; }
      const row = t.closest('tr[data-id]');
      if (row) { openRecord(row.dataset.id); return; }
    });

    document.addEventListener('keydown', e => {
      if (e.key === 'Escape') { closeDrawer(); $('#filters').classList.remove('open'); }
      if ((e.key === 'Enter' || e.key === ' ') && e.target.matches('.bar-row[role="button"], .mp-row, path[data-district]')) { e.preventDefault(); e.target.dispatchEvent(new MouseEvent('click', { bubbles: true })); }
    });

    let qTimer;
    $('#q').addEventListener('input', e => {
      clearTimeout(qTimer);
      qTimer = setTimeout(() => setFilter('q', e.target.value.trim()), 300);
    });
    $('#resetBtn').addEventListener('click', () => {
      state.f = { scope: 'verified' }; state.page = 1; $('#q').value = ''; refresh();
    });
    $('#filterToggle').addEventListener('click', e => {
      const cls = matchMedia('(max-width: 760px)').matches ? 'open' : 'show-more';
      const on = $('#filters').classList.toggle(cls);
      e.currentTarget.setAttribute('aria-expanded', String(on));
      e.currentTarget.title = on ? 'Show fewer filters' : 'Show all filters';
    });
    $('#menuBtn').addEventListener('click', () => {
      const on = $('#sidebar').classList.toggle('open');
      $('#sidebarBg').hidden = !on;
      $('#menuBtn').setAttribute('aria-expanded', String(on));
    });
    $('#sidebarBg').addEventListener('click', closeMenu);
    addEventListener('hashchange', route);
    $('#applyMobile').addEventListener('click', () => $('#filters').classList.remove('open'));
    $('#pageSize').addEventListener('change', e => { state.size = +e.target.value; state.page = 1; loadRecordsOnly(); });
    $('#colMenu').addEventListener('change', e => {
      const c = REG_COLS.find(c => c.k === e.target.dataset.col);
      if (c) c.on = e.target.checked;
      localStorage.setItem('udid.cols', JSON.stringify(REG_COLS.filter(c => c.on).map(c => c.k)));
      if (lastRecs) renderRegister(lastRecs);
    });
    $('#drawerClose').addEventListener('click', closeDrawer);
    $('#drawerBg').addEventListener('click', closeDrawer);
    $('#themeBtn').addEventListener('click', () => {
      const dark = document.documentElement.dataset.theme !== 'dark';
      document.documentElement.dataset.theme = dark ? 'dark' : 'light';
      localStorage.setItem('udid.theme', dark ? 'dark' : 'light');
    });
    // redraw the daily graph whenever its box changes size (layout settling, window resize, page switch)
    let trendFrame = 0;
    new ResizeObserver(() => {
      cancelAnimationFrame(trendFrame);
      trendFrame = requestAnimationFrame(() => { if (summary && page === 'overview') renderTrend(summary.trend); });
    }).observe($('#trend'));
    let rz;
    addEventListener('resize', () => { clearTimeout(rz); rz = setTimeout(() => { if (summary && page === 'overview') renderTrend(summary.trend); if (page === 'coverage') applyMapZoom(); }, 150); });
  }

  // ------------------------------------------------------------------ pages (hash router)
  const PAGES = {
    overview: 'Overview', coverage: 'District Coverage', disability: 'Disability Profile', demographics: 'Demographics',
    benefits: 'Benefits & Schemes', verification: 'Verification & Field', actions: 'Action Points',
    data: 'Excel Data & Downloads',
  };
  function go(p) {
    if (location.hash === `#/${p}`) route(); else location.hash = `#/${p}`;
  }
  function closeMenu() {
    $('#sidebar').classList.remove('open');
    $('#sidebarBg').hidden = true;
    $('#menuBtn').setAttribute('aria-expanded', 'false');
  }
  function route() {
    let p = (location.hash.match(/^#\/([a-z]+)/) || [])[1];
    if (p === 'register' || p === 'reports') p = 'data';   // old links still work
    const next = PAGES[p] ? p : 'overview';
    const changed = next !== page;
    page = next;
    $$('.page').forEach(s => { s.hidden = s.dataset.page !== page; });
    $$('[data-nav]').forEach(a => a.dataset.nav === page ? a.setAttribute('aria-current', 'page') : a.removeAttribute('aria-current'));
    document.title = `${PAGES[page]} · State Nodal Dashboard · UDID Status`;
    closeMenu();
    $('#filters').classList.remove('open');
    if (changed) scrollTo({ top: 0 });
    renderFilterNote();
    if (page === 'overview' && summary) renderTrend(summary.trend);
    if (page === 'coverage') setTimeout(applyMapZoom, 0);
  }

  // On analysis pages the filter bar is not shown, so tell the reader which filters are on
  // and offer a way to edit or clear them.
  let lastChips = [];
  function renderFilterNote(chips) {
    if (chips) lastChips = chips;
    const note = $('#filterNote');
    const active = lastChips.length || state.f.scope === 'all';
    note.hidden = page === 'data' || !active;
    if (note.hidden) return;
    const scope = state.f.scope === 'all' ? '<span class="chip"><b>Data scope:</b> All entries</span>' : '';
    note.innerHTML = `<b>Filtered view:</b> ${scope}${lastChips.join('')}
      <span class="fn-actions"><a class="btn" href="#/data">Edit filters</a><button class="btn" id="fnClear">Clear all</button></span>`;
    $('#fnClear').onclick = () => { state.f = { scope: 'verified' }; state.page = 1; $('#q').value = ''; refresh(); };
  }

  // ------------------------------------------------------------------ boot
  async function boot() {
    const theme = localStorage.getItem('udid.theme') || (matchMedia('(prefers-color-scheme: dark)').matches ? 'dark' : 'light');
    document.documentElement.dataset.theme = theme;
    readUrl();
    try {
      meta = await api('/api/meta');
    } catch (e) {
      $('#kpis').innerHTML = `<div class="card empty">Could not reach the server (${esc(e.message)}).</div>`;
      return;
    }
    $('#syncInfo').textContent = `Last sync ${dt(meta.lastSync, true)}`;
    $('#navTotal').textContent = n(meta.totalRecords);
    await loadMapShapes();
    buildFilters();
    buildColMenu();
    wire();
    wireMapPan();
    page = '';
    route();
    syncControls();
    load();
  }
  boot();
})();
