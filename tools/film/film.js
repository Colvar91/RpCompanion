// Der Vorstellungsfilm für TikTok (1080 x 1920): Ein Geschichtenbuch erzählt, was RP Companion kann.
// Die Kulissen stehen in sets.js, der Schnittplan in plan.js. Fenster, Texte und Figuren sind dieselben
// wie in den README-Bildern (../preview). Zeiten in einer Szene zählen ab ihrem Beginn.
//
// Alles hängt nur von der Zeit ab: seek(ms) stellt jedes Bild genau her. Was klingen soll, meldet
// eine Szene mit cue(); soundtrack.py macht daraus den Ton.

import * as THREE from "three";
import { TTFLoader } from "three/addons/loaders/TTFLoader.js";
import { Font } from "three/addons/loaders/FontLoader.js";
import { Book, pageHeight, Room, spring as paperSpring } from "./book.js";
import { lerp, rnd, star } from "./paper.js";
import { LEAD, LENGTH, MARK, PLAN, START, VOICE, yalms } from "./plan.js";
import { build } from "./sets.js";
import { Stage } from "./stage.js";

const W = 1080, H = 1920, SCALE = 2.4, UI = 400;   // so breit ist ein Fenster, bevor es vergrößert wird

// --- Bewegung ---------------------------------------------------------------------

const EXPO = "cubic-bezier(.16, 1, .3, 1)", IN = "cubic-bezier(.6, 0, .9, .4)";
const part = (time, at, duration) => clamp((time - at) / duration, 0, 1);
const outExpo = t => t >= 1 ? 1 : 1 - 2 ** (-10 * t);
const inCubic = t => t * t * t;
const inOut = t => t < .5 ? 4 * t * t * t : 1 - (-2 * t + 2) ** 3 / 2;
const spring = t => t <= 0 ? 0 : t >= 1 ? 1 : 1 - Math.exp(-6.2 * t) * Math.cos(11 * t);
const SPRING = `linear(${Array.from({ length: 41 }, (_, i) => spring(i / 40).toFixed(4)).join(", ")})`;
/** Ein Wert, der nacheinander neue Ziele ansteuert: [ab wann, wie lange, wohin]. */
const track = (time, value, steps) => steps.reduce((now, [at, duration, to]) => lerp(now, to, inOut(part(time, at, duration))), value);
const px = value => `${value.toFixed(2)}px`;
const hex = colour => [1, 3, 5].map(i => parseInt(colour.slice(i, i + 2), 16));
const mix = (a, b, t) => `rgb(${hex(a).map((v, i) => Math.round(lerp(v, hex(b)[i], t))).join(",")})`;
const fade = (colour, alpha) => `rgba(${hex(colour).join(",")},${alpha})`;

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
const NIB = [37, 88], ROWS = [[35.2, 50], [46.2, 42], [57.2, 34]];

function emblem(size, id) {
  const node = el("div", "", `<svg class="mark" width="${size}" height="${size}" viewBox="0 0 100 100" style="overflow:visible;display:block">
    <defs><linearGradient id="ink-${id}" x1="0" y1="0" x2="0" y2="100" gradientUnits="userSpaceOnUse"><stop stop-color="#ffb566"/><stop offset="1" stop-color="#e06028"/></linearGradient></defs>
    <path fill="url(#ink-${id})" d="M27 17H65A17 17 0 0 1 82 34V54A17 17 0 0 1 65 71H41L15 89L22 70A17 17 0 0 1 10 54V34A17 17 0 0 1 27 17Z"/>
    ${ROWS.map(([y, end]) => `<path class="row" d="M22.2 ${y}H${end - 2.2}" stroke="#a84a22" stroke-width="4.5" stroke-linecap="round" pathLength="1" stroke-dasharray="1 2" stroke-dashoffset="1"/>`).join("")}
    <g class="feather">${FEATHER}</g><path class="star" fill="#ffd98a" d="M16 3.5L17.6 9.5 23.5 11 17.6 12.6 16 18.5 14.4 12.6 8.5 11 14.4 9.5z"/></svg>`).firstChild;
  const rows = [...node.querySelectorAll(".row")], feather = node.querySelector(".feather"), twinkle = node.querySelector(".star");
  /** Die Feder schreibt drei Zeilen und fällt dann an ihren Platz. */
  node.write = (time, at) => {
    const step = 150, come = outExpo(part(time, at, 420));
    let x = lerp(150, 20, come), y = lerp(-60, ROWS[0][0], come);
    ROWS.forEach(([row, end], i) => {
      const begin = at + 320 + i * step, done = inOut(part(time, begin, step - 30));
      rows[i].style.strokeDashoffset = 1 - done;
      if (time < begin) return;
      const next = ROWS[i + 1], back = next ? inOut(part(time, begin + step - 40, 40)) : 0;
      x = lerp(lerp(20, end, done), 20, back);
      y = lerp(row, next?.[0] ?? row, back) + Math.sin(time / 16) * .8 * (done < 1);
    });
    const rest = spring(part(time, at + 320 + 3 * step, 520)), turn = lerp(30 * (1 - come) + 6 * Math.sin(time / 45) * (1 - rest), 0, rest);
    x = lerp(x, NIB[0], rest); y = lerp(y, NIB[1], rest);
    feather.setAttribute("transform", `translate(${(x - NIB[0]).toFixed(2)} ${(y - NIB[1]).toFixed(2)}) rotate(${turn.toFixed(2)} ${NIB[0]} ${NIB[1]})`);
    feather.style.opacity = part(time, at, 80);
    const shine = spring(part(time, at + 880, 500)) * (1 + .14 * Math.sin(time / 260));
    twinkle.setAttribute("transform", `translate(16 11) scale(${shine.toFixed(3)}) rotate(${(8 * Math.sin(time / 500)).toFixed(2)}) translate(-16 -11)`);
  };
  return node;
}

// --- Szenen ------------------------------------------------------------------------

class Scene {
  constructor(movie, name, length) {
    Object.assign(this, { movie, name, length, start: START[name], end: START[name] + length, mark: MARK[name] ?? {} });
    this.root = el("div", `scene ${name}`);
    movie.layer.append(this.root);
  }

  // Dieselben Aufrufe wie bei Timeline, damit die Bauteile aus engine.js hier genauso laufen.
  to(node, at, duration, from, to, easing) { this.movie.tl.to(node, this.start + at, duration, from, to, easing); return this; }
  show(node, at, duration = 250) { return this.to(node, at, duration, { opacity: 0 }, { opacity: 1 }, "linear"); }
  hide(node, at, duration = 250) { return this.to(node, at, duration, { opacity: 1 }, { opacity: 0 }, "linear"); }
  each(hook) { this.movie.tl.each(time => { if (time >= this.start - 800 && time <= this.end + 300) hook(time - this.start); }); return this; }

  /** Wie to, aber das Element steht vorher schon auf "from". */
  enter(node, at, duration, from, to = { opacity: 1, transform: "none" }, easing = SPRING) { Object.assign(node.style, from); return this.to(node, at, duration, from, to, easing); }

  cue(sound, at, value = 1) { this.movie.cues.push([sound, this.start + at, value]); return this; }
  burst(at, x, y, options = {}) { this.movie.bursts.push({ at: this.start + at, x, y, ...options }); return this; }
  wave(at, x, y, radius, colour = "#ffd98a") { this.movie.waves.push({ at: this.start + at, x, y, radius, colour }); return this; }
  flash(at, strength, duration = 380) { this.movie.flashes.push([this.start + at, strength, duration]); return this; }
}

/** Der gesprochene Satz als Untertitel: Jedes Wort erscheint, wenn es fällt. skip: Sätze, die die Überschrift schon zeigt. */
function captions(scene, top, { skip = 0, keys = /$^/, last = scene.length - LEAD + 40 } = {}) {
  const { sentences } = scene.movie.voice[scene.name], rest = sentences.slice(skip), when = at => VOICE + at * 1000;
  rest.forEach((sentence, i) => {
    const line = el("div", "caption");
    line.style.top = px(top);
    sentence.forEach(([word, at], k) => {
      const node = el("span", keys.test(word) ? "lit" : "", word);
      line.append(node, k < sentence.length - 1 ? " " : "");
      scene.enter(node, when(at) - 70, 420, { opacity: 0, transform: "translateY(22px) scale(.86)" });
    });
    scene.root.append(line);
    const gone = rest[i + 1] ? when(rest[i + 1][0][1]) - 210 : last;
    scene.to(line, gone, 170, { opacity: 1, transform: "none" }, { opacity: 0, transform: "translateY(-22px)" }, IN);
  });
}

/** Überschrift: Die Wörter steigen auf, darunter zieht sich ein goldener Strich mit Stern. */
function title(scene, heading, { at = -60, top = 176, size = 98, ...options } = {}) {
  const box = el("div", "title", `<h2 style="font-size:${size}px">${heading.split(" ").map(word => `<span><b>${word}</b></span>`).join(" ")}</h2>
    <svg class="rule" width="520" height="26" viewBox="-260 -13 520 26"><g fill="none" stroke="#e8c478" stroke-width="4" stroke-linecap="round"><path d="M-24 0C-90 -9 -170 8 -250 0" pathLength="1" stroke-dasharray="1 2"/><path d="M24 0C90 9 170 -8 250 0" pathLength="1" stroke-dasharray="1 2"/></g><path class="tip" fill="#ffd98a" d="${star(0, 0, 13)}"/></svg>`);
  box.style.top = px(top);
  scene.root.append(box);
  box.querySelectorAll("b").forEach((word, i) => scene.enter(word, at + i * 70, 700, { transform: "translateY(120%) rotate(6deg)" }, { transform: "none" }, EXPO));
  const strokes = box.querySelectorAll("g path"), tip = box.querySelector(".tip");
  scene.each(time => {
    const drawn = outExpo(part(time, at + 260, 800));
    for (const stroke of strokes) { stroke.style.strokeDashoffset = 1 - drawn; stroke.style.opacity = drawn ? 1 : 0; }
    tip.setAttribute("transform", `scale(${spring(part(time, at + 200, 600)).toFixed(3)}) rotate(${(90 * outExpo(part(time, at + 200, 900))).toFixed(1)})`);
  });
  scene.to(box, scene.length - LEAD + 40, 220, { opacity: 1, transform: "none" }, { opacity: 0, transform: "translateY(-60px)" }, IN);
  captions(scene, top + size * 1.12 + 62, options);
  return box;
}

