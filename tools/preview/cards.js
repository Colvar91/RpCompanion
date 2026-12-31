// Die Bilder der README. Jede Funktion baut eine Kachel und ihre Zeitleiste; gezeigt werden
// erfundene Figuren. Texte und Aufbau folgen dem Plugin.

const HALF = [408, 408], FULL = 820;

const CARDS = {
  hero: { size: [FULL, 312], build: hero },
  write: { size: [FULL, 492], build: write, tint: "#e67833", title: "Write freely",
    text: "Coloured as you type. Up to 10,000 characters, sent with a single press of Enter." },
  messenger: { size: [FULL, 482], build: messenger, tint: "#ff8fc0", title: "Tells like a messenger",
    text: "Turn it on, and every conversation gets a window of its own, out of the chat." },
  tells: { size: HALF, build: tells, tint: "#ff8fc0", title: "Never miss your name",
    text: "Mentions light up, and every tell gets its own tab." },
  snooper: { size: HALF, build: snooper, tint: "#e8c478", title: "The snooper",
    text: "A window for what your target says and does." },
  range: { size: HALF, build: range, tint: "#59c2a8", title: "Within earshot",
    text: "Only see chat from nearby, 2 to 50 yalms." },
  people: { size: HALF, build: people, tint: "#8fc46b", title: "Right-click a name",
    text: "Plate, invite, block, report. Even from afar." },
  names: { size: HALF, build: hiddenNames, tint: "#9d7bff", title: "Ready for screenshots",
    text: "One click gives everyone a stand-in name." },
  look: { size: HALF, build: look, tint: "#7d6bd6", title: "Feels like home",
    text: "Our night blue, or just like the game’s chat." },
  "button-install": { size: [190, 50], build: button("install", "Install", "main") },
  "button-discord": { size: [190, 50], build: button("discord", "Discord") },
  "button-kofi": { size: [190, 50], build: button("kofi", "Ko-fi") },
};

const FISH = "@Dex Rowe@: Fresh fish! Best prices in town!";
const JUG = "@Bo Berg@: Coming right up! *grabs the jug*";
const MUGS = '@Bo Berg@ slides two mugs across the counter. "On the house."';

// --- Landschaft -----------------------------------------------------------------

