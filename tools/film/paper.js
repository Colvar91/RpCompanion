// Ausgeschnittenes Papier: Aus Umrissen (wie in SVG, 100 Einheiten = 1) werden dünne Bögen mit heller
// Schnittkante. Daraus entstehen Häuser, Bäume, Figuren und alles andere in den Kulissen.

import * as THREE from "three";
import { SVGLoader } from "three/addons/loaders/SVGLoader.js";
import { mergeGeometries } from "three/addons/utils/BufferGeometryUtils.js";

export const rnd = (index, channel = 0) => {
  const value = Math.sin(index * 12.9898 + channel * 78.233) * 43758.547;
  return value - Math.floor(value);
};
export const lerp = (a, b, t) => a + (b - a) * t;

// --- Oberflächen ------------------------------------------------------------------

export function canvasTexture(width, height, paint, { repeat = false, colour = true } = {}) {
  const canvas = document.createElement("canvas");
  Object.assign(canvas, { width, height });
  paint(canvas.getContext("2d"), width, height);
  const texture = new THREE.CanvasTexture(canvas);
  if (colour) texture.colorSpace = THREE.SRGBColorSpace;
  if (repeat) texture.wrapS = texture.wrapT = THREE.RepeatWrapping;
  texture.anisotropy = 8;
  return texture;
}

/** Fasern und Flecken von Büttenpapier, kachelbar. */
function fibre(ctx, w, h, base, strength) {
  ctx.fillStyle = `rgb(${base},${base},${base})`;
  ctx.fillRect(0, 0, w, h);
  const wrap = draw => { for (const dx of [-w, 0, w]) for (const dy of [-h, 0, h]) { ctx.save(); ctx.translate(dx, dy); draw(); ctx.restore(); } };
  for (let i = 0; i < 260; i++) {
    const x = rnd(i, 1) * w, y = rnd(i, 2) * h, r = 8 + 40 * rnd(i, 3), light = rnd(i, 4) > .5;
    wrap(() => {
      const spot = ctx.createRadialGradient(x, y, 0, x, y, r);
      spot.addColorStop(0, light ? `rgba(255,255,255,${.10 * strength})` : `rgba(0,0,0,${.07 * strength})`);
      spot.addColorStop(1, "rgba(128,128,128,0)");
      ctx.fillStyle = spot;
      ctx.fillRect(x - r, y - r, 2 * r, 2 * r);
    });
  }
  for (let i = 0; i < 1500; i++) {
    const x = rnd(i, 5) * w, y = rnd(i, 6) * h, a = rnd(i, 7) * 7, l = 3 + 12 * rnd(i, 8);
    ctx.strokeStyle = rnd(i, 9) > .5 ? `rgba(255,255,255,${.16 * strength})` : `rgba(0,0,0,${.13 * strength})`;
    ctx.lineWidth = .6 + .7 * rnd(i, 10);
    ctx.beginPath(); ctx.moveTo(x, y); ctx.quadraticCurveTo(x + l * Math.cos(a), y + l * Math.sin(a), x + l * 1.6 * Math.cos(a + .6), y + l * 1.6 * Math.sin(a + .6)); ctx.stroke();
  }
}
const grain = canvasTexture(512, 512, (ctx, w, h) => fibre(ctx, w, h, 236, 1), { repeat: true });
const bump = canvasTexture(512, 512, (ctx, w, h) => fibre(ctx, w, h, 128, 2.4), { repeat: true, colour: false });

const materials = new Map();
/** Papier in einer Farbe. glow: leuchtet selbst so stark (Fenster, Feuer). */
export function sheet(colour, { glow = 0, edge = false } = {}) {
  const key = `${colour}|${glow}|${edge}`;
  if (!materials.has(key)) {
    const tone = new THREE.Color(colour);
    if (edge) tone.lerp(new THREE.Color("#fff3dd"), .42);
    materials.set(key, glow ? new THREE.MeshBasicMaterial({ color: tone.multiplyScalar(glow) })
      : new THREE.MeshLambertMaterial({ color: tone, map: grain, bumpMap: bump, bumpScale: 1.1, vertexColors: true }));
  }
  return materials.get(key);
}

// --- Schneiden --------------------------------------------------------------------