/** Ein Fenster, das aus dem Buch aufsteigt und vor dem Umblättern wieder zuklappt. */
function rig(scene, { top = 500, height = 250, at = -40, until = scene.length - LEAD - 10, left = 60, width = UI, scale = SCALE, tilt = 1, from = "book" } = {}) {
  const node = el("div", "rig"), ui = el("div", "ui");
  Object.assign(node.style, { left: px(left), top: px(top), width: px(width * scale), height: px(height * scale) });
  // zoom statt scale(): Sonst zeichnet der Browser die Schrift klein und vergrößert sie unscharf.
  Object.assign(ui.style, { width: px(width), height: px(height), zoom: scale });
  node.append(ui);
  scene.root.append(node);
  const box = { node, ui, width, height, pose: () => ({}) };
  scene.each(time => {
    const a = outExpo(part(time, at, 950)), lift = 1 - a, b = inCubic(part(time, until, 340));
    const { x = 0, y = 0, scale: more = 1, turn = 0, opacity = 1, lean = 0 } = box.pose(time);
    const ry = tilt * 3.4 * Math.sin(time / 1500 + scene.start / 900) + (from === "side" ? lift * 50 : 0), rx = tilt * 1.6 * Math.cos(time / 1200) + lean;
    const shiftX = (from === "side" ? lift * 900 : 0), shiftY = from === "book" ? lift * (1330 - top - height * scale / 2) : 0;
    node.style.transform = `perspective(2400px) translate(${px(x + shiftX)}, ${px(y + shiftY + b * 420 + 5 * Math.sin(time / 800))}) rotateY(${ry.toFixed(3)}deg) rotateX(${(rx + (from === "book" ? -62 * lift : 0) + 74 * b).toFixed(3)}deg) rotate(${(turn - (from === "book" ? 7 * lift : 0)).toFixed(3)}deg) scale(${(more * (from === "book" ? .18 + .82 * a : 1) * (1 - .45 * b)).toFixed(4)})`;
    node.style.opacity = opacity * clamp(a * 2.2, 0, 1) * (1 - part(time, until + 110, 220));
    node.style.visibility = time < at ? "hidden" : "";
  });
  if (from === "book") scene.cue("window", at + 20).burst(at + 60, W / 2, 1330, { count: 44, speed: 1100, life: 1100, rise: 900, wide: .8 });
  return Object.assign(box, {
    spot: (inner, x, y) => within(inner, ui, x, y),
    screen: ([x, y]) => [left + x * scale, top + y * scale],
  });
}

// --- 1: Das Limit -------------------------------------------------------------------------

function hook(scene) {
  const { root, movie, mark: { limit, lift } } = scene, { voice } = movie;
  const small = el("small", "", "POV: you roleplay in FINAL FANTASY XIV");
  small.style.top = "206px";
  root.append(small);
  // Der erste Satz steht von Anfang an da: Schon das erste Bild muss etwas sagen.
  const lines = [["Your character has", "a story to tell."], ["But the chat cuts", "it off mid-sentence."]].map((rows, i) => {
    const node = el("h1", i ? "torn" : "", rows.map(row => row.split(" ").map(word => `<b>${word}</b>`).join(" ")).join("<br>"));
    node.style.top = "276px";
    root.append(node);
    return node;
  });
  const [first, second] = voice.hook.sentences.map(sentence => sentence.map(([, at]) => VOICE + at * 1000));
  lines[0].querySelectorAll("b").forEach((word, i) => scene.to(word, first[i] - 40, 360, { transform: "translateY(-10px) scale(1.07)", color: "#ffd98a" }, { transform: "none", color: "#faf4e8" }, "ease-out"));
  scene.to(lines[0], second[0] - 200, 150, { opacity: 1, transform: "none" }, { opacity: 0, transform: "translateY(-50px) scale(.96)" }, IN);
  lines[1].querySelectorAll("b").forEach((word, i) => scene.enter(word, second[i] - 60, 420, { opacity: 0, transform: "translateY(46px) rotate(5deg) scale(.8)" }));

  const box = [60, 640, 960, 176], frame = place(el("div", "box"), ...box), run = el("div", "run");
  frame.append(run, el("div", "veil"));
  const meter = place(el("div", "meter"), box[0] + 8, box[1] + box[3] + 32, box[2] - 300, 14), fill = el("i"), count = el("div", "count");
  meter.append(fill);
  Object.assign(count.style, { right: px(W - box[0] - box[2] + 8), top: px(box[1] + box[3] + 18) });
  root.append(frame, meter, count);

  const stop = POST.indexOf("yet to meet") + 8, begin = stop - 40, { letters } = movie;
  scene.each(time => {
    const length = Math.min(stop, begin + Math.floor(Math.max(0, time + 120) / (limit + 120) * (stop - begin))), full = length === stop, used = 500 - (stop - length);
    run.innerHTML = colour(POST.slice(0, length), true) + '<i class="caret"></i>';
    const tone = mix("#e8c478", "#ff4d3d", full ? 1 : smooth((used - 470) / 30) * .7);
    fill.style.background = count.style.color = tone;
    fill.style.transform = `scaleX(${used / 500})`;
    count.textContent = `${used} / 500`;
    frame.style.borderColor = full ? tone : "";
    frame.style.boxShadow = full ? "0 30px 90px rgba(3, 2, 9, .85), 0 0 80px rgba(255, 77, 61, .4)" : "";
    const after = time - limit, shake = after > 0 ? 30 * Math.exp(-after / 140) * Math.sin(after / 17) : 0;
    const nudge = letters.reduce((sum, { born }) => sum + (time > born ? 5 * Math.exp(-(time - born) / 40) : 0), 0), gone = inCubic(part(time, lift + 60, 420));
    for (const node of [frame, meter, count]) { node.style.transform = `translate(${px(shake + nudge)}, ${px(-120 * gone)}) scale(${(1 - .3 * gone).toFixed(4)})`; node.style.opacity = 1 - gone; }
    small.style.opacity = 1 - part(time, lift, 300);
  });
  scene.to(lines[1], lift + 80, 320, { opacity: 1, transform: "none" }, { opacity: 0, transform: "translateY(-70px)" }, IN);

  for (let i = 0; i < stop - begin; i++) scene.cue("type", i * limit / (stop - begin), .6 + .4 * rnd(i, 167));
  for (const { born, lands } of letters) { scene.cue("pop", born, .5); scene.cue("tick", lands, .5); }
  scene.cue("limit", limit).cue("rise", lift - 50, 900);
}

/** Die Buchstaben hinter dem Limit: fallen als Körper auf die Seiten und wirbeln später hinauf zum Zeichen. */
function spill(movie, font) {
  const { limit, lift } = MARK.hook, { stage } = movie, stop = POST.indexOf("yet to meet") + 8;
  const chars = [...POST.slice(stop, stop + 90)].filter(char => char !== " ").slice(0, 54), cache = new Map(), root = new THREE.Group();
  const tones = { s: new THREE.MeshLambertMaterial({ color: "#fff6e6", emissive: "#4a3a2a" }), o: new THREE.MeshLambertMaterial({ color: "#ff7a2e", emissive: "#6a2206" }) };
  const glow = new THREE.MeshBasicMaterial({ color: new THREE.Color("#ffc46a").multiplyScalar(2.2) });
  movie.letters = chars.map((char, i) => {
    if (!cache.has(char)) {
      const geometry = new THREE.ExtrudeGeometry(font.generateShapes(char, .27), { depth: .05, bevelEnabled: true, bevelThickness: .008, bevelSize: .006, bevelSegments: 2, curveSegments: 5 });
      geometry.center();
      cache.set(char, geometry);
    }
    const mesh = new THREE.Mesh(cache.get(char), tones[i < 3 ? "s" : "o"]), born = limit + 40 + i * 34;
    mesh.castShadow = true;
    mesh.visible = false;
    root.add(mesh);
    // Landeplatz auf den Seiten, gleichmäßig gestreut.
    const a = i * 2.39996, r = Math.sqrt((i + .6) / chars.length), to = [1.75 * r * Math.cos(a) + .12 * (rnd(i, 170) - .5), 0, .25 + .98 * r * Math.sin(a)];
    to[1] = pageHeight(to[0]) + .035;
    return { mesh, born, to, lands: born + 660 + 120 * rnd(i, 171), yaw: -1 + 2 * rnd(i, 172), spin: [6 * (rnd(i, 173) - .5), 5 * (rnd(i, 174) - .5), 7 * (rnd(i, 175) - .5)], i };
  });
  movie.stage.scene.add(root);
  return time => {
    root.visible = time > limit && time < START.logo + 60;
    if (!root.visible) return;
    const from = stage.world(930, 730, 1.0), heart = stage.world(540, 430, .2);
    for (const { mesh, born, to, lands, yaw, spin, i } of movie.letters) {
      mesh.visible = time > born;
      if (!mesh.visible) continue;
      const t = part(time, born, lands - born), hop = part(time, lands, 260), hop2 = part(time, lands + 260, 150), up = inCubic(part(time, lift + i * 5, 760));
      let x = lerp(from[0], to[0], t), z = lerp(from[2], to[2], t), y = from[1] + (to[1] - from[1]) * t * t + 1.25 * 4 * t * (1 - t) * .55;
      y += .30 * 4 * hop * (1 - hop) + .07 * 4 * hop2 * (1 - hop2);
      const wild = 1 - t * .72 - .28 * part(time, lands, 260);
      mesh.rotation.set(lerp(-Math.PI / 2, 0, 0) * (1 - wild) + spin[0] * wild * 2, spin[1] * wild * 2, yaw * (1 - wild) + spin[2] * wild);
      mesh.material = up > .12 ? glow : tones[i < 3 ? "s" : "o"];
      if (up > 0) {
        // Ein Wirbel, der enger wird, je höher er steigt.
        const angle = 7 * up + i * .6, wide = (1 - up) * up * 4 * .8;
        x = lerp(x, heart[0], up) + wide * Math.cos(angle); z = lerp(z, heart[2], up) + wide * .6 * Math.sin(angle); y = lerp(y, heart[1], up);
        mesh.rotation.x += 6 * up; mesh.rotation.y += 5 * up;
      }
      mesh.position.set(x, y, z);
      mesh.scale.setScalar(Math.max(.01, part(time, born, 90) * (1 - .8 * up) * (1 - part(up, .97, .03))));
    }
  };
}

