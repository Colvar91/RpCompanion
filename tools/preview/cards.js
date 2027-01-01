// Die Bilder der README. Jede Funktion baut eine Kachel und ihre Zeitleiste; gezeigt werden
// erfundene Figuren. Texte und Aufbau folgen dem Plugin.
//
// Die Kacheln sind flach und ruhig: ein einziger Rahmen, der Chat steht direkt darauf, und jede
// zeigt genau eine Sache. Rechts neben der Überschrift ist Platz für eine kleine Anzeige ("aside").

const TILE = [408, 248], WIDE = [820, 248];

const CARDS = {
  hero: { size: [820, 212], build: hero },
  write: { size: WIDE, build: write, title: "Write freely", text: "Coloured as you type. Up to 10,000 characters, sent with a single press of Enter." },
  tells: { size: TILE, build: tells, title: "Never miss your name", text: "Mentions light up, and every tell gets its own tab." },
  messenger: { size: TILE, build: messenger, title: "Tells like a messenger", text: "If you like, each conversation in its own window." },
  snooper: { size: TILE, build: snooper, title: "The snooper", text: "A window for what your target says and does." },
  range: { size: TILE, build: range, title: "Within earshot", text: "Only see chat from nearby, 2 to 50 yalms." },
  people: { size: TILE, build: people, title: "Right-click a name", text: "Plate, block and report. Even from afar." },
  names: { size: TILE, build: hiddenNames, title: "Ready for screenshots", text: "One click gives everyone a stand-in name." },
  look: { size: TILE, build: look, title: "Feels like home", text: "Our night blue, or just like the game’s chat." },
  "button-install": { size: [150, 40], build: button("install", "Install", "main") },
  "button-discord": { size: [150, 40], build: button("discord", "Discord") },
  "button-kofi": { size: [150, 40], build: button("kofi", "Ko-fi") },
};

const FISH = "@Dex Rowe@: Fresh fish! Best prices in town!";
const JUG = "@Bo Berg@: Coming right up! *grabs the jug*";
const MUGS = '@Bo Berg@ slides two mugs across the counter. "On the house."';

// --- Landschaft -----------------------------------------------------------------

/** Nacht über den Hügeln, der Mond bei "moon" und die Taverne mit der Mitte bei "at"; ohne Zeitleiste steht alles still. */
function scenery(stage, height, at, [mx, my], tl = null) {
  const noise = (index, channel) => {
    const value = Math.sin(index * 12.9898 + channel * 78.233) * 43758.547;
    return value - Math.floor(value);
  };
  const ground = height - 46;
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
      <mask id="crescent"><rect width="808" height="${height}" fill="#fff"/><circle cx="${mx + 11}" cy="${my - 6}" r="23" fill="#000"/></mask>
    </defs>
    <rect width="808" height="${height}" fill="url(#sky)"/>
    ${stars}${sparkle(mx + 74, my - 14, 9)}${sparkle(455, 30, 7)}${sparkle(mx + 196, my - 4, 6)}
    <circle cx="${mx}" cy="${my}" r="76" fill="url(#halo)"/>
    <circle cx="${mx}" cy="${my}" r="25" fill="#ffeecb" mask="url(#crescent)"/>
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

  // Alles läuft ganzzahlig oft je Schleife, damit sie nahtlos ist. Es ändert sich langsam und
  // rückt nur alle 150 ms weiter, das sieht gleich aus und hält die Datei klein.
  tl.each(time => {
    const calm = Math.floor(time / 150) * 150 / tl.duration;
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
      const life = (calm * (1 + i % 2) + noise(i, 10)) % 1;
      ember.setAttribute("cx", (at - 100 + 200 * noise(i, 11) + 6 * Math.sin(life * 9 + i)).toFixed(1));
      ember.setAttribute("cy", (ground + 24 - 90 * life).toFixed(1));
      ember.setAttribute("opacity", (0.85 * Math.sin(Math.PI * life)).toFixed(2));
    });
  });
}

// --- Kopf -----------------------------------------------------------------------