/** Nacht über den Hügeln, darauf die Taverne mit der Mitte bei "at"; ohne Zeitleiste steht alles still. */
function scenery(stage, height, at, tl = null) {
  const noise = (index, channel) => {
    const value = Math.sin(index * 12.9898 + channel * 78.233) * 43758.547;
    return value - Math.floor(value);
  };
  const ground = height - 62;
  const stars = Array.from({ length: 80 }, (_, i) =>
    `<circle class="${i % 3 ? "" : "twinkle"}" cx="${(noise(i, 1) * 808).toFixed(1)}" cy="${(noise(i, 2) * (height - 120)).toFixed(1)}"
      r="${(0.5 + noise(i, 6)).toFixed(2)}" fill="#fff5de" opacity="${(0.25 + 0.6 * noise(i, 4)).toFixed(2)}"/>`).join("");
  const sparkle = (x, y, r) => `<path class="sparkle" style="transform-origin:${x}px ${y}px" fill="#e9c478" d="M${x} ${y - r}
    Q${x} ${y} ${x + r} ${y} Q${x} ${y} ${x} ${y + r} Q${x} ${y} ${x - r} ${y} Q${x} ${y} ${x} ${y - r}z"/>`;
  const window = (x, y, w, h) => `<g class="glow"><rect x="${x - 5}" y="${y - 5}" width="${w + 10}" height="${h + 10}" rx="6" fill="#ff9d45" opacity=".35" filter="url(#soft)"/>
    <rect x="${x}" y="${y}" width="${w}" height="${h}" rx="1.5" fill="#ffc46b"/>
    <path d="M${x + w / 2} ${y}v${h}M${x} ${y + h / 2}h${w}" stroke="#3a2418" stroke-width="1.6"/></g>`;

  const wrap = el("div", "scenery", `<svg class="scenery" viewBox="0 0 808 ${height}">
    <defs>
      <linearGradient id="sky" x2="0" y2="1"><stop stop-color="#191631"/><stop offset=".5" stop-color="#2b2145"/>
        <stop offset=".8" stop-color="#5a3548"/><stop offset="1" stop-color="#8a4a3c"/></linearGradient>
      <radialGradient id="halo"><stop stop-color="#ffe6b8" stop-opacity=".34"/><stop offset="1" stop-color="#ffe6b8" stop-opacity="0"/></radialGradient>
      <radialGradient id="warm"><stop stop-color="#ff9a45" stop-opacity=".5"/><stop offset="1" stop-color="#ff9a45" stop-opacity="0"/></radialGradient>
      <filter id="soft" x="-80%" y="-80%" width="260%" height="260%"><feGaussianBlur stdDeviation="4"/></filter>
      <mask id="crescent"><rect width="808" height="${height}" fill="#fff"/><circle cx="743" cy="48" r="23" fill="#000"/></mask>
    </defs>
    <rect width="808" height="${height}" fill="url(#sky)"/>
    ${stars}${sparkle(600, 44, 11)}${sparkle(455, 30, 7)}${sparkle(690, 104, 7)}
    <circle cx="732" cy="54" r="76" fill="url(#halo)"/>
    <circle cx="732" cy="54" r="25" fill="#ffeecb" mask="url(#crescent)"/>
    <path fill="#33264a" d="M0 ${ground - 18}L70 ${ground - 58} 128 ${ground - 30} 205 ${ground - 82} 292 ${ground - 26} 360 ${ground - 60} 440 ${ground - 22} 520 ${ground - 74} 600 ${ground - 30} 700 ${ground - 86} 808 ${ground - 34}V${height}H0z"/>
    <path fill="#241c37" d="M0 ${ground + 6}C120 ${ground - 34} 240 ${ground + 16} 380 ${ground - 4}S650 ${ground - 40} 808 ${ground - 2}V${height}H0z"/>
    <ellipse cx="${at}" cy="${ground + 8}" rx="130" ry="44" fill="url(#warm)"/>
    <g transform="translate(${at - 640} ${ground - 238})">
      <g fill="#120e1c">
        <rect x="664" y="152" width="13" height="34"/>
        <path d="M578 246V200L628 158 678 200V246z"/><path d="M568 204L628 153 688 204 682 210 628 164 574 210z"/>
        <path d="M674 246V212H722V246z"/><path d="M668 214L684 194H716L729 214z"/>
        <path d="M553 246V202h3V246zM553 204h20v2.5h-20z"/><rect x="559" y="209" width="13" height="11" rx="2"/>
      </g>
      ${window(592, 206, 15, 17)}${window(649, 206, 15, 17)}${window(621, 176, 14, 13)}${window(690, 221, 15, 11)}
      <path fill="#ffb45a" d="M619 246V221a9 9 0 0 1 18 0V246z"/><path fill="#7a4423" d="M622 246V222a6 6 0 0 1 12 0V246z"/>
    </g>
    <path fill="#14101f" d="M0 ${ground + 26}C110 ${ground - 2} 270 ${ground + 40} 430 ${ground + 16}S690 ${ground - 4} 808 ${ground + 24}V${height}H0z"/>
  </svg>`);
  stage.append(wrap);
  if (!tl) return;
  const svg = wrap.firstChild;

  // Rauch aus dem Schornstein und Glut vor der Tür.
  const add = (r, fill, opacity) => {
    const dot = document.createElementNS("http://www.w3.org/2000/svg", "circle");
    dot.setAttribute("r", r);
    dot.setAttribute("fill", fill);
    dot.setAttribute("opacity", opacity);
    svg.append(dot);
    return dot;
  };
  const smoke = Array.from({ length: 6 }, () => add(5, "#b9a9c9", 0));
  const embers = Array.from({ length: 12 }, () => add(1.3, "#ffb765", 0));
  const twinkles = [...svg.querySelectorAll(".twinkle")], sparkles = [...svg.querySelectorAll(".sparkle")];
  const base = twinkles.map(star => +star.getAttribute("opacity"));

  // Alles läuft ganzzahlig oft je Schleife, damit sie nahtlos ist. Sterne und Rauch ändern sich
  // langsam; sie rücken nur alle 150 ms weiter, das sieht gleich aus und halbiert die Datei.
  tl.each(time => {
    const turn = time / tl.duration, calm = Math.floor(time / 150) * 150 / tl.duration;
    const wave = (cycles, phase) => 0.5 + 0.5 * Math.sin(2 * Math.PI * (cycles * calm + phase));
    twinkles.forEach((star, i) => star.setAttribute("opacity", (base[i] * (0.25 + 0.75 * wave(2 + i % 3, noise(i, 5)))).toFixed(2)));
    sparkles.forEach((star, i) => {
      const beat = wave(3, i * 0.31);
      star.style.transform = `scale(${(0.6 + 0.45 * beat).toFixed(3)})`;
      star.style.opacity = (0.45 + 0.55 * beat).toFixed(2);
    });
    smoke.forEach((puff, i) => {
      const life = (calm * 2 + i / smoke.length) % 1;
      puff.setAttribute("cx", (at + 30 + 26 * life * life + 3 * Math.sin(life * 7 + i)).toFixed(1));
      puff.setAttribute("cy", (ground - 90 - 62 * life).toFixed(1));
      puff.setAttribute("r", (3 + 9 * life).toFixed(1));
      puff.setAttribute("opacity", (0.2 * Math.sin(Math.PI * life)).toFixed(3));
    });
    embers.forEach((ember, i) => {
      const life = (turn * (1 + i % 2) + noise(i, 10)) % 1;
      ember.setAttribute("cx", (at - 100 + 200 * noise(i, 11) + 6 * Math.sin(life * 9 + i)).toFixed(1));
      ember.setAttribute("cy", (ground + 24 - 90 * life).toFixed(1));
      ember.setAttribute("opacity", (0.85 * Math.sin(Math.PI * life)).toFixed(2));
    });
  });
}

// --- Kopf -----------------------------------------------------------------------

function hero(stage, tl) {
  tl.duration = 9000;
  tl.poster = 3000;
  stage.classList.add("hero");
  scenery(stage, 300, 668, tl);
  const emblem = el("img", "emblem");
  emblem.src = window.EMBLEM ?? "../../RpCompanion/images/emblem.png";
  stage.append(emblem, el("h1", "", "RP Companion"), el("h3", "", "Your story, your voice"));

  // Was man tippt, bekommt gleich seine Farbe.
  const typed = el("div", "typed");
  stage.append(typed);
  const says = [[300, 4200, '*pushes the door open* Room for one more?'], [4700, 8600, '*raises a mug* To old friends!']];
  tl.each(time => {
    const [from, until, text] = says.find(([, end]) => time < end + 400) ?? says[0];
    const length = time < until ? (time - from) / 42 : text.length * (1 - (time - until) / 300);
    typed.innerHTML = colour(text.slice(0, clamp(Math.round(length), 0, text.length)), false) + '<i class="caret"></i>';
  });
}

// --- Schreiben --------------------------------------------------------------------

const POST = 'raises the mug and looks around the crowded room. "To old friends, and to the ones we have yet to meet!" '
  + 'Then she turns towards the door and pulls out a chair. "Come on, Cira, sit with us. There is still room right by the fire, '
  + 'and Bo is paying tonight." She laughs softly, sets the mug down and brushes the snow from her sleeves. "You should have '
  + 'seen the pass this morning. Not a soul on the road, only the wind and my stubborn old mule." Her voice drops to a whisper. '
  + '"Now, tell me everything."';