// --- 2 und 14: Zeichen und Schriftzug --------------------------------------------------------

function brand(scene, { size, mark: [markX, markY], name, big = 122 }) {
  const { root } = scene, mark = emblem(size, scene.name), heading = el("h1"), rule = el("div", "line"), slogan = el("h3", "", "Your story, your voice");
  root.classList.add("brand");
  heading.innerHTML = [..."RP Companion"].map(char => `<b>${char}</b>`).join("");
  heading.style.cssText = `top: ${name}px; font-size: ${big}px`;
  rule.style.top = px(name + big * 1.24);
  slogan.style.top = px(name + big * 1.24 + 10);
  Object.assign(mark.style, { left: px(markX - size * .48), top: px(markY - size * .46), transformOrigin: "48% 50%" });
  root.append(heading, rule, slogan, mark);
  return { mark, heading, rule, slogan };
}

function logo(scene) {
  const { root } = scene, [hx, hy] = [540, 400], { mark, heading, rule, slogan } = brand(scene, { size: 400, mark: [hx, hy], name: 622 });
  scene.each(time => {
    const pop = spring(part(time, 0, 700));
    mark.style.transform = `translateY(${px(7 * Math.sin(time / 500))}) scale(${pop.toFixed(4)}) rotate(${(-14 * (1 - pop)).toFixed(2)}deg)`;
    mark.write(time, 200);
    const out = inCubic(part(time, scene.length - LEAD + 30, 260));
    root.style.transform = `scale(${(1 + .03 * part(time, 0, scene.length) + .25 * out).toFixed(4)})`;
    root.style.transformOrigin = "50% 32%";
    root.style.opacity = 1 - out;
  });
  [...heading.children].forEach((char, i) => scene.enter(char, 330 + i * 38, 800, { opacity: 0, transform: "translateY(80px) rotate(9deg)" }));
  scene.enter(rule, 900, 700, { transform: "scaleX(0)" }, { transform: "scaleX(1)" }, EXPO);
  scene.enter(slogan, 1000, 800, { opacity: 0, clipPath: "inset(-20% 100% -20% 0)" }, { opacity: 1, clipPath: "inset(-20% -5% -20% 0)" }, EXPO);
  captions(scene, 918, { skip: 1, keys: /roleplayers/, last: scene.length - 300 });
  scene.flash(0, .75, 520).burst(0, hx, hy, { count: 130, speed: 1500, life: 1600, size: 1.5 }).wave(0, hx, hy, 900).wave(130, hx, hy, 620, "#ff9d4a")
    .cue("boom", 0).cue("quill", 520, 450).cue("sparkle", 1080);
}

// --- 3: Schreiben -------------------------------------------------------------------------

function writing(scene) {
  const { mark: { type, press, join } } = scene;
  title(scene, "Write freely", { skip: 1, keys: /10,000|Enter|single|post/ });
  const box = rig(scene, { height: 272, top: 486 }), { ui, width, height } = box, { lines } = chat(ui, [0, 0, width, height], { channel: "Emote" });
  lines.append(line("20:14", JUG), line("20:15", '@Cira Moss@ pushes the door open and shakes off the snow. "Is there still a seat?"', "em"));
  const split = cutAt(POST.length), block = line("20:16", "Aria Wind " + POST.slice(0, split), "em"), paragraph = block.querySelector("p");
  lines.append(block);
  const firstHeight = block.offsetHeight, second = el("span", "", colour(POST.slice(split), true));
  paragraph.append(second);
  const fullHeight = block.offsetHeight;
  block.style.height = block.style.opacity = second.style.opacity = 0;
  scene.to(block, press + 160, 420, { height: "0px" }, { height: px(firstHeight) }, EXPO).show(block, press + 200, 240);
  scene.to(block, join, 460, { height: px(firstHeight) }, { height: px(fullHeight) }, EXPO).show(second, join + 80, 300);

  const writer = place(el("div", "window writer"), 9, 24, width - 18, height - 42), count = el("div", "count"), text = el("div", "text"), bar = el("div", "bar", "Emote");
  bar.append(count, el("div", "x", icon("close")));
  writer.append(bar, text);
  ui.append(writer);
  scene.enter(writer, 340, 420, { opacity: 0, transform: "translateY(34px) scale(.9)" });
  const pace = (press - 700 - type) / POST.length, page = el("div"), typedAt = time => clamp(Math.floor((time - type) / pace), 0, POST.length);
  text.append(page);
  text.style.overflow = "hidden";
  const write = length => { page.innerHTML = colour(POST.slice(0, length), true, cutAt(length)) + '<i class="caret"></i>'; };

  // Wird der Text länger als das Feld, rollt er weich mit. Wie weit, steht für jede Länge vorher fest.
  text.style.height = px(height - 42 - 50);
  const room = text.clientHeight - parseFloat(getComputedStyle(text).paddingTop) - parseFloat(getComputedStyle(text).paddingBottom);
  const need = Array.from({ length: POST.length + 1 }, (_, length) => { write(length); return Math.max(0, page.offsetHeight - room); });
  const scroll = time => { let sum = 0; for (let i = 0; i < 16; i++) sum += need[typedAt(time - i * 14)]; return sum / 16; };

  page.innerHTML = colour(POST, true, split);
  const [x, y] = box.spot(page.querySelector(".cut"), 0, 0), hint = el("div", "pill", "Part 2 starts here"), typed = type + pace * POST.length;
  hint.style.left = px(clamp(x - 70, 14, width - 165));
  ui.append(hint);
  scene.each(time => {
    const length = typedAt(time), up = scroll(time);
    count.textContent = `${length}/10000${cutAt(length) ? " (2 msgs)" : ""}`;
    write(length);
    page.style.transform = `translateY(${px(-up)})`;
    hint.style.top = px(y + 25 - up);
  });
  const cutTime = type + pace * 300;
  scene.enter(hint, cutTime, 420, { opacity: 0, transform: "translateY(-10px) scale(.8)" }).hide(hint, press - 60, 140);

  const key = el("div", "key", "Enter ↵");
  key.style.cssText = `right: 24px; top: ${height - 46}px; z-index: 5`;
  ui.append(key);
  scene.enter(key, press - 640, 420, { opacity: 0, transform: "translateY(26px)" });
  scene.to(key, press - 60, 90, { transform: "none" }, { transform: "translateY(5px) scale(.93)" });
  scene.to(writer, press + 60, 300, { opacity: 1, transform: "none" }, { opacity: 0, transform: "translateY(40px) scale(.9)" }, "cubic-bezier(.5, 0, .9, .5)").hide(key, press + 90, 200);
  const at = box.screen(box.spot(key));
  scene.burst(press, ...at, { count: 70, speed: 1100, life: 900 }).wave(press, ...at, 380);
  const pill = el("div", "pill", "2 messages, shown as one post");
  pill.style.cssText = "right: 14px; bottom: 10px; z-index: 6";
  ui.append(pill);
  scene.enter(pill, join + 450, 500, { opacity: 0, transform: "translateY(16px) scale(.85)" });
  for (let at = type; at < typed; at += 46) scene.cue("type", at, .3 + .3 * rnd(at, 168));
  scene.cue("cut", cutTime).cue("key", press).cue("send", press + 180).cue("send", join + 20, 1.2).cue("sparkle", join + 450, .6);
}

// --- 4: Ansprache und Flüstern ----------------------------------------------------------------

