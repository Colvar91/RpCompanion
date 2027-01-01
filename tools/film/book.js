// Das Geschichtenbuch auf dem Tisch: umblätternde Seiten, aus denen die Kulissen aufklappen,
// dazu Tisch, Kerze, Tinte und der dunkle Raum dahinter.

import * as THREE from "three";
import { canvasTexture, sheet, rnd, lerp, shine, quill, star } from "./paper.js";

export const PAGE = { width: 2.42, depth: 3.3, top: .34 };
const clamp01 = t => Math.min(1, Math.max(0, t));
const soft = t => { t = clamp01(t); return t * t * (3 - 2 * t); };
const inOut = t => { t = clamp01(t); return t < .5 ? 4 * t * t * t : 1 - (-2 * t + 2) ** 3 / 2; };
/** Federt beim Aufklappen über das Ziel hinaus. */
export const spring = (t, swing = 9.5, calm = 5.2) => t <= 0 ? 0 : t >= 1 ? 1 : 1 - Math.exp(-calm * t) * Math.cos(swing * t) * (1 - t ** 6);

/** Höhe der aufgeschlagenen Seite; zum Falz hin fällt sie ab. */
export const pageHeight = x => PAGE.top - .085 * Math.exp(-Math.abs(x) / .09) + .035 * Math.sin(Math.min(1, Math.abs(x) / PAGE.width) * Math.PI) - .03 * (x / PAGE.width) ** 2;

// --- Seiten -----------------------------------------------------------------------

const PX = 1000, PY = Math.round(PX * PAGE.depth / PAGE.width);

function parchment(ctx, w, h, side, tone = "#f0dfbf") {
  ctx.fillStyle = tone;
  ctx.fillRect(0, 0, w, h);
  for (let i = 0; i < 420; i++) {
    const x = rnd(i, 20) * w, y = rnd(i, 21) * h, r = 14 + 110 * rnd(i, 22) ** 2, spot = ctx.createRadialGradient(x, y, 0, x, y, r);
    spot.addColorStop(0, rnd(i, 23) > .5 ? "rgba(140,92,40,.06)" : "rgba(255,250,232,.09)"); spot.addColorStop(1, "rgba(200,160,100,0)");
    ctx.fillStyle = spot; ctx.fillRect(x - r, y - r, 2 * r, 2 * r);
  }
  // Nachgedunkelte Ränder, Schatten im Falz.
  const rim = ctx.createRadialGradient(w / 2, h / 2, h * .36, w / 2, h / 2, h * .74);
  rim.addColorStop(0, "rgba(120,70,25,0)"); rim.addColorStop(1, "rgba(110,62,22,.42)");
  ctx.fillStyle = rim; ctx.fillRect(0, 0, w, h);
  const fold = side < 0 ? w : 0, gutter = ctx.createLinearGradient(fold, 0, fold - side * -1 * w * .2, 0);
  const crease = ctx.createLinearGradient(fold, 0, fold + side * w * .22, 0);
  crease.addColorStop(0, "rgba(60,30,12,.55)"); crease.addColorStop(.35, "rgba(80,42,18,.16)"); crease.addColorStop(1, "rgba(80,42,18,0)");
  ctx.fillStyle = crease; ctx.fillRect(0, 0, w, h);
}

/** Zierrahmen mit Ecken wie in alten Büchern. */
function ornament(ctx, w, h, ink) {
  ctx.strokeStyle = ctx.fillStyle = ink;
  ctx.lineWidth = 5; ctx.strokeRect(44, 44, w - 88, h - 88);
  ctx.lineWidth = 2; ctx.strokeRect(58, 58, w - 116, h - 116);
  for (const [x, y, a] of [[44, 44, 0], [w - 44, 44, 1], [w - 44, h - 44, 2], [44, h - 44, 3]]) {
    ctx.save(); ctx.translate(x, y); ctx.rotate(a * Math.PI / 2);
    ctx.lineWidth = 4;
    for (const s of [1, -1]) {
      ctx.save(); if (s < 0) { ctx.rotate(Math.PI / 2); ctx.scale(1, -1); }
      ctx.beginPath(); ctx.moveTo(16, 16); ctx.bezierCurveTo(70, 10, 120, 60, 84, 84); ctx.bezierCurveTo(62, 96, 52, 64, 76, 62); ctx.stroke();
      ctx.beginPath(); ctx.moveTo(60, 24); ctx.bezierCurveTo(110, 20, 150, 26, 170, 44); ctx.stroke();
      ctx.beginPath(); ctx.ellipse(178, 48, 11, 6, .5, 0, 7); ctx.fill();
      ctx.restore();
    }
    ctx.fill(new Path2D(star(30, 30, 20)));
    ctx.restore();
  }
}