// Wo der zweite Teil beginnt, je nach Länge des Textes; so entscheidet MessageSplitter bei diesem Text.
const cutAt = length => length >= 286 ? 255 : length >= 256 ? 189 : 0;

function write(stage, tl) {
  tl.duration = 13600;
  tl.poster = 7200;
  const { lines, window: frame } = chat(stage, [28, 100, 752, 352], { tabs: ["RP", "All", "Party", "Community"], channel: "Emote" });
  lines.append(line("20:14", JUG), line("20:15", '@Cira Moss@ pushes the door open and shakes off the snow. "Is there still a seat?"', "em"));

  // Der Text im Verlauf: Der zweite Teil hängt sich an den ersten.
  const block = line("20:16", "Aria Wind " + POST.slice(0, cutAt(POST.length)), "em");
  const paragraph = block.querySelector("p");
  lines.append(block);
  const firstHeight = block.offsetHeight;
  const second = el("span", "", colour(POST.slice(cutAt(POST.length)), true));
  paragraph.append(second);
  const fullHeight = block.offsetHeight;
  block.style.height = block.style.opacity = second.style.opacity = 0;
  const px = value => ({ height: `${value}px` });
  tl.to(block, 8700, 420, px(0), px(firstHeight)).show(block, 8760, 360);
  tl.to(block, 9700, 420, px(firstHeight), px(fullHeight)).show(second, 9800, 420);
  const pill = Object.assign(el("div", "pill", "2 messages, shown as one post"), { style: "right: 48px; bottom: 74px; opacity: 0" });
  stage.append(pill);
  tl.to(pill, 10400, 350, { opacity: 0, transform: "translateY(8px)" }, { opacity: 1, transform: "none" });
  tl.hide(pill, 12900, 300);
  leave(tl, block, 13000, 500);

  // Das Schreibfenster.
  const writer = place(el("div", "window writer"), 138, 143, 632, 202);
  const count = el("div", "count"), text = el("div", "text"), close = el("div", "x", icon("close"));
  const bar = el("div", "bar", "Emote");
  bar.append(count, close);
  writer.append(bar, text);
  stage.append(writer);
  writer.style.opacity = 0;
  const low = { opacity: 0, transform: "translateY(16px) scale(.97)" }, up = { opacity: 1, transform: "none" };
  tl.to(writer, 300, 320, low, up);

  const start = 800, pace = 11;
  tl.each(time => {
    const length = clamp(Math.floor((time - start) / pace), 0, POST.length);
    const cut = cutAt(length);
    count.textContent = `${length}/10000${cut ? " (2 msgs)" : ""}`;
    text.innerHTML = colour(POST.slice(0, length), true, cut) + '<i class="caret"></i>';
  });

  const [x, y] = tl.spot(".cut", 6600);
  const hint = el("div", "pill", "Part 2 starts here");
  hint.style.cssText = `right: ${808 - x + 10}px; top: ${y - 16}px; opacity: 0`;
  stage.append(hint);
  tl.show(hint, 6500).hide(hint, 7900, 200);

  const key = el("div", "key", "Enter ↵");
  key.style.cssText = "right: 58px; top: 324px; opacity: 0";
  stage.append(key);
  tl.to(key, 7600, 300, { opacity: 0, transform: "translateY(12px)" }, { opacity: 1, transform: "none" });
  tl.to(key, 8150, 110, { transform: "none" }, { transform: "translateY(4px) scale(.95)" });
  tl.to(writer, 8300, 260, up, { opacity: 0, transform: "translateY(24px) scale(.95)" });
  tl.hide(key, 8400, 250);
}

// --- Ansprache und Flüstern ---------------------------------------------------------

const BOX = [16, 86, 364, 294];

function tells(stage, tl) {
  tl.duration = 11600;
  tl.poster = 2900;
  const parts = chat(stage, BOX);
  const { lines, tabs, strip, push, log, channel, field } = parts;
  lines.append(line("20:13", FISH, "shout"), line("20:14", JUG), line("20:15", '@Aria Wind@ leans against the counter. "One mead, please."', "em"));

  const mention = lines.appendChild(line("20:16", "@Cira Moss@: Aria, save me a seat! <waves>", "say", { mention: true }));
  const mark = mention.querySelector(".mark");
  arrive(tl, mention, 500);
  tl.to(mark, 700, 700, { backgroundColor: "rgba(232, 196, 120, .75)" }, { backgroundColor: "rgba(232, 196, 120, .20)" }, "ease-out");

  // Der Tab des Gesprächs schiebt sich hinter die eigenen.
  const whisper = el("div", "tab tell");
  const face = el("i"), dot = el("div", "unread"), shut = el("div", "shut", icon("close"));
  face.style.opacity = shut.style.opacity = 0;
  whisper.append(face, el("b", "", "Cira"), dot, shut);
  const divider = el("div", "split");
  strip.insertBefore(divider, push);
  strip.insertBefore(whisper, push);
  whisper.style.opacity = divider.style.opacity = 0;
  tl.to(whisper, 2000, 350, { opacity: 0, transform: "translateX(-12px)" }, { opacity: 1, transform: "none" }).to(divider, 2000, 350, { opacity: 0 }, { opacity: .6 });
  tl.to(dot, 2300, 500, { transform: "scale(2.6)" }, { transform: "scale(1)" });

  const talk = el("div", "lines");
  log.append(talk);
  talk.append(line("19:58", "Cira Moss &gt;&gt; Nearly there. Is it busy tonight?", "tellc"), line("19:59", "&gt;&gt; Cira Moss: Packed. Hurry!", "tellc"),
    line("20:16", "Cira Moss &gt;&gt; Psst. Is that the captain?", "tellc"));
  const reply = talk.appendChild(line("20:17", "&gt;&gt; Cira Moss: It is. Act natural.", "tellc"));
  const answer = talk.appendChild(line("20:17", "Cira Moss &gt;&gt; Too late, they are waving at us!", "tellc"));
  arrive(tl, reply, 6900);
  arrive(tl, answer, 8300);
  talk.style.opacity = 0;

  const pointer = new Pointer(stage, tl);
  const at = pointer.click(pointer.move(tl.spot(whisper, 3000, .4), 3300));
  pointer.leave(at + 500);
  tl.hide(dot, at, 100).show(face, at, 150).show(shut, at, 150);
  tl.hide(tabs.RP.face, at, 150).hide(tabs.RP.label, at, 150);
  tl.hide(lines, at, 160).show(talk, at + 120, 200);

  const draft = "It is. Act natural.";
  tl.each(time => {
    const open = time >= at + 100 && time < 11100;
    channel.innerHTML = open ? '<span class="tellc">Tell</span>' : "Say";
    const length = clamp(Math.floor((time - 5200) / 70), 0, draft.length);
    field.innerHTML = !open ? "Write a message ..." : length && time < 6850
      ? `<span class="tellc">${draft.slice(0, length)}</span><i class="caret"></i>` : "To Cira ...";
  });

  // Zurück zum Anfang.
  tl.hide(talk, 11000, 200).hide(face, 11000, 200).hide(whisper, 11000, 300).to(divider, 11000, 300, { opacity: .6 }, { opacity: 0 });
  tl.show(tabs.RP.face, 11100, 200).show(tabs.RP.label, 11100, 200);
  tl.to(mention, 11000, 1, { height: `${mention.firstChild.offsetHeight}px` }, { height: "0px" });
  tl.show(lines, 11250, 250);
}

