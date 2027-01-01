// Die Kulissen des Films. Jede beschreibt eine Doppelseite: ihre bemalten Seiten, die Teile, die
// daraus aufklappen, und die Stimmung (Licht und Farben). Zeiten zählen ab Beginn des Films.

import * as THREE from "three";
import { at, box, canvasTexture, CAST, cloud, cut, disc, figure, group, hanging, house, lamp, lerp, pane, pine, quill, ridge, rnd, shine, star, tree } from "./paper.js";
import { movers, pageHeight, pageTexture, piece, spring } from "./book.js";
import { MARK, START, yalms } from "./plan.js";

const TAU = Math.PI * 2;
const part = (time, from, length) => Math.min(1, Math.max(0, (time - from) / length));
const soft = t => t * t * (3 - 2 * t);
const moving = (node, move) => { node.userData.move = move; return node; };
const pair = options => ({ left: pageTexture(-1, options), right: pageTexture(1, options) });

// --- Bemalte Böden -------------------------------------------------------------------

const specks = (colour, count, size, channel) => (ctx, w, h) => {
  for (let i = 0; i < count; i++) { ctx.fillStyle = colour(i); ctx.beginPath(); ctx.arc(rnd(i, channel) * w, rnd(i, channel + 1) * h, 1 + size * rnd(i, channel + 2), 0, 7); ctx.fill(); }
};
const snowfield = specks(i => `rgba(255,255,255,${.25 + .5 * rnd(i, 80)})`, 240, 4, 81);
const meadow = (tones, flowers) => (ctx, w, h) => {
  for (let i = 0; i < 900; i++) {
    const x = rnd(i, 84) * w, y = rnd(i, 85) * h;
    ctx.strokeStyle = tones[i % tones.length]; ctx.lineWidth = 2.4; ctx.globalAlpha = .55;
    ctx.beginPath(); ctx.moveTo(x, y); ctx.quadraticCurveTo(x + 3, y - 12, x + 10 * (rnd(i, 86) - .5), y - 24); ctx.stroke();
  }
  ctx.globalAlpha = 1;
  for (let i = 0; i < 46; i++) { ctx.fillStyle = flowers[i % flowers.length]; for (let k = 0; k < 5; k++) { ctx.beginPath(); ctx.arc(rnd(i, 87) * w + 6 * Math.cos(k * 1.257), rnd(i, 88) * h + 6 * Math.sin(k * 1.257), 4.5, 0, 7); ctx.fill(); } }
};
const cobbles = tone => (ctx, w, h) => {
  for (let y = 0, row = 0; y < h; y += 54, row++) for (let x = -60 + (row % 2) * 42; x < w; x += 84) {
    const i = row * 40 + x;
    ctx.fillStyle = tone(rnd(i, 89)); ctx.beginPath(); ctx.roundRect(x + 4 + 6 * rnd(i, 90), y + 4 + 5 * rnd(i, 91), 70 + 8 * rnd(i, 92), 42 + 5 * rnd(i, 93), 17); ctx.fill();
    ctx.fillStyle = "rgba(255,240,210,.10)"; ctx.beginPath(); ctx.roundRect(x + 12, y + 9, 54, 9, 5); ctx.fill();
  }
};
const planks = (dark, light) => (ctx, w, h) => {
  for (let x = 0, i = 0; x < w; x += 92, i++) {
    ctx.fillStyle = i % 2 ? dark : light; ctx.globalAlpha = .34; ctx.fillRect(x, 0, 92, h); ctx.globalAlpha = 1;
    ctx.fillStyle = "rgba(40,16,6,.6)"; ctx.fillRect(x, 0, 4, h); ctx.fillRect(x, (rnd(i, 94) * h) | 0, 92, 4);
    for (let k = 0; k < 7; k++) { ctx.strokeStyle = "rgba(50,22,8,.22)"; ctx.lineWidth = 2; const a = x + 10 + 76 * rnd(i * 9 + k, 95); ctx.beginPath(); ctx.moveTo(a, 0); ctx.bezierCurveTo(a + 8, h * .3, a - 8, h * .6, a + 4, h); ctx.stroke(); }
  }
};
const rug = (ctx, w, h, side) => {
  ctx.save(); ctx.translate(side < 0 ? w : 0, h * .56); ctx.scale(1, .62);
  for (const [r, tone] of [[690, "#6e1f2a"], [650, "#d9a24a"], [630, "#8f2c34"], [470, "#d9a24a"], [456, "#5b1a2c"], [300, "#e2b765"], [284, "#8f2c34"]]) { ctx.fillStyle = tone; ctx.beginPath(); ctx.arc(0, 0, r, 0, 7); ctx.fill(); }
  ctx.fillStyle = "#e8c478"; for (let i = 0; i < 28; i++) { const a = i / 28 * TAU; ctx.fill(new Path2D(star(560 * Math.cos(a), 560 * Math.sin(a), 32))); }
  for (let i = 0; i < 14; i++) { const a = i / 14 * TAU; ctx.fill(new Path2D(star(378 * Math.cos(a), 378 * Math.sin(a), 44))); }
  ctx.restore();
};

// --- Einzelteile ---------------------------------------------------------------------

/** Feuer aus Papier. */
export function fire(scale = 1, glow = 2.4) {
  const tongues = [["M-17 0C-26 -22 -10 -30 -12 -52C2 -42 4 -34 8 -58C22 -38 26 -20 17 0z", "#ff5a1e", 1.5], ["M-12 0C-18 -16 -6 -22 -7 -38C3 -30 4 -24 7 -40C16 -26 17 -13 12 0z", "#ff9a2e", 2], ["M-7 0C-10 -10 -3 -14 -2 -24C6 -16 9 -8 7 0z", "#ffe48a", 2.6]]
    .map(([path, tone, light], i) => cut(path, tone, { z: i * 1.3, glow: light * glow / 2.4, foot: 0 }));
  const node = group(tongues, shine("#ff8a2e", 210, .75, 0, -24, 8));
  node.scale.setScalar(scale);
  return moving(node, time => tongues.forEach((tongue, i) => {
    const s = time / 1000 * (7 + 3 * i);
    tongue.scale.set(1 + .09 * Math.sin(s * 1.3 + i), 1 + .14 * Math.sin(s + i * 2) + .05 * Math.sin(s * 2.7), 1);
    tongue.rotation.z = .07 * Math.sin(s * .7 + i * 1.7);
  }));
}

const lantern = (tone = "#ffc46a", size = 1) => {
  const node = group(cut("M-.6 -34h1.200v34h-1.200z", "#3a2a26", { shadow: false }), cut(box(-7, -1, 14, 4, 1), "#3a2a26", { z: 1 }), cut("M-10 4Q0 -3 10 4Q14 14 9 23H-9Q-14 14 -10 4z", tone, { glow: 1.9, z: .5 }), cut("M-5 2Q-8 13 -5 24h1.200Q-6.500 13 -3.600 2zM5 2Q8 13 5 24h-1.200Q6.500 13 3.600 2z", "#a85a24", { z: 1.400, thick: .8 }), cut(box(-7, 22, 14, 4, 1), "#3a2a26", { z: 1 }), shine("#ff9a3d", 120, .45, 0, 12, 6));
  node.scale.setScalar(size);
  return node;
};

/** Eine Wimpelkette zwischen zwei Punkten. */
function bunting(width, sag, tones, count = 11) {
  const parts = [], y = x => sag * (1 - (2 * x / width) ** 2);
  let rope = `M${-width / 2} 0`, backward = "";
  for (let i = 0; i <= 20; i++) { const x = -width / 2 + width * i / 20; rope += `L${x.toFixed(1)} ${y(x).toFixed(1)}`; backward = `L${x.toFixed(1)} ${(y(x) + 1.4).toFixed(1)}` + backward; }
  parts.push(cut(`${rope}${backward}z`, "#e9d9b6", { foot: 0, thick: .8 }));
  const flags = [];
  for (let i = 0; i < count; i++) { const x = -width / 2 + width * (i + .5) / count, flag = cut("M-7 0H7L0 17z", tones[i % tones.length], { x, y: y(x) + .6, z: .6, thick: 1, foot: .12 }); flags.push(flag); parts.push(flag); }
  return moving(group(parts), time => flags.forEach((flag, i) => { flag.rotation.x = .28 * Math.sin(time / 420 + i * .8); flag.rotation.z = .05 * Math.sin(time / 500 + i); }));
}