/** Gedruckte Zeilen mit Initiale. */
function print(ctx, x, y, width, lines, ink, text) {
  ctx.fillStyle = ink;
  ctx.textBaseline = "alphabetic";
  const initial = text[0];
  ctx.font = "700 150px Title"; ctx.fillText(initial, x, y + 104);
  const indent = ctx.measureText(initial).width + 16;
  ctx.font = "400 italic 37px Title";
  const words = text.slice(1).split(" ");
  let row = 0, now = "";
  const flush = () => { ctx.fillText(now, x + (row < 3 ? indent : 0), y + 26 + row * 47); now = ""; row++; };
  for (const word of words) {
    if (ctx.measureText(now + word).width > width - (row < 3 ? indent : 0)) flush();
    if (row === lines) return;
    now += word + " ";
  }
  flush();
}

const TALES = [
  "Once upon a winter night the travellers came down from the pass, and the lamps of the tavern were the only stars they could see. Snow lay on every roof, and the road was quiet but for one stubborn mule. Somebody had left a light in the window. Somebody always did. And so they knocked, and the door swung wide, and the warmth came out to meet them like an old friend. There were songs that night, and a bear of a man behind the counter who laughed at every one of them. There was a cat-eared healer with cold hands and a warm smile, and a fishmonger who swore the catch was fresh. Nobody asked where the others had come from. They only asked what happened next, and pulled their chairs a little closer. Outside the snow went on falling, and the night went on, as good nights do.",
  "She pushed the door open, shook the snow from her sleeves and smiled at the crowded room. Every table had a tale to tell, and every tale was waiting for a voice. The keeper slid two mugs across the counter and asked for nothing but news from the road. So she sat down by the fire, took a long breath, and began to speak, and one by one the others fell silent and listened. She told them of the pass and the wind, of a lantern seen far off between the pines, and of the promise that had brought her here. When her voice grew quiet, somebody filled her mug again. When she stopped, somebody asked for more. A good story, the keeper said, never ends where the page does. It only waits for the next hand to turn it, and for someone to say what comes after.",
];

/**
 * Eine Seite. ground: Farben des gemalten Bodens (oder null für reine Schrift); motif malt darauf.
 */
export function pageTexture(side, { paper = "#f0dfbf", ink = "#5b3418", ground = null, motif = null, text = false } = {}) {
  return canvasTexture(PX, PY, (ctx, w, h) => {
    parchment(ctx, w, h, side, paper);
    if (ground) {
      // Gemalter Boden, der zur Mitte hin ausläuft und den Rahmen frei lässt.
      ctx.save();
      ctx.beginPath(); ctx.rect(70, 70, w - 140 + (side < 0 ? 200 : 0), h - 140);
      if (side > 0) { ctx.beginPath(); ctx.rect(-10, 70, w - 60, h - 140); }
      ctx.clip();
      const paint = ctx.createRadialGradient(side < 0 ? w : 0, h * .5, 40, side < 0 ? w : 0, h * .5, h * .78);
      ground.forEach((tone, i) => paint.addColorStop(i / (ground.length - 1), tone));
      ctx.fillStyle = paint; ctx.fillRect(0, 0, w, h);
      for (let i = 0; i < 700; i++) {
        ctx.fillStyle = rnd(i, 25) > .5 ? "rgba(255,255,255,.035)" : "rgba(0,0,0,.05)";
        ctx.beginPath(); ctx.ellipse(rnd(i, 26) * w, rnd(i, 27) * h, 10 + 70 * rnd(i, 28), 3 + 11 * rnd(i, 29), .2 * (rnd(i, 30) - .5), 0, 7); ctx.fill();
      }
      motif?.(ctx, w, h, side);
      ctx.restore();
    }
    ornament(ctx, w, h, ground ? "#d9ab5c" : ink);
    if (text) {
      print(ctx, 120, 150, w - 240, text === "short" ? 8 : 22, ink, TALES[side < 0 ? 0 : 1]);
    }
  });
}

/** Das Netz einer Seite: u über die Breite, v über die Tiefe. */
function pageGrid(columns = 44, rows = 4) {
  const geometry = new THREE.PlaneGeometry(1, 1, columns, rows);
  geometry.attributes.position.setUsage(THREE.DynamicDrawUsage);
  return geometry;
}