function hero(stage, tl) {
  tl.duration = 9000;
  stage.classList.add("hero");
  scenery(stage, 200, 688, [574, 52], tl);
  const emblem = el("img", "emblem");
  emblem.src = window.EMBLEM ?? "../../RpCompanion/images/emblem.png";
  stage.append(emblem, el("h1", "", "RP Companion"), el("h3", "", "Your story, your voice"));
}

// --- Bausteine --------------------------------------------------------------------

/** Nur der Verlauf, direkt auf der Kachel. */
function history(stage, ...lines) {
  const box = stage.appendChild(el("div", "history")).appendChild(el("div", "lines"));
  box.append(...lines);
  return box;
}

/** Ein Symbol neben der Überschrift, das aufleuchten kann. */
function signal(aside, name) {
  const node = aside.appendChild(el("div", "icon", icon(name)));
  node.lit = node.appendChild(el("div", "lit", icon(name)));
  node.lit.style.opacity = 0;
  return node;
}

/** Bevor die Schleife neu beginnt, verschwinden neue Nachrichten wieder. */
function rewind(tl, lines, added, at) {
  tl.hide(lines, at, 250);
  for (const node of added) tl.to(node, at + 300, 1, {}, { height: "0px" });
  tl.show(lines, at + 350, 300);
}

// --- Schreiben --------------------------------------------------------------------

const POST = 'raises the mug and looks around the crowded room. "To old friends, and to the ones we have yet to meet!" '
  + 'Then she turns towards the door and pulls out a chair. "Come on, Cira, sit with us. There is still room right by the fire, '
  + 'and Bo is paying tonight." She laughs softly, sets the mug down and brushes the snow from her sleeves. "You should have '
  + 'seen the pass this morning. Not a soul on the road, only the wind and my stubborn old mule." Her voice drops to a whisper. '
  + '"Now, tell me everything."';

// Wo der zweite Teil beginnt, je nach Länge des Textes; so entscheidet MessageSplitter bei diesem Text.
const cutAt = length => length >= 286 ? 255 : length >= 256 ? 189 : 0;

function write(stage, tl, aside) {
  tl.duration = 12400;
  tl.poster = 5700;
  const lines = history(stage, line("20:15", '@Cira Moss@ pushes the door open and shakes off the snow. "Is there still a seat?"', "em"));

  // Der Text im Verlauf: Der zweite Teil hängt sich an den ersten.
  const block = lines.appendChild(line("20:16", "Aria Wind " + POST.slice(0, cutAt(POST.length)), "em"));
  const firstHeight = block.offsetHeight;
  const second = el("span", "", colour(POST.slice(cutAt(POST.length)), true));
  block.querySelector("p").append(second);
  const fullHeight = block.offsetHeight;
  block.style.height = block.style.opacity = second.style.opacity = lines.style.opacity = 0;
  const px = value => ({ height: `${value}px` });
  tl.show(lines, 6900, 300);
  tl.to(block, 7150, 420, px(0), px(firstHeight)).show(block, 7210, 360);
  tl.to(block, 8250, 420, px(firstHeight), px(fullHeight)).show(second, 8350, 420);
  tl.hide(lines, 11900, 350);

  const draft = el("div", "draft"), text = el("div"), key = el("div", "key", "Enter ↵");
  draft.append(text, key);
  stage.append(draft);
  draft.style.opacity = key.style.opacity = 0;
  const there = { opacity: 1, transform: "none" };
  tl.show(draft, 50, 300);
  tl.show(key, 5300, 300).to(key, 6450, 110, there, { opacity: 1, transform: "translateY(2px) scale(.95)" });
  tl.to(draft, 6600, 280, there, { opacity: 0, transform: "translateY(-10px)" });

  tl.each(time => {
    const length = clamp(Math.floor((time - 450) / 10), 0, POST.length), cut = cutAt(length);
    text.innerHTML = colour(POST.slice(0, length), true, cut) + '<i class="caret"></i>';
    aside.textContent = time < 6700 ? `${length} / 10,000${cut ? "  ·  2 messages" : ""}` : time < 12000 ? "2 messages, one post" : "";
    aside.style.color = cut || time > 6700 ? "var(--gold)" : "";
    aside.style.opacity = time < 6700 ? 1 : smooth((time - 8400) / 300) * (1 - smooth((time - 11600) / 300));
  });
}