const barrel = () => group(cut("M-17 2Q-22 -20 -17 -42H17Q22 -20 17 2z", "#8a5630"), cut("M-18.700 -8H18.700V-4H-18.700zM-19.500 -36H19.500V-32H-19.500z", "#4a4450", { z: .9, thick: 1 }), cut("M-6 -41Q-8 -20 -6 1h1Q-7 -20 -5 -41zM5 -41Q7 -20 5 1h1Q8 -20 6 -41z", "#5f3a20", { z: .7, thick: .8 }));
const crate = (tone = "#a8703e") => group(cut(box(-20, -34, 40, 36), tone), cut(`${box(-20, -34, 40, 6)}${box(-20, -4, 40, 6)}${box(-20, -34, 6, 36)}${box(14, -34, 6, 36)}M-14 -4L10 -28h4v4L-10 -2z`, "#7a4c28", { z: .9, thick: 1.2 }));
const table = (w = 70) => group(cut(`${box(-w / 2 + 6, -26, 6, 28)}${box(w / 2 - 12, -26, 6, 28)}M${-w / 2 + 12} -14h${w - 24}v4h${-(w - 24)}z`, "#5f3a22"), cut(box(-w / 2, -31, w, 7, 2), "#9a633a", { z: 1.4, thick: 3 }));
const mug = () => group(cut("M0 -16H13V0H0zM13 -13q7 0 7 5.500t-7 5.500v-2.500q4 0 4 -3t-4 -3z", "#c98d4a"), cut("M-1 -15q-2 -5 3 -5t5 -2 5 1 3 3-1 4z", "#fff6e2", { z: .8 }));
const bottle = (tone, h = 26) => cut(`M-4.500 0V${-h * .6}Q-4.500 ${-h * .72} -2 ${-h * .76}V${-h}H2V${-h * .76}Q4.500 ${-h * .72} 4.500 ${-h * .6}V0z`, tone, { thick: 1.4 });
const envelope = (seal = "#d6457d") => group(cut(box(-17, -11, 34, 22, 1.5), "#fff3dc", { foot: .05 }), cut("M-17 -11L0 4 17 -11z", "#f6dcc4", { z: .8, thick: 1 }), cut(disc(0, 2, 4.400), seal, { z: 1.6, thick: 1.300 }));
function flyer(seal) {
  const wing = side => cut(side > 0 ? "M0 0C8 -18 24 -26 34 -24C32 -18 32 -16 28 -14C30 -10 24 -6 21 -6C20 -1 10 3 0 3z" : "M0 0C-8 -18 -24 -26 -34 -24C-32 -18 -32 -16 -28 -14C-30 -10 -24 -6 -21 -6C-20 -1 -10 3 0 3z", "#ffffff", { foot: .15, thick: 1 });
  const wings = [wing(1), wing(-1)], node = group(at(wings[0], 13, -4, -2), at(wings[1], -13, -4, -2), envelope(seal));
  node.userData.flap = time => { wings[0].rotation.y = .9 * Math.sin(time / 75); wings[1].rotation.y = -.9 * Math.sin(time / 75); };
  return node;
}
const crystal = (w, h, tone = "#8f6ff0", light = "#d8c9ff") => group(cut(`M${-w / 2} 4V${-h * .72}L0 ${-h}L${w / 2} ${-h * .72}V4z`, tone, { foot: .5, thick: 2.4 }), cut(`M${-w / 2} 4V${-h * .72}L0 ${-h}L${-w * .1} ${-h * .66}V4z`, light, { z: 1.1, foot: .6, thick: 1 }), cut(`M${w * .18} 4V${-h * .7}L${w / 2} ${-h * .72}V4z`, "#5d3fc0", { z: 1.1, thick: 1 }));
const stall = (tones, goods = "#c98d4a", sign = null) => {
  const stripes = [];
  for (let i = 0; i < 8; i++) { const x = -56 + i * 14, k = x * .84; stripes.push(cut(`M${k} -104H${k + 11.800}L${x + 14} -76a7 7 0 0 1 -14 0z`, tones[i % 2], { z: 2, thick: 2, foot: .2 })); }
  return group(cut(`${box(-50, -98, 5, 102)}${box(45, -98, 5, 102)}`, "#5b3825"), cut(box(-54, -38, 108, 42), "#8d5b35", { z: 1.5 }), cut(`${box(-54, -38, 108, 6)}${box(-30, -32, 3, 36)}${box(0, -32, 3, 36)}${box(28, -32, 3, 36)}`, "#6d4327", { z: 2.6, thick: 1.2 }),
    ...Array.from({ length: 7 }, (_, i) => cut(disc(0, 0, 6.500 + 2 * rnd(i, 96)), Array.isArray(goods) ? goods[i % goods.length] : goods, { x: -42 + i * 14, y: -42, z: 1.800 + (i % 2) * .7 })), stripes, sign ?? []);
};

/** Dünner Draht, auf dem Papier steckt. */
const wire = (length, tone = "#d9c7a0") => cut(box(-.45, -length, .9, length + 2), tone, { thick: .7, foot: 0 });

// --- Kulissen --------------------------------------------------------------------------