/** Legt eine Seite: angle 0 liegt rechts, Pi links. lift hebt sie ein wenig an. */
function layPage(geometry, angle, lift = 0) {
  const { position, uv } = geometry.attributes, w = PAGE.width, columns = geometry.parameters.widthSegments, steps = columns * 3, moving = Math.sin(angle);
  const curve = [];
  let x = 0, y = PAGE.top - .08;
  for (let i = 0; i <= steps; i++) {
    const u = i / steps;
    if (i % 3 === 0) {
      const flat = angle < Math.PI / 2 ? 1 : -1, rest = [flat * u * w, pageHeight(u * w)], blend = soft(moving * 2.2);
      curve.push([lerp(rest[0], x, blend), lerp(rest[1], y, blend) + lift]);
    }
    // Der Rand hängt beim Umblättern nach, das Papier biegt sich.
    const bend = angle + moving * (.62 * (1 - u) - .95 * u * (angle < Math.PI / 2 ? 1 : .55));
    x += Math.cos(bend) * w / steps; y += Math.sin(bend) * w / steps;
  }
  for (let i = 0; i < position.count; i++) {
    const [px, py] = curve[Math.round(uv.getX(i) * columns)];
    position.setXYZ(i, px, Math.max(py, pageHeight(px) + lift * .5), (.5 - uv.getY(i)) * PAGE.depth);
  }
  position.needsUpdate = true;
  geometry.computeVertexNormals();
}

// --- Das Buch ----------------------------------------------------------------------

export class Book {
  constructor(scene) {
    this.node = new THREE.Group();
    scene.add(this.node);
    this.spreads = [];
    const leather = new THREE.MeshLambertMaterial({ color: "#3a1d2c" }), gold = new THREE.MeshLambertMaterial({ color: "#c98f3d" });
    const board = new THREE.Mesh(new THREE.BoxGeometry(PAGE.width * 2 + .34, .07, PAGE.depth + .26), leather);
    board.position.y = .035; board.castShadow = board.receiveShadow = true;
    const line = new THREE.Mesh(new THREE.BoxGeometry(PAGE.width * 2 + .343, .008, PAGE.depth + .263), gold);
    line.position.y = .05;
    this.node.add(board, line);

    // Buchblock: viele Blätter, deren Kanten man sieht.
    const edges = canvasTexture(64, 256, (ctx, w, h) => {
      ctx.fillStyle = "#e3cda4"; ctx.fillRect(0, 0, w, h);
      for (let y = 0; y < h; y += 3) { ctx.fillStyle = `rgba(95,58,26,${.12 + .5 * rnd(y, 40)})`; ctx.fillRect(0, y, w, 1 + rnd(y, 41)); }
    }, { repeat: true });
    edges.repeat.set(1, 3.2);
    const side = new THREE.MeshLambertMaterial({ map: edges });
    for (const s of [-1, 1]) {
      const outline = new THREE.Shape();
      outline.moveTo(0, .07);
      for (let i = 0; i <= 30; i++) { const x = PAGE.width * i / 30; outline.lineTo(s * x, pageHeight(x) - .004); }
      outline.lineTo(s * (PAGE.width + .02), .07);
      const block = new THREE.Mesh(new THREE.ExtrudeGeometry(outline, { depth: PAGE.depth - .01, bevelEnabled: false }), side);
      block.position.z = -PAGE.depth / 2 + .005;
      block.castShadow = block.receiveShadow = true;
      this.node.add(block);
    }
    const paper = (map, back = false) => new THREE.MeshLambertMaterial({ map, side: back ? THREE.BackSide : THREE.FrontSide });
    const page = angle => { const mesh = new THREE.Mesh(pageGrid(), paper(null)); layPage(mesh.geometry, angle, .003); mesh.receiveShadow = true; this.node.add(mesh); return mesh; };
    this.right = page(0);
    this.left = new THREE.Mesh(pageGrid(), paper(null, true));
    layPage(this.left.geometry, Math.PI, .003);
    // Die linke Seite ist ein umgeschlagenes Blatt: Man sieht seine Rückseite, das Bild steht also gespiegelt.
    this.left.receiveShadow = true;
    this.flipFront = new THREE.Mesh(pageGrid(), paper(null));
    this.flipBack = new THREE.Mesh(this.flipFront.geometry, paper(null, true));
    for (const mesh of [this.flipFront, this.flipBack]) { mesh.castShadow = mesh.receiveShadow = true; this.node.add(mesh); }
    this.node.add(this.left);
  }