// --- Messenger ----------------------------------------------------------------------

/** Ein Fenster des Messengers (Windows/WhisperWindow.cs). Ungelesenes färbt Symbol und Namen rosa. */
function dialog(stage, box, name, details) {
  const window = place(el("div", "window dialog"), ...box);
  const top = el("div", "tabs", `<div class="who">${icon("commentDots")}<b>${name}</b></div><div class="who fresh">${icon("commentDots")}<b>${name}</b></div>
    <span class="details">${details}</span><div class="push"></div>`);
  const [icons, fresh] = [{}, top.querySelector(".fresh")];
  for (const entry of ["more", "minus", "close"]) top.append(icons[entry] = el("div", "icon", icon(entry)));
  const log = el("div", "log"), lines = log.appendChild(el("div", "lines")), input = el("div", "input");
  const field = el("div", "field", `To ${name.split(" ")[0]} ...`);
  input.append(el("div", "channel", '<span class="tellc">Tell</span>'), field);
  window.append(top, log, input);
  stage.append(window);
  return { window, lines, field, fresh, icons };
}

/** Der Knopf mit den Sprechblasen bekommt eine kleine Zahl. */
function badge(button, count = 1) {
  const node = el("div", "badge", `${count}`);
  button.append(node);
  return node;
}

function messenger(stage, tl) {
  tl.duration = 12600;
  tl.poster = 8300;
  const { lines, icons } = chat(stage, [28, 100, 372, 342], { icons: ["comments", "binoculars", "gear"] });
  lines.append(line("20:13", '@Cira Moss@ hums a tune. "What a night."', "em"), line("20:14", JUG),
    line("20:15", '@Aria Wind@ leans against the counter. "One mead, please."', "em"));
  const said = [lines.appendChild(line("20:17", FISH, "shout")), lines.appendChild(line("20:18", MUGS, "em"))];

  const cira = dialog(stage, [412, 100, 368, 187], "Cira Moss", "WHM 100 «Hearth»");
  cira.lines.append(line("19:59", "Aria: Packed. Hurry!", "owntell"), line("20:16", "Cira: Psst. Is that the captain?", "tellc"));
  const reply = cira.lines.appendChild(line("20:17", "Aria: It is. Act natural.", "owntell"));
  const answer = cira.lines.appendChild(line("20:17", "Cira: Too late, they are waving at us!", "tellc"));
  const bo = dialog(stage, [412, 297, 368, 145], "Bo Berg", "CUL 100");
  bo.lines.append(line("20:18", "Bo: Your mead is getting warm.", "tellc"));

  // Die Fenster kommen aus dem Knopf im Chat, zugeklappt verschwinden sie wieder darin.
  const button = icons.comments, [bx, by] = tl.spot(button, 0);
  const inside = ({ window }) => {
    const [x, y] = tl.spot(window, 0);
    return { opacity: 0, transform: `translate(${bx - x}px, ${by - y}px) scale(.08)` };
  };
  const there = { opacity: 1, transform: "none" };
  const [fromCira, fromBo] = [inside(cira), inside(bo)];
  for (const { window } of [cira, bo]) window.style.opacity = 0;
  const count = badge(button);
  count.style.opacity = button.lit.style.opacity = cira.fresh.style.opacity = bo.fresh.style.opacity = 0;
  const news = (talk, from, at, read) => {
    tl.to(count, at, 260, { opacity: 0, transform: "scale(2.4)" }, { opacity: 1, transform: "none" }).show(button.lit, at, 160);
    tl.to(talk.window, at + 260, 520, from, there).show(talk.fresh, at, 1);
    tl.hide(count, read, 200).hide(button.lit, read, 200).hide(talk.fresh, read, 260);
  };
  const pointer = new Pointer(stage, tl), draft = "It is. Act natural.";
  let at = pointer.click(pointer.move(tl.spot(cira.field, 0, .4), 1900, 600));
  news(cira, fromCira, 700, at);
  pointer.leave(at + 400);
  arrive(tl, reply, 4300);
  arrive(tl, said[0], 5000);
  arrive(tl, answer, 5700);
  news(bo, fromBo, 6500, 9700);
  arrive(tl, said[1], 7900);
  tl.each(time => {
    const length = clamp(Math.floor((time - 2900) / 65), 0, draft.length);
    cira.field.innerHTML = time < 2600 || time > 4250 ? "To Cira ..." : `<span class="owntell">${draft.slice(0, length)}</span><i class="caret"></i>`;
  });

  // Der Strich oben klappt das Gespräch zu.
  at = pointer.click(pointer.move(tl.spot(cira.icons.minus, 0), 9500, 600));
  tl.to(cira.window, at, 480, there, fromCira, INOUT);
  pointer.leave(at + 300);
  tl.to(bo.window, 11700, 480, there, fromBo, INOUT);
  tl.hide(lines, 11900, 250);
  for (const node of [...said, reply, answer]) tl.to(node, 12250, 1, {}, { height: "0px" });
  tl.show(lines, 12300, 250);
}