const BUILD = {
  blank() {
    return { ...pair({ text: true }), pieces: [], mood: { heart: ["#ffb060", 0], tint: "#ffb45e" } };
  },

  /** Die Taverne in der Winternacht. */
  tavern() {
    const moon = hanging(group(cut("M14 -26A27 27 0 1 0 26 14A22 22 0 1 1 14 -26z", "#ffe7b0", { glow: 1.25 }), shine("#ffd98a", 190, .35)), 90);
    const sky = group(at(moon, 128, -330, 0), ...[[-165, 130, 9], [-106, 82, 6], [64, 60, 7], [182, 150, 8], [-44, 104, 5]].map(([x, drop, r]) => at(hanging(cut(star(0, 0, r * 1.5), "#ffe0a0", { glow: 1.5 }), drop), x, -360, 0)));
    const inn = group(
      at(house({ w: 104, h: 56, roof: 46, wall: "#c08f60", tiles: "#8f3b2c", beam: "#4c2a1b", snow: "#eef1fb", chimney: 26, windows: [[-36, -44, 20, 24], [14, -44, 20, 24]] }), 92, 0, -6, .92),
      at(house({ w: 92, h: 60, roof: 44, wall: "#b07f54", tiles: "#7e3428", beam: "#4c2a1b", snow: "#eef1fb", windows: [[-32, -46, 20, 24], [10, -46, 20, 24]] }), -92, 0, -6, .9),
      at(house({ w: 124, h: 92, roof: 82, wall: "#cfa070", tiles: "#a8452f", beam: "#532d1d", snow: "#f4f6ff", door: [-15, 30, 58], windows: [[-50, -66, 24, 30], [26, -66, 24, 30], [-13, -126, 26, 30, true]] }), 0, 0, 2),
      cut(box(-30, -84, 60, 15, 3), "#5d321d", { z: 8 }), cut("M-4 -81h6v8h-6zM2 -79.500q4 0 4 2.500t-4 2.500v-1.500q2 0 2 -1t-2 -1z", "#ffd27a", { z: 9, glow: 1.2 }), cut(`${star(-18, -77, 4)}${star(18, -77, 4)}`, "#ffd27a", { z: 9, glow: 1.1 }));
    const smoke = group(Array.from({ length: 5 }, () => cut("M-9 0a8 8 0 0 1 5 -9a9 9 0 0 1 15 2a7 7 0 0 1 2 8q-10 5 -22 -1z", "#d6cfe6", { foot: 0, shadow: false })));
    moving(smoke, time => smoke.children.forEach((puff, i) => {
      const life = (time / 4600 + i / 5) % 1;
      puff.position.set(.06 * Math.sin(life * 6 + i) + .24 * life, 1.15 * life, 0);
      puff.scale.setScalar(Math.max(.01, (.35 + 1.0 * life) * Math.sin(Math.PI * Math.min(1, life * 1.05)) ** .5));
    }));
    inn.add(at(smoke, 122, -112, -8));
    const fence = () => group(Array.from({ length: 9 }, (_, i) => cut(`M${i * 13} 4V-20l3.500 -5 3.500 5V4z`, "#6b4532", { z: i % 2 * .2 })), cut(`${box(-3, -16, 118, 3.500)}${box(-3, -7, 118, 3.500)}`, "#593727", { z: -.8 }), cut(Array.from({ length: 9 }, (_, i) => `M${i * 13 - .5} -19l4 -6.500 4 6.500q-4 -3 -8 0z`).join(""), "#f4f6ff", { z: 1, foot: 0 }));
    return { ...pair({ ground: ["#cfd9f5", "#93a6dc", "#4f63a8"], motif: snowfield }), pieces: [
      piece(sky, 0, -1.46, { delay: 120 }),
      piece(group(cut(ridge(205, 200, 3, { rough: 54, sharp: true }), "#2b3670"), cut(ridge(205, 150, 4, { rough: 54, sharp: true }), "#35428a", { z: 2 })), 0, -1.32, { delay: 60 }),
      piece(cut(ridge(215, 110, 8, { rough: 70 }), "#26406f"), 0, -1.02, { delay: 110 }),
      ...[[-1.9, -.92, 118], [-1.5, -.8, 150], [-1.16, -.95, 108], [1.95, -.9, 126], [1.55, -.78, 156], [1.2, -.95, 112], [-.72, -.98, 100], [.78, -.98, 104]].map(([x, z, h], i) => piece(pine(h, ["#1f5560", "#1b4a58", "#276468"][i % 3], i, "#e9eefb"), x, z, { delay: 140 + 45 * i })),
      piece(inn, 0, -.34, { delay: 190, pace: 1250 }),
      piece(lamp(96), -1.42, .3, { delay: 380 }),
      piece(fence(), .78, .42, { delay: 420 }), piece(fence(), -2.18, .48, { delay: 440 }),
      piece(CAST.ciraLetter(), 1.02, .72, { delay: 520, scale: .62 }),
      piece(pine(96, "#276468", 4, "#f4f6ff"), 2.02, .92, { delay: 420 }), piece(pine(74, "#1f5560", 5, "#f4f6ff"), -2.05, 1.02, { delay: 460 }),
      ...[[-1.25, 1.12, 88, 15], [1.25, 1.2, 92, 19]].map(([x, z, w, seed]) => piece(cut(ridge(w, 24, seed, { rough: 60, arch: .8 }), "#f4f6ff", { foot: .25 }), x, z, { delay: 400 })),
    ], mood: { heart: ["#ff9a45", 2.6, [0, 1.3, .75]], fill: 1.05, rim: "#8aa0ff", tint: "#8a9bff", low: "#101a48" } };
  },

  /** Im Schankraum: Aria erzählt, alle hören zu. */
  hall() {
    const wall = group(cut("M-212 4V-150Q-212 -192 -170 -196Q0 -226 170 -196Q212 -192 212 -150V4z", "#8a5433", { foot: .35 }),
      cut(Array.from({ length: 13 }, (_, i) => box(-200 + i * 33, -176 - 20 * (1 - ((i - 6) / 6) ** 2), 2.400, 180)).join(""), "#6a3d24", { z: .9, thick: 1 }),
      cut("M-212 -52H212V-45H-212z", "#5b3320", { z: 1.3, thick: 2 }), cut("M-214 -150Q-212 -194 -170 -198Q0 -228 170 -198Q212 -194 214 -150V-136Q206 -182 166 -184Q0 -212 -166 -184Q-206 -182 -214 -136z", "#4a2818", { z: 2, thick: 3 }),
      ...pane(-158, -142, 50, 58, { arch: true, frame: "#4a2818", light: "#5b78d8", glow: .85, z: 1.4 }), cut(`${star(-146, -118, 4)}${star(-122, -126, 3)}${star(-128, -104, 3)}`, "#fff0c4", { z: 2.6, glow: 1.8, thick: .8 }));
    const hearth = group(cut("M-44 4V-92Q-44 -100 -36 -100H36Q44 -100 44 -92V4H28V-44Q28 -66 0 -66T-28 -44V4z", "#8d8693", { foot: .4, thick: 4 }), cut("M-50 -108H50V-96H-50z", "#5b3320", { z: 2.4, thick: 4 }), cut("M-28 4V-44Q-28 -66 0 -66T28 -44V4z", "#2a1016", { z: -1.4 }),
      ...Array.from({ length: 12 }, (_, i) => cut(box(-42 + (i % 2 ? 72 : 0) + 2 * rnd(i, 97), -92 + Math.floor(i / 2) * 15, 11, 8, 2), i % 3 ? "#a39ba8" : "#77707f", { z: 2, thick: .9 })), at(fire(.92), 0, -2, 1), cut("M-26 -4L20 -11 22 -5 -24 3zM26 -4L-20 -11 -22 -5 24 3z", "#4a2a1a", { z: 3 }),
      at(mug(), -34, -108, 6, .8), at(bottle("#4f8a6a", 24), 22, -108, 6), at(bottle("#a8452f", 19), 34, -108, 6));
    const shelf = group(cut(`${box(-46, -88, 92, 5)}${box(-46, -56, 92, 5)}`, "#5b3320", { z: 2, thick: 5 }), ...[0, 1].flatMap(row => Array.from({ length: 7 }, (_, i) => at(bottle(["#4f8a6a", "#a8452f", "#d9a24a", "#5b78b8", "#8a5fa8"][(i * 3 + row) % 5], 16 + 9 * rnd(i + row * 9, 98)), -38 + i * 12.600, -56 - row * 32 + 0, 5))));
    const counter = group(cut("M-62 4V-42H62V4z", "#7a4628", { foot: .4 }), cut(`${box(-62, -42, 124, 5)}${[-58, -28, 2, 32].map(x => box(x, -32, 25, 30)).join("")}`, "#925a34", { z: 1, thick: 1.4 }), cut(box(-67, -48, 134, 8, 2), "#b5763f", { z: 2.2, thick: 5 }), at(mug(), -44, -48, 8), at(mug(), -22, -48, 9, .9));
    const garland = group([-150, -76, 0, 76, 150].map((x, i) => { const node = at(lantern(["#ffc46a", "#ff9d5a", "#ffd98a"][i % 3], 1.15), x, -182 + 16 * Math.abs(i - 2), 0), swing = group(node); return moving(swing, time => { node.rotation.z = .07 * Math.sin(time / 800 + i * 1.7); }); }));
    return { ...pair({ ground: ["#b9784a", "#9a5c36", "#6b3a22"], motif: (ctx, w, h, side) => { planks("#5b2f18", "#c98a55")(ctx, w, h); rug(ctx, w, h, side); } }), pieces: [
      piece(wall, 0, -1.4, { delay: 30 }), piece(hearth, -.56, -1.18, { delay: 130, scale: 1.0 }), piece(at(shelf, 0, 0, 0), 1.34, -1.22, { delay: 160 }),
      piece(garland, 0, -.75, { delay: 230 }),
      piece(CAST.bo(), 1.34, -.86, { delay: 300, scale: 1.0 }), piece(counter, 1.36, -.58, { delay: 250 }),
      piece(barrel(), -1.98, -.82, { delay: 280 }), piece(barrel(), -1.62, -.66, { delay: 300, scale: .86 }),
      piece(CAST.guard(), -1.42, -.22, { delay: 360, scale: .84 }), piece(CAST.ranger(), 2.02, .0, { delay: 400, scale: .84, flip: true }),
      piece(CAST.cira(), .92, .32, { delay: 420, scale: .92, flip: true }), piece(CAST.aria(), -.16, .22, { delay: 470, scale: 1.14 }),
      piece(table(74), -1.28, .62, { delay: 400 }), piece(at(mug(), 0, -31, 0), -1.42, .64, { delay: 480 }), piece(at(mug(), 0, -31, 0, .9), -1.08, .64, { delay: 500 }),
      piece(barrel(), 1.95, .84, { delay: 460, scale: .8 }),
    ], mood: { heart: ["#ff8a3a", 4.6, [-.5, .9, -.3]], fill: .85, fillLow: "#5a2a14", rim: "#ff9f6a", tint: "#ff9a45", low: "#2a1026" } };
  },

  /** Zwei Dächer, dazwischen fliegen Briefe. */
  letters(start) {
    const tower = (tone, tiles, seed) => group(house({ w: 92, h: 104, roof: 54, wall: tone, tiles, beam: "#5a2f4a", windows: [[-32, -84, 22, 28, true], [12, -84, 22, 28, true], [-32, -38, 20, 24]], door: [6, 24, 42] }));
    const balcony = group(cut(box(-40, -6, 80, 8, 2), "#5a2f4a", { thick: 9 }), cut(Array.from({ length: 9 }, (_, i) => box(-36 + i * 9, -24, 2.400, 20)).join("") + box(-40, -27, 80, 4, 1), "#7a4464", { z: 6, thick: 1.400 }));
    const town = group(...[[-170, 78, 60, "#7d4a78"], [-112, 96, 52, "#6b3f70"], [-52, 70, 66, "#85507c"], [14, 92, 54, "#6b3f70"], [72, 74, 62, "#7d4a78"], [132, 98, 50, "#6b3f70"], [184, 76, 56, "#85507c"]].map(([x, h, w, tone], i) =>
      at(group(cut(`M${-w / 2} 4V${-h}L0 ${-h - 40}L${w / 2} ${-h}V4z`, tone, { foot: .5 }), cut(`M0 ${-h - 46}L${w / 2 + 6} ${-h + 1}v7L0 ${-h - 33}L${-w / 2 - 6} ${-h + 8}v-7z`, "#4f2a55", { z: 1 }), ...[-12, 6].map(a => cut(box(a, -h + 12, 9, 12), "#ffb870", { z: 1, glow: 1.5, thick: .8 }))), x, 0, i % 2 * 4)));
    const birds = Array.from({ length: 5 }, (_, i) => flyer(i % 2 ? "#6d5bb0" : "#d6457d")), air = group(birds), glow = shine("#ffb0d4", 70, .8);
    air.add(glow);
    moving(air, time => birds.forEach((bird, i) => {
      const back = i % 2, life = ((time - start) / 2600 + i * .2 + 10) % 1, t = back ? 1 - life : life;
      bird.position.set(lerp(-1.1, 1.1, t), 2.06 + .95 * Math.sin(Math.PI * t) + .07 * i + .04 * Math.sin(time / 190 + i), .16 * i);
      bird.rotation.z = (back ? 1 : -1) * .5 * Math.cos(Math.PI * t) * (back ? -1 : 1) * -1;
      bird.scale.setScalar(Math.min(1, 7 * Math.sin(Math.PI * life)) * 1.02);
      bird.userData.flap(time + i * 90);
      if (!i) glow.position.copy(bird.position);
    }));
    const thread = (x, y, node) => at(hanging(node, 60 + y), x, -350, 0);
    return { ...pair({ ground: ["#f0a8b8", "#b8648f", "#5d3468"], motif: cobbles(v => `rgba(${v > .5 ? "255,210,210" : "70,25,70"},${.10 + .14 * v})`) }), pieces: [
      piece(group(thread(-60, 20, cloud(96, "#f6c9d8")), thread(104, -14, cloud(76, "#e9b4d0")), thread(-168, -20, cloud(70, "#e9b4d0"))), 0, -1.45, { delay: 150 }),
      piece(town, 0, -1.25, { delay: 60 }),
      piece(tower("#d98a9a", "#8a3a6a"), -1.45, -.3, { delay: 180 }), piece(tower("#a98ad0", "#54408f"), 1.45, -.3, { delay: 220 }),
      piece(at(balcony, 0, -108, 0), -1.42, .02, { delay: 260 }), piece(at(balcony.clone(), 0, -108, 0), 1.42, .02, { delay: 300 }),
      piece(at(CAST.ariaLetter(), 0, -112, 0), -1.42, -.02, { delay: 340, scale: 1 }), piece(at(CAST.ciraLetter(), 0, -112, 0), 1.42, -.02, { delay: 380, flip: true }),
      piece(air, 0, .1, { delay: 420 }),
      piece(lamp(92), -.58, .5, { delay: 400 }), piece(lamp(92), .64, .34, { delay: 430, flip: true }),
      piece(tree(84, ["#a84a7c", "#c4628f", "#de86a6"], 3), 0, -.72, { delay: 300 }), piece(tree(66, ["#8f3f78", "#b05288", "#d078a0"], 6), -2.08, .7, { delay: 420 }), piece(tree(60, ["#8f3f78", "#b05288", "#d078a0"], 9), 2.1, .76, { delay: 440 }),
    ], mood: { heart: ["#ff8fb0", 3.4, [0, 1.6, .9]], fill: 1.15, rim: "#c08aff", tint: "#ff8fc0", low: "#2a1040" } };
  },

  /** Der Markt am Abend; ein Lichtkegel sucht die Zielperson. */
  market(start) {
    const { lock } = MARK.snooper, when = start + lock;
    const houses = group(...[[-165, 100, 86, "#3f6a7a", "#27424f"], [-82, 124, 78, "#4f7f8a", "#2c4a58"], [0, 106, 84, "#3f6a7a", "#27424f"], [84, 128, 80, "#4a7785", "#2c4a58"], [168, 104, 84, "#3f6a7a", "#27424f"]].map(([x, h, w, tone, roof], i) =>
      at(house({ w, h, roof: 48, wall: tone, tiles: roof, beam: "#22343f", windows: [[-28, -h + 14, 18, 24, true], [8, -h + 14, 18, 24, true], [-28, -h + 56, 18, 20], [8, -h + 56, 18, 20]] }), x, 0, i % 2 * 5)));
    const crowd = [["guard", -1.9, -.42, .84, 0], ["elf", -1.02, -.5, .84, 1], ["ranger", 1.16, -.52, .84, 0], ["nia", 2.0, -.3, .88, 1], ["cira", -1.32, .42, .98, 0], ["dex", 1.42, .36, 1.0, 1]];
    const people = crowd.map(([name, x, z, scale, flip], i) => piece(CAST[name](), x, z, { delay: 300 + 50 * i, scale, flip: !!flip }));
    const bo = CAST.bo(), star_ = group(cut("M0 0L-11 -17H11z", "#ff8d4a", { glow: 1.7 }), shine("#ff8d4a", 70, .6, 0, -10));
    moving(star_, time => { const t = part(time, when, 500); star_.visible = t > 0; star_.position.y = 1.46 + .06 * Math.sin(time / 170) + .6 * (1 - spring(t)); star_.rotation.y = time / 420; });
    // Der Lichtkegel: ein Dreieck aus Licht und ein heller Fleck am Boden.
    const beam = new THREE.Mesh(new THREE.ConeGeometry(.74, 4.6, 48, 1, true), new THREE.MeshBasicMaterial({ color: "#ffd9a0", transparent: true, opacity: .0, blending: THREE.AdditiveBlending, depthWrite: false, side: THREE.DoubleSide, alphaMap: canvasTexture(8, 256, (ctx, w, h) => { const g = ctx.createLinearGradient(0, 0, 0, h); g.addColorStop(0, "#fff"); g.addColorStop(.5, "#666"); g.addColorStop(1, "#111"); ctx.fillStyle = g; ctx.fillRect(0, 0, w, h); }, { colour: false }) }));
    const pool = new THREE.Mesh(new THREE.CircleGeometry(.8, 48), new THREE.MeshBasicMaterial({ color: "#ffcf8a", transparent: true, blending: THREE.AdditiveBlending, depthWrite: false, map: shine("#fff", 1).material.map }));
    pool.rotation.x = -Math.PI / 2;
    const light = new THREE.Group();
    light.add(beam, pool);
    const mover = time => {
      const t = time - start, x = t < 420 ? lerp(-2.0, -1.0, soft(part(t, -200, 620))) : t < 850 ? lerp(-1.0, 1.42, soft(part(t, 420, 430))) : lerp(1.42, .05, soft(part(t, 900, lock - 900)));
      light.position.set(x, pageHeight(.5) + .02, .44);
      beam.position.y = 2.3; beam.material.opacity = .30 * part(t, -100, 300); pool.material.opacity = .95 * part(t, -100, 300);
      light.scale.setScalar(1 + .16 * Math.exp(-Math.max(0, t - lock) / 160) * (t > lock));
    };
    return { ...pair({ ground: ["#6f9a9f", "#3d6672", "#1d3644"], motif: cobbles(v => `rgba(${v > .5 ? "190,230,230" : "10,30,40"},${.10 + .16 * v})`) }), extras: [light], pieces: [
      piece(houses, 0, -1.34, { delay: 50 }),
      piece(at(bunting(420, 34, ["#e8693a", "#f2c45a", "#f4ead6", "#c9447a"], 15), 0, -214, 0), 0, -1.0, { delay: 260 }), piece(at(bunting(420, 46, ["#f2c45a", "#f4ead6", "#4fb0a8", "#e8693a"], 15), 0, -190, 0), 0, -.42, { delay: 320 }),
      piece(stall(["#c9522f", "#f4ead6"], "#9fd0da"), -1.28, -.86, { delay: 160 }), piece(stall(["#2f8a84", "#f4ead6"], ["#d9543a", "#e8a23a", "#7fae4a"]), .22, -.94, { delay: 200 }), piece(stall(["#d9a23a", "#f4ead6"], ["#b58ad0", "#e8c478"]), 1.66, -.86, { delay: 240 }),
      ...people, piece(group(bo, star_), .05, .44, { delay: 420, scale: 1.12 }),
      piece(crate(), -2.05, .74, { delay: 440, scale: .8 }), piece(crate("#8f5f36"), 2.06, .86, { delay: 460, scale: .76 }), piece(barrel(), -.72, .1, { delay: 420, scale: .6 }),
    ], movers: [mover], mood: { heart: ["#ffb45a", 3.2, [0, 1.5, 1.0]], fill: .95, rim: "#62d6d0", tint: "#4fc4bc", low: "#06262e" } };
  },

  /** Die Waldlichtung: Wer außer Hörweite gerät, klappt zurück in die Seite. */
  clearing(start) {
    const SCALE = .1;   // so groß ist ein Yalm auf der Seite
    const spots = [["dex", -18, -5.5, 1], ["nia", 17.5, -1.5, 1], ["guard", -11.5, -10.5, 0], ["elf", 11.8, -10, 1], ["cira", 5.6, 1.6, 1], ["bo", -5.8, 1.4, 0], ["ranger", 15, 8.5, 1]];
    const gone = far => { let t = 0; while (t < 5000 && yalms(t) > far) t += 20; return start + t; };
    const people = spots.map(([name, x, z, flip], i) => {
      const far = Math.hypot(x, z), when = far > yalms(4900) ? gone(far) : null;
      return piece(CAST[name](), x * SCALE, z * SCALE, { delay: 260 + 50 * i, scale: .84, flip: !!flip, fold: when && (time => { const t = part(time, when, 520); return t * t * (2.4 - 1.4 * t); }) });
    });
    const ring = new THREE.Mesh(new THREE.RingGeometry(.972, 1, 128), new THREE.MeshBasicMaterial({ color: new THREE.Color("#ffcf7a").multiplyScalar(2.2), transparent: true, side: THREE.DoubleSide, depthWrite: false }));
    const field = new THREE.Mesh(new THREE.CircleGeometry(1, 96), new THREE.MeshBasicMaterial({ color: "#ff9d4a", transparent: true, opacity: .16, blending: THREE.AdditiveBlending, depthWrite: false }));
    const waves = [0, 1, 2].map(() => new THREE.Mesh(new THREE.RingGeometry(.985, 1, 96), new THREE.MeshBasicMaterial({ color: new THREE.Color("#ffd98a").multiplyScalar(1.4), transparent: true, side: THREE.DoubleSide, depthWrite: false })));
    const circle = new THREE.Group();
    circle.add(ring, field, ...waves);
    circle.rotation.x = -Math.PI / 2; circle.position.y = pageHeight(.9) + .035;
    const mover = time => {
      const t = time - start, r = yalms(t) * SCALE * spring(part(t, 250, 900));
      circle.visible = t > 250;
      ring.scale.setScalar(Math.max(.01, r)); field.scale.setScalar(Math.max(.01, r));
      waves.forEach((wave, i) => { const life = (t / 1700 + i / 3) % 1; wave.scale.setScalar(Math.max(.01, r * life)); wave.material.opacity = .75 * (1 - life); });
    };
    const forest = [[-2.1, -1.2, 150], [-1.7, -1.34, 180], [-1.25, -1.28, 142], [-.8, -1.38, 172], [-.3, -1.3, 150], [.2, -1.38, 176], [.7, -1.3, 146], [1.15, -1.38, 182], [1.62, -1.28, 150], [2.05, -1.2, 168]];
    return { ...pair({ ground: ["#7fbf8a", "#3f8a68", "#1b4a44"], motif: meadow(["#2f7a56", "#9ad08a", "#1f5f4a"], ["#fff3c4", "#ffd0dc", "#bfe8ff"]) }), extras: [circle], pieces: [
      piece(group(cut(ridge(210, 150, 31, { rough: 90 }), "#1f5a5c"), cut(ridge(210, 110, 34, { rough: 80 }), "#276a62", { z: 2 })), 0, -1.5, { delay: 20 }),
      ...forest.map(([x, z, h], i) => piece(i % 3 === 1 ? tree(h * .86, ["#1f6a56", "#2f8566", "#4aa078"], i) : pine(h, ["#1a5a50", "#236a58", "#174c4a"][i % 3], i), x, z, { delay: 60 + 30 * i })),
      ...people, piece(CAST.ariaPlain(), 0, 0, { delay: 420, scale: 1.0 }),
      piece(tree(70, ["#1f6a56", "#2f8566", "#4aa078"], 21), -2.1, 1.05, { delay: 420 }), piece(pine(80, "#236a58", 22), 2.15, 1.2, { delay: 440 }),
    ], movers: [mover], mood: { heart: ["#ffc070", 3.2, [0, 1.3, .6]], fill: 1.15, rim: "#7affd0", tint: "#5fd0a8", low: "#06302a" } };
  },

  /** Ein kleines Theater: Nia tritt ins Rampenlicht. */
  theatre(start) {
    const drape = (side, folds = 5) => {
      const w = 74, parts = [];
      for (let i = 0; i < folds; i++) { const x = i * w / folds; parts.push(cut(`M${x} -205H${x + w / folds + 4}C${x + w / folds + 8} -140 ${x + w / folds - 6 - i * 3} -80 ${x + w / folds + 2} 4H${x - 2}C${x - 8} -80 ${x + 4} -140 ${x} -205z`, i % 2 ? "#a8263a" : "#c4354a", { z: i % 2 * 1.4, foot: .45 })); }
      parts.push(cut(`M-4 -86Q${w * .5} -66 ${w + 4} -90V-80Q${w * .5} -56 -4 -76z`, "#e8b04a", { z: 3.4, thick: 1.6 }));
      return at(group(parts), 0, 0, 0, 1, side < 0);
    };
    const arch = group(cut("M-208 4V-236H208V4H176V-190Q0 -214 -176 -190V4z", "#6d2436", { foot: .3, thick: 5 }), cut("M-170 4V-184Q0 -206 170 -184V4h5V-189Q0 -212 -175 -189V4z", "#e8b04a", { z: 2.6, thick: 2 }), cut(Array.from({ length: 11 }, (_, i) => star(-190 + i * 38, -222, 8)).join(""), "#ffd98a", { z: 2.8, glow: 1.3, thick: 1.6 }),
      cut(Array.from({ length: 8 }, (_, i) => `M${-172 + i * 43} -196h43v8q-21.500 30 -43 0z`).join(""), "#c4354a", { z: 3.4, thick: 2, foot: 0 }), cut(Array.from({ length: 8 }, (_, i) => `M${-172 + i * 43} -189q21.500 30 43 0v5q-21.500 30 -43 0z`).join(""), "#e8b04a", { z: 4.6, thick: 1.2, foot: 0 }));
    const back = group(cut("M-190 4V-200H190V4z", "#2b3a7a", { foot: .2 }), cut(ridge(190, 80, 41, { rough: 60 }), "#3a4f9a", { z: 1.4 }), cut(disc(70, -140, 24), "#ffe7b0", { z: 1, glow: 1.2 }), cut([[-120, -150, 7], [-60, -172, 5], [-10, -140, 6], [20, -176, 4], [-150, -110, 4], [130, -120, 5]].map(([x, y, r]) => star(x, y, r)).join(""), "#fff0c4", { z: 1, glow: 1.5, thick: .8 }));
    const lights = group(Array.from({ length: 9 }, (_, i) => group(cut("M-9 2a9 10 0 0 1 18 0z", "#5b3320", { z: 1 }), cut(disc(0, -2, 5), "#ffe0a0", { glow: 2.4 }), shine("#ffb45e", 60, .55, 0, -3, 5)).translateX((-160 + i * 40) / 100)));
    const nia = CAST.nia(), open = time => soft(part(time, start + 60, 800));
    const curtain = side => { const node = drape(side), pivot = group(node); return moving(pivot, time => { const t = open(time); pivot.position.x = side * lerp(.0, .98, t); pivot.scale.x = lerp(2.24, 1, t); }); };
    return { ...pair({ ground: ["#d98a5a", "#a8553a", "#5b2430"], motif: planks("#6b2f1c", "#e0a06a") }), pieces: [
      piece(back, 0, -1.4, { delay: 40 }), piece(tree(104, ["#33508f", "#4464a8", "#5a7ec4"], 5), -1.2, -1.1, { delay: 160 }), piece(tree(92, ["#33508f", "#4464a8", "#5a7ec4"], 8), 1.26, -1.15, { delay: 180 }),
      piece(CAST.elf(), -1.02, -.62, { delay: 260, scale: .96 }), piece(CAST.dex(), 1.02, -.62, { delay: 290, scale: .96, flip: true }),
      piece(nia, 0, -.12, { delay: 330, scale: 1.34 }),
      piece(group(curtain(1), curtain(-1)), 0, .18, { delay: 90 }), piece(arch, 0, .32, { delay: 60 }), piece(lights, 0, .86, { delay: 360 }),
    ], mood: { heart: ["#ffd08a", 5.2, [0, 1.3, 1.1]], fill: .9, rim: "#ff8fa0", tint: "#ff6f7f", low: "#2c0a1e" } };
  },

  /** Die Kristallhöhle: Beim Klick fallen Masken vor die Gesichter. */
  crystals(start) {
    const { click } = MARK.names, team = [["bo", -1.3, .12, 1.02, 0, "#4fb0a8"], ["ariaPlain", -.46, .36, 1.08, 0, "#e8693a"], ["cira", .44, .38, 1.08, 1, "#8c68f5"], ["nia", 1.28, .1, 1.04, 1, "#d6457d"]];
    const people = team.map(([name, x, z, scale, flip, tone], i) => {
      const who = CAST[name](), { head } = who.userData;
      const mask = group(cut("M-21 -90Q-11 -96 0 -90Q11 -96 21 -90Q23 -74 11 -73Q4 -73 0 -79Q-4 -73 -11 -73Q-23 -74 -21 -90zM-13.500 -84.500a4.800 3.600 0 1 0 9.600 0a4.800 3.600 0 1 0 -9.600 0zM3.900 -84.500a4.800 3.600 0 1 0 9.600 0a4.800 3.600 0 1 0 -9.600 0z", tone, { foot: 0, thick: 2 }), cut(`${star(0, -92, 5)}${star(-17, -79, 2.600)}${star(17, -79, 2.600)}`, "#ffe3a0", { z: 1.3, glow: 1.3, thick: 1 }));
      const line = cut(box(-.3, -330, .6, 236), "#efe2c4", { foot: 0, thick: .5, shadow: false });
      const drop = group(mask, line);
      drop.position.z = .115;
      head.add(drop);
      moving(drop, time => { const t = spring(part(time, start + click + 60 + i * 90, 700), 11, 5.5); drop.position.y = 2.6 * (1 - t); drop.visible = time > start + click; line.visible = t < 1.2; drop.rotation.z = .12 * (1 - t); });
      return piece(who, x, z, { delay: 320 + 60 * i, scale, flip: !!flip });
    });
    const cave = group(cut("M-212 4V-120Q-214 -230 -120 -238Q0 -252 120 -238Q214 -230 212 -120V4H150V-96Q150 -176 76 -186Q0 -196 -76 -186Q-150 -176 -150 -96V4z", "#35246b", { foot: .2, thick: 4 }), cut("M-204 4V-112Q-206 -222 -116 -229Q0 -242 116 -229Q206 -222 204 -112V4h-5V-112Q200 -216 114 -223Q0 -236 -114 -223Q-200 -216 -199 -112V4z", "#5a3fa8", { z: 2.2 }),
      cut([[-120, 40], [-84, 58], [-40, 34], [6, 50], [52, 36], [92, 60], [126, 38]].map(([x, l]) => `M${x - 9} -196L${x} ${-186 + l} ${x + 9} -196z`).join(""), "#4a3390", { z: 1.2, foot: 0 }));
    const rocks = [[-1.95, -.9, 52, 190, -.1], [-1.5, -1.05, 42, 136, .12], [1.9, -.92, 50, 200, .1], [1.46, -1.06, 40, 142, -.12], [-.72, -1.14, 46, 158, -.05], [0, -1.2, 58, 214, .02], [.72, -1.14, 44, 166, .07], [-2.1, .5, 32, 84, -.16], [2.12, .56, 34, 92, .16], [-1.85, .78, 22, 50, .1], [1.84, .84, 20, 46, -.1]];
    const glimmer = group(Array.from({ length: 16 }, (_, i) => { const s = cut(star(0, 0, 5 + 5 * rnd(i, 99)), "#efe4ff", { glow: 2, foot: 0, thick: .8 }); s.position.set(-1.9 + 3.8 * rnd(i, 100), .5 + 1.9 * rnd(i, 101), .5 * rnd(i, 102)); return moving(s, time => s.scale.setScalar(.05 + Math.max(0, Math.sin(time / 380 + i * 2.4)) ** 3)); }));
    return { ...pair({ ground: ["#b9a2ff", "#6a4ec4", "#2a1b5c"], motif: specks(i => `rgba(240,230,255,${.2 + .5 * rnd(i, 103)})`, 200, 5, 104) }), pieces: [
      piece(cave, 0, -1.44, { delay: 20 }), ...rocks.map(([x, z, w, h, lean], i) => { const c = crystal(w, h, ["#8f6ff0", "#7a58e0", "#a88aff"][i % 3]); c.rotation.z = -lean; return piece(group(c), x, z, { delay: 80 + 35 * i }); }),
      piece(glimmer, 0, -.7, { delay: 300 }), ...people,
    ], mood: { heart: ["#b09aff", 2.5, [0, 1.7, 1.2]], fill: 1.2, rim: "#b48aff", tint: "#8c68f5", low: "#1c0c50" } };
  },

  /** Ein Haufen Gil und ein Marktschreier; der Besen fegt beides fort. */
  coins(start) {
    const when = start + MARK.adverts.sweep, coin = (r, i) => group(cut(disc(0, 0, r), "#e0a53f", { foot: .1, thick: 2.4 }), cut(`${disc(0, 0, r * .8)}`, "#f2c45a", { z: 1.2, foot: 0, thick: .8 }), cut(star(0, 0, r * .55, 4, .36), "#b87a24", { z: 1.7, thick: .8, foot: 0 }));
    const heap = Array.from({ length: 46 }, (_, i) => { const row = Math.floor(Math.sqrt(i)), k = i - row * row, node = coin(13 + 3 * rnd(i, 107), i); node.userData.home = [(k - row) * .17 + .05 * (rnd(i, 108) - .5), 1.18 - row * .17 + .04 * rnd(i, 109), .02 * (i % 5) + .025 * row]; node.userData.fly = [1.7 + 2.5 * rnd(i, 110), 1.2 + 2.6 * rnd(i, 111), 6 * (rnd(i, 112) - .5)]; return node; });
    const pile = moving(group(heap), time => {
      for (const node of heap) { const [x, y, z] = node.userData.home, [vx, vy, spin] = node.userData.fly, t = Math.max(0, time - when - 90 - (x + .8) * 150) / 1000; node.position.set(x + vx * 1.5 * t, y + vy * 1.5 * t - 3.4 * t * t, z + .4 * t); node.rotation.set(spin * t, spin * 1.4 * t, spin * t); node.visible = t < 1.6; }
    });
    const horn = group(cut("M-14 -9L44 -32V26L-14 9Q-22 0 -14 -9z", "#d8463e", { foot: .1, thick: 3 }), cut("M40 -35q12 32 0 64q-9 -32 0 -64z", "#ffd27a", { z: 1.6, thick: 3 }), cut("M-4 7L2 28h9L8 3z", "#8f2f35", { z: -1 }));
    const shout = [0, 1, 2].map(i => cut(`M${54 + i * 11} ${-20 - i * 7}q${10 + i * 3} ${20 + i * 6} 0 ${38 + i * 13}l-3.500 -2q${8 + i * 3} ${-17 - i * 5} 0 ${-34 - i * 11}z`, "#ffe3a0", { glow: 1.5, foot: 0, thick: 1 }));
    horn.add(...shout);
    moving(horn, time => { const t = Math.max(0, time - when - 30) / 1000; shout.forEach((s, i) => { s.visible = (time / 110 + i) % 4 > i && t <= 0; }); horn.rotation.z = .25 + .05 * Math.sin(time / 60) * (t <= 0) - 5 * t; horn.position.set(-.92 + 4.4 * t, 1.62 + 2.2 * t - 3 * t * t, .2); horn.visible = t < 1.4; });
    const broom = group(cut("M-3 -250H3V-60H-3z", "#a8703e", { foot: 0, thick: 3 }), cut("M-10 -66H10L30 -4Q0 6 -30 -4z", "#e0b45a", { z: 1, thick: 4 }), cut("M-11 -68H11V-58H-11z", "#a8352f", { z: 2.6, thick: 3 }), cut(Array.from({ length: 7 }, (_, i) => `M${-1 + (i - 3) * 2.4} -56L${(i - 3) * 8.400} -4h1.600L${.8 + (i - 3) * 2.4} -56z`).join(""), "#b0802f", { z: 3.400, thick: .8, foot: 0 }));
    const sweep = moving(group(broom), time => { const t = part(time, when - 380, 950); broom.position.set(lerp(-3.6, 3.9, t * t * (3 - 2 * t)), .28 + .5 * (1 - Math.sin(Math.PI * t)), .5); broom.rotation.z = lerp(.55, -.75, t); broom.visible = t > 0 && t < 1; });
    return { ...pair({ ground: ["#d9c49a", "#a88a5a", "#5f4630"], motif: cobbles(v => `rgba(${v > .5 ? "255,240,200" : "60,40,20"},${.08 + .14 * v})`) }), pieces: [
      piece(group(cut(ridge(208, 130, 51, { rough: 80 }), "#8a5f3a"), cut(ridge(208, 92, 55, { rough: 70 }), "#a87646", { z: 2 })), 0, -1.35, { delay: 20 }), piece(stall(["#c9522f", "#ffe3a0"], "#e0a53f"), -1.5, -.8, { delay: 120 }), piece(stall(["#8f5fb0", "#ffe3a0"], "#e0a53f"), 1.5, -.8, { delay: 150 }),
      piece(at(bunting(400, 30, ["#e8693a", "#f2c45a", "#f4ead6"], 14), 0, -176, 0), 0, -.6, { delay: 200 }), piece(group(pile, horn, sweep), 0, .1, { delay: 160, pace: 800 }),
    ], mood: { heart: ["#ffc070", 2.6, [0, 1.4, .9]], fill: .95, rim: "#ffcf7a", tint: "#ffb03a", low: "#2c1606" } };
  },

  /** Eine Schriftrolle mit großer Feder. */
  scroll() {
    const roll = y => group(cut(box(-112, y - 11, 224, 22, 11), "#e0bd84", { foot: 0, thick: 9 }), cut(`${disc(-112, y, 13)}${disc(112, y, 13)}`, "#a8352f", { z: 3, thick: 5 }), cut(`${disc(-112, y, 6)}${disc(112, y, 6)}`, "#ffd27a", { z: 5.6, thick: 1.4 }));
    const sheet_ = group(cut("M-98 -6V-172H98V-6z", "#f6e6c4", { foot: .2 }), roll(-172), roll(-8), cut([[-152, 118], [-134, 150], [-116, 96], [-62, 140], [-44, 110], [-28, 64]].map(([y, w]) => box(-78, y, w, 5, 2)).join(""), "#b58a56", { z: 1, thick: .7, foot: 0 }), cut("M-60 -72L-36 -104h10L-50 -72z", "#e06a2c", { z: 1.4, thick: 1.6, foot: 0 }), cut(box(-16, -94, 88, 9, 3), "#e06a2c", { z: 1.400, thick: 1.400, foot: 0 }));
    const pen = quill("#ffffff"); pen.scale.setScalar(2.1);
    // Schreibt eine Zeile und schwingt im Bogen zurück an den Anfang der nächsten.
    moving(pen, time => { const t = (time / 1150) % 1, x = t < .76 ? t / .76 : 1 - soft((t - .76) / .24), up = t < .76 ? 0 : Math.sin(Math.PI * (t - .76) / .24); pen.position.set(.1 + .62 * x, .78 + .03 * (1 - up) * Math.sin(time / 55) + .16 * up, .22 + .12 * up); pen.rotation.z = .12 * (1 - up) * Math.sin(time / 110) - .18 * up; });
    const books = (x, tones) => group(tones.map((tone, i) => group(cut(box(-34 + 3 * (i % 2) + x, -16 - i * 17, 68 - 5 * (i % 3), 15, 2), tone, { foot: .1, thick: 12 }), cut(`${box(-26 + x, -16 - i * 17, 3, 15)}${box(18 + x, -16 - i * 17, 3, 15)}`, "#e8c478", { z: 6, thick: .8, foot: 0 }))));
    return { ...pair({ ground: ["#7fa0d8", "#4a68a8", "#22315c"], motif: specks(i => `rgba(220,232,255,${.14 + .4 * rnd(i, 113)})`, 170, 5, 114) }), pieces: [
      piece(group(cut(ridge(206, 176, 61, { rough: 60, sharp: true }), "#2b3a78"), cut(ridge(206, 128, 64, { rough: 60, sharp: true }), "#3a4f9a", { z: 2 })), 0, -1.38, { delay: 20 }),
      piece(books(0, ["#8f2f35", "#2f6a78", "#d08a3a", "#5a4494"]), -1.72, -.5, { delay: 140 }), piece(books(0, ["#3f6a4f", "#a8452f", "#4a5fa8"]), 1.76, -.42, { delay: 180 }),
      piece(group(sheet_, pen), 0, -.05, { delay: 180, scale: 1.05 }), piece(at(lantern("#ffc46a", 1.1), 0, -74, 0), -1.74, -.3, { delay: 260 }),
    ], mood: { heart: ["#ffd08a", 3.6, [0, 1.3, 1.0]], fill: 1.15, rim: "#8ab0ff", tint: "#6a90ff", low: "#0c1648" } };
  },

  /** Die Schatztruhe, in der die Szenen landen. */
  chest(start) {
    const lid = group(cut("M-78 0V-22Q-78 -58 0 -58T78 -22V0z", "#8a4f2a", { foot: .2, thick: 6 }), cut("M-82 2V-22Q-82 -62 0 -62T82 -22V2H70V-20Q70 -50 0 -50T-70 -20V2z", "#e0a53f", { z: 3.2, thick: 3 }), cut(box(-9, -60, 18, 62), "#e0a53f", { z: 3.4, thick: 3 }));
    const hinge = group(lid); hinge.position.set(0, .7, -.16);
    moving(hinge, time => { hinge.rotation.x = -1.05 * spring(part(time, start + 80, 800), 8, 5) + .02 * Math.sin(time / 300); });
    const chest = group(cut("M-78 4V-70H78V4z", "#9a5b32", { foot: .4, thick: 6 }), cut(`${box(-82, -74, 164, 12)}${box(-82, -8, 164, 14)}${box(-82, -74, 13, 78)}${box(69, -74, 13, 78)}`, "#e0a53f", { z: 3.2, thick: 3 }), cut("M-15 -74H15V-44Q15 -32 0 -32T-15 -44z", "#e0a53f", { z: 5, thick: 3 }), cut("M0 -62a5.500 5.500 0 0 1 3 10l2 11h-10l2 -11a5.500 5.500 0 0 1 3 -10z", "#3a1d14", { z: 6.600, thick: 1 }), shine("#ffd27a", 330, .55, 0, -84, -6));
    const pages = Array.from({ length: 7 }, (_, i) => group(cut(box(-16, -21, 32, 42, 2), "#fff3dc", { foot: 0, thick: 1.2 }), cut([0, 1, 2, 3, 4].map(k => box(-11, -15 + k * 7, [22, 18, 21, 15, 10][(k + i) % 5], 2.600, 1)).join(""), i % 2 ? "#e06a2c" : "#8a6a9a", { z: .8, thick: .6, foot: 0 })));
    const flight = moving(group(pages), time => pages.forEach((page, i) => {
      const life = ((time - start) / 1900 + i / 7 + 5) % 1, side = i % 2 ? 1 : -1;
      page.position.set(side * (1.55 - .1 * i) * (1 - life) ** 1.3, 2.5 - 1.75 * life + .55 * Math.sin(Math.PI * life), .1 + .05 * i);
      page.rotation.set(1.2 * life, side * 2.4 * (1 - life), side * .8 * Math.sin(life * 5));
      page.scale.setScalar(Math.min(1, 6 * life) * (1 - .55 * life ** 4) * (life < .97 ? 1 : .01));
    }));
    return { ...pair({ ground: ["#e8b078", "#b06a48", "#5b2c38"], motif: (ctx, w, h, side) => { planks("#6b341f", "#e0a870")(ctx, w, h); } }), pieces: [
      piece(group(cut("M-206 4V-170H206V4z", "#6d3a3f", { foot: .3 }), cut(Array.from({ length: 4 }, (_, i) => box(-206, -160 + i * 42, 412, 6)).join(""), "#4a2430", { z: 2, thick: 5 }), ...Array.from({ length: 44 }, (_, i) => { const row = i % 3, h = 24 + 9 * rnd(i, 117), x = -196 + Math.floor(i / 3) * 27 + 5 * rnd(i, 118); return cut(box(x, -118 + row * 42 - h, 10 + 9 * rnd(i, 119), h, 1), ["#a8452f", "#2f6a78", "#d09a3a", "#5a4494", "#3f7a5a", "#b04f86"][(i * 5 + row) % 6], { z: 3.4, thick: 3, foot: .2 }); })), 0, -1.3, { delay: 20 }),
      piece(group(chest, hinge), 0, -.05, { delay: 170, scale: 1.12 }), piece(flight, 0, .1, { delay: 300 }), piece(at(group(barrel()), 0, 0, 0), -1.85, .1, { delay: 220, scale: .9 }), piece(at(lantern("#ffc46a", 1.3), 0, -96, 0), 1.8, .05, { delay: 260 }), piece(crate(), 1.8, .0, { delay: 220 }), 
    ], mood: { heart: ["#ffc060", 5.0, [0, 1.25, .45]], fill: .95, rim: "#ffb08a", tint: "#ff9a5a", low: "#2c0e1a" } };
  },

  /** Halb Nacht, halb Tag: zwei Gesichter desselben Hauses. */
  halves() {
    const half = side => {
      const night = side < 0, sky = night ? "#2b3a8a" : "#f2b45a", hill = night ? "#26407a" : "#9ab04a";
      const plane = cut(`M${side * 1} 4V-206Q${side * 200} -200 ${side * 206} -110V4z`, sky, { foot: 0 });
      const orb = night ? cut("M-96 -176A26 26 0 1 0 -84 -138A21 21 0 1 1 -96 -176z", "#ffe7b0", { z: 1, glow: 1.3 }) : group(cut(star(104, -146, 46, 14, .62), "#ffd98a", { z: .8, glow: 1.2, foot: 0 }), cut(disc(104, -146, 25), "#fff0b8", { z: 1.8, glow: 1.5 }));
      return group(plane, orb, night ? cut([[-40, -150, 7], [-60, -178, 5], [-150, -120, 6], [-30, -110, 4]].map(([x, y, r]) => star(x, y, r)).join(""), "#fff0c4", { z: 1, glow: 1.6, thick: .8 }) : at(cloud(56, "#fff6e2"), 46, -128, 4), cut(`M${side * 1} 4V-52Q${side * 70} -84 ${side * 130} -56T${side * 206} -62V4z`, hill, { z: 2 }));
    };
    const home = side => { const node = house({ w: 128, h: 82, roof: 76, wall: side < 0 ? "#6f78b8" : "#f0cf96", tiles: side < 0 ? "#39408a" : "#d9603a", beam: side < 0 ? "#232a5c" : "#8a5230", windows: [[-46, -60, 24, 30], [22, -60, 24, 30], [-13, -116, 26, 30, true]], door: [-14, 28, 52] }); return node; };
    // Jede Hälfte wird in der Mitte abgeschnitten.
    const clip = (node, side) => { const plane = new THREE.Plane(new THREE.Vector3(side, 0, 0), 0); node.traverse(mesh => { if (!mesh.isMesh) return; const own = material => { const copy = material.clone(); copy.clippingPlanes = [plane]; return copy; }; mesh.material = Array.isArray(mesh.material) ? mesh.material.map(own) : own(mesh.material); }); return node; };
    const brush = group(cut("M-3.500 -150L-5 -52H5L3.500 -150Q0 -156 -3.500 -150z", "#c9522f", { foot: 0, thick: 4 }), cut("M-6.500 -56H6.500V-40H-6.500z", "#e0c27a", { z: 1, thick: 4 }), cut("M-7 -41H7Q12 -20 0 4Q-12 -20 -7 -41z", "#5b78d8", { z: 1, thick: 4, foot: 0 }));
    moving(brush, time => { brush.rotation.z = -.35 + .16 * Math.sin(time / 260); brush.position.y = .55 + .05 * Math.sin(time / 260); });
    return { left: pageTexture(-1, { ground: ["#8fa4e8", "#4a5fb8", "#1f2a66"], motif: snowfield }), right: pageTexture(1, { ground: ["#d8e08a", "#9ab04a", "#5b7a34"], motif: meadow(["#6f9a3a", "#e0e890", "#55802f"], ["#fff", "#ffd0a0", "#ff9a7a"]) }), pieces: [
      piece(half(-1), 0, -1.35, { delay: 30 }), piece(half(1), 0, -1.35, { delay: 60 }),
      piece(pine(128, "#24407f", 71, "#dfe6ff"), -1.62, -.75, { delay: 160 }), piece(pine(104, "#2c4a90", 72, "#dfe6ff"), -1.16, -.95, { delay: 190 }), piece(tree(124, ["#4f8a3a", "#6fa84a", "#98c45f"], 73), 1.62, -.75, { delay: 160 }), piece(tree(98, ["#4f8a3a", "#6fa84a", "#98c45f"], 74), 1.14, -.95, { delay: 190 }),
      piece(clip(home(-1), -1), 0, -.25, { delay: 230 }), piece(clip(home(1), 1), 0, -.25, { delay: 230 }),
      piece(CAST.ariaPlain(), -.95, .42, { delay: 330, scale: .98 }), piece(CAST.dex(), .98, .42, { delay: 370, scale: .98, flip: true }), piece(brush, 2.0, .6, { delay: 380 }), piece(lamp(92), -1.85, .5, { delay: 360 }),
    ], mood: { heart: ["#ffc98a", 3.6, [0, 1.3, 1.0]], fill: 1.2, rim: "#a8b4ff", tint: "#8a9bff", low: "#14184a" } };
  },

  /** Der Morgen: die Sonne geht auf, alle sitzen am Feuer. */
  dawn(start) {
    const rays = cut(Array.from({ length: 18 }, (_, i) => { const a = i / 18 * TAU, b = a + .16; return `M0 0L${(190 * Math.cos(a)).toFixed(1)} ${(190 * Math.sin(a)).toFixed(1)}L${(190 * Math.cos(b)).toFixed(1)} ${(190 * Math.sin(b)).toFixed(1)}z`; }).join(""), "#ff8f3c", { glow: .62, foot: 0, thick: 1 });
    const sun = group(rays, cut(disc(0, 0, 58), "#ffa24c", { z: 1.2, glow: .95, foot: 0 }), cut(disc(0, 0, 44), "#ffd07a", { z: 2.2, glow: 1.05, foot: 0 }), shine("#ff9a4a", 420, .32, 0, 0, 6)), rise = group(sun);
    moving(rise, time => { const t = soft(part(time, start + 200, 2600)); sun.position.y = lerp(.25, 1.62, t); rays.rotation.z = time / 9000; });
    const sit = (name, x, z, flip, delay) => piece(CAST[name](), x, z, { delay, scale: .98, flip });
    const log = () => group(cut(box(-36, -13, 72, 15, 7), "#6b4028", { thick: 8 }), cut(disc(34, -5.500, 7.500), "#d9a870", { z: 4, thick: 2 }), cut(disc(34, -5.500, 4), "#a8703e", { z: 5.2, thick: .8 }));
    return { ...pair({ ground: ["#ffd09a", "#d98a6a", "#7a3f5f"], motif: meadow(["#b06a5a", "#ffdba8", "#8f4f5f"], ["#fff3c4", "#ffb0a0"]) }), pieces: [
      piece(rise, 0, -1.48, { delay: 20 }), piece(group(at(hanging(cloud(104, "#ffd9c4"), 60), -128, -310), at(hanging(cloud(84, "#ffc9b8"), 84), 134, -320)), 0, -1.3, { delay: 100 }),
      piece(cut(ridge(208, 150, 3, { rough: 60, sharp: true }), "#9a5578"), 0, -1.28, { delay: 50 }), piece(cut(ridge(212, 108, 75, { rough: 76 }), "#b8687a"), 0, -1.08, { delay: 80 }), piece(cut(ridge(214, 62, 78, { rough: 70 }), "#8a4a6a"), 0, -.86, { delay: 110 }),
      ...[[-1.95, -.7, 132], [-1.55, -.62, 104], [1.95, -.7, 138], [1.56, -.6, 108], [-1.2, -.76, 84], [1.24, -.76, 88]].map(([x, z, h], i) => piece(pine(h, ["#6a3f66", "#7a4870", "#5c375c"][i % 3], i + 80), x, z, { delay: 130 + 35 * i })),
      sit("bo", -1.32, .0, false, 300), sit("ariaPlain", -.66, .3, false, 340), sit("cira", .7, .3, true, 380), sit("nia", 1.36, .02, true, 420), sit("dex", -1.98, .44, false, 440), sit("elf", 2.0, .46, true, 460),
      piece(at(fire(1.15, 2.2), 0, -6, 0), 0, .5, { delay: 440 }), piece(cut("M-34 -2L26 -16 29 -8 -30 6zM34 -2L-26 -16 -29 -8 30 6z", "#5b3320", { thick: 6 }), 0, .54, { delay: 400 }), piece(log(), -1.3, .95, { delay: 420, scale: .9 }), piece(log(), 1.3, .95, { delay: 440, scale: .9, flip: true }),
    ], mood: { heart: ["#ff9a45", 3.9, [0, .9, 1.0]], fill: 1.2, fillHigh: "#c88ab0", rim: "#ffb07a", tint: "#ff9a6a", low: "#3a1440", high: "#fff0dc" } };
  },
};

/** Baut eine Kulisse; start: wann ihre Szene beginnt. */
export function build(name, start = 0) {
  const set = BUILD[name](start);
  set.movers = movers(set.pieces, set.movers ?? []);
  return set;
}