  /** spread: { left, right (Seitenbilder), at (Beginn des Umblätterns), pieces } */
  add(spread) {
    spread.left.wrapS = THREE.RepeatWrapping;
    spread.left.repeat.x = -1;
    spread.left.offset.x = 1;
    spread.root = new THREE.Group();
    for (const piece of spread.pieces) spread.root.add(piece.pivot);
    if (spread.extras) spread.root.add(...spread.extras);
    this.node.add(spread.root);
    this.spreads.push(spread);
    return spread;
  }

  /** turn: Dauer des Umblätterns in Millisekunden. */
  seek(time, turn = 900) {
    const { spreads } = this;
    let now = 0;
    for (let i = 1; i < spreads.length; i++) if (time >= spreads[i].at) now = i;
    const spread = spreads[now], before = spreads[now - 1], t = before ? clamp01((time - spread.at) / (spread.turn ?? turn)) : 1, turning = t < 1;
    const show = (mesh, map) => { if (mesh.material.map !== map) { const had = mesh.material.map; mesh.material.map = map; if (!had !== !map) mesh.material.needsUpdate = true; } };
    show(this.right, spread.right);
    show(this.left, turning ? before.left : spread.left);
    this.flipFront.visible = this.flipBack.visible = turning;
    if (turning) {
      show(this.flipFront, before.right);
      show(this.flipBack, spread.left);
      layPage(this.flipFront.geometry, Math.PI * inOut(t * .98 + .01), .012);
    }
    spreads.forEach((entry, i) => {
      const next = spreads[i + 1], from = i ? entry.at + (entry.turn ?? turn) * .5 : -1e9, until = next ? next.at + 20 : 1e9;
      entry.root.visible = time >= from && time < until + 420;
      if (!entry.root.visible) return;
      for (const piece of entry.pieces) {
        const up = i ? spring((time - from - piece.delay) / piece.pace) : 1, down = soft((time - until - piece.delay * .12) / 300);
        const fold = (1 - up) * (1 - down) + down, extra = piece.fold?.(time) ?? 0;
        piece.pivot.rotation.x = -Math.PI / 2 * Math.min(1.0, fold + extra) * .985 + piece.lean;
        piece.pivot.scale.y = piece.pivot.scale.x = lerp(1, .55, clamp01(fold));
        piece.pivot.visible = fold < .995;
      }
      entry.move?.(time);
      for (const mover of entry.movers) mover(time);
    });
    return spread;
  }
}

/**
 * Ein Teil, das aus der Seite aufklappt. x, z: wo es steht; delay: wann nach dem Umblättern.
 */
export function piece(node, x, z, { delay = 0, pace = 1100, lean = 0, scale = 1, flip = false, sink = .012, turn = 0, fold = null } = {}) {
  const pivot = new THREE.Group(), inner = new THREE.Group();
  inner.add(node);
  inner.scale.set(scale * (flip ? -1 : 1), scale, scale);
  inner.rotation.y = turn;
  pivot.add(inner);
  pivot.position.set(x, pageHeight(x) - sink, z);
  return { pivot, delay, pace, lean, fold, node };
}

/** Sammelt alles in einer Kulisse, was sich von selbst bewegt. */
export function movers(pieces, extra = []) {
  const found = [...extra];
  for (const { pivot } of pieces) pivot.traverse(node => { if (node.userData.move) found.push(node.userData.move); });
  return found;
}

// --- Der Raum ------------------------------------------------------------------------