// --- Snooper ----------------------------------------------------------------------

function snooper(stage, tl) {
  tl.duration = 11200;
  tl.poster = 7600;
  const { lines, icons } = chat(stage, [16, 219, 364, 163]);
  const people = [["Cira Moss", 84, "#6f6a94"], ["Bo Berg", 198, "#a8683e"], ["Dex Rowe", 312, "#4f7480"]]
    .map(([name, x, tint]) => person(stage, name, x, 200, tint, .95));
  const bo = people[1];
  const target = el("div", "", `<svg width="16" height="11"><path d="M0 0h16l-8 11z" fill="#ff8d4a"/></svg>`);
  target.style.cssText = "position: absolute; left: 190px; top: 119px; opacity: 0";
  stage.append(target);

  lines.append(line("20:13", '@Cira Moss@ hums a tune. "What a night."', "em"), line("20:14", JUG), line("20:15", FISH, "shout"));

  // Der Snooper legt sich über den Chat und kennt auch, was die Person vorher gesagt hat.
  const box = place(el("div", "window"), 16, 80, 364, 140);
  box.style.background = "rgb(19, 18, 27)";
  const top = el("div", "tabs", `<span style="width:16px;height:16px;margin:0 7px 0 4px;color:var(--gold)">${icon("binoculars").replace("<svg", '<svg width="16" height="16" fill="currentColor"')}</span>
    <b style="color:var(--gold);font-weight:600">Bo Berg</b><div class="push"></div><div class="icon">${icon("pin")}</div><div class="icon">${icon("close")}</div>`);
  const log = el("div", "log"), own = el("div", "lines");
  log.append(own);
  box.append(top, log);
  stage.append(box);
  own.append(line("20:14", JUG));

  const pointer = new Pointer(stage, tl);
  let at = pointer.click(pointer.move([198, 180], 400));
  tl.to(target, at, 300, { opacity: 0, transform: "translateY(-9px)" }, { opacity: 1, transform: "none" });
  at = pointer.click(pointer.move(tl.spot(icons.binoculars, 1500), 1500, 600));
  pointer.leave(at + 400);
  tl.show(icons.binoculars.lit, at, 150);
  box.style.opacity = 0;
  tl.to(box, at + 100, 420, { opacity: 0, transform: "translateY(26px)" }, { opacity: 1, transform: "none" });

  arrive(tl, lines.appendChild(line("20:16", "@Cira Moss@: Is it always this loud in here?")), 3600);
  const both = [lines.appendChild(line("20:16", MUGS, "em")), own.appendChild(line("20:16", MUGS, "em"))];
  for (const node of both) arrive(tl, node, 5100);
  const flash = el("div", "mark");
  both[1].firstChild.prepend(flash);
  tl.to(flash, 5200, 1500, { opacity: 1 }, { opacity: 0 }, "ease-in");
  flash.style.opacity = 0;
  arrive(tl, lines.appendChild(line("20:17", "@Dex Rowe@: Last crate, half price!", "shout")), 7900);

  tl.hide(box, 10300, 300).hide(icons.binoculars.lit, 10300, 200).hide(target, 10300, 200);
  tl.hide(lines, 10300, 250);
  for (const node of [...lines.children].slice(3)) tl.to(node, 10600, 1, {}, { height: "0px" });
  tl.show(lines, 10700, 300);
}

// --- Reichweite -------------------------------------------------------------------