const loader = new SVGLoader();
export function shapes(path) {
  const data = loader.parse(`<svg xmlns="http://www.w3.org/2000/svg"><path d="${path}"/></svg>`);
  const list = data.paths.flatMap(entry => entry.toShapes());
  const flip = points => points.map(p => new THREE.Vector2(p.x / 100, -p.y / 100));
  return list.map(shape => {
    const { shape: outline, holes } = shape.extractPoints(10);
    const result = new THREE.Shape(flip(outline));
    result.holes = holes.map(hole => new THREE.Path(flip(hole)));
    return result;
  });
}

const cuts = new Map();
/** Ein Stück Papier. z: wie viele Lagen vor dem Träger; thick: Stärke; foot: unten so viel dunkler. */
export function cut(path, colour, { z = 0, thick = 1.6, glow = 0, foot = .28, x = 0, y = 0, turn = 0, scale = 1, shadow = true } = {}) {
  const key = `${path}|${thick}|${foot}`;
  if (!cuts.has(key)) {
    const geometry = new THREE.ExtrudeGeometry(shapes(path), { depth: thick / 100, bevelEnabled: false });
    geometry.computeBoundingBox();
    const { position } = geometry.attributes, { min, max } = geometry.boundingBox, tone = new Float32Array(position.count * 3);
    for (let i = 0; i < position.count; i++) {
      const high = (position.getY(i) - min.y) / Math.max(.01, max.y - min.y);
      tone.fill(1 - foot * (1 - high) ** 1.6, i * 3, i * 3 + 3);
    }
    geometry.setAttribute("color", new THREE.BufferAttribute(tone, 3));
    cuts.set(key, geometry);
  }
  const mesh = new THREE.Mesh(cuts.get(key), [sheet(colour, { glow }), sheet(colour, { glow: glow * .8, edge: !glow })]);
  mesh.position.set(x / 100, -y / 100, z * 2.1 / 100);
  mesh.rotation.z = -turn * Math.PI / 180;
  if (scale !== 1) mesh.scale.set(scale, scale, 1);
  mesh.castShadow = shadow && !glow;
  mesh.receiveShadow = !glow;
  return mesh;
}

export const group = (...children) => { const node = new THREE.Group(); for (const child of children.flat()) node.add(child); return node; };
/** Setzt etwas an eine Stelle; Maße wie im Umriss. */
export const at = (node, x = 0, y = 0, z = 0, scale = 1, flip = false) => {
  node.position.set(x / 100, -y / 100, z / 100);
  node.scale.set(scale * (flip ? -1 : 1), scale, scale);
  return node;
};

const halo = canvasTexture(128, 128, (ctx, w) => {
  const light = ctx.createRadialGradient(w / 2, w / 2, 0, w / 2, w / 2, w / 2);
  light.addColorStop(0, "rgba(255,255,255,1)"); light.addColorStop(.25, "rgba(255,255,255,.42)"); light.addColorStop(.6, "rgba(255,255,255,.1)"); light.addColorStop(1, "rgba(255,255,255,0)");
  ctx.fillStyle = light; ctx.fillRect(0, 0, w, w);
});
/** Ein weicher Lichtschein, der immer zur Kamera zeigt. */
export function shine(colour, size, strength = 1, x = 0, y = 0, z = 4) {
  const node = new THREE.Sprite(new THREE.SpriteMaterial({ map: halo, color: new THREE.Color(colour).multiplyScalar(strength), blending: THREE.AdditiveBlending, depthWrite: false, transparent: true }));
  node.scale.setScalar(size / 100);
  node.position.set(x / 100, -y / 100, z / 100);
  node.userData.strength = new THREE.Color(colour);
  node.set = value => node.material.color.copy(node.userData.strength).multiplyScalar(value);
  return node;
}

// --- Umrisse ----------------------------------------------------------------------

export const box = (x, y, w, h, r = 0) => r ? `M${x + r} ${y}h${w - 2 * r}a${r} ${r} 0 0 1 ${r} ${r}v${h - 2 * r}a${r} ${r} 0 0 1 ${-r} ${r}h${-(w - 2 * r)}a${r} ${r} 0 0 1 ${-r} ${-r}v${-(h - 2 * r)}a${r} ${r} 0 0 1 ${r} ${-r}z`
  : `M${x} ${y}h${w}v${h}h${-w}z`;