function mentions(scene) {
  const { mark: { mention: MENTION, tab: TAB, click: CLICK } } = scene;
  title(scene, "Never miss your name", { skip: 1, size: 92, keys: /Mentions|tab/ });
  const box = rig(scene), { ui, width, height } = box, { lines, tabs, strip, push, log, channel, field } = chat(ui, [0, 0, width, height]);
  lines.append(line("20:13", '@Cira Moss@ hums a tune. "What a night."', "em"), line("20:13", FISH, "shout"), line("20:14", JUG),
    line("20:15", '@Aria Wind@ leans against the counter. "One mead, please."', "em"));
  const call = lines.appendChild(line("20:16", "", "say", { mention: true }));
  call.querySelector("p").innerHTML = 'Cira Moss: <span class="own" style="display:inline-block">Aria</span>, save me a seat! <span class="o">&lt;waves&gt;</span>';
  const mark = call.querySelector(".mark"), own = call.querySelector(".own"), [mx, my] = box.screen(box.spot(own));
  arrive(scene, call, MENTION);
  scene.to(mark, MENTION + 60, 1100, { backgroundColor: "rgba(255, 214, 130, .95)" }, { backgroundColor: "rgba(232, 196, 120, .24)" }, "ease-out");
  scene.to(own, MENTION + 60, 900, { transform: "scale(1.7)", color: "#fff3cf" }, { transform: "none", color: "#ffe9b8" }, SPRING);
  scene.burst(MENTION + 80, mx, my, { count: 80, speed: 1200, life: 1100 }).wave(MENTION + 60, mx, my, 520).cue("bell", MENTION);

  const whisper = el("div", "tab tell"), face = el("i"), dot = el("div", "unread"), shut = el("div", "shut", icon("close")), divider = el("div", "split");
  face.style.opacity = shut.style.opacity = divider.style.opacity = 0;
  whisper.append(face, el("b", "", "Cira"), dot, shut);
  strip.insertBefore(divider, push);
  strip.insertBefore(whisper, push);
  scene.enter(whisper, TAB, 480, { opacity: 0, transform: "translateX(-26px) scale(.7)" }).to(divider, TAB, 300, { opacity: 0 }, { opacity: .6 }).to(dot, TAB + 160, 500, { transform: "scale(3.4)" }, { transform: "scale(1)" });
  const [tx, ty] = box.screen(box.spot(whisper));
  scene.wave(TAB + 60, tx, ty, 260, "#ffa6cc").burst(TAB + 60, tx, ty, { count: 30, speed: 700, life: 800, colours: ["#ff8fc0", "#ffd3e6", "#ffd98a"] }).cue("tab", TAB);

  const talk = el("div", "lines");
  talk.style.opacity = 0;
  log.append(talk);
  talk.append(line("19:58", "Cira Moss &gt;&gt; Nearly there. Is it busy tonight?", "tellc"), line("19:59", "&gt;&gt; Cira Moss: Packed. Hurry!", "tellc"), line("20:16", "Cira Moss &gt;&gt; Psst. Is that the captain?", "tellc"));
  const reply = talk.appendChild(line("20:17", "&gt;&gt; Cira Moss: It is. Act natural.", "tellc"));
  const pointer = new Pointer(ui, scene);
  pointer.move(box.spot(whisper, .4), CLICK - 420, 400);
  pointer.click(CLICK);
  pointer.leave(CLICK + 350);
  scene.hide(dot, CLICK, 80).show(face, CLICK, 120).show(shut, CLICK, 120).hide(tabs.RP.face, CLICK, 120).hide(tabs.RP.label, CLICK, 120).hide(lines, CLICK, 120).show(talk, CLICK + 80, 160).cue("click", CLICK);
  const draft = "It is. Act natural.", TYPE = CLICK + 130, SEND = TYPE + draft.length * 30 + 60;
  arrive(scene, reply, SEND);
  scene.each(time => {
    const open = time >= CLICK + 60, length = clamp(Math.floor((time - TYPE) / 30), 0, draft.length);
    channel.innerHTML = open ? '<span class="tellc">Tell</span>' : "Say";
    field.innerHTML = !open ? "Write a message ..." : length && time < SEND ? `<span class="tellc">${draft.slice(0, length)}</span><i class="caret"></i>` : "To Cira ...";
  });
  for (let i = 0; i < draft.length; i += 2) scene.cue("type", TYPE + i * 30, .4);
  scene.cue("send", SEND, .8);
}

// --- 5: Messenger ---------------------------------------------------------------------------

function windows(scene) {
  const { mark: { first, second } } = scene;
  title(scene, "Tells like a messenger", { size: 88, keys: /window/ });
  const box = rig(scene, { height: 330, top: 452 }), { ui, width } = box, { lines, icons } = chat(ui, [0, 0, width, 232], { icons: ["comments", "binoculars", "gear"] });
  lines.append(line("20:14", JUG), line("20:15", FISH, "shout"), line("20:15", '@Aria Wind@ leans against the counter. "One mead, please."', "em"), line("20:16", MUGS, "em"), line("20:17", "@Dex Rowe@: Last crate, half price!", "shout"));
  const cira = dialog(ui, [26, 66, width - 20, 166], "Cira Moss", "WHM 100 «Hearth»"), bo = dialog(ui, [-12, 208, width - 14, 132], "Bo Berg", "CUL 100");
  cira.lines.append(line("20:18", "Cira: Are they still waving?", "tellc"));
  const reply = cira.lines.appendChild(line("20:18", "Aria: Do not look up.", "owntell")), answer = cira.lines.appendChild(line("20:18", "Cira: They are coming over!", "tellc"));
  bo.lines.append(line("20:19", "Bo: Your mead is getting warm.", "tellc"));

  // Jedes Fenster springt aus dem Knopf im Chat, auf dem gerade die Zahl erschienen ist.
  const button = icons.comments, [bx, by] = box.spot(button), count = badge(button), [sx, sy] = box.screen([bx, by]);
  count.style.opacity = button.lit.style.opacity = 0;
  const open = (talk, at, read) => {
    const [x, y] = box.spot(talk.window);
    scene.to(count, at, 260, { opacity: 0, transform: "scale(3)" }, { opacity: 1, transform: "none" }).show(button.lit, at, 100);
    scene.enter(talk.window, at + 180, 620, { opacity: 0, transform: `translate(${px(bx - x)}, ${px(by - y)}) scale(.06) rotate(-14deg)` });
    scene.hide(count, read, 160).hide(button.lit, read, 160).hide(talk.fresh, read, 200);
    scene.wave(at + 40, sx, sy, 240, "#ffa6cc").burst(at + 180, sx, sy, { count: 40, speed: 900, life: 900, colours: ["#ff8fc0", "#ffd3e6", "#ffd98a"] }).cue("tab", at).cue("window", at + 180);
  };
  open(cira, first, first + 650);
  open(bo, second, second + 1000);
  const draft = "Do not look up.", TYPE = first + 600, SEND = TYPE + draft.length * 34 + 40;
  scene.each(time => {
    const length = clamp(Math.floor((time - TYPE) / 34), 0, draft.length);
    cira.field.innerHTML = time < TYPE - 60 || time > SEND ? "To Cira ..." : `<span class="owntell">${draft.slice(0, length)}</span><i class="caret"></i>`;
  });
  for (let i = 0; i < draft.length; i += 2) scene.cue("type", TYPE + i * 34, .4);
  arrive(scene, reply, SEND);
  arrive(scene, answer, second + 800);
  scene.cue("send", SEND, .8).cue("pop", second + 800);
}

// --- 6: Snooper ---------------------------------------------------------------------------

function snooping(scene) {
  const { movie, mark: { lock, open } } = scene;
  title(scene, "The snooper", { at: open + 40, keys: /only|snooper/ });
  const box = rig(scene, { at: open + 120, height: 262 }), { ui, width, height } = box, half = 108;
  const below = chat(ui, [0, half + 10, width, height - half - 10]);
  below.icons.binoculars.lit.style.opacity = 1;
  below.lines.append(line("20:13", '@Cira Moss@ hums a tune. "What a night."', "em"), line("20:14", JUG), line("20:15", FISH, "shout"));
  const own = el("div", "lines"), view = place(el("div", "window"), 0, 0, width, half);
  view.append(el("div", "tabs", `<span style="width:16px;height:16px;margin:0 7px 0 4px;color:var(--gold)">${icon("binoculars").replace("<svg", '<svg width="16" height="16" fill="currentColor"')}</span>
    <b style="color:var(--gold);font-weight:600">Bo Berg</b><div class="push"></div><div class="icon">${icon("pin")}</div><div class="icon">${icon("close")}</div>`), el("div", "log", own));
  view.style.borderColor = "rgba(255, 210, 130, .9)";
  ui.append(view);
  own.append(line("20:14", JUG));
  const talk = open + 900, both = [below.lines.appendChild(line("20:16", MUGS, "em")), own.appendChild(line("20:16", MUGS, "em"))];
  for (const node of both) arrive(scene, node, talk);
  const flash = el("div", "mark");
  flash.style.opacity = 0;
  both[1].firstChild.prepend(flash);
  scene.to(flash, talk + 60, 1600, { opacity: 1 }, { opacity: 0 }, "ease-in");
  const [fx, fy] = box.screen([width / 2, 78]);
  scene.wave(talk + 60, fx, fy, 420);
  [["@Cira Moss@: Is it always this loud in here?", "say"], ["@Dex Rowe@: Last crate, half price!", "shout"], ["@Nia Vale@: Has anyone seen my hat?", "say"]].forEach(([text, kind], i) => {
    arrive(scene, below.lines.appendChild(line("20:17", text, kind)), talk + 550 + i * 480);
    scene.cue("pop", talk + 550 + i * 480);
  });
  scene.cue("tab", talk).cue("lens", -100).cue("lens", 450).cue("lens", 950).cue("lock", lock).cue("whoosh", open, .8);

  // Der Blick durchs Fernglas; die Kamera selbst folgt dem Lichtkegel (siehe SHOTS).
  movie.ink.push((ctx, now) => {
    const time = now - scene.start;
    if (time < -360 || time > open + 620) return;
    const close = inOut(part(time, -360, 300)), away = inCubic(part(time, open, 560)), radius = 400 * (1 + 7 * away) * (1 + 3 * (1 - close)), gap = radius * .42;
    const cx = W / 2 + 8 * Math.sin(time / 190), cy = 960 + 7 * Math.cos(time / 240);
    ctx.save();
    ctx.globalAlpha = close * (1 - away);
    ctx.fillStyle = "#040208";
    ctx.fillRect(0, 0, W, H);
    ctx.globalCompositeOperation = "destination-out";
    ctx.globalAlpha = 1;
    for (const side of [-1, 1]) {
      const hole = ctx.createRadialGradient(cx, cy + side * gap, radius * .93, cx, cy + side * gap, radius);
      hole.addColorStop(0, "#000"); hole.addColorStop(1, "transparent");
      ctx.fillStyle = hole;
      ctx.beginPath(); ctx.arc(cx, cy + side * gap, radius, 0, 7); ctx.fill();
    }
    ctx.globalCompositeOperation = "source-over";
    // Eckige Klammern schnappen um die Zielperson.
    const snap = outExpo(part(time, lock - 60, 280));
    if (snap > 0 && !away) {
      ctx.strokeStyle = "#ffd98a"; ctx.lineWidth = 9; ctx.lineCap = "round"; ctx.globalAlpha = snap; ctx.shadowColor = "#ffb65c"; ctx.shadowBlur = 26;
      for (const [sx, sy] of [[-1, -1], [1, -1], [1, 1], [-1, 1]]) {
        const x = W / 2 + sx * lerp(430, 245, snap), y = 975 + sy * lerp(520, 320, snap);
        ctx.beginPath(); ctx.moveTo(x, y - sy * 70); ctx.lineTo(x, y); ctx.lineTo(x - sx * 70, y); ctx.stroke();
      }
      ctx.font = '700 54px UI'; ctx.textAlign = "center"; ctx.fillStyle = "#ffe3a8"; ctx.fillText("Bo Berg", W / 2, 1390);
    }
    ctx.restore();
  });
}