export class Room {
  constructor(scene) {
    const wood = canvasTexture(1400, 1400, (ctx, w, h) => {
      ctx.fillStyle = "#4a2a1a"; ctx.fillRect(0, 0, w, h);
      const plank = h / 5;
      for (let p = 0; p < 5; p++) {
        ctx.save(); ctx.beginPath(); ctx.rect(0, p * plank, w, plank); ctx.clip();
        ctx.fillStyle = `rgba(${p % 2 ? "255,180,110" : "0,0,0"},${.05 + .07 * rnd(p, 50)})`; ctx.fillRect(0, p * plank, w, plank);
        for (let i = 0; i < 90; i++) {
          const y = p * plank + rnd(i, 51 + p) * plank, wave = 4 + 16 * rnd(i, 52 + p);
          ctx.strokeStyle = rnd(i, 53) > .35 ? `rgba(24,10,5,${.10 + .28 * rnd(i, 54)})` : "rgba(220,150,90,.09)";
          ctx.lineWidth = .8 + 3 * rnd(i, 55);
          ctx.beginPath(); ctx.moveTo(-10, y);
          for (let x = 0; x <= w; x += 60) ctx.lineTo(x, y + wave * Math.sin(x / (190 + 90 * rnd(p, 56)) + i * .05 + p));
          ctx.stroke();
        }
        ctx.fillStyle = "rgba(10,4,2,.85)"; ctx.fillRect(0, p * plank, w, 5); ctx.fillStyle = "rgba(255,190,120,.12)"; ctx.fillRect(0, p * plank + 5, w, 3);
        ctx.restore();
      }
    }, { repeat: true });
    wood.repeat.set(1.6, 1.6);
    const desk = new THREE.Mesh(new THREE.PlaneGeometry(26, 22), new THREE.MeshLambertMaterial({ map: wood }));
    desk.rotation.x = -Math.PI / 2; desk.position.z = -1; desk.receiveShadow = true;
    scene.add(desk);

    // Hinten der dunkle Raum mit unscharfen Lichtern.
    const wall = new THREE.Mesh(new THREE.PlaneGeometry(70, 46), new THREE.MeshBasicMaterial({ map: canvasTexture(64, 512, (ctx, w, h) => {
      const g = ctx.createLinearGradient(0, 0, 0, h);
      g.addColorStop(0, "#06050c"); g.addColorStop(.45, "#100c1e"); g.addColorStop(.72, "#1d1430"); g.addColorStop(1, "#2a1828");
      ctx.fillStyle = g; ctx.fillRect(0, 0, w, h);
    }) }));
    wall.position.set(0, 8, -22);
    this.wall = wall;
    scene.add(wall);

    const ball = canvasTexture(128, 128, (ctx, w) => {
      const g = ctx.createRadialGradient(w / 2, w / 2, 0, w / 2, w / 2, w / 2);
      g.addColorStop(0, "rgba(255,255,255,.5)"); g.addColorStop(.8, "rgba(255,255,255,.62)"); g.addColorStop(.9, "rgba(255,255,255,.9)"); g.addColorStop(.97, "rgba(255,255,255,.2)"); g.addColorStop(1, "rgba(255,255,255,0)");
      ctx.fillStyle = g; ctx.fillRect(0, 0, w, w);
    });
    this.lights = Array.from({ length: 34 }, (_, i) => {
      const warm = rnd(i, 60), colour = new THREE.Color(warm > .35 ? (warm > .7 ? "#ff9a3d" : "#ffc46a") : (warm > .17 ? "#7a6bff" : "#ff6f8f"));
      const light = new THREE.Sprite(new THREE.SpriteMaterial({ map: ball, color: colour, transparent: true, blending: THREE.AdditiveBlending, depthWrite: false }));
      light.position.set(-7.5 + 15 * rnd(i, 61), 1.4 + 9.5 * rnd(i, 62) ** 1.15, -9 - 9 * rnd(i, 63));
      light.scale.setScalar(.35 + 1.15 * rnd(i, 64));
      light.userData = { colour: colour.clone(), base: .10 + .26 * rnd(i, 65), phase: rnd(i, 66) * 7 };
      scene.add(light);
      return light;
    });

    // Die Kerze links.
    const wax = new THREE.MeshLambertMaterial({ color: "#f1dcb4", emissive: "#5a2a10" }), brass = new THREE.MeshLambertMaterial({ color: "#a8743a" });
    const candle = this.candle = new THREE.Group();
    const lathe = (points, material) => { const m = new THREE.Mesh(new THREE.LatheGeometry(points.map(p => new THREE.Vector2(...p)), 40), material); m.castShadow = m.receiveShadow = true; return m; };
    candle.add(lathe([[0, 0], [.62, 0], [.66, .05], [.62, .09], [.28, .12], [.27, .24], [.31, .26]], brass), lathe([[0, .2], [.215, .2], [.21, 1.26], [.225, 1.33], [.19, 1.36], [.12, 1.3], [0, 1.28]], wax),
      lathe([[0, 1.28], [.012, 1.28], [.01, 1.44], [0, 1.45]], new THREE.MeshBasicMaterial({ color: "#1a0d08" })));
    for (let i = 0; i < 5; i++) { const a = i * 1.5 + .4, drop = new THREE.Mesh(new THREE.CapsuleGeometry(.03, .16 + .3 * rnd(i, 67), 4, 10), wax); drop.position.set(.215 * Math.cos(a), 1.2 - .1 * rnd(i, 68), .215 * Math.sin(a)); candle.add(drop); }
    const flame = this.flame = lathe([[0, 0], [.05, .05], [.066, .13], [.05, .24], [.02, .36], [0, .42]], new THREE.MeshBasicMaterial({ color: new THREE.Color("#ffb04a").multiplyScalar(4.2) }));
    flame.castShadow = false; flame.position.y = 1.38;
    this.halo = shine("#ff8a2e", 330, .55, 0, -158, 0);
    candle.add(flame, this.halo);
    candle.position.set(-4.4, 0, -1.75);
    scene.add(candle);

    // Tintenfass mit Feder rechts.
    const glass = new THREE.MeshLambertMaterial({ color: "#1c2342", emissive: "#070a18" });
    const ink = this.ink = new THREE.Group();
    ink.add(lathe([[0, 0], [.34, 0], [.37, .05], [.36, .3], [.2, .4], [.17, .45], [.17, .54], [.21, .56], [.21, .6], [.13, .6], [.12, .5]], glass), lathe([[.168, .44], [.19, .45], [.19, .5], [.168, .51]], brass));
    const pen = this.pen = quill();
    pen.scale.setScalar(2.0); pen.position.set(-.02, .45, 0); pen.rotation.set(0, -.25, .05);
    ink.add(pen);
    ink.position.set(3.1, 0, -1.35);
    scene.add(ink);

    // Ein paar Münzen vorn.
    const gil = new THREE.MeshLambertMaterial({ color: "#e0a53f", emissive: "#3a2006" });
    for (const [x, z, y, tilt] of [[2.75, 2.15, 0, 0], [3.02, 2.3, 0, 0], [2.84, 2.2, .045, .12], [-2.9, 2.3, 0, 0]]) {
      const coin = new THREE.Mesh(new THREE.CylinderGeometry(.16, .16, .035, 36), gil);
      coin.position.set(x, .02 + y, z); coin.rotation.z = tilt; coin.castShadow = coin.receiveShadow = true;
      scene.add(coin);
    }

    // Staub, der im Licht schwebt.
    const count = 130, dust = new THREE.BufferGeometry();
    dust.setAttribute("position", new THREE.BufferAttribute(new Float32Array(count * 3), 3));
    dust.setAttribute("color", new THREE.BufferAttribute(new Float32Array(count * 3), 3));
    this.dust = new THREE.Points(dust, new THREE.PointsMaterial({ size: .055, map: shine("#fff", 1).material.map, vertexColors: true, transparent: true, depthWrite: false, blending: THREE.AdditiveBlending }));
    this.dust.frustumCulled = false;
    scene.add(this.dust);
  }