export const disc = (x, y, r, s = r) => `M${x - r} ${y}a${r} ${s} 0 1 0 ${2 * r} 0a${r} ${s} 0 1 0 ${-2 * r} 0z`;
const star = (x, y, r, points = 4, inner = .3) => "M" + Array.from({ length: points * 2 }, (_, i) => {
  const a = Math.PI * i / points - Math.PI / 2, l = i % 2 ? r * inner : r;
  return `${(x + l * Math.cos(a)).toFixed(2)} ${(y + l * Math.sin(a)).toFixed(2)}`;
}).join("L") + "z";
export { star };

/** Ein Hügel- oder Bergzug von -w bis w. */
export function ridge(w, height, seed, { rough = 60, sharp = false, bottom = 12, arch = 0 } = {}) {
  const points = [], steps = Math.round(2 * w / (sharp ? 26 : 12));
  for (let i = 0; i <= steps; i++) {
    const x = -w + 2 * w * i / steps, a = x / rough + 50, k = Math.floor(a), f = a - k, t = sharp ? f : f * f * (3 - 2 * f);
    const bumpy = lerp(rnd(k, seed), rnd(k + 1, seed), t) * .7 + lerp(rnd(Math.floor(a * 2.7), seed + 1), rnd(Math.floor(a * 2.7) + 1, seed + 1), sharp ? a * 2.7 % 1 : (a * 2.7 % 1) ** 2 * (3 - 2 * (a * 2.7 % 1))) * .3;
    points.push(`${x.toFixed(1)} ${(-height * (.35 + .65 * bumpy) * (1 - arch * (x / w) ** 2)).toFixed(1)}`);
  }
  return `M${-w} ${bottom}L${points.join("L")}L${w} ${bottom}z`;
}

// --- Landschaft -------------------------------------------------------------------

export function pine(height, colour = "#1f4a4a", seed = 1, snow = null) {
  const layers = 4, parts = [cut(box(-height * .035, -height * .16, height * .07, height * .2), "#5a3a2a")];
  for (let i = 0; i < layers; i++) {
    const base = -height * (.1 + .2 * i), tip = base - height * (.44 - .04 * i), half = height * (.27 - .05 * i), n = 5;
    let hem = "";
    for (let k = 0; k < n; k++) hem += `L${(half - 2 * half * (k + .5) / n).toFixed(1)} ${(base + height * .035 * (.6 + rnd(k, seed + i))).toFixed(1)}L${(half - 2 * half * (k + 1) / n).toFixed(1)} ${base.toFixed(1)}`;
    parts.push(cut(`M0 ${tip.toFixed(1)}Q${(half * .35).toFixed(1)} ${((tip + base) / 2).toFixed(1)} ${half.toFixed(1)} ${base.toFixed(1)}${hem}Q${(-half * .35).toFixed(1)} ${((tip + base) / 2).toFixed(1)} 0 ${tip.toFixed(1)}z`, colour, { z: 1 + i * .8, foot: .42 }));
    if (snow) parts.push(cut(`M0 ${tip.toFixed(1)}Q${(half * .2).toFixed(1)} ${(tip * .72 + base * .28).toFixed(1)} ${(half * .42).toFixed(1)} ${(tip * .45 + base * .55).toFixed(1)}Q${(half * .2).toFixed(1)} ${(tip * .58 + base * .42).toFixed(1)} 0 ${(tip * .4 + base * .6).toFixed(1)}Q${(-half * .2).toFixed(1)} ${(tip * .62 + base * .38).toFixed(1)} ${(-half * .42).toFixed(1)} ${(tip * .45 + base * .55).toFixed(1)}Q${(-half * .2).toFixed(1)} ${(tip * .72 + base * .28).toFixed(1)} 0 ${tip.toFixed(1)}z`, snow, { z: 1.9 + i * .8, foot: 0, thick: 1 }));
  }
  return group(parts);
}