function range(stage, tl) {
  tl.duration = 8400;
  tl.poster = 4300;
  const SCALE = 6.6, FLAT = .35, MIDDLE = [198, 160];
  const ground = place(el("div"), 16, 82, 364, 140);
  ground.style.cssText += "border-radius: 9px; border: 1px solid var(--border); background: linear-gradient(#1a2130, #26303a 40%, #2b3a3b); overflow: hidden";
  const circle = el("div", "", `<svg width="396" height="396" style="position:absolute;left:0;top:0"><ellipse cx="${MIDDLE[0]}" cy="${MIDDLE[1]}" fill="rgba(230,120,51,.16)" stroke="#0007" stroke-width="4.5"/>
    <ellipse cx="${MIDDLE[0]}" cy="${MIDDLE[1]}" fill="none" stroke="rgb(232,196,120)" stroke-width="2"/></svg>`);
  const label = el("div", "", "");
  label.style.cssText = `position: absolute; left: ${MIDDLE[0] - 50}px; width: 100px; text-align: center; font-size: 14px; line-height: 16px; font-weight: 600; color: var(--gold); text-shadow: 0 1px 2px #000`;
  stage.append(ground, circle);

  // Wer wo steht (in Yalm), was er sagt und in welcher Farbe.
  const crowd = [
    ["Dex Rowe", -15.5, -5, "#4f7480", ["20:14", FISH, "shout"]],
    ["Cira Moss", 7, -3.5, "#6f6a94", ["20:14", "@Cira Moss@: *scoots closer* Listen."]],
    ["Nia Vale", 17, 5, "#7c5a72", ["20:15", "@Nia Vale@: Anyone up for a dungeon run?"]],
    ["Bo Berg", -6, 4, "#a8683e", ["20:15", "@Bo Berg@: Finally, a quiet corner."]],
  ];
  const figures = [...crowd, ["You", 0, 0, "#e08a4a"]].sort((a, b) => a[2] - b[2]).map(([name, x, y, tint]) =>
    Object.assign(person(stage, name, MIDDLE[0] + x * SCALE, MIDDLE[1] + 5 + y * SCALE * FLAT, tint, .72), { far: Math.hypot(x, y) }));
  stage.append(label);

  const slider = place(el("div", "slider"), 16, 231, 300, 26);
  const grab = el("div", "grab"), value = el("span");
  value.style.position = "relative";
  slider.append(grab, value);
  const caption = el("div", "", "Range");
  caption.style.cssText = "position: absolute; left: 326px; top: 233px";
  stage.append(slider, caption);

  const box = place(el("div", "window"), 16, 266, 364, 114);
  const log = el("div", "log"), lines = el("div", "lines");
  log.style.margin = "0";
  log.append(lines);
  box.append(log);
  stage.append(box);

  // Der Regler geht von 19 auf 9 Yalm und wieder zurück.
  const radius = time => 19 - 10 * (smooth((time - 1200) / 1300) - smooth((time - 6300) / 1100));
  for (const [, x, y, , said] of crowd) {
    const node = lines.appendChild(line(...said));
    const far = Math.hypot(x, y);
    if (far < 9) continue;
    let out = 0, back = 0;
    for (let time = 0; time < tl.duration; time += 10) {
      if (!out && radius(time) < far) out = time;
      if (out && !back && time > 5000 && radius(time) >= far) back = time;
    }
    const height = node.firstChild.offsetHeight;
    leave(tl, node, out, 380);
    tl.to(node, back, 300, { height: "0px" }, { height: `${height}px` }).show(node, back + 60, 260);
  }

  const place_ = yalms => 16 + 8 + (yalms - 2) / 48 * (300 - 16);
  const pointer = el("div", "pointer", new Pointer(el("div"), tl).node.innerHTML);
  stage.append(pointer);
  tl.show(pointer, 500, 250).hide(pointer, 3100, 250).show(pointer, 5600, 250).hide(pointer, 7800, 250);
  tl.each(time => {
    const yalms = radius(time);
    for (const ellipse of circle.querySelectorAll("ellipse")) {
      ellipse.setAttribute("rx", (yalms * SCALE).toFixed(1));
      ellipse.setAttribute("ry", (yalms * SCALE * FLAT).toFixed(1));
    }
    label.textContent = value.textContent = `${Math.round(yalms)} yalms`;
    label.style.top = `${MIDDLE[1] + yalms * SCALE * FLAT + 3}px`;
    grab.style.transform = `translateX(${(place_(yalms) - 16 - 7).toFixed(1)}px)`;
    pointer.style.transform = `translate(${place_(yalms).toFixed(1)}px, 244px)`;
    for (const figure of figures) figure.style.opacity = 1 - .62 * smooth((figure.far - yalms) / 1.5 + .5);
  });
}

// --- Das Menü zu einem Namen ----------------------------------------------------------

/** Ein Abenteurerpass, frei gezeichnet. */
function plate(box) {
  const stars = Array.from({ length: 26 }, (_, i) => {
    const at = seed => { const value = Math.sin((i + 1) * 12.9898 + seed * 78.233) * 43758.547; return value - Math.floor(value); };
    return `<circle cx="${(at(1) * 120).toFixed(1)}" cy="${(at(2) * 110).toFixed(1)}" r="${(.4 + at(3)).toFixed(2)}" fill="#fff5de" opacity="${(.3 + .6 * at(4)).toFixed(2)}"/>`;
  }).join("");
  return place(el("div", "plate", `<svg viewBox="0 0 120 168" preserveAspectRatio="xMidYMax slice"><defs><linearGradient id="dusk" x2="0" y2="1"><stop stop-color="#231c44"/>
      <stop offset=".65" stop-color="#6d3f5c"/><stop offset="1" stop-color="#d9815a"/></linearGradient></defs>
      <rect width="120" height="168" fill="url(#dusk)"/>${stars}<circle cx="92" cy="30" r="11" fill="#ffeecb"/><circle cx="97" cy="27" r="10" fill="#2b2149"/>
      <path d="M0 128L28 100 52 120 84 92 120 122V168H0z" fill="#33264a"/>
      <g transform="translate(9 46) scale(3)"><path d="M3 45c0-15 5-24 14-24s14 9 14 24c-8 2.5-20 2.5-28 0z" fill="#9a6f8c"/><circle cx="17" cy="12" r="9.5" fill="#d9a78c"/>
        <path d="M7 14a10.2 10.2 0 0 1 20 0c-3-3-5-7.5-9-7.5s-7 4-11 7.5z" fill="#4a2b3d"/></g></svg>
    <div><small>Adventurer plate</small><h4>Nia Vale</h4><hr><p>«Hearth»</p><p>Around in the evenings</p><p><span>Roleplay</span><span>Taverns</span></p></div>`), ...box);
}

/** Dieselben Einträge wie in Windows/ChatMenu.cs, bei jemandem, der weit weg ist. */
const PERSON_MENU = `<div class="name">Nia Vale</div><div>Tell</div><div>Invite to party</div><div class="hover plates">Adventurer plate</div><div>Send friend request</div><hr>
  <div class="hover blocks">Block functions<em>›</em></div><div>Report</div><hr><div>Copy name</div><hr><div>Copy message</div>`;
