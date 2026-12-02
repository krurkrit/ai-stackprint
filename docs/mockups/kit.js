// Shared look for the model and harness mockups: the app's Theme colors (src/App/Ui/Theme.cs), its type sizes and a few icons.
// Each mockup page calls page(draw, width): draw(t) returns the HTML for one theme; the page shows light and dark side by side.
const T = {
  light: { name: "Light", bg: "#EFF1F3", card: "#F8F9FA", text: "#13161A", muted: "#40454A", line: "rgba(19,22,26,.14)", soft: "rgba(19,22,26,.05)",
    tile: "rgba(20,80,160,.10)", acc: "#1450A0", onAcc: "#F8F9FA", link: "#004190", warnT: "#654702", warnI: "#B17E00", errT: "#9D010E",
    okT: "#025915", okI: "#019D2A", del: "rgba(157,1,14,.08)", add: "rgba(1,157,42,.09)", scrim: "rgba(19,22,26,.28)" },
  dark: { name: "Dark", bg: "#1A1C1D", card: "#262626", text: "#F8F9FA", muted: "#BEC3C9", line: "#343434", soft: "rgba(248,249,250,.05)",
    tile: "rgba(253,126,20,.14)", acc: "#FD7E14", onAcc: "#141517", link: "#74A8F4", warnT: "#FAB72A", warnI: "#FAB72A", errT: "#FD0105",
    okT: "#58DD64", okI: "#58DD64", del: "rgba(253,1,5,.12)", add: "rgba(88,221,100,.12)", scrim: "rgba(0,0,0,.45)" }
};
const P = {
  cpu: '<rect x="5" y="5" width="14" height="14" rx="2"/><rect x="9" y="9" width="6" height="6"/><path d="M9 2v3M15 2v3M9 19v3M15 19v3M2 9h3M2 15h3M19 9h3M19 15h3"/>',
  warn: '<path d="M12 9v4M12 17h.01M10.3 3.9 1.8 18a2 2 0 0 0 1.7 3h17a2 2 0 0 0 1.7-3L13.7 3.9a2 2 0 0 0-3.4 0z"/>',
  stop: '<path d="M7.9 2h8.2L22 7.9v8.2L16.1 22H7.9L2 16.1V7.9z"/><path d="M15 9l-6 6M9 9l6 6"/>',
  check: '<path d="M5 12l5 5L20 7"/>',
  okc: '<circle cx="12" cy="12" r="10"/><path d="M8 12l3 3 5-6"/>',
  info: '<circle cx="12" cy="12" r="10"/><path d="M12 16v-4M12 8h.01"/>',
  pen: '<path d="M17 3a2.8 2.8 0 0 1 4 4L7.5 20.5 2 22l1.5-5.5z"/>',
  search: '<circle cx="11" cy="11" r="7"/><path d="M21 21l-4.3-4.3"/>',
  x: '<path d="M18 6 6 18M6 6l12 12"/>',
  down: '<path d="M6 9l6 6 6-6"/>',
  right: '<path d="M9 6l6 6-6 6"/>',
  heart: '<path d="M22 12h-4l-3 9L9 3l-3 9H2"/>',
  layers: '<path d="M12 2 2 7l10 5 10-5z"/><path d="M2 17l10 5 10-5M2 12l10 5 10-5"/>',
  bot: '<rect x="4" y="8" width="16" height="12" rx="3"/><path d="M12 8V4M9 13h.01M15 13h.01M10 17h4"/>',
  term: '<rect x="2" y="4" width="20" height="16" rx="2"/><path d="M6 9l3 3-3 3M12 15h5"/>',
  sparkle: '<path d="M12 3l1.9 5.1L19 10l-5.1 1.9L12 17l-1.9-5.1L5 10l5.1-1.9z"/>',
  arrow: '<path d="M5 12h14M13 6l6 6-6 6"/>',
  globe: '<circle cx="12" cy="12" r="10"/><path d="M2 12h20M12 2a15 15 0 0 1 0 20M12 2a15 15 0 0 0 0 20"/>',
  home: '<path d="M3 11l9-8 9 8v10H3z"/><path d="M9 21v-6h6v6"/>',
  refresh: '<path d="M21 12a9 9 0 0 1-15.5 6.2M3 12A9 9 0 0 1 18.5 5.8"/><path d="M18 2v4h-4M6 22v-4h4"/>',
  up: '<path d="M12 19V5M5 12l7-7 7 7"/>',
  puzzle: '<path d="M10 3a2 2 0 0 1 4 0v2h4v4h2a2 2 0 0 1 0 4h-2v7H4v-4h2a2 2 0 0 0 0-4H4V5h6z"/>'
};
const ic = (n, s = 14, c = "currentColor", w = 2) =>
  `<svg viewBox="0 0 24 24" style="width:${s}px;height:${s}px;flex:none;fill:none;stroke:${c};stroke-width:${w};stroke-linecap:round;stroke-linejoin:round">${P[n]}</svg>`;