export function tree(height, crown = ["#2f6b4f", "#3f8560", "#55a070"], seed = 1) {
  const h = height, parts = [cut(`M${-h * .04} 4L${-h * .025} ${-h * .5}L${-h * .14} ${-h * .66}L${-h * .11} ${-h * .68}L0 ${-h * .56}L${h * .1} ${-h * .7}L${h * .13} ${-h * .67}L${h * .03} ${-h * .5}L${h * .045} 4z`, "#6b4630")];
  const blob = (x, y, r, s) => { let d = ""; const n = 9; for (let i = 0; i <= n; i++) { const a = 2 * Math.PI * i / n, l = r * (1 + .09 * (rnd(i % n, s) - .5)); const p = `${(x + l * Math.cos(a)).toFixed(1)} ${(y + l * .9 * Math.sin(a)).toFixed(1)}`; d += i ? `A${(r * .42).toFixed(1)} ${(r * .42).toFixed(1)} 0 0 1 ${p}` : `M${p}`; } return d + "z"; };
  [[0, -.74, .27, 0], [-.17, -.62, .18, 1], [.18, -.63, .19, 1], [.02, -.82, .18, 2], [-.08, -.66, .13, 2]].forEach(([x, y, r, tone], i) => parts.push(cut(blob(x * h, y * h, r * h, seed + i), crown[tone], { z: 1 + i * .9, foot: .38 })));
  return group(parts);
}

/** Fenster mit Licht dahinter. */
export function pane(x, y, w, h, { frame = "#4a2b1e", light = "#ffb54f", glow = 2.1, arch = false, z = 1.2 } = {}) {
  const hole = arch ? `M${x} ${y + h}V${y + w / 2}a${w / 2} ${w / 2} 0 0 1 ${w} 0V${y + h}z` : box(x, y, w, h);
  const bars = `${box(x + w / 2 - 1.1, y, 2.2, h)}${box(x, y + h * .5 - 1.1, w, 2.2)}`;
  const ring = arch ? `M${x - 3} ${y + h + 3}V${y + w / 2}a${w / 2 + 3} ${w / 2 + 3} 0 0 1 ${w + 6} 0V${y + h + 3}z` : box(x - 3, y - 3, w + 6, h + 6, 1.5);
  return [cut(ring, frame, { z, thick: 1.2 }), cut(hole, light, { z: z + .72, thick: .5, glow }), cut(bars, frame, { z: z + 1.05, thick: 1 }),
    cut(box(x - 5, y + h + 2, w + 10, 4, 1), frame, { z: z + .5, thick: 2.4 })];
}

/** Ein Haus: Wand, Fachwerk, Dach mit Schindeln, Schornstein. */
export function house({ w = 90, h = 70, roof = 62, wall = "#d9b48a", beam = "#6a4130", tiles = "#a3452f", windows = [], door = null, chimney = null, over = 12, snow = null } = {}) {
  const parts = [];
  if (chimney) parts.push(cut(box(chimney, -h - roof * .95, 13, roof * .9), "#7a5344", { z: -1 }), cut(box(chimney - 2.5, -h - roof * .95 - 4, 18, 6, 1), "#5d3d33", { z: -.6 }));
  parts.push(cut(`M${-w / 2} 4V${-h}L0 ${-h - roof}L${w / 2} ${-h}V4z`, wall, { z: 0, foot: .4 }));
  const t = 4;
  parts.push(cut(`${box(-w / 2, -h - t / 2, w, t)}${box(-w / 2, -h, t, h)}${box(w / 2 - t, -h, t, h)}${box(-w / 2, -h * .48, w, t * .8)}M${-w / 2 + t} ${-h * .46}L${-w * .28} ${-h}h${t}L${-w / 2 + t} ${-h * .36}zM${w / 2 - t} ${-h * .46}L${w * .28} ${-h}h${-t}L${w / 2 - t} ${-h * .36}z`, beam, { z: .8, thick: 1.2, foot: .2 }));
  // Das Dach als Winkel, darauf Reihen von Schindeln.
  const slope = (inner, outer, drop) => { const k = roof / (w / 2); return `M0 ${-h - roof - outer}L${w / 2 + over} ${-h + over * k - outer}v${drop}L0 ${-h - roof - inner + 2}L${-w / 2 - over} ${-h + over * k - outer + drop}v${-drop}z`; };
  parts.push(cut(slope(-9, 9, 13), tiles, { z: 1.9, thick: 3, foot: .3 }));
  if (snow) parts.push(cut(slope(3, 11, 5), snow, { z: 3, thick: 2, foot: 0 }));
  for (const [x, y, a, b, arch] of windows) parts.push(...pane(x, y, a, b, { arch, frame: beam }));
  if (door) {
    const [x, width, height] = door;
    parts.push(cut(`M${x - 3} 4V${-height + width / 2}a${width / 2 + 3} ${width / 2 + 3} 0 0 1 ${width + 6} 0V4z`, beam, { z: 1.1 }),
      cut(`M${x} 4V${-height + width / 2}a${width / 2} ${width / 2} 0 0 1 ${width} 0V4z`, "#a8642f", { z: 1.9, thick: 1 }),
      cut(disc(x + width * .78, -height * .42, 1.7), "#ffd27a", { z: 2.5, thick: 1.4, glow: 1.3 }));
  }
  return group(parts);
}