const BLOCK_MENU = `<div>Add to blacklist</div><div>Add to mute list</div><div>Add to term filters</div>`;

const FC_TALK = [["20:12", "Dex Rowe: Sold out, at last!"], ["20:14", "Nia Vale: Home again. Who wants soup?"], ["20:15", "Bo Berg: Save me a bowl!"]];

function people(stage, tl) {
  tl.duration = 10800;
  tl.poster = 3700;
  const { lines } = chat(stage, BOX, { tabs: ["RP", "All", "FC"], active: "FC", channel: "FC" });
  lines.append(...FC_TALK.map(([time, text]) => line(time, text.replace(/^[^:]+/, '<span class="who">$&</span>'), "fc")));
  const nia = lines.children[1].querySelector(".who");

  const menu = el("div", "menu tight", PERSON_MENU), blocks = el("div", "menu tight", BLOCK_MENU);
  menu.style.cssText = "left: 68px; top: 106px";
  stage.append(menu, blocks);
  const entries = [menu.querySelector(".plates"), menu.querySelector(".blocks")];
  const [mx, my] = tl.spot(entries[1], 0, 1, 0);
  blocks.style.cssText = `left: ${mx + 3}px; top: ${my - 6}px; width: 146px`;
  menu.style.opacity = blocks.style.opacity = 0;

  const pointer = new Pointer(stage, tl), over = [0, 0];
  let at = pointer.click(pointer.move(tl.spot(nia, 0, .55), 500, 600));
  tl.show(menu, at, 150);
  over[0] = pointer.move(tl.spot(entries[0], 0, .5), at + 400, 450);
  at = pointer.click(over[0] + 350);
  tl.hide(menu, at + 40, 150);
  pointer.leave(at + 250);
  const pass = plate([36, 122, 324, 190]);
  stage.append(pass);
  pass.style.opacity = 0;
  tl.to(pass, at + 120, 520, { opacity: 0, transform: "perspective(900px) rotateY(-70deg) scale(.8)" }, { opacity: 1, transform: "perspective(900px) rotateY(0deg) scale(1)" });
  tl.to(pass, 5200, 300, { opacity: 1, transform: "none" }, { opacity: 0, transform: "scale(.92)" });

  at = pointer.click(pointer.move(tl.spot(nia, 0, .55), 5600, 600));
  tl.show(menu, at, 150);
  over[1] = pointer.move(tl.spot(entries[1], 0, .4), at + 350, 550);
  tl.to(blocks, over[1] + 80, 220, { opacity: 0, transform: "translateX(-12px)" }, { opacity: 1, transform: "none" });
  tl.each(time => {
    entries[0].style.setProperty("--on", smooth((time - over[0] + 120) / 120) * (time < 5000));
    entries[1].style.setProperty("--on", smooth((time - over[1] + 120) / 120));
  });
  pointer.leave(9700);
  tl.hide(menu, 9900, 220).hide(blocks, 9900, 220);
}

// --- Verborgene Namen ---------------------------------------------------------------

function hiddenNames(stage, tl) {
  tl.duration = 9800;
  tl.poster = 6500;
  const { lines, log, tabs, strip, icons } = chat(stage, BOX);
  const content = hidden => [
    line("20:14", JUG, "say", { hidden }),
    line("20:15", "@Cira Moss@: @Aria@, save me a seat! <waves>", "say", { hidden, mention: true }),
    line("20:16", '@Aria Wind@ pulls out a chair. "Come on, @Cira@, sit with us. @Bo@ is paying tonight."', "em", { hidden }),
  ];
  lines.append(...content(false));
  const masked = el("div", "lines");
  masked.append(...content(true));
  masked.style.opacity = 0;
  log.append(masked);
  const badge = el("div", "icon", icon("mask"));
  badge.append(el("div", "lit", icon("mask")));
  strip.insertBefore(badge, icons.binoculars);
  badge.style.opacity = 0;

  const menu = el("div", "menu", `<div>Edit tab “RP”</div><div>New tab</div><hr><div>Chat range …</div>
    <div class="hover">Hide names (screenshot)</div><div>Clear chat</div><div>Close window</div>`);
  menu.style.cssText = "left: 52px; top: 112px; opacity: 0";
  stage.append(menu);
  const entry = menu.querySelector(".hover");

  const pointer = new Pointer(stage, tl);
  let at = pointer.click(pointer.move(tl.spot(tabs.RP, 0, .7, .7), 500));
  tl.show(menu, at, 150);
  const over = pointer.move(tl.spot(entry, 1500, .45), at + 450, 500);
  at = pointer.click(over + 350);
  pointer.leave(at + 350);
  tl.each(time => entry.style.setProperty("--on", smooth((time - over + 120) / 120)));
  tl.hide(menu, at + 60, 150).show(badge, at + 60, 250);
  tl.hide(lines, at + 60, 260).show(masked, at + 60, 260);
  for (const name of masked.querySelectorAll(".swapped"))
    tl.to(name, at + 60, 1500, { backgroundColor: "rgba(140, 104, 245, 1)", boxShadow: "0 0 0 1.5px rgba(140, 104, 245, 1)" },
      { backgroundColor: "rgba(140, 104, 245, .35)", boxShadow: "0 0 0 1.5px rgba(140, 104, 245, .35)" }, "ease-out");

  // Und jetzt das Foto.
  const corner = "position:absolute;width:26px;height:26px;border:solid #fff;";
  const finder = place(el("div", "", `<i style="${corner}left:0;top:0;border-width:3px 0 0 3px"></i><i style="${corner}right:0;top:0;border-width:3px 3px 0 0"></i>
    <i style="${corner}left:0;bottom:0;border-width:0 0 3px 3px"></i><i style="${corner}right:0;bottom:0;border-width:0 3px 3px 0"></i>`), 8, 78, 380, 310);
  const flash = place(el("div"), 0, 0, 396, 396);
  finder.style.position = flash.style.position = "absolute";
  flash.style.background = "#fff";
  finder.style.opacity = flash.style.opacity = 0;
  stage.append(finder, flash);
  tl.to(finder, at + 1500, 400, { opacity: 0, transform: "scale(1.08)" }, { opacity: 1, transform: "none" });
  tl.to(flash, at + 2300, 60, { opacity: 0 }, { opacity: .9 }).to(flash, at + 2360, 420, { opacity: .9 }, { opacity: 0 }, "ease-out");
  tl.hide(finder, at + 2900, 300);

  tl.hide(masked, 9200, 260).show(lines, 9200, 260).hide(badge, 9200, 260);
}

