// Das Vorstellungsvideo für TikTok (hochkant) und X (quer). Jede Funktion baut eine Szene;
// Zeiten sind Millisekunden ab ihrem Beginn. Fenster, Texte und Figuren sind dieselben wie in
// den README-Bildern (../preview). 120 Schläge je Minute: Alle 500 ms fällt ein Schlag der Musik.
// Durch das Video führt die Viera (presenter.js); was sie sagt, steht in narration.js, und die
// Szenen richten sich mit said() nach ihren Worten.
//
// Was klingen soll, meldet eine Szene mit cue(); tools/make_soundtrack.py macht daraus den Ton.

(() => {

const FORMATS = {
  tiktok: {
    size: [1080, 1920], ground: 1560, spacing: 1500, props: 0,
    // Oben und unten liegen auf TikTok die Bedienelemente, dort steht nichts Wichtiges.
    title: [66, 172, 960], big: 85, small: 45, underline: 430,
    rig: [60, 352], ui: [400, 344], scale: 2.4,
    // Unter dem Fenster steht die Viera, neben ihrem Mund die Sprechblase.
    presenter: { box: [0, 900, 1080, 1020], x: 262, floor: 2060, scale: .86 }, speech: [508, 1330, 462],
  },
  x: {
    size: [1920, 1080], ground: 948, spacing: 2300, props: -545,
    title: [104, 318, 660], big: 90, small: 39, underline: 380,
    rig: [830, 150], ui: [430, 334], scale: 2.32,
  },
};

// Szene, Länge und wann sie darin zu sprechen beginnt.
const PLAN = [["hook", 4000, 150], ["logo", 6000, 300], ["write", 6000, 150], ["tells", 6000, 350], ["messenger", 4000, 100], ["snooper", 6000, 250],
  ["range", 4000, 250], ["names", 6000, 350], ["look", 4000, 250], ["end", 6000, 700]];

// --- Bewegung ---------------------------------------------------------------------

const EXPO = "cubic-bezier(.16, 1, .3, 1)";
const part = (time, at, duration) => clamp((time - at) / duration, 0, 1);
const outExpo = t => t >= 1 ? 1 : 1 - 2 ** (-10 * t);
const inCubic = t => t * t * t;
const inOut = t => t < .5 ? 4 * t * t * t : 1 - (-2 * t + 2) ** 3 / 2;
/** Schwingt kurz über das Ziel hinaus. */
const spring = t => t <= 0 ? 0 : t >= 1 ? 1 : 1 - Math.exp(-6.2 * t) * Math.cos(11 * t);
const SPRING = `linear(${Array.from({ length: 41 }, (_, i) => spring(i / 40).toFixed(4)).join(", ")})`;
/** Ein Wert, der nacheinander neue Ziele ansteuert: [ab wann, wie lange, wohin]. */
const track = (time, value, steps) => steps.reduce((now, [at, duration, to]) => lerp(now, to, inOut(part(time, at, duration))), value);

const px = value => `${value.toFixed(2)}px`;

/** Wo ein Element in seinem Vorfahren steht, ohne Rücksicht auf Verschiebungen und Vergrößerung. */
function within(node, ancestor, x = .5, y = .5) {
  let left = node.offsetWidth * x, top = node.offsetHeight * y;
  for (; node && node !== ancestor; node = node.offsetParent) { left += node.offsetLeft; top += node.offsetTop; }
  return [left, top];
}

// --- Das Zeichen des Plugins (wie emblem() in ../make_images.py, hier beweglich) ------

const FEATHER = `<path d="M42 80Q46 25 93 7Q92 55 50 68Z" fill="#faf4e8" stroke="#1e1828" stroke-width="3.4" stroke-linejoin="round" paint-order="stroke"/>
  <path d="M42 80Q64 45 88 14" fill="none" stroke="#96704e" stroke-width="1.4"/>
  <path d="M65 47L56 42M75 32L67 27M70 41L84 40" stroke="#bea07d" stroke-width="1"/>
  <path d="M42 80L37 88" stroke="#e9c478" stroke-width="2.2" stroke-linecap="round"/>`;
const NIB = [37, 88];

const svg = (markup, size, box = "0 0 100 100", classes = "") => {
  const node = el("div", "", `<svg class="${classes}" width="${size}" height="${size}" viewBox="${box}" style="overflow:visible;display:block">${markup}</svg>`);
  return node.firstChild;
};

const BUBBLE = `<defs><linearGradient id="ink" x1="0" y1="0" x2="0" y2="100" gradientUnits="userSpaceOnUse"><stop stop-color="#ffaa56"/><stop offset="1" stop-color="#e06028"/></linearGradient></defs>
  <path fill="url(#ink)" d="M27 17H65A17 17 0 0 1 82 34V54A17 17 0 0 1 65 71H41L15 89L22 70A17 17 0 0 1 10 54V34A17 17 0 0 1 27 17Z"/>`;
const LINES = [[35.2, 50], [46.2, 42], [57.2, 34]];

/** Das Zeichen als bewegliche Teile; draw(time) lässt die Feder die Zeilen schreiben. */
function emblem(size, id) {
  const node = svg(`${BUBBLE.replaceAll("ink", `ink-${id}`)}
    ${LINES.map(([y, end]) => `<path class="row" d="M22.2 ${y}H${end - 2.2}" stroke="#a84a22" stroke-width="4.5" stroke-linecap="round" pathLength="1" stroke-dasharray="1 2" stroke-dashoffset="1"/>`).join("")}
    <g class="feather">${FEATHER}</g>
    <path class="star" fill="#e9c478" d="M16 3.5L17.6 9.5 23.5 11 17.6 12.6 16 18.5 14.4 12.6 8.5 11 14.4 9.5z"/>`, size, "0 0 100 100", "mark");
  const rows = [...node.querySelectorAll(".row")], feather = node.querySelector(".feather"), star = node.querySelector(".star");
  const write = (time, at) => {
    // Erst die drei Zeilen, dann fällt die Feder an ihren Platz.
    const step = 170;
    let [x, y] = [150, -60], turn = 30;
    const come = outExpo(part(time, at, 420));
    [x, y] = [lerp(x, 20, come), lerp(y, LINES[0][0], come)];
    LINES.forEach(([row, end], i) => {
      const done = inOut(part(time, at + 380 + i * step, step - 30));
      rows[i].style.strokeDashoffset = 1 - done;
      if (time < at + 380 + i * step) return;
      const next = LINES[i + 1], back = next ? inOut(part(time, at + 380 + (i + 1) * step - 40, 40)) : 0;
      x = lerp(lerp(20, end, done), 20, back);
      y = lerp(row, next?.[0] ?? row, back) + Math.sin(time / 16) * .8 * (done < 1);
    });
    const rest = spring(part(time, at + 380 + 3 * step, 520));
    [x, y] = [lerp(x, NIB[0], rest), lerp(y, NIB[1], rest)];
    turn = lerp(30 * (1 - come) + 6 * Math.sin(time / 45) * (1 - rest), 0, rest);
    feather.setAttribute("transform", `translate(${(x - NIB[0]).toFixed(2)} ${(y - NIB[1]).toFixed(2)}) rotate(${turn.toFixed(2)} ${NIB[0]} ${NIB[1]})`);
    feather.style.opacity = part(time, at, 80);
    const shine = spring(part(time, at + 1000, 500)) * (1 + .14 * Math.sin(time / 260));
    star.setAttribute("transform", `translate(16 11) scale(${shine.toFixed(3)}) rotate(${(8 * Math.sin(time / 500)).toFixed(2)}) translate(-16 -11)`);
  };
  return Object.assign(node, { write });
}

// --- Film und Szenen ----------------------------------------------------------------

class Scene {
  constructor(movie, name, start, end) {
    Object.assign(this, { movie, name, start, end, length: end - start, L: movie.L });
    this.root = el("div", `scene ${name}`);
    movie.stage.append(this.root);
  }

  // Dieselben Aufrufe wie bei Timeline, damit die Bauteile aus engine.js hier genauso laufen.
  to(node, at, duration, from, to, easing) { this.movie.tl.to(node, this.start + at, duration, from, to, easing); return this; }
  show(node, at, duration = 250) { return this.to(node, at, duration, { opacity: 0 }, { opacity: 1 }, "linear"); }
  hide(node, at, duration = 250) { return this.to(node, at, duration, { opacity: 1 }, { opacity: 0 }, "linear"); }
  each(hook) {
    this.movie.tl.each(time => { if (time >= this.start - 700 && time <= this.end + 500) hook(time - this.start); });
    return this;
  }

  /** Wie to, aber das Element steht vorher schon auf "from". */
  enter(node, at, duration, from, to, easing = EXPO) {
    Object.assign(node.style, from);
    return this.to(node, at, duration, from, to, easing);
  }

  cue(sound, at, value = 1) { this.movie.cues.push([sound, this.start + at, value]); return this; }
  burst(at, x, y, options = {}) { this.movie.bursts.push({ at: this.start + at, x, y, ...options }); return this; }
  wave(at, x, y, radius, colour = "#e8c478") { this.movie.waves.push({ at: this.start + at, x, y, radius, colour }); return this; }
  flash(at, strength, duration = 380) { this.movie.flashes.push([this.start + at, strength, duration]); return this; }

  /** Wann sie dieses Wort ausspricht. */
  said(word) {
    const found = NARRATION[this.name].words.find(([entry]) => entry.replace(/[^\w']/g, "") === word);
    if (!found) throw new Error(`${this.name}: "${word}" sagt sie nicht`);
    return this.speaks + found[1];
  }
  /** Haltung der Viera, siehe Presenter.act(). */
  act(at, duration, goals) { this.movie.presenter?.act(this.start + at, duration, goals); return this; }
}

/** Überschrift: Die Wörter steigen auf, die Feder zieht den Strich darunter. */
function title(scene, heading, text, at = 60) {
  const { L } = scene, [left, top, width] = L.title;
  const box = el("div", "title", `<h2>${heading.split(" ").map(word => `<span><b>${word}</b></span>`).join(" ")}</h2>
    <svg class="stroke" width="${L.underline}" height="26"><path d="M3 13C${L.underline * .3} 3 ${L.underline * .62} 22 ${L.underline - 4} 9" fill="none" stroke="#e8c478" stroke-width="6" stroke-linecap="round"/></svg>
    ${L.presenter ? "" : `<p>${text}</p>`}`);   // mit Sprecherin erklärt sie es selbst
  Object.assign(box.style, { left: px(left), top: px(top), width: px(width) });
  scene.root.append(box);
  box.querySelectorAll("b").forEach((word, i) => scene.enter(word, at + i * 80, 720, { transform: "translateY(118%) rotate(5deg)" }, { transform: "none" }));
  const explanation = box.querySelector("p");
  if (explanation) scene.enter(explanation, at + 420, 600, { opacity: 0, transform: "translateY(26px)" }, { opacity: 1, transform: "none" });

  const stroke = box.querySelector("path"), length = stroke.getTotalLength();
  const [sx, sy] = [left, top + box.querySelector("h2").offsetHeight + parseFloat(getComputedStyle(box.querySelector(".stroke")).marginTop)];
  const size = L.big * 1.9, quill = svg(FEATHER, size, "0 0 100 100", "quill");
  scene.root.append(quill);
  stroke.style.strokeDasharray = `${length} ${length}`;
  const from = at + 330, pace = 430;
  scene.each(time => {
    const drawn = inOut(part(time, from, pace));
    stroke.style.strokeDashoffset = length * (1 - drawn);
    stroke.style.opacity = drawn > 0 ? 1 : 0;
    const point = stroke.getPointAtLength(length * drawn);
    const come = 1 - outExpo(part(time, from - 330, 330)), go = inCubic(part(time, from + pace, 420));
    const x = sx + point.x + 420 * come + 520 * go, y = sy + point.y - 260 * come - 420 * go + 4 * Math.sin(time / 22) * (drawn > 0 && drawn < 1);
    quill.style.transform = `translate(${px(x - NIB[0] * size / 100)}, ${px(y - NIB[1] * size / 100)}) rotate(${(24 * come + 5 * Math.sin(time / 60) - 26 * go).toFixed(2)}deg)`;
    quill.style.transformOrigin = `${NIB[0]}% ${NIB[1]}%`;
    quill.style.opacity = clamp(3 * (1 - come), 0, 1) * (1 - go);
  });
  scene.cue("quill", from, pace);
  scene.to(box, scene.length - 330, 330, { opacity: 1, transform: "none" }, { opacity: 0, transform: "translateX(-90px)" }, "cubic-bezier(.6, 0, .9, .4)");
  return box;
}

/** Ein Fenster, das im Raum schwebt. come: right, up, zoom; go: left, up, zoom, drop, stay. */
function rig(scene, { come = "right", go = "left", at = -120, until = scene.length - 340, left = scene.L.rig[0], top = scene.L.rig[1], size = scene.L.ui, scale: zoom = scene.L.scale } = {}) {
  const { L } = scene, [W, H] = L.size, [width, height] = size;
  const node = el("div", "rig"), ui = el("div", "ui");
  Object.assign(node.style, { left: px(left), top: px(top), width: px(width * zoom), height: px(height * zoom) });
  // zoom statt scale(): Sonst zeichnet der Browser die Schrift klein und vergrößert sie unscharf.
  Object.assign(ui.style, { width: px(width), height: px(height), zoom });
  node.append(ui);
  scene.root.append(node);
  const box = { node, ui, width, height, pose: () => ({}) };   // pose: was eine Szene noch dazugibt
  scene.each(time => {
    const a = outExpo(part(time, at, 800)), b = inCubic(part(time, until, 400));
    let { x = 0, y = 0, scale = 1, turn = 0 } = box.pose(time), opacity = 1;
    let ry = (L.props ? -4 : 0) + 2.1 * Math.sin(time / 1300 + 1), rx = 1.3 * Math.cos(time / 1100);
    if (come === "right") { x += (1 - a) * W * .85; ry -= (1 - a) * 34; }
    if (come === "up") { y += (1 - a) * H * .55; rx -= (1 - a) * 30; opacity *= clamp(a * 2, 0, 1); }
    if (come === "zoom") { scale *= .55 + .45 * a; opacity *= clamp(a * 1.6, 0, 1); }
    if (go === "left") { x -= b * W * .95; ry += b * 26; }
    if (go === "up") { y -= b * H * .7; rx += b * 26; }
    if (go === "zoom") { scale *= 1 + b * .5; opacity *= 1 - b; }
    if (go === "drop") { y += b * H * .8; turn += b * 16; }
    node.style.transform = `perspective(2600px) translate(${px(x)}, ${px(y + 5 * Math.sin(time / 800))}) rotateY(${ry.toFixed(3)}deg) rotateX(${rx.toFixed(3)}deg) rotate(${turn.toFixed(3)}deg) scale(${scale.toFixed(4)})`;
    node.style.opacity = opacity;
  });
  return Object.assign(box, {
    spot: (inner, x, y) => within(inner, ui, x, y),
    screen: ([x, y]) => [left + x * zoom, top + y * zoom],
  });
}

/** Die Sprechblase: Satzteil für Satzteil, das Wort, das sie gerade sagt, leuchtet auf.
    Was sie vor aside sagt, spricht sie aus dem Off: Dann steht die Blase vor allem anderen und in der Mitte. */
function subtitles(front, tl, [left, middle, width], words, at, last, aside = 0) {
  const parts = [[]];
  words.forEach((word, i) => {
    parts.at(-1).push(word);
    if (/[.,!?]$/.test(word[0]) && words[i + 1]) parts.push([]);
  });
  const halved = parts.flatMap(part => part.map(([word]) => word).join(" ").length < 40 ? [part] : [part.slice(0, part.length * .4), part.slice(part.length * .4)]);
  halved.forEach((part, index) => {
    const bubble = el("div", "speech", part.map(([word]) => `<span>${word}</span>`).join(" ")), spans = [...bubble.children];
    Object.assign(bubble.style, { left: px(left), top: px(middle), maxWidth: px(width) });
    front.before(bubble);
    // So schmal wie die längste Zeile.
    bubble.style.width = px(Math.max(...spans.map(span => span.offsetLeft + span.offsetWidth)) + 38);
    const start = at + part[0][1] - 70, next = halved[index + 1], end = next ? at + next[0][1] - 70 : Math.min(last - 80, at + part.at(-1)[2] + 380);
    if (at + part.at(-1)[1] < aside) {
      bubble.classList.add("aside");
      front.after(bubble);
      bubble.style.left = px((front.width - bubble.offsetWidth) / 2);
      bubble.style.top = px(front.height * .72);
    }
    tl.each(time => {
      const shown = time >= start && time < end;
      bubble.style.display = shown ? "" : "none";
      if (!shown) return;
      const pop = spring((time - start) / 420), go = next ? 0 : inCubic((time - end + 160) / 160 < 0 ? 0 : (time - end + 160) / 160);
      bubble.style.transform = `translateY(-50%) scale(${((index ? .93 + .07 * pop : .6 + .4 * pop) * (1 - .3 * go)).toFixed(4)})`;
      bubble.style.opacity = (index ? 1 : clamp((time - start) / 90, 0, 1)) * (1 - go);
      spans.forEach((span, i) => {
        const from = at + part[i][1] - 40, until = i + 1 < part.length ? at + part[i + 1][1] - 40 : at + part[i][2] + 120;
        span.className = time < from ? "later" : time < until ? "now" : "";
        span.style.transform = time >= from && time < until + 200 ? `scale(${(1 + .06 * Math.sin(Math.PI * clamp((time - from) / 260, 0, 1))).toFixed(4)})` : "";
      });
    });
  });
}

// --- 1: Das Limit im Spiel --------------------------------------------------------------

function hook(scene) {
  const { root, L, movie } = scene, [W, H] = L.size, tall = H > W;
  const top = el("h1", "", "<small>POV: roleplaying in FFXIV</small>Your best line hits<br>the chat limit …");
  const rest = el("h1", "", "<i>… and the rest</i><br><i>is just gone.</i>");
  const box = tall ? [60, 812, 960, 190] : [150, 560, 1620, 176];
  Object.assign(top.style, tall ? { left: "70px", top: "196px" } : { left: "150px", top: "196px" });
  Object.assign(rest.style, tall ? { left: "70px", top: "488px" } : { left: "1060px", top: "247px" });
  const frame = place(el("div", "box"), ...box), run = el("div", "run");
  frame.append(run, el("div", "veil"));
  const meter = place(el("div", "meter"), box[0] + 8, box[1] + box[3] + 30, box[2] - 300, 14), fill = el("i");
  meter.append(fill);
  const count = el("div", "count");
  Object.assign(count.style, { right: px(W - box[0] - box[2] + 8), top: px(box[1] + box[3] + 18) });
  root.append(top, rest, frame, meter, count);

  const type = tall ? 66 : 62;
  root.style.setProperty("--type", px(type));
  root.style.setProperty("--line", px(box[3] - 8));
  root.style.setProperty("--count", px(tall ? 42 : 38));
  run.style.paddingRight = px(56);

  // Bis zum Limit wird normal getippt, danach fallen die Buchstaben herunter.
  const LIMIT = 1500, stop = POST.indexOf("yet to meet") + 8, first = stop - 36;
  scene.each(time => {
    const length = Math.min(stop, first + Math.floor(Math.max(0, time) / LIMIT * (stop - first)));
    const full = length === stop, count_ = 500 - (stop - length);
    run.innerHTML = colour(POST.slice(0, length), true) + '<i class="caret"></i>';
    const heat = full ? 1 : smooth((count_ - 470) / 30) * .7;
    const tone = mix("#e8c478", "#ff4d3d", heat);
    fill.style.background = tone;
    fill.style.transform = `scaleX(${count_ / 500})`;
    count.style.color = tone;
    count.textContent = `${count_} / 500`;
    frame.style.borderColor = full ? tone : "rgba(232, 196, 120, .4)";
    const after = time - LIMIT, shake = after > 0 ? 26 * Math.exp(-after / 130) * Math.sin(after / 17) : 0;
    // Jeder weitere Buchstabe prallt ab und lässt den Kasten zucken.
    const nudge = letters.reduce((sum, { born }) => sum + (time > born ? 5 * Math.exp(-(time - born) / 40) : 0), 0);
    const gone = inCubic(part(time, 3300, 520));
    const [cx, cy] = movie.heart;
    for (const node of [frame, meter, count]) {
      node.style.transform = `translate(${px(shake + nudge + gone * (cx - W / 2) * .4)}, ${px(gone * (cy - box[1]) * .45)}) scale(${(1 - .55 * gone).toFixed(4)})`;
      node.style.opacity = 1 - gone;
    }
    top.style.transform = `scale(${(1 + .018 * part(time, 0, 3300) + .12 * gone).toFixed(4)})`;
    top.style.transformOrigin = "0 100%";
    top.style.opacity = rest.style.opacity = 1 - inCubic(part(time, 3280, 420));
  });
  rest.querySelectorAll("i").forEach((node, i) => scene.enter(node, 2000 + i * 250, 520, { opacity: 0, transform: "translateY(40px) rotate(3deg)" }, { opacity: 1, transform: "none" }, SPRING));

  // Die Flugbahn jedes Buchstabens wird vorab berechnet.
  const chars = [...POST.slice(stop, stop + 46)].filter(char => char !== " ");
  const floor = tall ? 1760 : 985, STEP = 1000 / 120, letters = [];
  chars.slice(0, 32).forEach((char, i) => {
    const born = LIMIT + 60 + i * 46;
    let x = box[0] + box[2] - 62, y = box[1] + box[3] * .5, vx = -430 + 520 * rnd(i, 61), vy = -620 - 420 * rnd(i, 62), angle = 0, spin = -6 + 12 * rnd(i, 63), hits = 0;
    const path = [];
    for (let time = born; time < 4100; time += STEP) {
      const dt = STEP / 1000;
      vy += 2700 * dt; x += vx * dt; y += vy * dt; angle += spin * dt;
      if (x < 60 || x > W - 60) { vx *= -.6; x = clamp(x, 60, W - 60); }
      if (y > floor - 10 * rnd(i, 64) && vy > 0) {
        if (hits++ < 2) scene.cue("tick", time, Math.min(1, vy / 1600));
        vy *= -(.34 + .16 * rnd(i, 65)); vx *= .62; spin *= .55;
        y = floor - 10 * rnd(i, 64);
        if (Math.abs(vy) < 90) vy = spin = 0;
      }
      path.push([x, y, angle]);
    }
    letters.push({ char, born, path, speech: i < 5 });
    scene.cue("pop", born, .5);
  });
  movie.ink.push((ctx, time) => {
    if (time > 4060) return;
    ctx.textAlign = "center";
    ctx.textBaseline = "middle";
    letters.forEach(({ char, born, path, speech }, i) => {
      if (time < born) return;
      let [x, y, angle] = path[Math.min(path.length - 1, Math.floor((time - born) / STEP))];
      // Zum Schluss werden sie zu Tinte und fliegen dorthin, wo gleich das Zeichen entsteht.
      const pull = inCubic(part(time, 3230 + i * 9, 640)), [cx, cy] = movie.heart;
      const swirl = pull * (1 - pull) * 4 * (150 + 190 * rnd(i, 66)) * (i % 2 ? 1 : -1);
      const toX = cx - x, toY = cy - y, far = Math.hypot(toX, toY) || 1;
      x += toX * pull - toY / far * swirl;
      y += toY * pull + toX / far * swirl;
      const size = type * (1 - .72 * pull);
      ctx.save();
      ctx.translate(x, y);
      ctx.rotate(angle * (1 + pull));
      if (pull > 0) {
        ctx.shadowColor = "#ffb65c";
        ctx.shadowBlur = 40 * pull;
      }
      ctx.font = `500 ${size}px UI`;
      ctx.fillStyle = mix(speech ? "#f7f7f7" : "#ff8040", "#ffdf9e", clamp(pull * 2, 0, 1));
      ctx.fillText(char, 0, 0);
      ctx.restore();
    });
  });

  for (let i = 0; i < stop - first; i++) scene.cue("type", i * LIMIT / (stop - first), .6 + .4 * rnd(i, 67));
  scene.cue("limit", LIMIT).cue("rise", 3000, 1000);
  scene.act(-10, 1, { x: 470, floor: 2090, scale: .95, lean: 14, shade: .8, y: .1, brow: 1.5, lookY: -1 }).act(0, 420, { y: 0 });
  scene.act(LIMIT - 60, 200, { brow: 5, ears: -9, head: -4 }).act(LIMIT + 300, 500, { arm: 34, wrist: -18, elbow: 12 }).act(LIMIT + 420, 400, { lookX: 2 });
}

// --- 2: Zeichen und Schriftzug ----------------------------------------------------------

function brand(scene, { mark, big, name, rule, slogan }) {
  const { root } = scene;
  const parts = { mark, name: el("h1"), rule: el("div", "rule"), slogan: el("h3", "", "Your story, your voice") };
  parts.name.innerHTML = [..."RP Companion"].map(char => `<b>${char}</b>`).join("");
  root.classList.add("brand");
  root.style.setProperty("--huge", px(big));
  root.style.setProperty("--slogan", px(big * .43));
  root.append(parts.name, parts.rule, parts.slogan, mark);
  Object.assign(parts.name.style, name);
  Object.assign(parts.rule.style, rule);
  Object.assign(parts.slogan.style, slogan);
  return parts;
}

const centred = (node, width, middle) => { node.style.left = px(middle - width / 2); };

function logo(scene) {
  const { root, L, movie } = scene, [W, H] = L.size, tall = H > W;
  const size = tall ? 400 : 350, [hx, hy] = movie.heart;
  const mark = emblem(size, "logo");
  Object.assign(mark.style, { left: px(hx - size * .48), top: px(hy - size * .46) });
  const big = tall ? 122 : 146, line = tall ? 600 : 700, left = tall ? 0 : 700;
  const parts = brand(scene, { mark, big,
    name: { top: px(tall ? 640 : 238), left: px(left) },
    rule: { top: px(tall ? 812 : 424), left: px(tall ? W / 2 - line / 2 : left + 6), width: px(line) },
    slogan: { top: px(tall ? 830 : 440), left: px(left + 6) } });
  const text = el("p", "", "The chat window for roleplayers<br>in FINAL FANTASY XIV");
  text.style.setProperty("--small", px(tall ? 48 : 42));
  Object.assign(text.style, { top: px(tall ? 926 : 540), left: px(left + 8) });
  root.append(text);
  if (tall) {
    text.style.textAlign = "center";
    for (const node of [parts.name, parts.slogan, text]) centred(node, node.offsetWidth, W / 2);
  }

  const NAME = scene.said("RP") - 260;
  scene.each(time => {
    const pop = spring(part(time, 0, 700));
    mark.style.transform = `translateY(${px(7 * Math.sin(time / 500))}) scale(${pop.toFixed(4)}) rotate(${(-14 * (1 - pop)).toFixed(2)}deg)`;
    mark.style.transformOrigin = "48% 50%";
    mark.write(time, 260);
    const out = inCubic(part(time, scene.length - 440, 420));
    root.style.transform = `scale(${(1 + .02 * part(time, 0, scene.length - 400) + .5 * out).toFixed(4)})`;
    root.style.transformOrigin = `50% ${tall ? 38 : 45}%`;
    root.style.opacity = 1 - out;
  });
  [...parts.name.children].forEach((char, i) => scene.enter(char, NAME + i * 38, 800, { opacity: 0, transform: "translateY(70px) rotate(9deg)" }, { opacity: 1, transform: "none" }, SPRING));
  scene.enter(parts.rule, NAME + 580, 700, { transform: "scaleX(0)" }, { transform: "scaleX(1)" });
  scene.enter(parts.slogan, NAME + 730, 800, { opacity: 0, clipPath: "inset(-20% 100% -20% 0)" }, { opacity: 1, clipPath: "inset(-20% -5% -20% 0)" });
  scene.enter(text, scene.said("chat") - 120, 700, { opacity: 0, transform: "translateY(34px)" }, { opacity: 1, transform: "none" });

  scene.flash(0, .8, 520).burst(0, hx, hy, { count: 110, speed: tall ? 1500 : 1700, life: 1500, size: 1.5 })
    .wave(0, hx, hy, tall ? 900 : 1100).wave(130, hx, hy, tall ? 620 : 760, "#ff9d4a")
    .cue("boom", 0).cue("quill", 640, 500).cue("sparkle", NAME + 700);
  const { x, floor, scale } = L.presenter ?? {};
  scene.act(-300, 700, { x, floor, scale, shade: 1 }).act(-60, 220, { brow: 3, ears: 8, head: 3, arm: 0, wrist: 0, elbow: 0, lookX: 0, lookY: 0 }).act(500, 500, { brow: 1, ears: 0, head: 0 });
  scene.act(NAME - 60, 460, { arm: 92, wrist: 14, elbow: 8, lookX: 1.5, lookY: -2.2, head: 3 }).act(scene.said("chat"), 600, { arm: 0, wrist: 0, elbow: 0, lookX: 0, lookY: 0, head: 0 });
}

// --- 3: Schreiben ---------------------------------------------------------------------

function writing(scene) {
  title(scene, "Write freely", "Up to <em>10,000 characters</em>, coloured as you type. Sent with one press of Enter.");
  const box = rig(scene, { come: "zoom", go: "left" }), { ui, width, height } = box;
  const { lines, window: frame } = chat(ui, [0, 0, width, height], { channel: "Emote" });
  lines.append(line("20:14", JUG), line("20:15", '@Cira Moss@ pushes the door open and shakes off the snow. "Is there still a seat?"', "em"));

  const block = line("20:16", "Aria Wind " + POST.slice(0, cutAt(POST.length)), "em"), paragraph = block.querySelector("p");
  lines.append(block);
  const firstHeight = block.offsetHeight;
  const second = el("span", "", colour(POST.slice(cutAt(POST.length)), true));
  paragraph.append(second);
  const fullHeight = block.offsetHeight;
  block.style.height = block.style.opacity = second.style.opacity = 0;

  const start = 620, pace = 4.4, press = scene.said("Enter") + 180, wide = { height: height - 56, top: 28 };
  scene.to(block, press + 180, 420, { height: "0px" }, { height: px(firstHeight) }, EXPO).show(block, press + 220, 260);
  scene.to(block, press + 700, 460, { height: px(firstHeight) }, { height: px(fullHeight) }, EXPO).show(second, press + 780, 300);

  const writer = place(el("div", "window writer"), 11, wide.top, width - 22, wide.height);
  const count = el("div", "count"), text = el("div", "text"), bar = el("div", "bar", "Emote");
  bar.append(count, el("div", "x", icon("close")));
  writer.append(bar, text);
  ui.append(writer);
  scene.enter(writer, 300, 420, { opacity: 0, transform: "translateY(34px) scale(.9)" }, { opacity: 1, transform: "none" }, SPRING);
  scene.each(time => {
    const length = clamp(Math.floor((time - start) / pace), 0, POST.length), cut = cutAt(length);
    count.textContent = `${length}/10000${cut ? " (2 msgs)" : ""}`;
    text.innerHTML = colour(POST.slice(0, length), true, cut) + '<i class="caret"></i>';
  });

  // Wo der zweite Teil beginnt.
  text.innerHTML = colour(POST, true, cutAt(POST.length));
  const [x, y] = box.spot(text.querySelector(".cut"), 0, 0);
  const hint = el("div", "pill", "Part 2 starts here");
  hint.style.top = px(y + 25);
  hint.style.left = px(clamp(x - 70, 14, width - 165));
  ui.append(hint);
  const typed = start + pace * POST.length;
  scene.enter(hint, typed - 100, 420, { opacity: 0, transform: "translateY(-10px) scale(.8)" }, { opacity: 1, transform: "none" }, SPRING).hide(hint, press - 60, 140);

  const key = el("div", "key", "Enter ↵");
  key.style.cssText = `right: 26px; top: ${wide.top + wide.height - 26}px; z-index: 5`;
  ui.append(key);
  scene.enter(key, press - 700, 420, { opacity: 0, transform: "translateY(26px)" }, { opacity: 1, transform: "none" }, SPRING);
  scene.to(key, press - 60, 90, { transform: "none" }, { transform: "translateY(5px) scale(.93)" });
  scene.to(writer, press + 60, 300, { opacity: 1, transform: "none" }, { opacity: 0, transform: "translateY(40px) scale(.9)" }, "cubic-bezier(.5, 0, .9, .5)");
  scene.hide(key, press + 90, 200);
  const at = box.screen(box.spot(key));
  scene.burst(press, ...at, { count: 46, speed: 900, life: 800 }).wave(press, ...at, 300);

  const pill = el("div", "pill", "2 messages, shown as one post");
  pill.style.cssText = `right: 14px; bottom: 9px; z-index: 6`;
  ui.append(pill);
  scene.enter(pill, press + 1200, 500, { opacity: 0, transform: "translateY(16px) scale(.85)" }, { opacity: 1, transform: "none" }, SPRING);

  for (let at = start; at < typed; at += 46) scene.cue("type", at, .35 + .3 * rnd(at, 68));
  scene.cue("window", 300).cue("cut", typed - 100).cue("key", press).cue("send", press + 200).cue("send", press + 720, 1.2).cue("sparkle", press + 1200, .6);
  scene.act(120, 460, { arm: 84, wrist: 12, lookX: 1.5, lookY: -2.2, head: 3 }).act(1700, 550, { arm: 8, wrist: 0, lookX: 0, lookY: 0, head: 0 });
  scene.act(press - 260, 180, { arm: 60, wrist: 24, brow: 3 }).act(press - 60, 110, { arm: 46, wrist: -16 }).act(press + 300, 500, { arm: 0, wrist: 0, brow: 1 });
}

// --- 4: Ansprache und Flüstern ------------------------------------------------------------

function mentions(scene) {
  title(scene, "Never miss your name", "Mentions light up. Every tell gets <em>its own tab</em>.");
  const box = rig(scene), { ui, width, height } = box;
  const { lines, tabs, strip, push, log, channel, field } = chat(ui, [0, 0, width, height]);
  lines.append(line("20:13", '@Cira Moss@ hums a tune. "What a night."', "em"), line("20:13", FISH, "shout"), line("20:14", JUG),
    line("20:15", '@Aria Wind@ leans against the counter. "One mead, please."', "em"));

  const mention = lines.appendChild(line("20:16", '<span class="own">Aria</span>, save me a seat!', "say", { mention: true }));
  mention.querySelector("p").innerHTML = 'Cira Moss: <span class="own" style="display:inline-block">Aria</span>, save me a seat! <span class="o">&lt;waves&gt;</span>';
  const mark = mention.querySelector(".mark"), own = mention.querySelector(".own");
  const AT = scene.said("says"), LIGHT = scene.said("lights"), [mx, my] = box.screen(box.spot(own));
  arrive(scene, mention, AT);
  mark.style.opacity = 0;
  scene.show(mark, LIGHT, 60).to(mark, LIGHT, 1100, { backgroundColor: "rgba(255, 214, 130, .95)" }, { backgroundColor: "rgba(232, 196, 120, .22)" }, "ease-out");
  scene.to(own, LIGHT, 900, { transform: "scale(1.55)", color: "#fff3cf" }, { transform: "none", color: "#ffe9b8" }, SPRING);
  scene.burst(LIGHT + 20, mx, my, { count: 54, speed: 1000, life: 1000 }).wave(LIGHT, mx, my, 420).cue("pop", AT).cue("bell", LIGHT - 40);

  const whisper = el("div", "tab tell"), face = el("i"), dot = el("div", "unread"), shut = el("div", "shut", icon("close")), divider = el("div", "split");
  face.style.opacity = shut.style.opacity = divider.style.opacity = 0;
  whisper.append(face, el("b", "", "Cira"), dot, shut);
  strip.insertBefore(divider, push);
  strip.insertBefore(whisper, push);
  const TAB = scene.said("tell") - 80;
  scene.enter(whisper, TAB, 480, { opacity: 0, transform: "translateX(-26px) scale(.7)" }, { opacity: 1, transform: "none" }, SPRING).to(divider, TAB, 300, { opacity: 0 }, { opacity: .6 });
  scene.to(dot, TAB + 200, 500, { transform: "scale(3.4)" }, { transform: "scale(1)" });
  const [tx, ty] = box.screen(box.spot(whisper));
  scene.wave(TAB + 60, tx, ty, 200, "#ffa6cc").cue("tab", TAB);

  const talk = el("div", "lines");
  talk.style.opacity = 0;
  log.append(talk);
  talk.append(line("19:58", "Cira Moss &gt;&gt; Nearly there. Is it busy tonight?", "tellc"), line("19:59", "&gt;&gt; Cira Moss: Packed. Hurry!", "tellc"),
    line("20:16", "Cira Moss &gt;&gt; Psst. Is that the captain?", "tellc"));
  const reply = talk.appendChild(line("20:17", "&gt;&gt; Cira Moss: It is. Act natural.", "tellc"));
  const answer = talk.appendChild(line("20:17", "Cira Moss &gt;&gt; Too late, they are waving at us!", "tellc"));

  const pointer = new Pointer(ui, scene), click = TAB + 860;
  pointer.move(box.spot(whisper, .4), click - 440, 420);
  pointer.click(click);
  pointer.leave(click + 350);
  scene.hide(dot, click, 80).show(face, click, 120).show(shut, click, 120).hide(tabs.RP.face, click, 120).hide(tabs.RP.label, click, 120);
  scene.hide(lines, click, 120).show(talk, click + 80, 160).cue("click", click);
  arrive(scene, reply, click + 850);
  arrive(scene, answer, click + 1350);
  const draft = "It is. Act natural.";
  scene.each(time => {
    const open = time >= click + 60, length = clamp(Math.floor((time - click - 180) / 32), 0, draft.length);
    channel.innerHTML = open ? '<span class="tellc">Tell</span>' : "Say";
    field.innerHTML = !open ? "Write a message ..." : length && time < click + 840 ? `<span class="tellc">${draft.slice(0, length)}</span><i class="caret"></i>` : "To Cira ...";
  });
  for (let i = 0; i < draft.length; i += 2) scene.cue("type", click + 180 + i * 32, .4);
  scene.cue("send", click + 850, .8).cue("tab", click + 1350, .7);
  scene.act(AT + 200, 200, { ears: 10, brow: 4, lookX: 1.5, lookY: -2 }).act(LIGHT + 700, 500, { ears: 0, brow: 1, lookX: 0, lookY: 0 });
  scene.act(TAB - 200, 400, { arm: 88, wrist: 12, lookX: 1.5, lookY: -2.2, head: 3 }).act(click + 500, 600, { arm: 0, wrist: 0, lookX: 0, lookY: 0, head: 0 });
}

// --- 5: Messenger -----------------------------------------------------------------------

function windows(scene) {
  title(scene, "Tells like a messenger", "Turn it on, and everyone you talk to gets <em>their own window</em>.");
  const { L } = scene, tall = !L.props, [width] = L.ui;
  const box = rig(scene, tall ? { size: [width, 428], left: 122, top: 344, scale: 2.02 } : { size: [width, 428], top: 44 }), { ui } = box;
  const { lines, icons } = chat(ui, [0, 0, width, 300], { icons: ["comments", "binoculars", "gear"] });
  lines.append(line("20:13", '@Cira Moss@ hums a tune. "What a night."', "em"), line("20:14", JUG), line("20:15", FISH, "shout"),
    line("20:15", '@Aria Wind@ leans against the counter. "One mead, please."', "em"), line("20:16", MUGS, "em"), line("20:17", "@Dex Rowe@: Last crate, half price!", "shout"));

  const cira = dialog(ui, [34, 98, width - 14, 187], "Cira Moss", "WHM 100 «Hearth»");
  cira.lines.append(line("20:18", "Cira: Are they still waving?", "tellc"));
  const reply = cira.lines.appendChild(line("20:18", "Aria: Do not look up.", "owntell"));
  const answer = cira.lines.appendChild(line("20:18", "Cira: They are coming over!", "tellc"));
  const bo = dialog(ui, [-20, 292, width - 10, 136], "Bo Berg", "CUL 100");
  bo.lines.append(line("20:19", "Bo: Your mead is getting warm.", "tellc"));

  // Jedes Fenster springt aus dem Knopf im Chat, auf dem gerade die Zahl erschienen ist.
  const button = icons.comments, [bx, by] = box.spot(button), count = badge(button), [sx, sy] = box.screen([bx, by]);
  count.style.opacity = button.lit.style.opacity = 0;
  const open = (talk, at, read) => {
    const [x, y] = box.spot(talk.window);
    scene.to(count, at, 260, { opacity: 0, transform: "scale(3)" }, { opacity: 1, transform: "none" }).show(button.lit, at, 100);
    scene.enter(talk.window, at + 200, 620, { opacity: 0, transform: `translate(${px(bx - x)}, ${px(by - y)}) scale(.06) rotate(-14deg)` }, { opacity: 1, transform: "none" }, SPRING);
    scene.hide(count, read, 160).hide(button.lit, read, 160).hide(talk.fresh, read, 200);
    scene.wave(at + 40, sx, sy, 190, "#ffa6cc").burst(at + 200, sx, sy, { count: 26, speed: 800, life: 800, colours: ["#ff8fc0", "#ffd3e6", "#e8c478"] });
    scene.cue("tab", at).cue("window", at + 200);
  };
  open(cira, 520, 1250);
  open(bo, 2350, 3500);

  const draft = "Do not look up.", TYPE = 1250, SEND = 1900;
  scene.each(time => {
    const length = clamp(Math.floor((time - TYPE) / 38), 0, draft.length);
    cira.field.innerHTML = time < TYPE - 60 || time > SEND ? "To Cira ..." : `<span class="owntell">${draft.slice(0, length)}</span><i class="caret"></i>`;
  });
  for (let i = 0; i < draft.length; i += 2) scene.cue("type", TYPE + i * 38, .4);
  arrive(scene, reply, SEND);
  arrive(scene, answer, 3000);
  scene.cue("send", SEND, .8).cue("pop", 3000);
  scene.act(300, 300, { brow: 3, lookX: 1.5, lookY: -2, ears: 5 }).act(scene.said("everyone") - 200, 420, { arm: 80, wrist: 12, head: 3 }).act(3300, 500, { arm: 0, wrist: 0, brow: 1, lookX: 0, lookY: 0, ears: 0, head: 0 });
}

// --- 6: Snooper -----------------------------------------------------------------------

const CROWD = { "Cira Moss": "#8a84b8", "Bo Berg": "#b8733f", "Dex Rowe": "#5f8f9f", "Nia Vale": "#9a6f8c", You: "#e98d49" };

function snooping(scene) {
  const { L, movie } = scene, OPEN = scene.said("snooper") - 180, NEWS = scene.said("target") - 500;
  title(scene, "The snooper", "See only what <em>your target</em> says and does.", OPEN + 160);
  const box = rig(scene, { come: "up", at: OPEN + 170 }), { ui, width, height } = box, half = 146;

  const below = chat(ui, [0, half + 12, width, height - half - 12]);
  below.icons.binoculars.lit.style.opacity = 1;
  below.lines.append(line("20:13", '@Cira Moss@ hums a tune. "What a night."', "em"), line("20:14", JUG), line("20:15", FISH, "shout"));
  const own = el("div", "lines"), log = el("div", "log", own);
  const view = place(el("div", "window"), 0, 0, width, half);
  view.append(el("div", "tabs", `<span style="width:16px;height:16px;margin:0 7px 0 4px;color:var(--gold)">${icon("binoculars").replace("<svg", '<svg width="16" height="16" fill="currentColor"')}</span>
    <b style="color:var(--gold);font-weight:600">Bo Berg</b><div class="push"></div><div class="icon">${icon("pin")}</div><div class="icon">${icon("close")}</div>`), log);
  view.style.borderColor = "rgba(232, 196, 120, .6)";
  ui.append(view);
  own.append(line("20:14", JUG));

  const both = [below.lines.appendChild(line("20:16", MUGS, "em")), own.appendChild(line("20:16", MUGS, "em"))];
  for (const node of both) arrive(scene, node, NEWS);
  const flash = el("div", "mark");
  flash.style.opacity = 0;
  both[1].firstChild.prepend(flash);
  scene.to(flash, NEWS + 60, 1300, { opacity: 1 }, { opacity: 0 }, "ease-in");
  arrive(scene, below.lines.appendChild(line("20:16", "@Cira Moss@: Is it always this loud in here?")), NEWS + 600);
  arrive(scene, below.lines.appendChild(line("20:17", "@Dex Rowe@: Last crate, half price!", "shout")), NEWS + 1200);
  scene.cue("tab", NEWS).cue("pop", NEWS + 600).cue("pop", NEWS + 1200);

  // Auf dem Platz: durch das Fernglas von einem zum anderen, bis die Zielperson gefunden ist.
  const spots = [["Dex Rowe", 250], ["Cira Moss", -250], ["Bo Berg", 0]];
  const LOCK = OPEN - 260;
  movie.world.props.push([scene.place + 405, PROPS.stall]);
  movie.world.flats.push([scene.place, 700]);
  movie.world.props.push([scene.place, (ctx, now) => {
    const time = now - scene.start;
    for (const [name, x] of spots) {
      ctx.save();
      ctx.translate(x, 8);
      figure(ctx, name, CROWD[name], 3.1, { bob: -.7 * Math.abs(Math.sin(now / 330 + x)), size: 27 });
      if (name === "Bo Berg" && time > LOCK) {
        const drop = spring(part(time, LOCK, 500)), hop = 5 * Math.sin(time / 170);
        ctx.fillStyle = "#ff8d4a";
        ctx.globalAlpha = part(time, LOCK, 90);
        ctx.beginPath();
        const tip = -226 - 60 * (1 - drop) + hop;
        ctx.moveTo(0, tip + 26); ctx.lineTo(-20, tip); ctx.lineTo(20, tip);
        ctx.fill();
      }
      ctx.restore();
    }
  }]);
  const [W, H] = L.size;
  scene.open = OPEN;
  scene.lens = time => {
    // Welche Stelle der Welt gerade in der Mitte des Fernglases steht.
    const x = track(time, 250, [[200, 480, -250], [LOCK - 420, 360, 0]]) , open = inOut(part(time, OPEN, 620));
    const focus = [W / 2 + L.props + x - movie.drift(time + scene.start), L.ground - 74];
    return { zoom: lerp(2.1, 1, open), focus, aim: [lerp(W / 2, focus[0], open), lerp(H / 2, focus[1], open)] };
  };
  movie.ink.push((ctx, now) => {
    const time = now - scene.start;
    if (time < -260 || time > OPEN + 620) return;
    const close = inOut(part(time, -260, 260)), open = inCubic(part(time, OPEN, 560));
    const radius = Math.min(W, H) * .29 * (1 + 7 * open) * (1 + 3 * (1 - close)), gap = radius * .7;
    const wobble = [9 * Math.sin(time / 190), 7 * Math.cos(time / 240)];
    ctx.save();
    ctx.globalAlpha = close * (1 - open);
    ctx.fillStyle = "#07050d";
    ctx.beginPath();
    ctx.rect(0, 0, W, H);
    ctx.fill();
    ctx.globalCompositeOperation = "destination-out";
    ctx.globalAlpha = 1;
    for (const side of [-1, 1]) {
      const hole = ctx.createRadialGradient(W / 2 + side * gap + wobble[0], H / 2 + wobble[1], radius * .94, W / 2 + side * gap + wobble[0], H / 2 + wobble[1], radius);
      hole.addColorStop(0, "#000");
      hole.addColorStop(1, "transparent");
      ctx.fillStyle = hole;
      ctx.beginPath();
      ctx.arc(W / 2 + side * gap + wobble[0], H / 2 + wobble[1], radius, 0, 7);
      ctx.fill();
    }
    ctx.globalCompositeOperation = "source-over";
    // Eckige Klammern schnappen um die Zielperson.
    const snap = outExpo(part(time, LOCK - 80, 260));
    if (snap > 0 && !open) {
      const reach = lerp(330, 178, snap);
      ctx.strokeStyle = "#e8c478";
      ctx.lineWidth = 7;
      ctx.lineCap = "round";
      ctx.globalAlpha = snap;
      for (const [sx, sy] of [[-1, -1], [1, -1], [1, 1], [-1, 1]]) {
        const [px_, py] = [W / 2 + sx * reach, H / 2 - 30 + sy * reach * 1.15];
        ctx.beginPath();
        ctx.moveTo(px_, py - sy * 54); ctx.lineTo(px_, py); ctx.lineTo(px_ - sx * 54, py);
        ctx.stroke();
      }
    }
    ctx.restore();
  });
  scene.cue("lens", 220).cue("lens", LOCK - 400).cue("lock", LOCK - 20).cue("whoosh", OPEN, .7);
  // Durch das Fernglas schaut sie selbst, darum ist sie so lange nicht zu sehen.
  scene.act(-330, 300, { y: 1 }).act(OPEN + 20, 560, { y: 0 }).act(OPEN, 1, { lids: .3, brow: 3, head: 5, ears: 7 }).act(OPEN + 1500, 400, { lids: 0, head: 0, ears: 0, brow: 1 });
  scene.act(NEWS - 100, 420, { arm: 86, wrist: 12, lookX: 1.5, lookY: -2.2 }).act(NEWS + 1300, 550, { arm: 0, wrist: 0, lookX: 0, lookY: 0 });
}

// --- 7: Reichweite ----------------------------------------------------------------------

function earshot(scene) {
  const { L, movie } = scene, [W, H] = L.size, tall = H > W;
  title(scene, "Within earshot", "Only see chat from people nearby, <em>2 to 50 yalms</em>.");
  const box = rig(scene, { come: "up", left: L.rig[0], top: tall ? 774 : 686, size: [L.ui[0], tall ? 150 : 160] }), { ui, width } = box;

  const crowd = [
    ["Dex Rowe", -15.5, -5, ["20:14", FISH, "shout"]],
    ["Cira Moss", 7, -3.5, ["20:14", "@Cira Moss@: *scoots closer* Listen."]],
    ["Nia Vale", 17, 5, ["20:15", "@Nia Vale@: Anyone up for a dungeon run?"]],
    ["Bo Berg", -6, 4, ["20:15", "@Bo Berg@: Finally, a quiet corner."]],
  ];
  const slider = place(el("div", "slider"), 0, 0, width - 56, 28), grab = el("div", "grab"), value = el("span");
  value.style.position = "relative";
  slider.style.background = "rgb(38, 35, 52)";
  slider.append(grab, value);
  const caption = el("div", "", "Range");
  caption.style.cssText = `position: absolute; left: ${width - 46}px; top: 3px; text-shadow: 0 1px 4px #000`;
  const frame = place(el("div", "window"), 0, 38, width, box.height - 38), log = el("div", "log"), lines = el("div", "lines");
  log.style.margin = "0";
  log.append(lines);
  frame.append(log);
  ui.append(slider, caption, frame);

  const SHRINK = scene.said("Just") - 200;
  const radius = time => 19 - 10 * inOut(part(time, SHRINK, 1300)) + .25 * Math.sin(time / 300);
  for (const [, x, y, said] of crowd) {
    const node = lines.appendChild(line(...said)), far = Math.hypot(x, y);
    if (far < 9) continue;
    let out = SHRINK;
    while (radius(out) > far) out += 10;
    leave(scene, node, out, 420);
    scene.cue("fade", out);
  }

  const SIZE = 22, FLAT = .35, centre = tall ? [540, 572] : [1310, 462];
  const ground = scene.ground = tall ? 390 : 352;
  movie.world.flats.push([scene.camera, tall ? 1500 : 2600]);
  movie.world.props.push([scene.camera + centre[0] - W / 2, (ctx, now) => {
    const time = now - scene.start, yalms = radius(time), rx = yalms * SIZE, ry = rx * FLAT, enter = outExpo(part(time, 60, 800));
    if (enter <= 0) return;
    ctx.translate(0, centre[1] - ground);
    movie.world.glow(0, 0, 520, "#e67833", .2 * enter, FLAT);
    ctx.fillStyle = "rgba(230, 120, 51, .17)";
    ctx.beginPath(); ctx.ellipse(0, 0, rx * enter, ry * enter, 0, 0, 7); ctx.fill();
    // Wellen wie ein Ruf, der so weit trägt wie der Kreis.
    for (let i = 0; i < 3; i++) {
      const life = (time / 1500 + i / 3) % 1;
      ctx.strokeStyle = `rgba(232, 196, 120, ${.5 * (1 - life) * enter})`;
      ctx.lineWidth = 3;
      ctx.beginPath(); ctx.ellipse(0, 0, rx * life, ry * life, 0, 0, 7); ctx.stroke();
    }
    ctx.lineWidth = 12; ctx.strokeStyle = "rgba(0, 0, 0, .4)";
    ctx.beginPath(); ctx.ellipse(0, 0, rx * enter, ry * enter, 0, 0, 7); ctx.stroke();
    ctx.lineWidth = 6; ctx.strokeStyle = "#e8c478"; ctx.shadowColor = "#ffb65c"; ctx.shadowBlur = 24;
    ctx.beginPath(); ctx.ellipse(0, 0, rx * enter, ry * enter, 0, 0, 7); ctx.stroke();
    ctx.shadowBlur = 0;
    for (const [name, x, y] of [...crowd, ["You", 0, 0]].sort((a, b) => a[2] - b[2])) {
      ctx.save();
      ctx.translate(x * SIZE, y * SIZE * FLAT + 12);
      const seen = 1 - .72 * smooth((Math.hypot(x, y) - yalms) / 1.4 + .5);
      ctx.globalAlpha = seen * enter;
      figure(ctx, name, CROWD[name], tall ? 2.5 : 2.4, { bob: -.7 * Math.abs(Math.sin(now / 340 + x)), size: 26 });
      ctx.restore();
    }
    ctx.globalAlpha = enter;
    ctx.font = "600 34px UI";
    ctx.textAlign = "center";
    ctx.fillStyle = "#e8c478";
    ctx.strokeStyle = "rgba(10, 8, 18, .8)";
    ctx.lineWidth = 7;
    ctx.strokeText(`${Math.round(yalms)} yalms`, 0, ry + 42);
    ctx.fillText(`${Math.round(yalms)} yalms`, 0, ry + 42);
  }]);

  const pointer = el("div", "pointer", new Pointer(el("div"), scene).node.innerHTML);
  ui.append(pointer);
  scene.show(pointer, 480, 160).hide(pointer, SHRINK + 1600, 250);
  scene.each(time => {
    const yalms = radius(time), at = (yalms - 2) / 48 * (width - 56 - 16);
    value.textContent = `${Math.round(yalms)} yalms`;
    grab.style.transform = `translateX(${px(at + 2)})`;
    pointer.style.transform = `translate(${px(at + 7)}, 15px)`;
  });
  for (let at = SHRINK + 60; at < SHRINK + 1280; at += 95) scene.cue("notch", at, .5);
  scene.act(200, 300, { brow: 4, head: -5, ears: -8, lookY: -2 }).act(SHRINK, 500, { ears: 11, head: 5, brow: 2, lookX: 1.5 }).act(3300, 500, { ears: 0, head: 0, brow: 1, lookX: 0, lookY: 0 });
}

// --- 8: Verborgene Namen --------------------------------------------------------------------

function screenshot(scene) {
  title(scene, "Ready for screenshots", "One click hides <em>every name</em>, even your own.");
  const box = rig(scene, { go: "drop" }), { ui, width, height } = box;
  const { lines, log, tabs, strip, icons } = chat(ui, [0, 0, width, height]), tall = !scene.L.props;
  const content = hidden => [
    line("20:14", JUG, "say", { hidden }),
    line("20:15", "@Cira Moss@: @Aria@, save me a seat! <waves>", "say", { hidden, mention: true }),
    line("20:16", '@Aria Wind@ pulls out a chair. "Come on, @Cira@, sit with us. @Bo@ is paying tonight."', "em", { hidden }),
    line("20:17", '@Bo Berg@ slides two mugs across the counter. "On the house, @Cira@."', "em", { hidden }),
  ];
  lines.append(...content(false));
  const masked = el("div", "lines");
  masked.append(...content(true));
  masked.style.opacity = 0;
  log.append(masked);
  const badge = el("div", "icon", icon("mask"));
  badge.append(el("div", "lit", icon("mask")));
  strip.insertBefore(badge, icons.binoculars);

  const menu = el("div", "menu", `<div>Edit tab “RP”</div><div>New tab</div><hr><div>Chat range …</div>
    <div class="hover">Hide names (screenshot)</div><div>Clear chat</div><div>Close window</div>`);
  menu.style.cssText = "left: 34px; top: 34px; transform-origin: 0 0; z-index: 8";
  ui.append(menu);
  const entry = menu.querySelector(".hover"), CLICK = scene.said("click") + 60, SHOT = scene.said("yours") + 620;
  scene.enter(menu, CLICK - 760, 260, { opacity: 0, transform: "scale(.8)" }, { opacity: 1, transform: "none" }, SPRING);
  const pointer = new Pointer(ui, scene);
  pointer.move(box.spot(entry, .5), CLICK - 640, 480);
  pointer.click(CLICK);
  pointer.leave(CLICK + 260);
  scene.each(time => entry.style.setProperty("--on", smooth((time - CLICK + 220) / 120)));
  scene.hide(menu, CLICK + 40, 130).enter(badge, CLICK + 60, 400, { opacity: 0, transform: "scale(.4)" }, { opacity: 1, transform: "none" }, SPRING);
  scene.hide(lines, CLICK + 60, 160).show(masked, CLICK + 60, 160).cue("click", CLICK).cue("swap", CLICK + 40);
  masked.querySelectorAll(".swapped").forEach((name, i) => {
    name.style.display = "inline-block";
    scene.enter(name, CLICK + 60 + i * 55, 620, { transform: "rotateX(90deg) scale(1.3)", backgroundColor: "rgba(140, 104, 245, 1)", boxShadow: "0 0 0 2px rgba(140, 104, 245, 1), 0 0 16px rgba(170, 140, 255, .9)" },
      { transform: "none", backgroundColor: "rgba(140, 104, 245, .42)", boxShadow: "0 0 0 1.5px rgba(140, 104, 245, .42), 0 0 0 rgba(170, 140, 255, 0)" }, SPRING);
    const [x, y] = box.screen(box.spot(name));
    scene.burst(CLICK + 80 + i * 55, x, y, { count: 9, speed: 420, life: 700, colours: ["#b9a2ff", "#e2d6ff", "#8c68f5"] });
  });

  // Klick: Aus dem Fenster wird ein Foto.
  const corner = "position:absolute;width:30px;height:30px;border:solid #fff;";
  const finder = place(el("div", "", `<i style="${corner}left:0;top:0;border-width:3px 0 0 3px"></i><i style="${corner}right:0;top:0;border-width:3px 3px 0 0"></i>
    <i style="${corner}left:0;bottom:0;border-width:0 0 3px 3px"></i><i style="${corner}right:0;bottom:0;border-width:0 3px 3px 0"></i>`), -11, -11, width + 22, height + 22);
  ui.append(finder);
  scene.enter(finder, SHOT - 420, 320, { opacity: 0, transform: "scale(1.12)" }, { opacity: 1, transform: "none" }).hide(finder, SHOT, 40);
  const photo = place(el("div", "photo", "<span>One night at the tavern</span>"), -13, -13, width + 26, height + 58);
  photo.style.opacity = 0;
  ui.prepend(photo);
  scene.show(photo, SHOT + 20, 30).flash(SHOT, 1, 620).cue("shutter", SHOT);
  box.pose = time => {
    const after = spring(part(time, SHOT + 20, 800));
    return { turn: -4.5 * after, scale: 1 - .1 * after, y: (tall ? -28 : 6) * after };
  };
  scene.act(200, 400, { brow: 3, head: 3 }).act(CLICK - 500, 420, { arm: 84, wrist: 20, lookX: 1.5, lookY: -2.2 }).act(CLICK - 60, 110, { wrist: -12, arm: 74 }).act(CLICK + 700, 550, { arm: 0, wrist: 0, lookX: 0, lookY: 0, head: 0 });
  // Fürs Foto wirft sie sich in Pose.
  scene.act(SHOT - 420, 340, { head: -7, lean: 10, ears: 9, brow: 4 }).act(SHOT + 900, 600, { head: 0, lean: 14, ears: 0, brow: 1 });
}

// --- 9: Aussehen ------------------------------------------------------------------------

function looks(scene) {
  title(scene, "Feels like home", "Our own <em>night blue</em>, or a look just like the game’s chat.");
  const { L } = scene, box = rig(scene, { come: "zoom", go: "zoom", size: [L.ui[0], L.props ? L.ui[1] : 284] }), { ui, width, height } = box, OTHER = scene.said("or") - 60;
  const content = () => [
    line("20:14", '@Aria Wind@ leans against the counter. "A mead, please."', "em"),
    line("20:15", FISH, "shout"),
    line("20:16", "@Cira Moss@: Aria, save me a seat! <waves>", "say", { mention: true }),
    line("20:16", "Cira Moss &gt;&gt; Psst. Is that the captain?", "tellc"),
    line("20:17", MUGS, "em"),
  ];
  const front = el("div", "stage"), game = el("div", "stage");
  ui.append(front, game);
  chat(front, [0, 0, width, height]).lines.append(...content());

  gameChat(game, [0, 0, width, height]).lines.append(...content());

  const wipe = el("div", "wipe");
  wipe.style.top = "-12px";
  wipe.style.bottom = "-12px";
  ui.append(wipe);
  const pills = [["Night blue", "left: 0"], ["Game look", "right: 0"]].map(([name, side]) => {
    const pill = el("div", "pill", name);
    pill.style.cssText = `${side}; top: ${height + (L.props ? -44 : 12)}px; z-index: 6`;
    if (L.props) pill.style.cssText = `${side}; top: -38px; z-index: 6`;
    ui.append(pill);
    return pill;
  });
  scene.each(time => {
    const x = track(time, width + 16, [[OTHER, 900, -8], [OTHER + 1250, 600, width * .5]]) + 3 * Math.sin(time / 260) * part(time, OTHER + 1800, 300);
    front.style.clipPath = `inset(-40px ${px(width - x)} -40px -40px)`;
    game.style.clipPath = `inset(-40px -40px -40px ${px(x)})`;
    wipe.style.left = px(x);
    wipe.style.opacity = part(time, OTHER - 220, 200);
    pills[0].style.opacity = .3 + .7 * smooth((x / width - .1) / .35);
    pills[1].style.opacity = .3 + .7 * smooth((.9 - x / width) / .35);
  });
  scene.cue("wipe", OTHER, 900).cue("wipe", OTHER + 1250, 600);
  scene.act(120, 460, { arm: 84, wrist: 12, lookX: 1.5, lookY: -2.2, head: 3 }).act(OTHER, 800, { arm: 58 }).act(OTHER + 1000, 600, { arm: 0, wrist: 0, lookX: 0, lookY: 0, head: 0 });
}

// --- 10: Morgen --------------------------------------------------------------------------

function finale(scene) {
  const { root, L } = scene, [W, H] = L.size, tall = H > W;
  const size = tall ? 250 : 260, big = tall ? 112 : 128, line = tall ? 600 : 620, left = tall ? 0 : 640;
  const mark = emblem(size, "end");
  Object.assign(mark.style, { left: px(tall ? W / 2 - size * .49 : 330), top: px(tall ? 166 : 116) });
  const parts = brand(scene, { mark, big,
    name: { top: px(tall ? 424 : 108), left: px(left) },
    rule: { top: px(tall ? 574 : 270), left: px(tall ? W / 2 - line / 2 : left + 6), width: px(line) },
    slogan: { top: px(tall ? 588 : 284), left: px(left + 6) } });
  const text = el("p", "", "Free plugin for FINAL FANTASY XIV");
  text.style.setProperty("--small", px(tall ? 48 : 42));
  text.style.top = px(tall ? 704 : 428);
  text.style.whiteSpace = "nowrap";

  const address = "github.com/Colvar91/RpCompanion";
  const offer = el("div", "offer", `${icon("install").replace("<svg", `<svg width="${tall ? 50 : 44}" height="${tall ? 50 : 44}"`)}<span></span>`), typed = offer.lastChild;
  offer.style.setProperty("--type", px(tall ? 52 : 46));
  const box = tall ? [60, 788, 960, 112] : [W / 2 - 440, 504, 880, 104];
  place(offer, ...box);
  offer.style.padding = `0 ${tall ? 38 : 34}px`;
  offer.style.gap = "26px";
  const chips = el("div", "chips", ["English", "Deutsch", "Français", "日本語"].map(name => `<span>${name}</span>`).join(""));
  chips.style.setProperty("--chip", px(tall ? 36 : 31));
  chips.style.top = px(tall ? 932 : 638);
  const fine = el("div", "fine", tall ? "Early version. Fan project for Dalamud, not affiliated with Square Enix.<br>FINAL FANTASY XIV © SQUARE ENIX"
    : "Early version. Fan project for Dalamud, not affiliated with Square Enix. FINAL FANTASY XIV © SQUARE ENIX");
  fine.style.setProperty("--fine", px(tall ? 26 : 24));
  fine.style.textAlign = "center";
  fine.style.top = px(tall ? 1034 : 1022);
  root.append(text, offer, chips, fine);
  for (const node of [text, chips, fine]) centred(node, node.offsetWidth, W / 2);
  if (tall) for (const node of [parts.name, parts.slogan]) centred(node, node.offsetWidth, W / 2);

  scene.each(time => {
    const pop = spring(part(time, 120, 700));
    mark.style.transform = `translateY(${px(6 * Math.sin(time / 520))}) scale(${pop.toFixed(4)})`;
    mark.write(time, 260);
    const length = clamp(Math.floor((time - 1500) / 36), 0, address.length);
    typed.innerHTML = address.slice(0, length) + (time < 2900 || Math.floor(time / 500) % 2 ? '<i class="caret" style="width:4px;margin-left:5px;background:var(--gold)"></i>' : "");
    const glow = .5 + .5 * Math.sin((time - 2700) / 318);
    offer.style.boxShadow = `0 14px 60px rgba(20, 8, 20, .55), 0 0 ${px(46 * glow * part(time, 2650, 400))} rgba(255, 190, 100, .8)`;
  });
  [...parts.name.children].forEach((char, i) => scene.enter(char, 250 + i * 32, 800, { opacity: 0, transform: "translateY(60px) rotate(9deg)" }, { opacity: 1, transform: "none" }, SPRING));
  scene.enter(parts.rule, 700, 700, { transform: "scaleX(0)" }, { transform: "scaleX(1)" });
  scene.enter(parts.slogan, 800, 800, { opacity: 0, clipPath: "inset(-20% 100% -20% 0)" }, { opacity: 1, clipPath: "inset(-20% -5% -20% 0)" });
  scene.enter(text, 1100, 700, { opacity: 0, transform: "translateY(30px)" }, { opacity: 1, transform: "none" });
  scene.enter(offer, 1200, 600, { opacity: 0, transform: "scale(.86)" }, { opacity: 1, transform: "none" }, SPRING);
  [...chips.children].forEach((chip, i) => scene.enter(chip, 2700 + i * 90, 600, { opacity: 0, transform: "translateY(34px) scale(.7)" }, { opacity: 1, transform: "none" }, SPRING));
  scene.enter(fine, 3100, 600, { opacity: 0 }, { opacity: 1 }, "linear");

  const [ox, oy] = [box[0] + box[2] / 2, box[1] + box[3] / 2];
  scene.burst(2620, ox, oy, { count: 60, speed: 1200, life: 1300, wide: 1.7 }).cue("quill", 640, 500).cue("sparkle", 2620);
  for (let i = 0; i < address.length; i++) scene.cue("type", 1500 + i * 36, .5);

  // Zum Abschied winkt sie.
  const BYE = scene.said("See");
  scene.act(-200, 1400, { shade: .3 }).act(scene.said("free") - 200, 300, { brow: 4, ears: 8 }).act(scene.said("on") - 100, 420, { arm: 88, wrist: 12, lookX: 1.5, lookY: -2.2, head: 3, ears: 0 });
  scene.act(BYE - 220, 480, { arm: 128, wrist: 6, lookX: 0, lookY: 0, head: -4, brow: 3 });
  for (let i = 0; i < 9; i++) scene.act(BYE + 260 + i * 210, 210, { elbow: i % 2 ? -13 : 17, wrist: i % 2 ? -10 : 16 });
  scene.act(BYE + 2250, 700, { arm: 0, elbow: 0, wrist: 0, brow: 1, head: 0 });
}

// --- Zusammenbau ----------------------------------------------------------------------------

const BUILD = { hook, logo, write: writing, tells: mentions, messenger: windows, snooper: snooping, range: earshot, names: screenshot, look: looks, end: finale };
const TINTS = { hook: ["#e67833", .1], logo: ["#e67833", .08], write: ["#e67833", .2], tells: ["#e8c478", .18], messenger: ["#ff6fae", .24], snooper: ["#e8c478", .16],
  range: ["#3fc2a3", .2], names: ["#8c68f5", .3], look: ["#5d7bff", .2], end: ["#ff9d4a", 0] };

window.setupVideo = async format => {
  await Promise.all([400, 500, 600].map(weight => document.fonts.load(`${weight} 15px UI`)));
  await Promise.all([document.fonts.load("700 23px Title"), document.fonts.load("italic 400 23px Title")]);
  const L = FORMATS[format], [W, H] = L.size, tall = H > W;
  const video = el("div");
  video.id = "video";
  Object.assign(video.style, { width: `${W}px`, height: `${H}px` });
  const backdrop = el("canvas"), front = el("canvas"), stage = el("div", "scene"), flash = el("div", "flash");
  Object.assign(front, { width: W, height: H });
  video.append(backdrop, el("div", "vignette"), stage, front, flash);
  document.body.append(video);
  video.style.setProperty("--big", px(L.big));
  video.style.setProperty("--small", px(L.small));
  video.style.setProperty("--huge", px(tall ? 98 : 90));

  const tl = new Timeline(), world = new World(backdrop, W, H);
  world.home = L.ground;
  const presenter = L.presenter && new Presenter(L.presenter.box);
  const movie = { L, tl, world, stage, presenter, cues: [], bursts: [], waves: [], flashes: [], ink: [], drift: time => 24 * Math.sin(time / 1700), heart: tall ? [540, 420] : [480, 400] };

  let start = 0;
  const scenes = PLAN.map(([name, length, speaks], index) => {
    const scene = new Scene(movie, name, start, start + length);
    scene.speaks = speaks;
    scene.camera = Math.max(0, index - 1) * L.spacing;
    scene.place = scene.camera + L.props;   // wo in der Welt die Kulisse der Szene steht
    start += length;
    return scene;
  });
  tl.duration = start;
  for (const scene of scenes) BUILD[scene.name](scene);
  const by = Object.fromEntries(scenes.map(scene => [scene.name, scene]));
  if (presenter) {
    front.before(presenter.canvas);
    await presenter.load();
    for (const scene of scenes) presenter.say(NARRATION[scene.name].sounds, scene.start + scene.speaks);
    tl.each(time => presenter.draw(time));
    // Im Auftakt steht schon groß da, was sie sagt.
    for (const scene of scenes.slice(1)) subtitles(front, tl, L.speech, NARRATION[scene.name].words, scene.start + scene.speaks, scene.end, scene.open && scene.start + scene.open);
  }

  // Die Kulisse.
  const put = (scene, offset, draw) => world.props.push([scene.place + offset, draw]);
  world.props.unshift([by.logo.camera + (tall ? 0 : 420), PROPS.tavern(tall ? 3 : 3.1)]);
  put(by.logo, tall ? -430 : -330, PROPS.lamp(170));
  put(by.write, tall ? -330 : -150, PROPS.windmill(tall ? .8 : .95));
  put(by.write, tall ? 260 : 190, PROPS.cottage(.9));
  put(by.tells, -240, PROPS.cottage(.95));
  put(by.tells, 90, PROPS.lamp(165));
  put(by.tells, 300, PROPS.cottage(.8, -1));
  put(by.messenger, tall ? 300 : 230, PROPS.windmill(.85));
  put(by.messenger, -230, PROPS.cottage(1, -1));
  put(by.names, tall ? 0 : 60, PROPS.crystals);
  put(by.look, -210, PROPS.lamp(165));
  put(by.look, 130, PROPS.cottage(1));
  world.props.push([by.end.camera, PROPS.campfire(tall ? 1.15 : 1.05)]);
  world.flats.push([by.logo.camera + (tall ? 0 : 420), 500], [by.end.camera, 800]);
  world.meteors.push(500, by.logo.start + 1500, by.tells.start + 200, by.names.start + 2700, by.look.start + 1500);

  for (const scene of scenes.slice(2)) if (scene.name !== "snooper") movie.cues.push(["whoosh", scene.start - 300, 1]);

  const camera = time => {
    const moves = scenes.slice(2).map(({ start, camera }) => [start - 420, 1000, camera]);
    // Zum Auftakt sieht man nur Himmel, dann senkt sich der Blick auf die Taverne.
    const ground = track(time, L.ground + H * .75, [[by.logo.start - 120, 1500, L.ground - (tall ? 60 : 0)], [by.write.start - 300, 900, L.ground],
      [by.range.start - 420, 1000, by.range.ground], [by.names.start - 420, 1000, L.ground], [by.end.start - 300, 1300, tall ? 1480 : 960]]);
    const dim = track(time, .12, [[by.logo.start - 100, 300, 0], [by.write.start - 200, 600, .3], [by.snooper.start - 300, 200, 0], [by.snooper.start + by.snooper.open, 600, .22], [by.range.start - 200, 600, .1],
      [by.names.start - 200, 600, .3], [by.end.start - 300, 900, 0]]);
    const scene = scenes.findLast(({ start }) => time >= start - 200) ?? scenes[0], before = scenes[Math.max(0, scenes.indexOf(scene) - 1)];
    const blend = part(time, scene.start - 200, 600), [tint, alpha] = TINTS[scene.name], [old, faded] = TINTS[before.name];
    const lens = scene.name === "snooper" && time >= scene.start - 60 && time < scene.start + by.snooper.open + 700 ? by.snooper.lens(time - scene.start) : {};
    return { x: track(time, 0, moves) + movie.drift(time), ground, dim, dawn: smooth((time - by.look.start - 1200) / 5200),
      tint: scene === before ? tint : mixHex(old, tint, blend), tintAlpha: lerp(faded, alpha, blend), ...lens };
  };
  const mixHex = (a, b, t) => "#" + hex(a).map((v, i) => Math.round(lerp(v, hex(b)[i], t)).toString(16).padStart(2, "0")).join("");

  const pen = front.getContext("2d");
  tl.each(time => {
    for (const { root, start, end } of scenes) root.style.display = time >= start - 450 && time < end + 120 ? "" : "none";
    world.draw(time, camera(time));
    pen.setTransform(1, 0, 0, 1, 0, 0);
    pen.clearRect(0, 0, W, H);
    for (const draw of movie.ink) { pen.save(); draw(pen, time); pen.restore(); }
    for (const { at, x, y, radius, colour } of movie.waves) {
      const t = (time - at) / 700;
      if (t <= 0 || t >= 1) continue;
      pen.strokeStyle = fade(colour, .8 * (1 - t) ** 1.6);
      pen.lineWidth = 16 * (1 - t) + 1;
      pen.beginPath(); pen.arc(x, y, radius * outExpo(t * .8), 0, 7); pen.stroke();
    }
    movie.bursts.forEach(({ at, x, y, count = 40, speed = 900, life = 900, size = 1, wide = 1, colours = ["#ffcf8f", "#ff9d4a", "#fff3d6", "#e8c478"] }, seed) => {
      const t = (time - at) / life;
      if (t <= 0 || t >= 1) return;
      const seconds = (time - at) / 1000, slow = (1 - Math.exp(-4.2 * seconds)) / 4.2;
      for (let i = 0; i < count; i++) {
        const angle = 2 * Math.PI * rnd(i, seed + 70), force = speed * (.2 + .8 * rnd(i, seed + 80));
        const alpha = (1 - t) ** 1.4 * (.6 + .4 * Math.sin(time / 40 + i)), r = size * (3 + 9 * rnd(i, seed + 90)) * (1 - .6 * t);
        const px_ = x + Math.cos(angle) * force * slow * wide, py = y + Math.sin(angle) * force * slow + 320 * seconds * seconds;
        pen.globalAlpha = clamp(alpha, 0, 1);
        if (i % 3) { pen.fillStyle = colours[i % colours.length]; pen.beginPath(); pen.arc(px_, py, r * .42, 0, 7); pen.fill(); }
        else world.sparkle(px_, py, r * 1.7, colours[i % colours.length], pen);
      }
      pen.globalAlpha = 1;
    });
    flash.style.opacity = Math.max(0, ...movie.flashes.map(([at, strength, duration]) => time < at ? 0 : strength * (1 - part(time, at, duration)) ** 1.8));
  });

  window.seek = time => tl.seek(time);
  seek(0);
  const voice = presenter ? scenes.map(({ name, start, speaks }) => ({ at: start + speaks, from: NARRATION[name].from, length: NARRATION[name].length })) : [];
  return { size: L.size, duration: tl.duration, voice, cues: movie.cues.sort((a, b) => a[1] - b[1]), scenes: scenes.map(({ name, start, end }) => ({ name, start, end })) };
};

// Im Browser ansehen: ?format=tiktok&play oder ?format=x&at=9000
const query = new URLSearchParams(location.search);
if (query.has("format")) {
  setupVideo(query.get("format")).then(({ duration }) => {
    const from = +(query.get("at") ?? 0);
    seek(from);
    if (!query.has("play")) return;
    const start = performance.now();
    const frame = now => { seek((from + now - start) % duration); requestAnimationFrame(frame); };
    requestAnimationFrame(frame);
  });
}

})();