// --- 7: Reichweite ---------------------------------------------------------------------------

function earshot(scene) {
  title(scene, "Within earshot", { keys: /earshot|fade|away/ });
  const box = rig(scene, { height: 190, top: 486 }), { ui, width, height } = box;
  // Entfernungen wie in der Kulisse: Wer umklappt, verstummt auch hier.
  const crowd = [[18.8, ["20:14", FISH, "shout"]], [5.8, ["20:14", "@Cira Moss@: *scoots closer* Listen."]], [17.6, ["20:15", "@Nia Vale@: Anyone up for a dungeon run?"]],
    [15.6, ["20:15", "@Guard@: Move along, please!", "shout"]], [6, ["20:16", "@Bo Berg@: Finally, a quiet corner."]]];
  const slider = place(el("div", "slider"), 0, 0, width - 62, 30), grab = el("div", "grab"), value = el("span"), caption = el("div", "", "Range");
  slider.style.cssText += "; background: rgb(38, 35, 52); line-height: 28px; font-size: 16px; border-color: rgba(240, 200, 120, .5); box-shadow: 0 8px 24px rgba(3, 2, 9, .7)";
  value.style.position = "relative";
  slider.append(grab, value);
  caption.style.cssText = `position: absolute; left: ${width - 52}px; top: 4px; font-size: 17px; font-weight: 600; text-shadow: 0 1px 6px #000`;
  const frame = place(el("div", "window"), 0, 40, width, height - 40), log = el("div", "log"), lines = el("div", "lines");
  log.style.margin = "0";
  log.append(lines);
  frame.append(log);
  ui.append(slider, caption, frame);
  for (const [far, said] of crowd) {
    const node = lines.appendChild(line(...said));
    if (far < yalms(4900)) continue;
    let out = scene.mark.shrink;
    while (yalms(out) > far) out += 10;
    leave(scene, node, out, 460);
    scene.cue("fade", out);
  }
  const pointer = el("div", "pointer", new Pointer(el("div"), scene).node.innerHTML);
  ui.append(pointer);
  scene.show(pointer, 620, 160).hide(pointer, scene.mark.done + 300, 250);
  scene.each(time => {
    const now = yalms(time), at = (now - 2) / 48 * (width - 62 - 16);
    value.textContent = `${Math.round(now)} yalms`;
    grab.style.transform = `translateX(${px(at + 2)})`;
    pointer.style.transform = `translate(${px(at + 7)}, 17px)`;
  });
  for (let at = scene.mark.shrink + 60; at < scene.mark.done - 100; at += 110) scene.cue("notch", at, .5);
}

// --- 8: Das Menü zu einem Namen ----------------------------------------------------------------

function contact(scene) {
  const { mark: { open: OPEN, invite: INVITE, block: BLOCK, plate: PLATE, click: CLICK } } = scene;
  title(scene, "Right-click a name", { keys: /invite|block|plate/ });
  const box = rig(scene, { height: 262 }), { ui, width, height } = box, { lines } = chat(ui, [0, 0, width, height], { tabs: ["RP", "All", "FC"], active: "FC", channel: "FC" });
  const talk = [["20:09", "Bo Berg: Kitchen is open."], ["20:10", "Dex Rowe: Two crates left!"], ["20:11", "Bo Berg: Bring one over."], ...FC_TALK];
  lines.append(...talk.map(([time, text]) => line(time, text.replace(/^[^:]+/, '<span class="who">$&</span>'), "fc")));
  const nia = lines.children[4].querySelector(".who"), [nx, ny] = box.spot(nia);
  const menu = el("div", "menu tight", PERSON_MENU.replace("<div>Invite to party</div>", '<div class="hover invite">Invite to party</div>')), blocks = el("div", "menu tight", BLOCK_MENU);
  ui.append(menu, blocks);
  menu.style.cssText = `left: ${px(nx - 4)}; top: ${px(height - menu.offsetHeight - 14)}; transform-origin: 0 100%; z-index: 8`;
  const [invite, plates, blocking] = ["invite", "plates", "blocks"].map(name => menu.querySelector(`.${name}`)), [mx, my] = box.spot(blocking, 1, 0);
  blocks.style.cssText = `left: ${px(mx + 3)}; top: ${px(my - 6)}; width: 146px; z-index: 9`;

  const pointer = new Pointer(ui, scene);
  pointer.move([nx, ny], 120, 400);
  pointer.click(OPEN);
  pointer.move(box.spot(invite, .5), INVITE - 260, 260);
  pointer.move(box.spot(blocking, .45), BLOCK - 260, 260);
  pointer.move(box.spot(plates, .55), PLATE - 260, 280);
  pointer.click(CLICK);
  pointer.leave(CLICK + 240);
  scene.enter(menu, OPEN + 40, 260, { opacity: 0, transform: "scale(.8)" }).enter(blocks, BLOCK + 30, 240, { opacity: 0, transform: "translateX(-16px)" }, { opacity: 1, transform: "none" }, EXPO).hide(blocks, PLATE - 130, 110).hide(menu, CLICK + 40, 130);
  const lit = (node, from, to) => time => node.style.setProperty("--on", smooth((time - from + 60) / 100) * (1 - smooth((time - to + 60) / 100)));
  const glows = [lit(invite, INVITE, BLOCK - 100), lit(blocking, BLOCK, PLATE - 100), lit(plates, PLATE, 9e9)];
  scene.each(time => glows.forEach(glow => glow(time)));

  const pass = plate([-4, height * .5 - 112, width + 8, 224]);
  pass.classList.add("large");
  ui.append(pass);
  scene.enter(pass, CLICK + 80, 760, { opacity: 0, transform: "perspective(900px) rotateY(-95deg) scale(.6)" }, { opacity: 1, transform: "perspective(900px) rotateY(0deg) scale(1)" });
  const at = box.screen([width / 2, height / 2]);
  scene.burst(CLICK + 200, ...at, { count: 90, speed: 1500, life: 1200, wide: 1.4 }).wave(CLICK + 120, ...at, 720);
  scene.cue("click", OPEN).cue("pop", INVITE).cue("pop", BLOCK).cue("click", CLICK).cue("swap", CLICK + 80).cue("curtain", 40);
}

// --- 9: Verborgene Namen -----------------------------------------------------------------------

