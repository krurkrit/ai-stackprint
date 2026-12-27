// Helpers for the item-usage mockups: 90 days of sample counts per item, the period switch, day bars, sparklines. Load after kit-tables.js.
Object.assign(P, { trash: '<path d="M4 7h16M9 7V4h6v3M6 7l1 13h10l1-13"/>', bolt: '<path d="M13 2 4 14h7l-1 8 9-12h-7z"/>' });
// An item: name, app (0 Claude Code, 2 Codex CLI, 3 Cursor), level, uses on a busy day, days since the last use (null: never), known, extra cells.
const item = (name, a, level, busy, last, extra = [], known = true) => {
  let seed = [...name].reduce((n, c) => (n * 31 + c.charCodeAt(0)) % 9973, 7);
  const rnd = () => (seed = (seed * 137 + 71) % 9973) / 9973;
  const days = Array.from({ length: 90 }, (_, i) => {
    const ago = 89 - i, weekend = [5, 6].includes((i + 2) % 7), r = rnd();   // day 89 is Sunday 27 December
    return !known || last === null || ago < last ? 0 : ago === last ? Math.max(1, Math.round(busy * .6)) : Math.round(busy * r * (weekend ? .25 : 1));
  });
  return { name, a, level, last, extra, known, days };
};
const uses = (i, n) => i.days.slice(-n).reduce((s, v) => s + v, 0);
const APPS = { 0: "Claude Code", 2: "Codex CLI", 3: "Cursor" };
const num = n => n.toLocaleString("en-US");
const count = (t, i, n) => !i.known ? muted(t, "–", 13) : (i.a === 2 && uses(i, n) ? "about " : "") + num(uses(i, n));
const lastUsed = (t, i) => !i.known ? muted(t, "Not known", 13) : i.last === null ? `<span style="color:${t.warnT}">Not in 90 days</span>` : i.last === 0 ? "Today" : i.last === 1 ? "Yesterday" : `${i.last} days ago`;
const period = (t, n) => seg(t, ["90 days", "30 days", "7 days"], `${n} days`);
const spark = (t, i, n) => {
  if (!i.known) return "";
  const step = n === 90 ? 3 : 1, v = [];   // 90 days: three days a bar
  for (let d = 90 - n; d < 90; d += step) v.push(i.days.slice(d, d + step).reduce((s, x) => s + x, 0));
  const max = Math.max(1, ...v), w = 110 / v.length;
  return `<svg width="110" height="22" style="display:block">${v.map((x, k) => `<rect x="${k * w}" y="${x ? 21 - 20 * x / max : 20}" width="${Math.max(1.5, w - 1.2)}" height="${x ? 20 * x / max + 1 : 1}" fill="${x ? t.acc : t.line}"/>`).join("")}</svg>`;
};
const date = k => new Date(Date.UTC(2026, 11, 27 - 89 + k));
// Stacked bars per day. series: [[name, color, days]]
const bars = (t, series, n, h = 130, kept = 0) => {
  const W = 1000, L = 40, R = 988, max0 = Math.max(1, ...Array.from({ length: n }, (_, k) => series.reduce((s, [, , d]) => s + d[90 - n + k], 0)));
  const unit = 10 ** Math.floor(Math.log10(max0 / 3 || 1)), st = Math.max(1, [1, 2, 3, 4, 5, 6, 8, 10].map(u => u * unit).find(u => u * 3 >= max0) || max0), max = st * 3, bw = (R - L) / n;
  let o = "";
  for (let g = 0; g <= 3; g++) { const y = 8 + h - h * g / 3; o += `<line x1="${L}" x2="${W}" y1="${y}" y2="${y}" stroke="${t.line}"/><text x="${L - 6}" y="${y + 4}" text-anchor="end" font-size="11" fill="${t.muted}">${num(st * g)}</text>`; }
  for (let k = 0; k < n; k++) {
    let y = 8 + h; const x = L + k * bw;
    for (const [, c, d] of series) { const v = d[90 - n + k], b = h * v / max; if (v) { y -= b; o += `<rect x="${x + bw * .08}" y="${y}" width="${bw * .84}" height="${b}" fill="${c}"/>`; } }
    const dt = date(90 - n + k), every = n === 90 ? 14 : n === 30 ? 4 : 1;
    if ((n - 1 - k) % every === 0) o += `<text x="${x + bw / 2}" y="${h + 24}" text-anchor="middle" font-size="11" fill="${t.muted}">${dt.getUTCDate()} ${dt.toLocaleString("en-US", { month: "short", timeZone: "UTC" })}</text>`;
    if (k < kept) o += `<circle cx="${x + bw / 2}" cy="${h + 32}" r="1.6" fill="${t.muted}"/>`;
  }
  return `<svg viewBox="0 0 ${W} ${h + 36}" style="width:100%;display:block">${o}</svg>`;
};
const legend = (t, series) => `<span style="display:inline-flex;gap:14px;flex-wrap:wrap;font-size:13px">${series.map(([s, c]) => inl(dot(c, true) + s, 6)).join("")}</span>`;
const top4 = (t, items, n) => {
  const s = items.filter(i => uses(i, n)).sort((a, b) => uses(b, n) - uses(a, n)), rest = s.slice(4);
  return [...s.slice(0, 4).map((i, k) => [i.name, col(t, k), i.days]), ...(rest.length ? [["Other", t.muted, rest[0].days.map((_, d) => rest.reduce((x, i) => x + i.days[d], 0))]] : [])];
};
const figures = (t, a) => `<div style="display:flex;gap:10px;margin:12px 0">${a.map(([v, k, c]) => `<div style="background:${t.soft};border-radius:8px;padding:9px 16px;min-width:84px"><div style="font-size:18px;font-weight:600;${c ? `color:${c}` : ""}">${v}</div>${muted(t, k)}</div>`).join("")}</div>`;
const useCard = (t, n, figs, series, foot = "", kept = 0) => card(t, "bars", "Use by day", inl(muted(t, "Hide", 13) + ic("up", 13, t.muted), 4),
  `<div style="display:flex;gap:18px;align-items:center">${period(t, n)}${legend(t, series)}</div>${figures(t, figs)}${bars(t, series, n, 130, kept)}${foot ? muted(t, foot) : ""}`);