// --- Aussehen -----------------------------------------------------------------------

function look(stage, tl) {
  tl.duration = 9000;
  tl.poster = 0;
  const [left, top, width] = BOX, tall = 286, side = 396;
  const back = el("div", "stage"), front = el("div", "stage"), game = el("div", "stage");
  stage.append(back, front, game);
  // Ein Ausschnitt, in dem der Mond rechts neben der Überschrift steht.
  scenery(back, side + 26, 300);
  back.firstChild.firstChild.setAttribute("viewBox", `390 26 396 ${side}`);
  for (const node of back.querySelectorAll(".sparkle")) node.remove();
  const veil = el("div", "stage");
  veil.style.background = "linear-gradient(rgba(16, 14, 26, .55), rgba(16, 14, 26, .15) 30%, transparent)";
  back.append(veil);

  const content = () => [
    line("20:15", FISH, "shout"),
    line("20:16", "@Cira Moss@: Aria, save me a seat! <waves>", "say", { mention: true }),
    line("20:16", "Cira Moss &gt;&gt; Psst. Is that the captain?", "tellc"),
    line("20:17", MUGS, "em"),
  ];
  chat(front, [left, top, width, tall]).lines.append(...content());
  gameChat(game, [left, top, width, tall]).lines.append(...content());

  const wipe = el("div", "wipe");
  const names = [["Night blue", "left: 26px"], ["Game look", "right: 26px"]].map(([name, at]) => {
    const pill = el("div", "pill", name);
    pill.style.cssText = `${at}; top: ${top + 56}px; z-index: 6`;
    return pill;
  });
  stage.append(wipe, ...names);
  tl.each(time => {
    const x = 198 + 186 * smooth((time - 900) / 1300) - 372 * smooth((time - 3700) / 1700) + 186 * smooth((time - 7000) / 1300);
    front.style.clipPath = `inset(0 ${side - x}px 0 0)`;
    game.style.clipPath = `inset(0 0 0 ${x}px)`;
    wipe.style.left = `${x}px`;
    names[0].style.opacity = smooth((x - 110) / 60);
    names[1].style.opacity = smooth((286 - x) / 60);
  });
}

/** Das Chatfenster im Look des Spiels. */
function gameChat(stage, box, tabs = ["RP", "All", "Party"]) {
  const frame = place(el("div", "game window"), ...box), log = el("div", "log"), lines = el("div", "lines");
  frame.style.cssText += "; background: none; border: 0; box-shadow: none; display: block";
  log.append(lines);
  frame.append(el("div", "shade"), log, el("div", "thumb"), el("div", "channelname", "Say"), el("div", "field", "Write a message ..."),
    el("div", "strip", `<div class="metal">${tabs.map((name, i) => `<span class="tabname ${i ? "" : "open"}">${name}</span>`).join("")}</div>
    <div class="round">${icon("binoculars")}</div><div class="round">${icon("gear")}</div>`));
  stage.append(frame);
  return { frame, lines };
}

// --- Knöpfe -------------------------------------------------------------------------

function button(symbol, label, extra = "") {
  return (stage, tl) => stage.append(el("div", `button ${extra}`, `${icon(symbol)}<span>${label}</span>`));
}

// --- Start --------------------------------------------------------------------------

window.setup = async name => {
  await Promise.all([400, 500, 600].map(weight => document.fonts.load(`${weight} 15px UI`)));
  await Promise.all([document.fonts.load("700 23px Title"), document.fonts.load("italic 400 23px Title")]);
  const { size, build, tint = "#e67833", title, text } = CARDS[name];
  const image = el("div"), isButton = name.startsWith("button-");
  image.id = "image";
  Object.assign(image.style, { width: `${size[0]}px`, height: `${size[1]}px`, padding: isButton ? "0" : "6px" });
  const card = el("div", isButton ? "" : `card ${size[0] === FULL ? "big" : ""}`);
  card.style.cssText = `--tint: ${tint}; height: 100%`;
  const stage = el("div", isButton ? "" : "stage");
  stage.style.height = "100%";
  card.append(stage);
  image.append(card);
  document.body.append(image);
  const tl = new Timeline();
  build(stage, tl);
  if (title) card.append(el("div", "head", `<h2>${title}</h2><p>${text}</p>`));
  await Promise.all([...document.images].map(picture => picture.decode()));
  tl.seek(tl.poster);
  window.seek = time => tl.seek(time);
  return { size, duration: tl.duration, poster: tl.poster };
};

// Im Browser ansehen: ?card=write&play
const query = new URLSearchParams(location.search);
if (query.has("card")) {
  setup(query.get("card")).then(({ duration, poster }) => {
    if (!query.has("play")) return;
    const start = performance.now();
    const frame = now => { seek((poster + now - start) % duration); requestAnimationFrame(frame); };
    requestAnimationFrame(frame);
  });
}