export function lamp(height = 120, glow = 2.6) {
  const node = group(cut(`${box(-2.5, -height, 5, height + 4)}${box(-7, -4, 14, 8, 2)}${box(-2.5, -height, 30, 4)}M2 ${-height + 20}L18 ${-height + 3}h5L2 ${-height + 27}z`, "#2e2434"));
  const lantern = group(cut("M-.8 0h1.6v7h-1.6z", "#2e2434"), cut("M-10 12L0 5 10 12z", "#2e2434", { z: 1 }), cut(box(-7.5, 12, 15, 18), "#ffc46a", { z: .6, glow, thick: 1 }),
    cut(`${box(-8.5, 11, 2, 21)}${box(6.5, 11, 2, 21)}${box(-.9, 12, 1.8, 18)}${box(-9.5, 29.5, 19, 3.6, 1)}`, "#2e2434", { z: 1.1 }), shine("#ff9a3d", 130, .55, 0, 21, 6));
  lantern.position.set(.25, (height - 2) / 100, 0);
  node.add(lantern);
  node.userData.move = time => { lantern.rotation.z = .07 * Math.sin(time / 760 + height); };
  return node;
}

export function cloud(w = 90, colour = "#e9dff2") {
  const r = w / 5;
  return group(cut(`M${-w / 2} 0a${r} ${r} 0 0 1 ${r * .9} ${-r * 1.0}a${r * 1.25} ${r * 1.25} 0 0 1 ${r * 2.1} ${-r * .55}a${r} ${r} 0 0 1 ${r * 1.5} ${r * .9}a${r * .8} ${r * .8} 0 0 1 ${r * .5} ${r * .65}z`, colour, { foot: .25 }),
    cut(`M${-w * .28} 3a${r * .6} ${r * .6} 0 0 1 ${r * .9} ${-r * .6}a${r * .8} ${r * .8} 0 0 1 ${r * 1.5} 0a${r * .6} ${r * .6} 0 0 1 ${r * .7} ${r * .6}z`, colour, { z: 1.4, foot: .1 }));
}

/** Etwas, das an einem Faden von oben hängt. */
export function hanging(node, length) {
  const string = cut(box(-.35, -length, .7, length), "#e9dcc0", { foot: 0, thick: .6, shadow: false });
  const pivot = group(string, node);
  node.position.y -= length / 100 * 0;
  const top = group(pivot);
  pivot.position.y = -length / 100;
  top.userData.move = time => { top.rotation.z = .035 * Math.sin(time / 1100 + length); pivot.rotation.y = .5 * Math.sin(time / 1500 + length * .3); };
  return top;
}

// --- Figuren ------------------------------------------------------------------------

/**
 * Eine Figur aus Papierlagen, Füße bei 0, etwa 115 hoch.
 * hair: [Farbe, Form]; ears: "cat", "elf" oder null; hat, beard, apron, hood, item.
 */