const tile = (t, n) => `<span class="tile" style="background:${t.tile};color:${t.acc}">${ic(n, 16)}</span>`;
const chip = (t, s, on) => `<span class="chip" style="${on ? `background:${t.acc};color:${t.onAcc};border-color:${t.acc}` : `border-color:${t.line};color:${t.text}`}">${s}</span>`;
const tag = (t, s, kind) => {
  const c = kind === "warn" ? t.warnT : kind === "err" ? t.errT : kind === "ok" ? t.okT : t.muted;
  return `<span class="tag" style="color:${c};border-color:${kind ? c : t.line}">${s}</span>`;
};
const btn = (t, s, primary, icon) => `<span class="btn" style="${primary ? `background:${t.acc};color:${t.onAcc};border-color:${t.acc}` : `background:${t.card};color:${t.text};border-color:${t.line}`}">${icon ? ic(icon, 14) : ""}${s}</span>`;
const radio = (t, on) => `<span class="radio" style="border-color:${on ? t.acc : t.muted}">${on ? `<i style="background:${t.acc}"></i>` : ""}</span>`;
const mono = s => `<span class="mono">${s}</span>`;
const card = (t, icon, title, right, body) => `<div class="card" style="background:${t.card};border-color:${t.line}">
  <div class="ch">${tile(t, icon)}<span class="ct">${title}</span><span style="margin-left:auto;display:flex;gap:8px">${right || ""}</span></div>${body}</div>`;
const dialog = (t, title, body, foot, width = 600) => `<div class="dlg" style="background:${t.card};border-color:${t.line};width:${width}px">
  <div class="dh"><span>${title}</span><span style="color:${t.muted}">${ic("x", 16)}</span></div>${body}
  <div class="df">${foot}</div></div>`;
const diff = (t, file, rows) => `<div class="diff" style="border-color:${t.line}">
  <div class="dfh" style="color:${t.muted};border-color:${t.line}">${file}</div>
  ${rows.map(([k, s]) => `<div class="dl" style="background:${k === "-" ? t.del : k === "+" ? t.add : "transparent"};color:${k ? t.text : t.muted}"><b style="color:${k === "-" ? t.errT : t.okT}">${k || " "}</b>${s}</div>`).join("")}</div>`;
const cap = (t, s) => `<p class="cap" style="color:${t.muted}">${s}</p>`;

// Filter menus as in the rest of the app: a drop-down button with a check list, all checked by default; the button says what is shown.
const box = (t, on) => `<span style="width:16px;height:16px;border-radius:4px;box-sizing:border-box;flex:none;display:inline-flex;align-items:center;justify-content:center;${on ? `background:${t.acc};border:1.5px solid ${t.acc}` : `border:1.5px solid ${t.muted}`}">${on ? ic("check", 12, t.onAcc, 3) : ""}</span>`;
const drop = (t, label, value, open) => `<span class="input" style="border-color:${open ? t.acc : t.line};background:${t.card};padding:5px 10px;font-size:13px">
  <span style="color:${t.muted}">${label}</span><span>${value}</span>${ic("down", 13, t.muted)}</span>`;
