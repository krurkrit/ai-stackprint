// Helpers on top of kit.js for the mockups of the next features: tables, links, app dots, page titles. Load after kit.js.
Object.assign(P, {
  folder: '<path d="M3 6a2 2 0 0 1 2-2h4l2 3h8a2 2 0 0 1 2 2v9a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2z"/>',
  chat: '<path d="M4 4h16v12H9l-5 4z"/>',
  copy: '<rect x="9" y="9" width="11" height="11" rx="2"/><path d="M5 15H4V4h11v1"/>',
  plus: '<path d="M12 5v14M5 12h14"/>',
  bell: '<path d="M6 9a6 6 0 0 1 12 0c0 6 2 7 2 7H4s2-1 2-7M10 20h4"/>',
  user: '<circle cx="12" cy="8" r="4"/><path d="M4 21a8 8 0 0 1 16 0"/>',
  users: '<circle cx="9" cy="8" r="4"/><path d="M2 21a7 7 0 0 1 14 0M16 4a4 4 0 0 1 0 8M18 14a7 7 0 0 1 4 7"/>',
  server: '<rect x="3" y="4" width="18" height="7" rx="2"/><rect x="3" y="13" width="18" height="7" rx="2"/><path d="M7 7.5h.01M7 16.5h.01"/>',
  bars: '<path d="M4 20V10M10 20V4M16 20v-8M22 20H2"/>',
  send: '<path d="M21 3 10 14M21 3l-7 18-4-7-7-4z"/>'
});
const S = { light: ["#1450A0", "#B4460F", "#0F7A3C", "#7A28C8", "#8A6100"], dark: ["#74A8F4", "#FD7E14", "#58DD64", "#B890F5", "#FAB72A"] };
const col = (t, i) => S[t.name.toLowerCase()][i];
const muted = (t, s, size = 12) => `<span style="font-size:${size}px;color:${t.muted}">${s}</span>`;
const link = (t, s) => `<span style="color:${t.link}">${s}</span>`;
const inl = (s, gap = 8) => `<span style="display:inline-flex;gap:${gap}px;align-items:center">${s}</span>`;
const dot = (c, round) => `<i style="width:10px;height:10px;border-radius:${round ? 5 : 3}px;background:${c};display:inline-block;flex:none"></i>`;
const app = (t, i, s) => inl(`${dot(col(t, i))}${s}`);
const step = (n, s, note, t) => `<div style="font-size:15px;font-weight:600;margin-top:16px">${n}. ${s}${note ? ` <span style="font-weight:400;font-size:12px;color:${t.muted}">${note}</span>` : ""}</div>`;
const table = (t, heads, rows) => `<table><tr>${heads.map(([h, r]) => `<th style="color:${t.muted}" class="${r ? "r" : ""}">${h}</th>`).join("")}</tr>
  ${rows.map(r => `<tr>${r.map((c, i) => `<td style="border-color:${t.line};font-size:13px;vertical-align:middle" class="${heads[i][1] ? "r" : ""}">${c}</td>`).join("")}</tr>`).join("")}</table>`;
const title = (t, s, right) => `<div style="display:flex;align-items:center;gap:8px"><span style="font-size:22px;font-weight:600">${s}</span><span style="margin-left:auto;display:inline-flex;gap:8px;align-items:center">${right || ""}</span></div>`;
const crumb = (t, a, b) => `${link(t, a)} <span style="color:${t.muted};font-weight:400">›</span> ${b}`;
const box2 = (t, body, style = "") => `<div style="border:1px solid ${t.line};background:${t.card};border-radius:10px;padding:12px 16px;font-size:13px;${style}">${body}</div>`;
const code = (t, s) => `<div class="mono" style="background:${t.soft};border-radius:8px;padding:10px 12px;white-space:pre;overflow:hidden">${s}</div>`;
const search = (t, s, w = 240) => `<span class="input" style="border-color:${t.line};background:${t.card};width:${w}px;box-sizing:border-box;padding:5px 10px;font-size:13px;color:${t.muted}">${ic("search", 14)}${s}</span>`;
const seg = (t, a, on) => `<span style="display:inline-flex;border:1px solid ${t.line};border-radius:6px;overflow:hidden;font-size:13px">${a.map(s => `<span style="padding:5px 12px;${s === on ? `background:${t.tile};color:${t.acc}` : ""}">${s}</span>`).join("")}</span>`;
const meter = (t, p, c) => `<div style="height:8px;border-radius:4px;background:${t.soft};box-shadow:inset 0 0 0 1px ${t.line}"><div style="height:8px;border-radius:4px;width:${p}%;background:${c || t.acc}"></div></div>`;
const tiles = (t, a) => `<div style="display:flex;gap:44px">${a.map(([k, v]) => `<div>${muted(t, k)}<div style="font-size:20px;font-weight:600">${v}</div></div>`).join("")}</div>`;
const dim = (t, body) => `<div style="background:${t.scrim};border-radius:12px;padding:24px;display:flex;gap:20px;justify-content:center;align-items:flex-start">${body}</div>`;
const head = (t, s) => `<div style="font-size:20px;font-weight:600">${s}</div>${muted(t, `${t.name} · mockup, sample data`)}`;