export function figure({ skin = "#f0c19a", cloak = "#d9773a", shirt = "#f3e3c6", trim = "#ffd27a", hair = ["#7a3b22", "long"], ears = null, hat = null, beard = null, apron = null, item = null, wide = 1, eyes = "#2a1a22", smile = true } = {}) {
  const parts = [], head = group(), W = wide, [tone, style] = hair;
  const dark = new THREE.Color(cloak).multiplyScalar(.62).getStyle(), lock = new THREE.Color(tone).multiplyScalar(.66).getStyle();
  parts.push(cut(`${box(-13, -9, 10, 12, 3)}${box(3, -9, 10, 12, 3)}`, "#3a2530", { z: -.3 }));
  parts.push(cut(`M${-31 * W} -3C${-34 * W} -34 ${-25 * W} -63 0 -65S${34 * W} -34 ${31 * W} -3Q${20 * W} 2 ${10 * W} -3T${-10 * W} -3T${-31 * W} -3z`, dark, { z: 0, foot: .45 }));
  parts.push(cut(`M${-15 * W} -6L${-13 * W} -58H${13 * W}L${15 * W} -6z`, shirt, { z: .9, foot: .3 }));
  if (apron) parts.push(cut(`M${-14 * W} -7Q0 -1 ${14 * W} -7L${12 * W} -40H${-12 * W}z`, apron, { z: 1.7, foot: .2 }));
  parts.push(cut(box(-15 * W, -33, 30 * W, 4.6, 1), "#5a3524", { z: 2.2, thick: 1.2 }), cut(box(-4, -34.4, 8, 7.4, 1.6), trim, { z: 2.8, thick: 1 }));
  // Umhang links und rechts, darüber der Kragen.
  for (const side of [1, -1]) parts.push(cut(side > 0 ? `M${7 * W} -62C${24 * W} -60 ${33 * W} -32 ${31 * W} -3Q${24 * W} 1 ${17 * W} -3C${21 * W} -30 ${17 * W} -46 ${7 * W} -62z` : `M${-7 * W} -62C${-24 * W} -60 ${-33 * W} -32 ${-31 * W} -3Q${-24 * W} 1 ${-17 * W} -3C${-21 * W} -30 ${-17 * W} -46 ${-7 * W} -62z`, cloak, { z: 2.5, foot: .36 }));
  parts.push(cut(`M${-17 * W} -57Q0 -46 ${17 * W} -57Q${12 * W} -67 0 -67T${-17 * W} -57z`, cloak, { z: 3.3, foot: .1 }), cut(disc(0, -55, 3.2), trim, { z: 4.1, thick: 1.4 }));

  const arm = group();
  if (item === "mug") {
    arm.add(cut("M-6 2C-8 -10 2 -22 12 -27L17 -18C10 -14 6 -6 6 3z", cloak, { foot: .1 }), cut(disc(16, -25, 5.2), skin, { z: .8 }),
      cut("M9 -47H25V-25Q17 -21 9 -25zM25 -42q9 0 8 7t-8 6v-3q5 0 5 -3.600t-5 -3.400z", "#c98d4a", { z: 1.3 }), cut("M8 -46q-2 -6 4 -6t5 -2 6 1 4 3-1 5z", "#fff6e2", { z: 2.1 }));
    arm.position.set(.2 * W, .5, .1);
  } else if (item === "fish") {
    arm.add(cut("M-6 2C-8 -10 2 -18 12 -20L15 -11C10 -8 6 -3 6 3z", cloak, { foot: .1 }), cut(disc(15, -16, 5), skin, { z: .8 }),
      cut("M14 -44q12 8 8 24q-2 9 -7 13q4 4 4 8h-12q0 -5 4 -8q-5 -6 -6 -14q-1 -15 9 -23z", "#8fc4cf", { z: 1.5 }), cut(disc(15.500, -35, 1.5), "#1f2b3a", { z: 2.3, thick: 1 }));
    arm.position.set(.2 * W, .5, .1);
  } else if (item === "letter") {
    arm.add(cut("M-6 2C-8 -10 2 -18 12 -20L15 -11C10 -8 6 -3 6 3z", cloak, { foot: .1 }), cut(disc(15, -16, 5), skin, { z: .8 }), cut(box(8, -36, 24, 16, 1), "#fff4de", { z: 1.5 }), cut("M8 -36L20 -26 32 -36z", "#f1c6d8", { z: 2.2, thick: 1 }), cut(disc(20, -26, 2.8), "#d6457d", { z: 2.8, thick: 1 }));
    arm.position.set(.2 * W, .5, .1);
  }
  const body = group(parts, arm);

  const back = { long: "M-22 -84C-25 -108 25 -108 22 -84C25 -66 27 -52 22 -42Q14 -38 9 -46H-9Q-14 -38 -22 -42C-27 -52 -25 -66 -22 -84z", bob: "M-22 -84C-25 -109 25 -109 22 -84C23 -74 23 -68 19 -64H-19C-23 -68 -23 -74 -22 -84z",
    short: "M-20 -84C-22 -107 22 -107 20 -84L17 -74H-17z", bun: "M-20 -84C-23 -107 23 -107 20 -84L17 -72H-17zM-9 -106a9.500 9.500 0 1 1 18 0z", none: "" }[style];
  if (back) head.add(cut(back, lock, { z: 0, foot: .2 }));
  if (ears === "cat") for (const s of [-1, 1]) head.add(cut(`M${s * 19} -93L${s * 20} -116 ${s * 4} -103z`, tone, { z: 2.2 }), cut(`M${s * 16.500} -97L${s * 17.500} -110 ${s * 8} -102z`, "#f3a9b0", { z: 2.9, thick: .9 }));
  if (ears === "elf") for (const s of [-1, 1]) head.add(cut(`M${s * 15} -86L${s * 31} -93 ${s * 16} -77z`, skin, { z: 1.6 }));
  head.add(cut("M-17.500 -84C-17.500 -102 17.500 -102 17.500 -84C17.500 -71 9 -63.500 0 -63.500S-17.500 -71 -17.500 -84z", skin, { z: 1.9, foot: .16 }));
  const lids = [-7, 7].map(x => cut(disc(0, 0, 2.15, 3), eyes, { x, y: -79.500, z: 2.75, thick: .9 }));
  head.add(...lids, ...[-7, 7].map(x => cut(disc(0, 0, .8), "#ffffff", { x: x + .8, y: -80.800, z: 3.2, thick: .6, foot: 0 })), ...[-11.500, 11.500].map(x => cut(disc(0, 0, 2.7, 1.7), "#ef8f7e", { x, y: -74, z: 2.7, thick: .7, foot: 0 })));
  if (smile && !beard) head.add(cut("M-3.600 -73.500Q0 -69.400 3.600 -73.500Q0 -71.600 -3.600 -73.500z", "#8a3a3a", { z: 2.75, thick: .7, foot: 0 }));
  if (beard) head.add(cut("M-17.600 -80Q-15 -70.500 -8 -71.500Q0 -74.500 8 -71.500Q15 -70.500 17.600 -80C19 -62 9 -50 0 -48S-19 -62 -17.600 -80z", beard, { z: 2.9, foot: .1 }), cut("M-10 -70.500Q-5 -75.500 0 -72Q5 -75.500 10 -70.500Q5 -67 0 -69.500Q-5 -67 -10 -70.500z", new THREE.Color(beard).multiplyScalar(1.6).getStyle(), { z: 3.6, foot: 0 }), cut("M-3.400 -67Q0 -63.600 3.400 -67Q0 -65 -3.400 -67z", "#f0c0a8", { z: 3.6, thick: .8, foot: 0 }), cut("M-3 -76q3 -3.500 6 0q-1 3 -3 3t-3 -3z", "#c07f58", { z: 3.400, thick: 1.400, foot: 0 }));
  const fringe = { long: "M-19.500 -80C-23 -106 23 -106 19.500 -80C16 -86 14 -90 11 -94C4 -88 -8 -87 -13 -91C-16 -88 -18 -84 -19.500 -80z", bob: "M-20 -78C-23 -107 23 -107 20 -78L15 -80V-88H-15V-80z", short: "M-19 -82C-22 -108 22 -108 19 -82C17 -89 15 -92 9 -93L5 -88 1 -93 -4 -88 -8 -93C-14 -92 -17 -89 -19 -82z",
    bun: "M-19 -81C-22 -105 22 -105 19 -81C15 -91 8 -94 0 -95C-8 -94 -15 -91 -19 -81z", none: "" }[style];
  if (fringe) head.add(cut(fringe, tone, { z: 3.3, foot: .06 }));
  if (hat === "wizard") head.add(cut("M-31 -90Q0 -80 31 -90Q24 -100 14 -100L9 -128Q14 -138 24 -136Q10 -148 -3 -138L-14 -100Q-24 -100 -31 -90z", "#8a3f6b", { z: 4.3, foot: .2 }), cut("M-15 -98Q0 -92 15 -98L14 -104Q0 -99 -14 -104z", trim, { z: 5, thick: 1.2 }), cut(star(2, -118, 6, 5, .45), "#ffe3a0", { z: 5, thick: 1, glow: 1.1 }));
  if (hat === "cap") head.add(cut("M-26 -93Q0 -85 27 -92Q30 -97 20 -99C20 -112 -18 -113 -20 -99Q-28 -98 -26 -93z", "#2c6a78", { z: 4.3, foot: .2 }), cut("M-20 -96Q0 -90 20 -96V-100Q0 -94 -20 -100z", trim, { z: 5, thick: 1 }));
  if (hat === "feather") head.add(cut("M10 -98C14 -118 26 -128 38 -130C38 -114 28 -100 12 -94z", "#fff1d6", { z: 4.1, foot: .1 }), cut("M11 -95L33 -124 31.500 -125 9.500 -97z", "#c98d4a", { z: 4.8, thick: .8 }), cut(disc(11, -96, 3), trim, { z: 5, thick: 1 }));
  if (hat === "hood") head.add(cut("M-26 -66C-32 -100 -16 -114 0 -114S32 -100 26 -66L17 -62C22 -84 16 -99 0 -99S-22 -84 -17 -62z", cloak, { z: 4.2, foot: .2 }));
  if (hat === "helm") head.add(cut("M-20 -82C-22 -108 22 -108 20 -82L14 -84Q0 -92 -14 -84z", "#aeb8c8", { z: 4.2 }), cut("M-3 -100Q-2 -124 20 -122Q14 -112 4 -100z", "#d8463e", { z: 3.5 }));
  const node = group(body, head), phase = (parseInt(cloak.slice(1), 16) % 97) / 9;
  Object.assign(node.userData, { head, body, arm, move: time => {
    const breath = Math.sin(time / 430 + phase);
    body.scale.y = 1 + .010 * breath;
    head.position.y = .010 * breath;
    head.rotation.z = .035 * Math.sin(time / 900 + phase * 2);
    arm.rotation.z = item === "mug" ? .10 * Math.sin(time / 380 + phase) + .04 : .06 * Math.sin(time / 600 + phase);
    const blink = (time / 1000 + phase) % 3.1 < .11 ? .12 : 1;
    for (const lid of lids) lid.scale.y = blink;
  } });
  return node;
}

