// Zeitleiste und Bauteile der README-Bilder. Alles hängt nur von der Zeit ab: seek(ms) stellt
// jeden Zustand genau her, so entsteht jedes Mal dasselbe Bild.

const el = (tag, classes = "", content = "") => {
  const node = document.createElement(tag);
  if (classes) node.className = classes;
  if (content instanceof Node) node.append(content);
  else node.innerHTML = content;
  return node;
};

const icon = name => `<svg viewBox="${ICONS[name][0]}"><path d="${ICONS[name][1]}"/></svg>`;
const clamp = (value, low, high) => Math.min(high, Math.max(low, value));
const smooth = t => { t = clamp(t, 0, 1); return t * t * (3 - 2 * t); };

const OUT = "cubic-bezier(.2, .7, .2, 1)";
const INOUT = "cubic-bezier(.5, 0, .3, 1)";

class Timeline {
  animations = [];
  hooks = [];
  duration = 0;   // so lang ist die Schleife
  poster = 0;     // damit beginnt sie; so ist schon das erste Bild sehenswert

  /** Bewegt ein Element ab "at" und lässt es am Ende dort stehen. */
  to(node, at, duration, from, to, easing = OUT) {
    const animation = node.animate([from, to], { delay: at, duration, easing, fill: "forwards" });
    animation.pause();
    this.animations.push(animation);
    return this;
  }

  show(node, at, duration = 250) { return this.to(node, at, duration, { opacity: 0 }, { opacity: 1 }, "linear"); }
  hide(node, at, duration = 250) { return this.to(node, at, duration, { opacity: 1 }, { opacity: 0 }, "linear"); }

  /** Läuft bei jedem Bild, für alles, was sich nicht als Übergang beschreiben lässt. */
  each(hook) { this.hooks.push(hook); return this; }

  seek(time) {
    for (const animation of this.animations) animation.currentTime = time;
    for (const hook of this.hooks) hook(time);
  }

  /** Wo ein Element zu einem Zeitpunkt steht, gemessen von der linken oberen Ecke der Kachel. */
  spot(find, at, x = 0.5, y = 0.5) {
    this.seek(at);
    const node = typeof find === "string" ? document.querySelector(find) : find;
    const box = node.getBoundingClientRect();
    const origin = document.querySelector(".card").getBoundingClientRect();
    return [box.left - origin.left + box.width * x, box.top - origin.top + box.height * y];
  }
}

// --- Text ---------------------------------------------------------------------

const PSEUDONYMS = { "Bo Berg": "Person A", "Bo": "Person A", "Cira Moss": "Person B", "Cira": "Person B" };

/** Namen stehen in @Klammeraffen@; auf Wunsch erscheinen die Ersatznamen. */
const names = (text, hidden) => text.replace(/@([^@]+)@/g, (_, name) =>
  hidden && PSEUDONYMS[name] ? `<span class="swapped">${PSEUDONYMS[name]}</span>` : name);

/**
 * Färbt wie das Plugin: im Emote ist die Rede weiß, sonst sind die Handlungen orange.
 * cut: dort steht der goldene Strich, an dem ein neuer Teil beginnt.
 */