function screenshot(scene) {
  const { movie, mark: { click: CLICK, shot: SHOT } } = scene;
  title(scene, "Ready for screenshots", { size: 90, keys: /One|click|every|Even|yours/ });
  const box = rig(scene, { until: SHOT + 60 }), { ui, width, height } = box, { lines, log, strip, icons } = chat(ui, [0, 0, width, height]);
  const content = hidden => [line("20:14", JUG, "say", { hidden }), line("20:15", "@Cira Moss@: @Aria@, save me a seat! <waves>", "say", { hidden, mention: true }),
    line("20:16", '@Aria Wind@ pulls out a chair. "Come on, @Cira@, sit with us. @Bo@ is paying tonight."', "em", { hidden }), line("20:17", '@Bo Berg@ slides two mugs across the counter. "On the house, @Cira@."', "em", { hidden })];
  lines.append(...content(false));
  const masked = el("div", "lines");
  masked.append(...content(true));
  masked.style.opacity = 0;
  log.append(masked);
  const badge = el("div", "icon", icon("mask"));
  badge.append(el("div", "lit", icon("mask")));
  strip.insertBefore(badge, icons.binoculars);
  const menu = el("div", "menu", `<div>Edit tab “RP”</div><div>New tab</div><hr><div>Chat range …</div><div class="hover">Hide names (screenshot)</div><div>Clear chat</div><div>Close window</div>`);
  menu.style.cssText = "left: 34px; top: 34px; transform-origin: 0 0; z-index: 8";
  ui.append(menu);
  const entry = menu.querySelector(".hover"), pointer = new Pointer(ui, scene);
  scene.enter(menu, CLICK - 900, 260, { opacity: 0, transform: "scale(.8)" });
  pointer.move(box.spot(entry, .5), CLICK - 800, 560);
  pointer.click(CLICK);
  pointer.leave(CLICK + 260);
  scene.each(time => entry.style.setProperty("--on", smooth((time - CLICK + 330) / 120)));
  scene.hide(menu, CLICK + 40, 130).enter(badge, CLICK + 60, 400, { opacity: 0, transform: "scale(.4)" }).hide(lines, CLICK + 60, 160).show(masked, CLICK + 60, 160).cue("pop", CLICK - 900).cue("click", CLICK).cue("swap", CLICK + 40);
  masked.querySelectorAll(".swapped").forEach((name, i) => {
    name.style.display = "inline-block";
    scene.enter(name, CLICK + 60 + i * 55, 620, { transform: "rotateX(90deg) scale(1.3)", backgroundColor: "rgba(140, 104, 245, 1)", boxShadow: "0 0 0 2px rgba(140, 104, 245, 1), 0 0 16px rgba(170, 140, 255, .9)" },
      { transform: "none", backgroundColor: "rgba(140, 104, 245, .5)", boxShadow: "0 0 0 1.5px rgba(140, 104, 245, .5), 0 0 0 rgba(170, 140, 255, 0)" });
    scene.burst(CLICK + 80 + i * 55, ...box.screen(box.spot(name)), { count: 12, speed: 480, life: 750, colours: ["#b9a2ff", "#e2d6ff", "#8c68f5"] });
  });

  // Klick: Die Gruppe in der Höhle wird zum Foto.
  const photo = place(el("div", "photo", "<span>One night, no names</span>"), 130, 500, 820, 880);
  movie.snapshot = Object.assign(el("canvas"), { width: 760, height: 740 });
  photo.prepend(movie.snapshot);
  photo.style.opacity = 0;
  scene.root.append(photo);
  scene.show(photo, SHOT + 20, 30).flash(SHOT, 1, 620).cue("shutter", SHOT).cue("window", SHOT + 120, .6).burst(SHOT + 40, 540, 930, { count: 80, speed: 1700, life: 1100, colours: ["#ffffff", "#e2d6ff", "#ffe3a8"] });
  scene.each(time => {
    const after = spring(part(time, SHOT + 20, 800)), out = inCubic(part(time, scene.length - LEAD + 60, 320));
    photo.style.transform = `perspective(2400px) translate(${px(-1180 * out)}, ${px(20 * after + 60 * out)}) rotateY(${(4 * Math.sin(time / 900) + 30 * out).toFixed(2)}deg) rotate(${(-4.5 * after - 14 * out).toFixed(2)}deg) scale(${(1.18 - .18 * after).toFixed(4)})`;
  });
}

// --- 10: Werbung --------------------------------------------------------------------------------

function adverts(scene) {
  const { mark: { sweep: SWEEP } } = scene;
  title(scene, "No more gil spam", { keys: /Filtered|out/ });
  const box = rig(scene, { height: 226, top: 470 }), { ui, width, height } = box, { lines } = chat(ui, [0, 0, width, height - 0]);
  const spam = text => { const node = line("20:14", text, "shout"); node.classList.add("advert"); node.firstChild.append(el("div", "strike")); return node; };
  const talk = [line("20:13", '@Cira Moss@ hums a tune. "What a night."', "em"), spam("Qxvbt Wjkl: CHEAP GIL!! 10M = $5, g i l s h o p"), line("20:14", JUG), spam("Zzrta Hqpo: Savage carry, pay by PayPal"), spam("Kjwqe Bnmt: Buy gil now! 5 min delivery, 20% OFF"), line("20:15", "@Nia Vale@: Is this seat taken?")];
  lines.append(...talk);
  talk.filter(node => node.classList.contains("advert")).forEach((node, i) => {
    const at = SWEEP - 60 + i * 110, high = node.offsetHeight, inner = node.firstChild;
    scene.enter(node.querySelector(".strike"), at - 120, 200, { transform: "scaleX(0)" }, { transform: "scaleX(1)" }, EXPO);
    scene.to(inner, at + 60, 380, { transform: "none", opacity: 1 }, { transform: `translate(460px, ${-20 + 14 * i}px) rotate(${5 + 4 * i}deg)`, opacity: .4 }, IN);
    scene.to(node, at + 330, 320, { height: px(high) }, { height: "0px" }, INOUT).cue("fade", at + 60);
  });
  const toggle = el("div", "pill toggle", "<i></i>Hide gil and carry adverts");
  toggle.style.cssText = "left: 50%; margin-left: -118px; bottom: 50px; z-index: 6; height: 34px; line-height: 32px; font-size: 16px";
  ui.append(toggle);
  scene.enter(toggle, SWEEP + 620, 480, { opacity: 0, transform: "translateY(16px) scale(.85)" }).cue("sweep", SWEEP - 320).cue("coins", SWEEP + 60).cue("sparkle", SWEEP + 620, .6);
}

// --- 11: Befehle ---------------------------------------------------------------------------------

function commands(scene) {
  const { mark: { type: TYPE, pick: PICK } } = scene;
  title(scene, "Help while you type", { keys: /Explained/ });
  const box = rig(scene, { height: 226, top: 470 }), { ui, width, height } = box, { lines, field } = chat(ui, [0, 0, width, height]);
  lines.append(line("20:15", '@Aria Wind@ leans against the counter. "One mead, please."', "em"), line("20:16", "@Bo Berg@: Take a seat, I will bring it over."));
  const list = place(el("div", "suggest"), 8, 50, width - 16, 132);
  const entries = [["/say", "Speak to everyone around you"], ["/shout", "Speak to a much wider area"], ["/sit", "Sit down, also on a chair"], ["/soothe", "Use the emote Soothe"]].map(([name, text]) => el("div", "", `<b>${name}</b><span>${text}</span>`));
  list.append(...entries);
  list.style.height = "auto";
  ui.append(list);
  list.style.top = px(height - 46 - list.offsetHeight);
  scene.enter(list, TYPE + 130, 380, { opacity: 0, transform: "translateY(18px) scale(.95)" });
  entries.forEach((entry, i) => scene.enter(entry, TYPE + 180 + i * 70, 360, { opacity: 0, transform: "translateX(-20px)" }));
  const key = el("div", "key", "Tab ⇥");
  key.style.cssText = `right: 18px; top: ${height - 42}px; z-index: 5`;
  ui.append(key);
  scene.enter(key, TYPE + 500, 420, { opacity: 0, transform: "translateY(26px)" });
  const steps = [PICK - 760, PICK - 380, PICK], names = ["/say", "/shout", "/sit"];
  for (const at of steps) scene.to(key, at - 50, 80, { transform: "none" }, { transform: "translateY(5px) scale(.93)" }).to(key, at + 50, 120, { transform: "translateY(5px) scale(.93)" }, { transform: "none" }).cue("key", at, .5).cue("notch", at, .8);
  scene.each(time => {
    const now = steps.findLastIndex(at => time >= at);
    entries.forEach((entry, i) => entry.style.setProperty("--on", i === now ? 1 : 0));
    field.innerHTML = time < TYPE ? "Write a message ..." : `<span class="s">${now < 0 ? (time < TYPE + 90 ? "/" : "/s") : names[now]}</span><i class="caret"></i>`;
  });
  const at = box.screen(box.spot(entries[2], .2));
  scene.cue("type", TYPE).cue("type", TYPE + 90).cue("pop", TYPE + 130).burst(PICK, ...at, { count: 40, speed: 900, life: 850 }).wave(PICK, ...at, 300).cue("sparkle", PICK + 40, .6);
}

// --- 12: Aufheben ----------------------------------------------------------------------------------

function keep(scene) {
  const { mark: { select: SELECT, copy: COPY } } = scene;
  title(scene, "Scenes worth keeping", { size: 92, keys: /Saved/ });
  const box = rig(scene, { height: 226, top: 470 }), { ui, width, height } = box, { lines } = chat(ui, [0, 0, width, height]);
  const talk = [line("20:16", '@Aria Wind@ raises the mug. "To old friends, and to the ones we have yet to meet!"', "em"), line("20:17", '@Cira Moss@ laughs. "And to whoever pays tonight."', "em"), line("20:17", '@Bo Berg@ sighs, and fills another round.', "em")];
  lines.append(...talk);
  // Die Maus zieht über den Text; markiert wird Zeichen für Zeichen.
  const spans = talk.flatMap(node => [...node.querySelectorAll("p span")]).flatMap(node => { const chars = [...node.textContent].map(char => el("span", "", char === " " ? "&#32;" : char)); node.replaceChildren(...chars); return chars; });
  const last = spans.length - 1, pointer = new Pointer(ui, scene);
  pointer.move(box.spot(spans[0], 0, .6), SELECT - 260, 250);
  pointer.move(box.spot(spans[last], 1, .6), SELECT, 720);
  scene.each(time => { const upto = Math.round(last * inOut(part(time, SELECT, 720))); spans.forEach((node, i) => { node.className = time > SELECT && i <= upto ? "marked" : ""; }); });
  const key = el("div", "key", "Ctrl + C");
  key.style.cssText = `left: 18px; top: ${height - 44}px; z-index: 5`;
  ui.append(key);
  scene.enter(key, COPY - 420, 380, { opacity: 0, transform: "translateY(26px)" }).to(key, COPY - 50, 80, { transform: "none" }, { transform: "translateY(5px) scale(.93)" }).to(key, COPY + 60, 120, { transform: "translateY(5px) scale(.93)" }, { transform: "none" });
  pointer.leave(COPY + 100);
  const file = el("div", "file", `<svg viewBox="0 0 26 32"><path d="M2 1h15l7 7v23H2z" fill="#fff" stroke="#b5763f" stroke-width="1.6" stroke-linejoin="round"/><path d="M17 1v7h7M6 14h14M6 19h14M6 24h9" fill="none" stroke="#b5763f" stroke-width="1.6"/></svg><span>2027-01-01.txt</span>`);
  file.style.cssText = `right: 12px; top: ${height - 52}px; z-index: 6`;
  ui.append(file);
  scene.enter(file, COPY + 120, 560, { opacity: 0, transform: "translate(-60px, -90px) scale(.3) rotate(-18deg)" });
  const at = box.screen(box.spot(file));
  scene.burst(COPY + 260, ...at, { count: 56, speed: 1000, life: 950 }).wave(COPY + 240, ...at, 360).cue("swipe", SELECT, 720).cue("key", COPY).cue("sparkle", COPY + 200).cue("window", COPY + 100, .6);
}