const itemFigs = (t, items, n, word) => {
  const k = items.filter(i => i.known), u = k.filter(i => uses(i, n));
  return [[num(k.reduce((s, i) => s + uses(i, n), 0)), word], [u.length, "Used"], [k.length - u.length, "Not used", k.length - u.length ? t.warnT : ""], [items.length - k.length, "Not known"]];
};
const tools = (t, hint, menus, shown, right = "") => `<div style="display:flex;gap:8px;align-items:center">
  <span class="input" style="flex:1;display:flex;align-items:center;gap:8px;border:1px solid ${t.line};border-radius:6px;background:${t.card};padding:6px 10px;font-size:13px;color:${t.muted}">${ic("search", 14)}${hint}</span>
  ${menus.map(m => `<span class="input" style="display:inline-flex;align-items:center;gap:6px;border:1px solid ${t.line};border-radius:6px;background:${t.card};padding:6px 10px;font-size:13px">${m}${ic("down", 13, t.muted)}</span>`).join("")}</div>
  <div style="display:flex;align-items:center;font-size:12px"><span><b>Shown:</b> ${shown}</span><span style="margin-left:auto">${right}</span></div>`;
const list = (t, body) => `<div class="card" style="background:${t.card};border-color:${t.line}">${body}</div>`;
const icons = (t, bin) => inl(ic("folder", 14) + ic("copy", 14) + (bin ? ic("trash", 14, t.errT) : ""), 12);
const itemRows = (t, items, n, bin) => [...items].sort((a, b) => b.known - a.known || uses(b, n) - uses(a, n)).map(i =>
  [`<b>${i.name}</b>`, app(t, i.a, APPS[i.a]), i.level, ...i.extra, lastUsed(t, i), spark(t, i, n), count(t, i, n), icons(t, bin)]);