function colour(text, emote, cut = 0) {
  const safe = (cut ? `${text.slice(0, cut)}|${text.slice(cut)}` : text).replace(/</g, "‹").replace(/>/g, "›");
  const pattern = emote ? /("[^"]*(?:"|$))/g : /(\*[^*]*(?:\*|$)|‹[^›]*(?:›|$))/g;
  const [inside, outside] = emote ? ["s", "o"] : ["o", "s"];
  return safe.split(pattern).map((part, index) => part && `<span class="${index % 2 ? inside : outside}">${part}</span>`)
    .join("").replace("|", '<span class="cut"></span>').replace(/‹/g, "&lt;").replace(/›/g, "&gt;");
}

/**
 * Eine Zeile im Verlauf. kind: say, em oder eine Farbklasse; dazu mention, member (Szene).
 */
function line(time, text, kind = "say", { mention = false, member = false, hidden = false } = {}) {
  const node = el("div", `line ${kind === "divider" ? "divider" : ""}`);
  const inner = el("div", "inner");
  if (mention) inner.append(el("div", "mark"));
  if (member) inner.append(el("div", "bar"));
  inner.append(el("time", "", time));
  const coloured = kind === "say" || kind === "em" ? colour(text, kind === "em")
    : kind === "divider" ? `<span>${text}</span>` : `<span class="${kind}">${text}</span>`;
  inner.append(el("p", "", names(coloured, hidden)));
  node.append(inner);
  return node;
}

// --- Fenster ------------------------------------------------------------------

function place(node, left, top, width, height) {
  Object.assign(node.style, { position: "absolute", left: `${left}px`, top: `${top}px`, width: `${width}px`, height: `${height}px` });
  return node;
}

/** Das Chatfenster mit Tabs, Symbolen, Verlauf und Eingabezeile; liefert die Teile zum Bewegen. */
function chat(stage, box, { tabs = ["RP", "All", "Party"], active = "RP", icons = ["binoculars", "gear"], channel = "Say" } = {}) {
  const window = place(el("div", "window"), ...box);
  const strip = el("div", "tabs");
  const parts = { window, strip, tabs: {}, icons: {} };
  for (const name of tabs) {
    const tab = el("div", "tab");
    const face = el("i"), label = el("b", "on", name);
    tab.append(face, el("b", "", name), label);
    face.style.opacity = label.style.opacity = name === active ? 1 : 0;
    strip.append(tab);
    parts.tabs[name] = Object.assign(tab, { face, label });
  }
  const push = parts.push = el("div", "push");
  strip.append(push);
  for (const entry of icons) {
    const [name, on] = entry.split("!");
    const button = el("div", "icon", icon(name));
    const lit = el("div", "lit", icon(name));
    lit.style.opacity = on === undefined ? 0 : 1;
    button.append(lit);
    strip.append(button);
    parts.icons[name] = Object.assign(button, { lit });
  }
  const log = el("div", "log");
  parts.lines = el("div", "lines");
  log.append(parts.lines);
  const input = el("div", "input");
  parts.channel = el("div", "channel", channel);
  parts.field = el("div", "field", "Write a message ...");
  input.append(parts.channel, parts.field);
  window.append(strip, log, input);
  stage.append(window);
  return Object.assign(parts, { log, input });
}

function switchTab(tl, from, to, at) {
  tl.hide(from.face, at, 150).hide(from.label, at, 150).show(to.face, at, 150).show(to.label, at, 150);
}

/** Eine neue Nachricht schiebt den Verlauf nach oben. */
function arrive(tl, node, at, duration = 300) {
  const height = node.firstChild.offsetHeight;
  node.style.height = 0;
  node.style.opacity = 0;
  tl.to(node, at, duration, { height: "0px" }, { height: `${height}px` });
  tl.show(node, at + 60, duration - 60);
  return node;
}

function leave(tl, node, at, duration = 380) {
  const height = node.firstChild.offsetHeight;
  tl.hide(node, at, duration * 0.6);
  tl.to(node, at + duration * 0.35, duration * 0.65, { height: `${height}px` }, { height: "0px" }, INOUT);
}

/** Der Mauszeiger: kommt, klickt (Zeitpunkt wird zurückgegeben) und geht wieder. */
class Pointer {
  constructor(stage, tl) {
    this.tl = tl;
    this.node = el("div", "pointer", `<svg viewBox="0 0 22 22"><path d="M3 1.5v16.2l4.3-3.9 2.7 6 3-1.3-2.6-5.9h5.9z" fill="#fff" stroke="#14121c" stroke-width="1.4" stroke-linejoin="round"/></svg>`);
    this.stage = stage;
    stage.append(this.node);
    this.at = null;
  }

  move(target, at, duration = 550) {
    const [x, y] = target;
    const from = this.at ?? [x + 70, y + 60];
    const css = ([a, b]) => ({ transform: `translate(${a - 3}px, ${b - 2}px)` });
    if (!this.at) this.tl.show(this.node, at, 180);
    this.tl.to(this.node, at, duration, css(from), css(target), INOUT);
    this.at = target;
    return at + duration;
  }

  click(at) {
    const ring = el("div", "ring");
    this.stage.append(ring);
    const [x, y] = this.at;
    const css = scale => `translate(${x}px, ${y}px) scale(${scale})`;
    this.tl.to(ring, at, 380, { transform: css(0.3), opacity: 1 }, { transform: css(1), opacity: 0 });
    this.tl.to(ring, at + 380, 1, { opacity: 0 }, { opacity: 0 });
    return at + 90;
  }

  leave(at) {
    this.tl.hide(this.node, at, 200);
    this.at = null;
  }
}

const person = (stage, name, x, y, tint, scale = 1) => {
  const node = el("div", "person", `<svg viewBox="0 0 34 46"><ellipse cx="17" cy="45" rx="15" ry="4" fill="#0006"/>
    <path d="M3 45c0-15 5-24 14-24s14 9 14 24c-8 2.5-20 2.5-28 0z" fill="${tint}"/><circle cx="17" cy="12" r="9.5" fill="${tint}"/>
    <path d="M7.5 12a9.5 9.5 0 0 1 19 0c-4-3-7-6.5-9-6.5s-6 4-10 6.5z" fill="#0004"/></svg><span>${name}</span>`);
  Object.assign(node.style, { left: `${x}px`, top: `${y}px`, transform: `scale(${scale})` });
  stage.append(node);
  return node;
};