// --- 13: Aussehen -----------------------------------------------------------------------------------

function looks(scene) {
  const { mark: { left: LEFT, middle: MIDDLE } } = scene;
  title(scene, "Feels like home", { keys: /Night|blue|game\?|choice/ });
  const box = rig(scene, { tilt: .4, height: 246 }), { ui, width, height } = box;
  const content = () => [line("20:14", '@Aria Wind@ leans against the counter. "A mead, please."', "em"), line("20:15", FISH, "shout"), line("20:16", "@Cira Moss@: Aria, save me a seat! <waves>", "say", { mention: true }), line("20:16", "Cira Moss &gt;&gt; Psst. Is that the captain?", "tellc"), line("20:17", MUGS, "em")];
  const front = el("div", "stage"), game = el("div", "stage"), wipe = el("div", "wipe");
  ui.append(front, game, wipe);
  chat(front, [0, 0, width, height]).lines.append(...content());
  gameChat(game, [0, 0, width, height]).lines.append(...content());
  const pills = [["Night blue", "left: 0"], ["Game look", "right: 0"]].map(([name, side]) => { const pill = el("div", "pill", name); pill.style.cssText = `${side}; top: ${height + 10}px; z-index: 6`; ui.append(pill); return pill; });
  scene.each(time => {
    const x = track(time, width + 16, [[LEFT, 950, -8], [MIDDLE, 800, width * .5]]) + 3 * Math.sin(time / 260) * part(time, MIDDLE + 800, 300);
    front.style.clipPath = `inset(-40px ${px(width - x)} -40px -40px)`;
    game.style.clipPath = `inset(-40px -40px -40px ${px(x)})`;
    wipe.style.left = px(x);
    wipe.style.opacity = part(time, LEFT - 200, 200);
    pills[0].style.opacity = .3 + .7 * smooth((x / width - .1) / .35);
    pills[1].style.opacity = .3 + .7 * smooth((.9 - x / width) / .35);
  });
  scene.cue("wipe", LEFT + 50, 850).cue("wipe", MIDDLE + 50, 700);
}

// --- 14: Morgen ---------------------------------------------------------------------------------------

function finale(scene) {
  const { root, mark: { address: ADDRESS, chips: CHIPS } } = scene, { mark, heading, rule, slogan } = brand(scene, { size: 250, mark: [540, 262], name: 394, big: 132 });
  const free = el("div", "free", "Free plugin for FINAL FANTASY XIV"), address = "github.com/Colvar91/RpCompanion", offer = el("div", "offer", `${icon("install")}<span></span>`), typed = offer.lastChild;
  free.style.top = "688px";
  place(offer, 60, 782, 960, 118);
  const chips = el("div", "chips", ["English", "Deutsch", "Français", "日本語"].map(name => `<span>${name}</span>`).join(""));
  chips.style.top = "940px";
  const fine = el("div", "fine", "Early version. Unofficial fan project for Dalamud, not affiliated with Square Enix.<br>Illustrated with fictional characters.");
  fine.style.top = "1040px";
  root.append(free, offer, chips, fine);
  const pace = 900 / address.length;
  scene.each(time => {
    const pop = spring(part(time, 60, 700));
    mark.style.transform = `translateY(${px(6 * Math.sin(time / 520))}) scale(${pop.toFixed(4)})`;
    mark.write(time, 160);
    typed.innerHTML = address.slice(0, clamp(Math.floor((time - ADDRESS) / pace), 0, address.length));
    const glow = .5 + .5 * Math.sin((time - CHIPS) / 318);
    offer.style.boxShadow = `0 16px 60px rgba(20, 8, 20, .7), 0 0 ${px(54 * glow * part(time, CHIPS, 400))} rgba(255, 190, 100, .85)`;
  });
  [...heading.children].forEach((char, i) => scene.enter(char, 180 + i * 32, 800, { opacity: 0, transform: "translateY(60px) rotate(9deg)" }));
  scene.enter(rule, 620, 700, { transform: "scaleX(0)" }, { transform: "scaleX(1)" }, EXPO);
  // Der Spruch kommt, wenn die Stimme ihn sagt.
  const say = scene.movie.voice.end.sentences, spoken = VOICE + say[2][0][1] * 1000;
  scene.enter(slogan, 720, 700, { opacity: 0 }, { opacity: 1 }, "linear");
  scene.to(slogan, spoken - 40, 900, { transform: "scale(1.16)", color: "#fff3cf", textShadow: "0 0 40px rgba(255, 200, 110, .95)" }, { transform: "none", color: "#ffd68c", textShadow: "0 3px 14px rgba(8, 7, 14, .95)" }, "ease-out");
  scene.enter(free, 1000, 700, { opacity: 0, transform: "translateY(30px)" }).enter(offer, ADDRESS - 260, 600, { opacity: 0, transform: "scale(.86)" });
  [...chips.children].forEach((chip, i) => scene.enter(chip, CHIPS + i * 90, 600, { opacity: 0, transform: "translateY(34px) scale(.7)" }));
  scene.enter(fine, CHIPS + 500, 600, { opacity: 0 }, { opacity: 1 }, "linear");
  scene.burst(CHIPS, 540, 840, { count: 80, speed: 1400, life: 1400, wide: 1.6 }).burst(spoken, 540, 590, { count: 70, speed: 1200, life: 1400, wide: 1.8 }).cue("quill", 480, 450).cue("sparkle", CHIPS).cue("sparkle", spoken, 1.2);
  for (let i = 0; i < address.length; i++) scene.cue("type", ADDRESS + i * pace, .4);
}

// --- Kamera --------------------------------------------------------------------------------------------

/** Je Szene: Kulisse und Fahrt von einer Einstellung zur nächsten (siehe Stage.aim). */
const BASE = { look: [0, 1.0, 0], away: 12.2, rise: 20, turn: 0, lens: 32, shift: .205, roll: 0, blur: 2.2 };
const SHOTS = {
  hook: { set: "blank", from: { look: [.1, .55, .3], away: 10.6, rise: 33, turn: 9, shift: .215, roll: -1.5 }, to: { look: [0, .5, .3], away: 9.9, rise: 37, turn: 4, shift: .215 } },
  logo: { set: "tavern", from: { look: [0, .95, .1], away: 8.6, rise: 15, turn: 13, shift: .25 }, to: { look: [0, 1.0, 0], away: 12.4, rise: 21, turn: -7, shift: .215 } },
  write: { set: "hall", from: { away: 11.6, turn: -9, rise: 18 }, to: { look: [0, .95, .1], away: 9.9, turn: 5, rise: 20, shift: .22 } },
  tells: { from: { look: [.35, .95, .2], away: 9.4, turn: 12, rise: 17, shift: .22 }, to: { look: [.4, .95, .2], away: 8.7, turn: 17, rise: 18, shift: .225 } },
  messenger: { set: "letters", from: { away: 12.6, turn: 8, rise: 16, look: [0, 1.25, 0] }, to: { away: 11.9, turn: -6, rise: 19, look: [0, 1.25, 0] } },
  snooper: { set: "market", from: { away: 11.4, turn: -7, rise: 19 }, to: { away: 10.6, turn: 6, rise: 21 } },
  range: { set: "clearing", from: { away: 12.0, turn: -5, rise: 33, look: [0, .5, .1] }, to: { away: 11.0, turn: 7, rise: 30, look: [0, .5, .1] } },
  people: { set: "theatre", from: { away: 12.0, turn: 10, rise: 15 }, to: { away: 10.2, turn: -3, rise: 17, look: [0, .95, .1] } },
  names: { set: "crystals", from: { away: 12.0, turn: -9, rise: 17 }, to: { away: 10.9, turn: 5, rise: 18 } },
  adverts: { set: "coins", from: { away: 11.6, turn: 8, rise: 19 }, to: { away: 10.9, turn: -2, rise: 21 } },
  commands: { set: "scroll", from: { away: 11.8, turn: -10, rise: 17 }, to: { away: 10.8, turn: 2, rise: 19 } },
  save: { set: "chest", from: { away: 11.4, turn: 10, rise: 20 }, to: { away: 10.6, turn: -2, rise: 23 } },
  look: { set: "halves", from: { away: 12.0, turn: -6, rise: 18 }, to: { away: 11.3, turn: 4, rise: 19 } },
  end: { set: "dawn", from: { away: 11.0, turn: -8, rise: 15 }, to: { away: 13.0, turn: 3, rise: 20, shift: .215 } },
};