// --- Ansprache und Flüstern ---------------------------------------------------------

function tells(stage, tl) {
  tl.duration = 10400;
  tl.poster = 2700;
  const { lines, tabs, strip, push, log, input } = chat(stage, [8, 66, 380, 164], { icons: [] });
  input.remove();
  lines.append(line("20:13", FISH, "shout"), line("20:14", JUG));

  const mention = lines.appendChild(line("20:16", "@Cira Moss@: Aria, save me a seat! <waves>", "say", { mention: true }));
  arrive(tl, mention, 600);
  tl.to(mention.querySelector(".mark"), 800, 900, { backgroundColor: "rgba(232, 196, 120, .55)" }, { backgroundColor: "rgba(232, 196, 120, .16)" }, "ease-out");

  // Der Tab des Gesprächs schiebt sich hinter die eigenen.
  const whisper = el("div", "tab tell"), divider = el("div", "split");
  const face = el("i"), dot = el("div", "unread"), shut = el("div", "shut", icon("close"));
  whisper.append(face, el("b", "", "Cira"), dot, shut);
  strip.insertBefore(divider, push);
  strip.insertBefore(whisper, push);
  face.style.opacity = shut.style.opacity = whisper.style.opacity = divider.style.opacity = 0;
  tl.to(whisper, 2100, 350, { opacity: 0, transform: "translateX(-12px)" }, { opacity: 1, transform: "none" }).to(divider, 2100, 350, { opacity: 0 }, { opacity: .6 });

  const talk = log.appendChild(el("div", "lines"));
  talk.append(line("19:59", "&gt;&gt; Cira Moss: Packed. Hurry!", "tellc"), line("20:16", "Cira Moss &gt;&gt; Psst. Is that the captain?", "tellc"));
  const answers = [["20:17", "&gt;&gt; Cira Moss: It is. Act natural."], ["20:17", "Cira Moss &gt;&gt; Too late, they are waving!"]]
    .map(([time, said]) => talk.appendChild(line(time, said, "tellc")));
  arrive(tl, answers[0], 5900);
  arrive(tl, answers[1], 7200);
  talk.style.opacity = 0;

  const at = tap(stage, tl, tl.spot(whisper, 3000, .4), 4300);
  tl.hide(dot, at, 100).show(face, at, 150).show(shut, at, 150).hide(tabs.RP.face, at, 150).hide(tabs.RP.label, at, 150);
  tl.hide(lines, at, 160).show(talk, at + 120, 200);

  // Zurück zum Anfang.
  tl.hide(talk, 9700, 250).hide(whisper, 9700, 250).to(divider, 9700, 250, { opacity: .6 }, { opacity: 0 });
  tl.show(tabs.RP.face, 9800, 200).show(tabs.RP.label, 9800, 200);
  tl.to(mention, 9700, 1, {}, { height: "0px" });
  tl.show(lines, 9950, 300);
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

function messenger(stage, tl, aside) {
  tl.duration = 10400;
  tl.poster = 6400;
  const button = signal(aside, "comments"), count = badge(button);
  const lines = history(stage, line("20:13", "@Cira Moss@ hums a tune.", "em"), line("20:14", JUG), line("20:15", "@Dex Rowe@: Evening, everyone!"), line("20:15", FISH, "shout"));
  const talk = dialog(stage, [14, 68, 368, 156], "Cira Moss", "WHM 100 «Hearth»");
  talk.lines.append(line("20:16", "Cira: Psst. Is that the captain?", "tellc"));
  const reply = talk.lines.appendChild(line("20:17", "Aria: It is. Act natural.", "owntell"));
  const answer = talk.lines.appendChild(line("20:17", "Cira: Too late, they are waving!", "tellc"));

  // Das Fenster kommt aus dem Knopf und verschwindet zugeklappt wieder darin.
  const [bx, by] = tl.spot(button, 0), [x, y] = tl.spot(talk.window, 0);
  const inside = { opacity: 0, transform: `translate(${bx - x}px, ${by - y}px) scale(.08)` }, there = { opacity: 1, transform: "none" };
  talk.window.style.opacity = count.style.opacity = talk.fresh.style.opacity = 0;
  tl.to(count, 600, 260, { opacity: 0, transform: "scale(2)" }, there).show(button.lit, 600, 160).show(talk.fresh, 600, 1);
  tl.to(talk.window, 1000, 520, inside, there).hide(lines, 1000, 300);
  tl.hide(count, 2500, 200).hide(button.lit, 2500, 200).hide(talk.fresh, 2500, 260);

  const draft = "It is. Act natural.";
  tl.each(time => {
    const length = clamp(Math.floor((time - 2800) / 65), 0, draft.length);
    talk.field.innerHTML = time < 2600 || time > 4250 ? "To Cira ..." : `<span class="owntell">${draft.slice(0, length)}</span><i class="caret"></i>`;
  });
  arrive(tl, reply, 4300);
  arrive(tl, answer, 5600);
  const at = tap(stage, tl, tl.spot(talk.icons.minus, 0), 9000);
  tl.to(talk.window, at, 480, there, inside, INOUT).show(lines, at + 200, 350);
}

// --- Snooper ----------------------------------------------------------------------

function snooper(stage, tl, aside) {
  tl.duration = 10600;
  tl.poster = 6900;
  const button = signal(aside, "binoculars");
  const lines = history(stage, line("20:12", "@Dex Rowe@: Evening, everyone!"), line("20:13", "@Cira Moss@: What a night."), line("20:13", "@Nia Vale@ hums a tune.", "em"),
    line("20:14", JUG), line("20:15", FISH, "shout"));

  // Der Snooper legt sich über den Chat und kennt auch, was die Person vorher gesagt hat.
  const box = el("div", "snoop", `<div class="who">${icon("binoculars")}<b>Bo Berg</b><div class="push"></div>${icon("pin")}</div>`);
  const own = box.appendChild(el("div"));
  own.append(line("20:14", JUG));
  stage.append(box);
  box.style.opacity = 0;

  const at = tap(stage, tl, tl.spot(button, 0), 1000), closed = { opacity: 0, transform: "translateY(-10px)" }, open = { opacity: 1, transform: "none" };
  tl.show(button.lit, at, 150).to(box, at + 60, 400, closed, open).to(lines, at + 60, 400, { opacity: 1 }, { opacity: .5 });
  const room = (at, from, to) => tl.to(lines.parentNode, at, 400, { top: `${from}px` }, { top: `${to}px` });
  room(at + 60, 66, 132);

  const MUG = '@Bo Berg@ slides over two mugs. "Enjoy!"';
  const added = [["20:16", "@Cira Moss@: Is it always this loud in here?"], ["20:16", MUG, "em"], ["20:17", "@Dex Rowe@: Last crate, half price!", "shout"]]
    .map(said => lines.appendChild(line(...said)));
  const news = own.appendChild(line("20:16", MUG, "em"));
  const flash = el("div", "mark");
  news.firstChild.prepend(flash);
  flash.style.opacity = 0;
  arrive(tl, added[0], 2800);
  arrive(tl, added[1], 4400);
  arrive(tl, news, 4400);
  room(4400, 132, 158);
  tl.to(flash, 4500, 1800, { opacity: 1 }, { opacity: 0 }, "ease-in");
  arrive(tl, added[2], 6200);

  tl.hide(button.lit, 9600, 200).to(box, 9600, 300, open, closed);
  tl.to(news, 9950, 1, {}, { height: "0px" });
  room(9950, 158, 66);
  rewind(tl, lines, added, 9650);
}

// --- Reichweite -------------------------------------------------------------------

function range(stage, tl, aside) {
  tl.duration = 8800;
  tl.poster = 4000;
  const SCALE = 5.1, FLAT = .46, MIDDLE = [112, 154];
  const circle = el("div", "", `<svg width="220" height="230" style="position:absolute;left:0;top:0;overflow:visible"><ellipse cx="${MIDDLE[0]}" cy="${MIDDLE[1]}"
    fill="rgba(232,196,120,.07)" stroke="rgb(232,196,120)" stroke-width="1.5"/></svg>`);
  const ellipse = circle.querySelector("ellipse");
  stage.append(circle);

  // Wer wo steht (in Yalm), was er sagt und in welcher Farbe.
  const crowd = [
    ["Dex", -14.5, -6, "#4f7480", "@Dex Rowe@: Fresh fish!", "shout"],
    ["Cira", 6.5, -5, "#6f6a94", "@Cira Moss@: *leans in*"],
    ["Nia", 15, 5, "#7c5a72", "@Nia Vale@: Dungeon run?"],
    ["Bo", -6, 5, "#a8683e", "@Bo Berg@: Now it is quiet."],
  ];
  const figures = [...crowd, ["You", 0, 0, "#e08a4a"]].sort((a, b) => a[2] - b[2]).map(([name, x, y, tint]) =>
    Object.assign(person(stage, name, MIDDLE[0] + x * SCALE, MIDDLE[1] + 10 + y * SCALE * FLAT, tint, .74), { far: Math.hypot(x, y) }));

  // Es wird von 18 auf 9 Yalm enger und wieder weiter.
  const radius = time => 18 - 9 * (smooth((time - 1000) / 1500) - smooth((time - 6600) / 1300));
  const lines = history(stage);
  lines.parentNode.classList.add("half");
  for (const [, x, y, , said, kind] of crowd) {
    const node = lines.appendChild(line("", said, kind)), far = Math.hypot(x, y);
    if (far < 9) continue;
    let out = 0, back = 0;
    for (let time = 0; time < tl.duration; time += 10) {
      if (!out && radius(time) < far) out = time;
      if (out && !back && time > 5000 && radius(time) >= far) back = time;
    }
    const height = node.firstChild.offsetHeight;
    leave(tl, node, out, 420);
    tl.to(node, back, 300, { height: "0px" }, { height: `${height}px` }).show(node, back + 60, 260);
  }

  tl.each(time => {
    const yalms = radius(time);
    ellipse.setAttribute("rx", (yalms * SCALE).toFixed(1));
    ellipse.setAttribute("ry", (yalms * SCALE * FLAT).toFixed(1));
    aside.textContent = `${Math.round(yalms)} yalms`;
    for (const figure of figures) figure.style.opacity = 1 - .7 * smooth((figure.far - yalms) / 1.5 + .5);
  });
  aside.style.color = "var(--gold)";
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
  tl.duration = 10000;
  tl.poster = 3600;
  const lines = history(stage, ...FC_TALK.map(([time, text]) => line(time, text.replace(/^[^:]+/, '<span class="who">$&</span>'), "fc")));
  const nia = tl.spot(lines.children[1].querySelector(".who"), 0);

  // Ein Ausschnitt aus dem Menü, das ganze wäre höher als die Kachel.
  const menu = el("div", "menu tight", `<div>Tell</div><div class="hover plates">Adventurer plate</div><div class="hover blocks">Block functions<em>›</em></div><div>Report</div>`);
  const blocks = el("div", "menu tight", BLOCK_MENU), pass = plate([98, 76, 246, 140]);
  menu.style.cssText = "left: 64px; top: 76px";
  stage.append(menu, blocks, pass);
  const entries = [menu.querySelector(".plates"), menu.querySelector(".blocks")];
  const [mx, my] = tl.spot(entries[1], 0, 1, 0);
  blocks.style.cssText = `left: ${mx + 8}px; top: ${my - 6}px; width: 146px`;
  menu.style.opacity = blocks.style.opacity = pass.style.opacity = 0;

  const hidden = { opacity: 0, transform: "translateX(-10px)" }, there = { opacity: 1, transform: "none" };
  tl.show(menu, tap(stage, tl, nia, 700), 200);
  const at = tap(stage, tl, tl.spot(entries[0], 0), 2200);
  tl.hide(menu, at, 200).to(pass, at + 100, 420, hidden, there).hide(pass, 5000, 250)
    .to(lines, at, 300, { opacity: 1 }, { opacity: .25 }).to(lines, 5000, 250, { opacity: .25 }, { opacity: 1 });
  tl.show(menu, tap(stage, tl, nia, 5400), 200).to(blocks, 6600, 250, hidden, there);
  tl.hide(menu, 9200, 250).hide(blocks, 9200, 250);
  tl.each(time => {
    entries[0].style.setProperty("--on", smooth((time - 1700) / 150) - smooth((time - 5100) / 150));
    entries[1].style.setProperty("--on", smooth((time - 6350) / 150));
  });
}

// --- Verborgene Namen ---------------------------------------------------------------

function hiddenNames(stage, tl, aside) {
  tl.duration = 8600;
  tl.poster = 4200;
  const button = signal(aside, "mask");
  const [lines, masked] = [false, true].map(hidden => history(stage,
    line("20:14", JUG, "say", { hidden }),
    line("20:15", "@Cira Moss@: @Aria@, save me a seat!", "say", { hidden }),
    line("20:16", '@Aria Wind@ pulls out a chair. "Come on, @Cira@, sit with us. @Bo@ is paying tonight."', "em", { hidden })));
  masked.style.opacity = 0;
  for (const list of [lines, masked]) list.style.justifyContent = "center";

  const at = tap(stage, tl, tl.spot(button, 0), 1200);
  tl.show(button.lit, at, 200).hide(lines, at, 220).show(masked, at + 120, 260);
  for (const name of masked.querySelectorAll(".swapped"))
    tl.to(name, at + 120, 1400, { backgroundColor: "rgba(140, 104, 245, .75)" }, { backgroundColor: "rgba(140, 104, 245, .28)" }, "ease-out");
  tl.hide(button.lit, 7400, 200).hide(masked, 7400, 220).show(lines, 7520, 260);
}

// --- Aussehen -----------------------------------------------------------------------

function look(stage, tl, aside) {
  tl.duration = 9600;
  const wide = 396, tall = 170, view = stage.appendChild(el("div", "view"));
  const [back, front, game] = ["", "front", ""].map(name => view.appendChild(el("div", `stage ${name}`)));
  // Ein Ausschnitt der Landschaft, sie scheint durch den Chat im Stil des Spiels.
  scenery(back, 220, -200, [-200, 0]);
  back.querySelector("svg").setAttribute("viewBox", `60 50 ${wide} ${tall}`);

  const content = () => [line("20:15", FISH, "shout"), line("20:16", "@Cira Moss@: Aria, save me a seat!"), line("20:16", "Cira Moss &gt;&gt; Is that the captain?", "tellc")];
  chat(front, [8, 0, 380, tall - 4]).lines.append(...content());
  gameChat(game, [14, 2, 368, tall - 14]).lines.append(...content());

  const wipe = view.appendChild(el("div", "wipe"));
  const names = ["Night blue", "Game look"].map(name => aside.appendChild(el("span", "", name)));
  tl.each(time => {
    const x = wide / 2 * (1 + smooth((time - 1200) / 1300) - 2 * smooth((time - 4000) / 1800) + smooth((time - 7800) / 1300));
    front.style.clipPath = `inset(0 ${wide - x}px 0 0)`;
    game.style.clipPath = `inset(0 0 0 ${x}px)`;
    wipe.style.left = `${x}px`;
    wipe.style.opacity = smooth(Math.min(x, wide - x) / 12);
    names[0].style.opacity = .35 + .65 * smooth((x - 150) / 60);
    names[1].style.opacity = .35 + .65 * smooth((246 - x) / 60);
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
  const { size, build, title, text } = CARDS[name];
  const image = el("div"), isButton = name.startsWith("button-");
  image.id = "image";
  Object.assign(image.style, { width: `${size[0]}px`, height: `${size[1]}px`, padding: isButton ? "0" : "6px" });
  const card = el("div", isButton ? "" : `card ${size === WIDE ? "wide" : ""}`);
  card.style.height = "100%";
  const stage = el("div", isButton ? "" : "stage"), aside = el("div", "aside");
  stage.style.height = "100%";
  card.append(stage);
  if (title) card.append(el("div", "head", `<h2>${title}</h2><p>${text}</p>`), aside);
  image.append(card);
  document.body.append(image);
  const tl = new Timeline();
  build(stage, tl, aside);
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