  seek(time, { lights = 1, tint = null, dust = 1 } = {}) {
    const s = time / 1000, flicker = 1 + .09 * Math.sin(s * 11) * Math.sin(s * 5.3) + .05 * Math.sin(s * 23);
    this.flame.scale.set(1 + .05 * Math.sin(s * 9), flicker, 1 + .05 * Math.sin(s * 9));
    this.flame.rotation.z = .07 * Math.sin(s * 3.7) + .03 * Math.sin(s * 8.1);
    this.halo.set(.55 * flicker);
    this.flicker = flicker;
    for (const light of this.lights) {
      const { colour, base, phase } = light.userData;
      light.material.color.copy(colour);
      if (tint) light.material.color.lerp(new THREE.Color(tint), .45);
      light.material.color.multiplyScalar(base * lights * (.8 + .2 * Math.sin(s * 1.1 + phase)));
    }
    const { position, color } = this.dust.geometry.attributes, gold = new THREE.Color(tint ?? "#ffbe6a").lerp(new THREE.Color("#ffbe6a"), .5);
    for (let i = 0; i < position.count; i++) {
      const life = (rnd(i, 70) + s * (.018 + .03 * rnd(i, 71))) % 1;
      position.setXYZ(i, -3.4 + 6.8 * rnd(i, 72) + .25 * Math.sin(s * .5 + i), .3 + 5.2 * life, -2.2 + 5 * rnd(i, 73) + .2 * Math.cos(s * .4 + i * 2));
      const light = dust * (.5 + 1.1 * rnd(i, 74)) * Math.sin(Math.PI * life) * (.55 + .45 * Math.sin(s * 2.2 + i * 3));
      color.setXYZ(i, gold.r * light, gold.g * light, gold.b * light);
    }
    position.needsUpdate = color.needsUpdate = true;
  }
}