function pose(name, time) {
  const shot = SHOTS[name], length = PLAN.find(([entry]) => entry === name)[1], t = clamp((time - START[name] + 500) / (length + 700), 0, 1), from = { ...BASE, ...shot.from }, to = { ...BASE, ...shot.to };
  const blend = (a, b, k) => Array.isArray(a) ? a.map((v, i) => lerp(v, b[i], k)) : lerp(a, b, k), ease = lerp(t, smooth(t), .6);
  const view = Object.fromEntries(Object.keys(BASE).map(key => [key, blend(from[key], to[key], ease)]));
  if (name === "snooper") {
    // Durchs Fernglas: ganz nah am Lichtkegel, der die Menge absucht.
    const now = time - START.snooper, { lock, open } = MARK.snooper, near = 1 - inOut(part(now, open, 700));
    if (near > 0) {
      const x = now < 420 ? lerp(-2.0, -1.1, smooth(part(now, -200, 620))) : now < 850 ? lerp(-1.1, 1.42, smooth(part(now, 420, 430))) : lerp(1.42, .05, smooth(part(now, 900, lock - 900)));
      const close = { look: [x, .80, .44], away: 5.6 - .5 * part(now, lock, 400), rise: 9, turn: 2, lens: 32, shift: .0, roll: 1.4 * Math.sin(now / 300), blur: 3.2 };
      for (const key of Object.keys(view)) view[key] = blend(view[key], close[key], near);
    }
  }
  return view;
}

function camera(time) {
  const names = PLAN.map(([name]) => name), index = names.findLastIndex(name => time >= START[name] - LEAD - 60), now = names[Math.max(0, index)], view = pose(now, time);
  if (index > 0) {
    const t = inOut(part(time, START[now] - LEAD - 60, 1000));
    if (t < 1) { const old = pose(names[index - 1], time); for (const key of Object.keys(view)) view[key] = Array.isArray(view[key]) ? view[key].map((v, i) => lerp(old[key][i], v, t)) : lerp(old[key], view[key], t); view.away += 1.1 * Math.sin(Math.PI * t); view.rise += 5 * Math.sin(Math.PI * t); }
  }
  // Ruhige Hand, aber keine tote Kamera.
  view.turn += .55 * Math.sin(time / 1900) + .2 * Math.sin(time / 730);
  view.rise += .3 * Math.sin(time / 1500 + 1);
  view.roll += .25 * Math.sin(time / 2300);
  return view;
}

// --- Zusammenbau ------------------------------------------------------------------------------------------

const BUILD = { hook, logo, write: writing, tells: mentions, messenger: windows, snooper: snooping, range: earshot, people: contact, names: screenshot, adverts, commands, save: keep, look: looks, end: finale };

window.setupFilm = async (ratio = 1) => {
  const voice = await (await fetch("out/voice/narration.json")).json(), font = new Font(await new TTFLoader().loadAsync("../../RpCompanion/fonts/FiraSans-Regular.ttf"));
  await Promise.all([...[400, 500, 600].map(weight => document.fonts.load(`${weight} 15px UI`)), document.fonts.load("700 23px Title"), document.fonts.load("italic 400 23px Title")]);

  const film = el("div"), picture = el("canvas"), front = Object.assign(el("canvas"), { width: W, height: H }), layer = el("div", "scene"), flash = el("div", "flash");
  film.id = "film";
  film.append(picture, el("div", "calm"), layer, front, flash);
  document.body.append(film);
  const calm = film.children[1], stage = new Stage(picture, W, H, ratio), room = new Room(stage.scene), book = new Book(stage.scene), tl = new Timeline();
  const movie = { stage, layer, tl, voice, cues: [], bursts: [], waves: [], flashes: [], ink: [], letters: [] };
  const fall = spill(movie, font);

  for (const [name] of PLAN) if (SHOTS[name].set) SHOTS[name].spread = book.add({ ...build(SHOTS[name].set, START[name]), at: START[name] - LEAD, turn: 860 });
  const scenes = PLAN.map(([name, length]) => new Scene(movie, name, length));
  for (const scene of scenes) BUILD[scene.name](scene);
  for (const { name, start } of scenes.slice(1)) if (SHOTS[name].set) movie.cues.push(["page", start - LEAD, 1], ["whoosh", start - LEAD + 60, .55], ["unfold", start + 20, 1]);

  const moods = name => { const at = PLAN.findIndex(([entry]) => entry === name); for (let i = at; i >= 0; i--) { const { spread } = SHOTS[PLAN[i][0]]; if (spread) return spread.mood; } };
  const tone = (a, b, t) => new THREE.Color(a).lerp(new THREE.Color(b), t);
  const world = (time, view = camera(time), { blur = view.blur, exposure = 1.06, edge } = {}) => {
    const names = PLAN.map(([name]) => name), index = Math.max(0, names.findLastIndex(name => time >= START[name] - LEAD + 200)), now = moods(names[index]), old = moods(names[Math.max(0, index - 1)]), t = smooth((time - START[names[index]] + LEAD - 200) / 500);
    const number = key => lerp(old[key] ?? 1, now[key] ?? 1, t), colour = (key, fallback) => tone(old[key] ?? fallback, now[key] ?? fallback, t);
    const [oldLight, newLight] = [old.heart, now.heart], dip = time > 2000 ? 1 - .55 * Math.sin(Math.PI * part(time, START[names[index]] - LEAD + 200, 500)) : 1;
    stage.heart.color.copy(tone(oldLight[0], newLight[0], t));
    stage.heart.intensity = lerp(oldLight[1], newLight[1], t) * dip;
    stage.heart.position.set(...(newLight[2] ?? [0, 1, .4]));
    stage.fill.intensity = number("fill");
    stage.fill.color.copy(colour("fillHigh", "#5a62b0")); stage.fill.groundColor.copy(colour("fillLow", "#3a2018"));
    stage.rim.color.copy(colour("rim", "#7d8cff"));
    room.seek(time, { tint: colour("tint", "#ffb45e") });
    stage.candle.position.set(-3.05, 1.75, -1.6); stage.candle.intensity = 7 * room.flicker;
    // Wo die Buchstaben aufsteigen, leuchtet die Luft.
    stage.magic.position.set(0, 2.4, .9); stage.magic.intensity = 9 * Math.sin(Math.PI * part(time, MARK.hook.lift, 1500));
    stage.aim(view);
    book.seek(time);
    fall(time);
    stage.draw({ blur, low: colour("low", "#14143a"), high: colour("high", "#fff1dc"), exposure, seed: Math.round(time), ...edge !== undefined && { edge } });
  };

  // Das Foto am Ende der Szene mit den Masken: einmal vorab aufgenommen.
  const shot = START.names + MARK.names.shot;
  world(shot, { look: [0, .98, .2], away: 9.3, rise: 11, turn: 0, lens: 32, shift: 0, roll: 0, blur: 2.6 }, { exposure: 1.3, edge: .2 });
  const cut = 1080 * ratio;
  movie.snapshot.getContext("2d").drawImage(picture, 0, (H * ratio - cut * 740 / 760) / 2 - 30 * ratio, cut, cut * 740 / 760, 0, 0, 760, 740);

  const pen = front.getContext("2d");
  tl.each(time => {
    for (const { root, start, end } of scenes) root.style.display = time >= start - 200 && time < end + 60 ? "" : "none";
    calm.style.opacity = track(time, .8, [[START.snooper - 400, 300, 0], [START.snooper + MARK.snooper.open, 500, 1], [START.end, 900, .9]]);
    world(time);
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
    pen.globalCompositeOperation = "lighter";
    movie.bursts.forEach(({ at, x, y, count = 40, speed = 900, life = 900, size = 1, wide = 1, rise = 0, colours = ["#ffcf8f", "#ff9d4a", "#fff3d6", "#ffd98a"] }, seed) => {
      const t = (time - at) / life;
      if (t <= 0 || t >= 1) return;
      const seconds = (time - at) / 1000, slow = (1 - Math.exp(-4.2 * seconds)) / 4.2;
      for (let i = 0; i < count; i++) {
        const angle = 2 * Math.PI * rnd(i, seed + 270), force = speed * (.2 + .8 * rnd(i, seed + 280)), r = size * (3 + 9 * rnd(i, seed + 290)) * (1 - .6 * t), colour = colours[i % colours.length];
        const a = x + Math.cos(angle) * force * slow * wide, b = y + Math.sin(angle) * force * slow - rise * slow + 320 * seconds * seconds;
        pen.globalAlpha = clamp((1 - t) ** 1.4 * (.6 + .4 * Math.sin(time / 40 + i)), 0, 1);
        pen.fillStyle = colour;
        if (i % 3) { pen.beginPath(); pen.arc(a, b, r * .42, 0, 7); pen.fill(); pen.globalAlpha *= .25; pen.beginPath(); pen.arc(a, b, r * 1.2, 0, 7); pen.fill(); }
        else { const s = r * 1.9; pen.beginPath(); pen.moveTo(a, b - s); pen.quadraticCurveTo(a, b, a + s, b); pen.quadraticCurveTo(a, b, a, b + s); pen.quadraticCurveTo(a, b, a - s, b); pen.quadraticCurveTo(a, b, a, b - s); pen.fill(); }
      }
    });
    pen.globalAlpha = 1;
    flash.style.opacity = Math.max(0, ...movie.flashes.map(([at, strength, duration]) => time < at ? 0 : strength * (1 - part(time, at, duration)) ** 1.8));
  });
  window.seek = time => tl.seek(time);
  seek(0);
  return { size: [W, H], duration: LENGTH, voice: VOICE, cues: movie.cues.sort((a, b) => a[1] - b[1]), scenes: scenes.map(({ name, start, end }) => ({ name, start, end })) };
};

const query = new URLSearchParams(location.search);
if (query.has("play") || query.has("at")) {
  setupFilm(+(query.get("ratio") ?? .5)).then(({ duration }) => {
    const from = +(query.get("at") ?? 0), start = performance.now();
    seek(from);
    if (query.has("play")) requestAnimationFrame(function frame(now) { seek((from + now - start) % duration); requestAnimationFrame(frame); });
  });
}
window.loaded = true;