export const CAST = {
  aria: () => figure({ cloak: "#dd6b2c", shirt: "#f6e6c9", hair: ["#8f3f20", "long"], hat: "feather", item: "mug" }),
  ariaLetter: () => figure({ cloak: "#dd6b2c", shirt: "#f6e6c9", hair: ["#8f3f20", "long"], hat: "feather", item: "letter" }),
  ariaPlain: () => figure({ cloak: "#dd6b2c", shirt: "#f6e6c9", hair: ["#8f3f20", "long"], hat: "feather" }),
  cira: () => figure({ cloak: "#6d5bb0", shirt: "#e9e0f5", hair: ["#d9d3ee", "bob"], ears: "cat", skin: "#f6cfb2", trim: "#bfe0ff" }),
  ciraLetter: () => figure({ cloak: "#6d5bb0", shirt: "#e9e0f5", hair: ["#d9d3ee", "bob"], ears: "cat", skin: "#f6cfb2", trim: "#bfe0ff", item: "letter" }),
  bo: () => figure({ cloak: "#7a4a2b", shirt: "#e8d3b0", apron: "#f4ead6", hair: ["#5f351f", "short"], beard: "#7a452a", wide: 1.18, skin: "#e0a67c", item: "mug" }),
  dex: () => figure({ cloak: "#2f7f8f", shirt: "#f0dfc2", hair: ["#2d2430", "short"], hat: "cap", skin: "#b97c55", item: "fish" }),
  nia: () => figure({ cloak: "#b04f86", shirt: "#fbe6ee", hair: ["#4a2b3d", "long"], hat: "wizard", skin: "#e5ab84" }),
  guard: () => figure({ cloak: "#8f2f35", shirt: "#9aa5b8", hair: ["#3a2a22", "none"], hat: "helm", skin: "#e8b48c" }),
  ranger: () => figure({ cloak: "#4f7f45", shirt: "#e9ddb8", hair: ["#c98d3c", "none"], hat: "hood", ears: null, skin: "#f0c19a" }),
  elf: () => figure({ cloak: "#3f6fae", shirt: "#eef0fb", hair: ["#e7c46d", "long"], ears: "elf", skin: "#f7d5b8" }),
};

// --- Federkiel --------------------------------------------------------------------

export const quill = (colour = "#fff4de") => group(
  cut("M0 0Q4 -55 51 -73Q50 -25 8 -12z", colour, { foot: .2, thick: 1.4 }), cut("M0 0Q22 -35 46 -66L44.500 -67.500Q19 -36 -1.500 -1z", "#a8794f", { z: .9, thick: 1.2 }),
  cut("M0 0L-5.500 9.500 -3.200 10.500 1.800 .8z", "#e9c478", { z: .4, thick: 1.6 }));
export { mergeGeometries };