function menu(t, items) {
  return `<div class="dlg" style="position:absolute;top:38px;left:0;width:230px;padding:6px;background:${t.card};border-color:${t.line};z-index:2;font-size:13px">
    ${items.map(([on, s, n]) => s === "-" ? `<div style="border-top:1px solid ${t.line};margin:4px 0"></div>` :
      `<div style="display:flex;align-items:center;gap:10px;padding:6px 8px;border-radius:6px">${box(t, on)}<span>${s}</span><span class="sm" style="margin-left:auto;color:${t.muted}">${n ?? ""}</span></div>`).join("")}
  </div>`;
}
const sw = (t, on) => `<span style="width:36px;height:20px;border-radius:10px;box-sizing:border-box;display:inline-flex;align-items:center;padding:2px;flex:none;${on ? `background:${t.acc};justify-content:flex-end` : `border:1.5px solid ${t.muted}`}"><i style="width:14px;height:14px;border-radius:7px;background:${on ? t.onAcc : t.muted}"></i></span>`;

function page(draw, width) {
  const css = `body{margin:0;font-family:Inter,"Noto Sans","Segoe UI",sans-serif;display:flex;font-size:14px;line-height:1.4}
  .th{padding:28px;box-sizing:border-box;width:${width}px;display:flex;flex-direction:column;gap:12px}
  .cap{font-size:12px;margin:8px 0 0}
  .card{border:1px solid;border-radius:12px;padding:18px 20px 16px}
  .ch{display:flex;align-items:center;gap:10px;margin-bottom:12px}
  .ct{font-size:16px;font-weight:600}
  .tile{width:32px;height:32px;border-radius:8px;display:flex;align-items:center;justify-content:center}
  .chip{display:inline-flex;align-items:center;gap:4px;border:1px solid;border-radius:12px;padding:2px 10px;font-size:13px}
  .tag{display:inline-flex;align-items:center;gap:4px;border:1px solid;border-radius:6px;padding:0 6px;font-size:11px;line-height:18px;white-space:nowrap}
  .btn{display:inline-flex;align-items:center;gap:6px;border:1px solid;border-radius:6px;padding:5px 14px;font-size:13px;font-weight:500;white-space:nowrap}
  .radio{width:16px;height:16px;border-radius:8px;border:1.5px solid;box-sizing:border-box;display:inline-flex;align-items:center;justify-content:center;flex:none}
  .radio i{width:8px;height:8px;border-radius:4px}
  .mono{font-family:"Cascadia Mono",Consolas,monospace;font-size:12px}
  table{border-collapse:collapse;width:100%}
  th{font-size:12px;font-weight:500;text-align:left;padding:0 10px 8px 0;white-space:nowrap}
  td{padding:9px 10px 9px 0;vertical-align:top;border-top:1px solid}
  .r{text-align:right}
  .sm{font-size:12px}
  .dlg{border:1px solid;border-radius:12px;padding:22px 24px 20px;box-shadow:0 8px 28px rgba(0,0,0,.18)}
  .dh{display:flex;justify-content:space-between;align-items:center;font-size:20px;font-weight:600;margin-bottom:10px}
  .df{display:flex;justify-content:flex-end;gap:10px;margin-top:18px}
  .diff{border:1px solid;border-radius:8px;overflow:hidden;font-family:"Cascadia Mono",Consolas,monospace;font-size:12px}
  .dfh{padding:6px 10px;border-bottom:1px solid;font-family:Inter,"Segoe UI",sans-serif}
  .dl{padding:3px 10px;white-space:pre}
  .dl b{display:inline-block;width:16px;font-weight:600}
  .field{display:grid;grid-template-columns:120px 1fr;gap:10px;align-items:center;margin:10px 0}
  .input{border:1px solid;border-radius:6px;padding:6px 12px;display:flex;align-items:center;gap:8px}`;
  document.head.insertAdjacentHTML("beforeend", `<style>${css}</style>`);
  document.body.innerHTML = ["light", "dark"].map(k => {
    const t = T[k];
    return `<div class="th" style="background:${t.bg};color:${t.text}">${draw(t)}</div>`;
  }).join("");
}
