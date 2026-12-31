// Die Landschaft des Videos: eine Nacht über den Hügeln, durch die die Kamera von Szene zu Szene
// zieht, bis es am Ende dämmert. Alles hängt nur von der Zeit ab, wie bei den README-Bildern.

const lerp = (a, b, t) => a + (b - a) * t;
const rnd = (index, channel = 0) => {
  const value = Math.sin(index * 12.9898 + channel * 78.233) * 43758.547;
  return value - Math.floor(value);
};
/** Rauschen in einer Dimension: weich für Hügel, eckig für Berge. */
const noise = (x, seed, sharp = false) => {
  const i = Math.floor(x), f = x - i;
  return lerp(rnd(i, seed), rnd(i + 1, seed), sharp ? f : f * f * (3 - 2 * f));
};
const hex = colour => [1, 3, 5].map(i => parseInt(colour.slice(i, i + 2), 16));
const mix = (a, b, t) => {
  const [x, y] = [hex(a), hex(b)];
  return `rgb(${x.map((v, i) => Math.round(lerp(v, y[i], t))).join(",")})`;
};
const fade = (colour, alpha) => {
  const [r, g, b] = hex(colour);
  return `rgba(${r},${g},${b},${alpha})`;
};

class World {
  constructor(canvas, width, height) {
    Object.assign(canvas, { width, height });
    this.ctx = canvas.getContext("2d");
    this.W = width;
    this.H = height;
    this.tall = height > width;
    this.props = [];     // [x, zeichnen(ctx, zeit)] auf dem Boden der vorderen Ebene
    this.flats = [];     // [x, breite]: dort ist der Boden eben
    this.meteors = [];   // Zeitpunkte
  }

  /** Höhe des vorderen Bodens an einer Stelle der Welt. */
  floor(x) {
    let bump = 46 * (noise(x / 420, 31) - .5) + 16 * (noise(x / 130, 32) - .5);
    for (const [at, width] of this.flats) bump *= smooth((Math.abs(x - at) - width * .5) / 260);
    return bump;
  }

  glow(x, y, radius, colour, alpha, squash = 1) {
    const { ctx } = this;
    ctx.save();
    ctx.translate(x, y);
    ctx.scale(1, squash);
    const light = ctx.createRadialGradient(0, 0, 0, 0, 0, radius);
    light.addColorStop(0, fade(colour, alpha));
    light.addColorStop(.35, fade(colour, alpha * .42));
    light.addColorStop(1, fade(colour, 0));
    ctx.fillStyle = light;
    ctx.fillRect(-radius, -radius, radius * 2, radius * 2);
    ctx.restore();
  }

  /**
   * cam: x (Weg durch die Welt), ground (Höhe des Bodens im Bild), zoom auf den Punkt focus, der dann
   * bei aim steht, dawn (0 Nacht bis 1 Morgen), tint und tintAlpha (Stimmung der Szene), dim (Abdunkeln).
   */
  draw(time, cam) {
    const { ctx, W, H, tall } = this;
    const { dawn } = cam;
    const seconds = time / 1000;
    ctx.setTransform(1, 0, 0, 1, 0, 0);

    // Himmel. Er reicht bis zum Boden und wandert beim Schwenken nur ein Stück mit.
    const deep = clamp((cam.ground - H) / H, 0, 1);
    const bottom = Math.min(H, cam.ground) + 40;
    const sky = ctx.createLinearGradient(0, 0, 0, bottom);
    sky.addColorStop(0, mix("#0d0b1c", "#241d47", dawn));
    sky.addColorStop(.42, mix("#1b1735", "#573663", dawn));
    sky.addColorStop(.74, mix(deep > .5 ? "#251d42" : "#37264f", "#b9586a", dawn));
    sky.addColorStop(.9, mix("#54334f", "#f0925a", dawn * (1 - deep)));
    sky.addColorStop(1, mix("#7a4348", "#ffd08a", dawn * (1 - deep)));
    ctx.fillStyle = sky;
    ctx.fillRect(0, 0, W, H);

    const drift = (cam.x * .03) % W, tilt = (cam.ground - this.home) * .12;
    this.stars(seconds, drift, tilt, 1 - dawn * .92);
    this.moon(seconds, tilt, 1 - dawn);
    if (dawn > 0) {
      const sun = cam.ground - 40 - 90 * dawn;
      this.glow(W * .5, sun, W * (tall ? .95 : .6), "#ffb45e", .55 * dawn, .7);
      this.glow(W * .5, sun, W * (tall ? .4 : .22), "#fff0c4", .75 * dawn, .8);
    }
    for (const at of this.meteors) this.meteor(time - at, at);

    // Zoom auf einen Punkt des Bodens.
    const zoom = cam.zoom ?? 1;
    if (zoom !== 1) {
      const [fx, fy] = cam.focus, [ax, ay] = cam.aim;
      ctx.translate(ax, ay);
      ctx.scale(zoom, zoom);
      ctx.translate(-fx, -fy);
    }

    const lift = cam.ground - this.home;
    const ridge = (depth, base, height, colour, haze) => {
      const shift = cam.x * depth, y = this.home + (lift > 0 ? lift * (.35 + depth * .65) : lift) - base;
      ctx.beginPath();
      ctx.moveTo(-20, H + 500);
      for (let x = -20; x <= W + 20; x += 6) ctx.lineTo(x, y - height(x + shift));
      ctx.lineTo(W + 20, H + 500);
      ctx.fillStyle = colour;
      ctx.fill();
      if (haze) {
        const mist = ctx.createLinearGradient(0, y - 60, 0, y + 90);
        mist.addColorStop(0, fade(haze, 0));
        mist.addColorStop(1, fade(haze, .34));
        ctx.fillStyle = mist;
        ctx.fillRect(-20, y - 60, W + 40, 150);
      }
      return [shift, y];
    };
    const size = tall ? 1 : .8;
    ridge(.06, 150 * size, x => size * (250 * noise(x / 210, 11, true) + 70 * noise(x / 63, 12, true)), mix("#2a2148", "#84476c", dawn), dawn > .5 ? "#f0a070" : "#5b3a5c");
    ridge(.16, 100 * size, x => size * (150 * noise(x / 260, 13, true) + 60 * noise(x / 90, 14, true)), mix("#221a3c", "#5f3560", dawn), dawn > .5 ? "#d07868" : "#463055");
    const hills = x => size * (90 * noise(x / 380, 15) + 24 * noise(x / 120, 16));
    const [shift, y] = ridge(.42, 30 * size, hills, mix("#191430", "#3f274f", dawn));

    // Tannen auf den Hügeln.
    ctx.fillStyle = mix("#161129", "#38234a", dawn);
    const gap = 46;
    for (let k = Math.floor((shift - 60) / gap); k * gap < shift + W + 60; k++) {
      if (rnd(k, 21) < .42) continue;
      const x = k * gap + 30 * rnd(k, 22), tallness = (44 + 74 * rnd(k, 23)) * size;
      this.pine(x - shift, y - hills(x) + 6, tallness, Math.sin(seconds * .9 + k) * .012);
    }

    // Vorderer Boden mit allem, was darauf steht.
    const near = cam.x - W / 2;
    const top = x => cam.ground - this.floor(x + near);
    ctx.beginPath();
    ctx.moveTo(-20, H + 500);
    for (let x = -20; x <= W + 20; x += 6) ctx.lineTo(x, top(x));
    ctx.lineTo(W + 20, H + 500);
    const soil = ctx.createLinearGradient(0, cam.ground - 40, 0, Math.max(cam.ground + 420, H));
    soil.addColorStop(0, mix("#17122a", "#35203f", dawn));
    soil.addColorStop(1, mix("#0a0814", "#140d1e", dawn));
    ctx.fillStyle = soil;
    ctx.fill();
    ctx.strokeStyle = mix("#17122a", "#35203f", dawn);
    ctx.lineWidth = 2.4;
    ctx.beginPath();
    for (let k = Math.floor((near - 20) / 13); k * 13 < near + W + 20; k++) {
      const x = k * 13 + 9 * rnd(k, 25) - near, blade = 7 + 15 * rnd(k, 26);
      const bend = 5 * Math.sin(seconds * 1.7 + k * .35) + 8 * (rnd(k, 27) - .5);
      ctx.moveTo(x, top(x) + 3);
      ctx.quadraticCurveTo(x, top(x) - blade * .6, x + bend, top(x) - blade);
    }
    ctx.stroke();

    for (const [at, draw] of this.props) {
      const x = at - near;
      if (x < -700 || x > W + 700) continue;
      ctx.save();
      ctx.translate(x, cam.ground - this.floor(at));
      draw(ctx, time, this);
      ctx.restore();
    }

    ctx.setTransform(1, 0, 0, 1, 0, 0);
    this.dust(seconds, cam);
    if (cam.tintAlpha) {
      this.glow(W * .95, H * .1, Math.max(W, H) * .75, cam.tint, cam.tintAlpha);
      this.glow(0, H * .75, Math.max(W, H) * .5, cam.tint, cam.tintAlpha * .5);
    }
    if (cam.dim) {
      ctx.fillStyle = `rgba(10, 8, 20, ${cam.dim})`;
      ctx.fillRect(0, 0, W, H);
    }
  }

  stars(seconds, drift, tilt, alpha) {
    const { ctx, W, H } = this;
    const count = this.tall ? 230 : 260;
    for (let i = 0; i < count; i++) {
      const y = rnd(i, 2) * H * .82 + tilt * (.5 + rnd(i, 7));
      const height = clamp(1.1 - y / (H * .9), 0, 1);
      const x = ((rnd(i, 1) * W - drift * (.6 + .8 * rnd(i, 8))) % W + W) % W;
      const beat = .55 + .45 * Math.sin(seconds * (1 + 2.4 * rnd(i, 5)) + i * 2.1);
      ctx.globalAlpha = alpha * height * (.25 + .7 * rnd(i, 4)) * (i % 3 ? 1 : beat);
      ctx.fillStyle = i % 7 ? "#fff5de" : "#ffd9a0";
      ctx.beginPath();
      ctx.arc(x, y, .7 + 1.7 * rnd(i, 6) ** 2, 0, 7);
      ctx.fill();
    }
    // Ein paar große vierzackige, wie im Zeichen des Plugins.
    const big = this.tall ? [[.13, .07, 15], [.5, .045, 10], [.93, .2, 10], [.07, .3, 9], [.62, .16, 8]]
      : [[.05, .12, 15], [.24, .07, 10], [.45, .28, 9], [.97, .1, 13], [.7, .06, 9]];
    big.forEach(([x, y, r], i) => {
      const beat = .5 + .5 * Math.sin(seconds * 2.1 + i * 1.9);
      ctx.globalAlpha = alpha * (.4 + .6 * beat);
      this.sparkle(x * W, y * H + tilt, r * (.7 + .5 * beat), "#e9c478");
    });
    ctx.globalAlpha = 1;
  }

  sparkle(x, y, r, colour, ctx = this.ctx) {
    ctx.fillStyle = colour;
    ctx.beginPath();
    ctx.moveTo(x, y - r);
    ctx.quadraticCurveTo(x, y, x + r, y);
    ctx.quadraticCurveTo(x, y, x, y + r);
    ctx.quadraticCurveTo(x, y, x - r, y);
    ctx.quadraticCurveTo(x, y, x, y - r);
    ctx.fill();
  }

  moon(seconds, tilt, alpha) {
    if (alpha <= 0) return;
    const { ctx, W, H, tall } = this;
    const x = (tall ? .84 : .26) * W - seconds * 1.6, y = (tall ? .085 : .1) * H + tilt * .2 + seconds * .6;
    const r = tall ? 50 : 46;
    this.glow(x, y, r * 5.2, "#ffe6b8", .30 * alpha);
    ctx.globalAlpha = alpha;
    ctx.fillStyle = "#ffeecb";
    // Sichel: ein Kreis, aus dem ein zweiter ausgeschnitten ist.
    const axis = -.4993, outer = 1.155, inner = 1.6767, off = .501 * r;
    ctx.beginPath();
    ctx.arc(x, y, r, axis + outer, axis - outer + 2 * Math.PI, false);
    ctx.arc(x + off * Math.cos(axis), y + off * Math.sin(axis), .92 * r, axis - inner, axis + inner, true);
    ctx.fill();
    ctx.globalAlpha = 1;
  }

  meteor(since, seed) {
    if (since < 0 || since > 900) return;
    const { ctx, W, H } = this;
    const t = since / 900, x = W * (.15 + .5 * rnd(seed, 1)) + W * .5 * t, y = H * (.03 + .1 * rnd(seed, 2)) + H * .13 * t;
    const tail = ctx.createLinearGradient(x, y, x - W * .16, y - H * .042);
    tail.addColorStop(0, `rgba(255, 245, 222, ${.95 * Math.sin(Math.PI * t)})`);
    tail.addColorStop(1, "rgba(255, 245, 222, 0)");
    ctx.strokeStyle = tail;
    ctx.lineWidth = 3.4;
    ctx.lineCap = "round";
    ctx.beginPath();
    ctx.moveTo(x, y);
    ctx.lineTo(x - W * .16, y - H * .042);
    ctx.stroke();
  }

  pine(x, y, height, sway = 0) {
    const { ctx } = this;
    ctx.save();
    ctx.translate(x, y);
    ctx.rotate(sway);
    ctx.beginPath();
    for (let i = 0; i < 4; i++) {
      const base = -height * (.08 + .2 * i), tip = base - height * (.42 - .035 * i), half = height * (.25 - .048 * i);
      ctx.moveTo(-half, base);
      ctx.lineTo(0, tip);
      ctx.lineTo(half, base);
    }
    ctx.rect(-height * .03, -height * .1, height * .06, height * .12);
    ctx.fill();
    ctx.restore();
  }

  /** Goldener Staub in der Luft, vorne größer und schneller. */
  dust(seconds, cam) {
    const { ctx, W, H } = this;
    for (let i = 0; i < 46; i++) {
      const depth = .5 + 1.1 * rnd(i, 41), span = W + 80;
      const x = (((rnd(i, 42) * span - cam.x * depth + 26 * Math.sin(seconds * .7 + i)) % span) + span) % span - 40;
      const rise = (((rnd(i, 43) * H - seconds * (16 + 34 * rnd(i, 44))) % H) + H) % H;
      const alpha = (.18 + .5 * rnd(i, 45)) * (.6 + .4 * Math.sin(seconds * 2.6 + i * 3)) * clamp(rise / 200, 0, 1);
      const r = .9 + 1.9 * depth * rnd(i, 46);
      ctx.fillStyle = fade("#ffb765", alpha * .2);
      ctx.beginPath(); ctx.arc(x, rise, r * 3.4, 0, 7); ctx.fill();
      ctx.fillStyle = fade("#ffcf8f", alpha);
      ctx.beginPath(); ctx.arc(x, rise, r, 0, 7); ctx.fill();
    }
  }
}

// --- Was in der Welt steht --------------------------------------------------------

const PROPS = {
  /** Die Taverne aus dem Kopf der README, mit Rauch und Glut. */
  tavern: scale => (ctx, time, world) => {
    const seconds = time / 1000;
    world.glow(0, 6, 330 * scale / 2.4, "#ff9a45", .5, .42);
    ctx.save();
    ctx.scale(scale, scale);
    ctx.translate(-628, -243);
    for (let i = 0; i < 7; i++) {
      const life = (seconds * .22 + i / 7) % 1;
      ctx.fillStyle = `rgba(196, 180, 214, ${.24 * Math.sin(Math.PI * life)})`;
      ctx.beginPath();
      ctx.arc(670 + 34 * life * life + 3 * Math.sin(life * 7 + i), 150 - 74 * life, 3 + 11 * life, 0, 7);
      ctx.fill();
    }
    ctx.fillStyle = "#0e0a18";
    for (const path of ["M664 152h13v34h-13z", "M578 252V200L628 158 678 200V252z", "M568 204L628 153 688 204 682 210 628 164 574 210z",
      "M674 252V212H722V252z", "M668 214L684 194H716L729 214z", "M553 252V202h3V252zM553 204h20v2.5h-20z", "M559 209h13v11h-13z"]) ctx.fill(new Path2D(path));
    ctx.lineWidth = 1.6;
    [[592, 206, 15, 17], [649, 206, 15, 17], [621, 176, 14, 13], [690, 221, 15, 11]].forEach(([x, y, w, h], i) => {
      const flicker = .85 + .15 * Math.sin(seconds * (5 + i) + i * 2) * Math.sin(seconds * 3.1 + i);
      world.glow(x + w / 2, y + h / 2, 26, "#ff9d45", .75 * flicker);
      ctx.fillStyle = "#ffc46b";
      ctx.fillRect(x, y, w, h);
      ctx.strokeStyle = "#3a2418";
      ctx.beginPath();
      ctx.moveTo(x + w / 2, y); ctx.lineTo(x + w / 2, y + h);
      ctx.moveTo(x, y + h / 2); ctx.lineTo(x + w, y + h / 2);
      ctx.stroke();
    });
    ctx.fillStyle = "#ffb45a"; ctx.fill(new Path2D("M619 246V221a9 9 0 0 1 18 0V246z"));
    ctx.fillStyle = "#7a4423"; ctx.fill(new Path2D("M622 246V222a6 6 0 0 1 12 0V246z"));
    PROPS.embers(ctx, seconds, 628, 262, 100, 12, .9);
    ctx.restore();
  },

  embers(ctx, seconds, x, y, spread, count, size) {
    for (let i = 0; i < count; i++) {
      const life = (seconds * (.24 + .16 * rnd(i, 52)) + rnd(i, 50)) % 1;
      ctx.fillStyle = `rgba(255, ${Math.round(150 + 60 * rnd(i, 53))}, 90, ${.9 * Math.sin(Math.PI * life)})`;
      ctx.beginPath();
      ctx.arc(x - spread + 2 * spread * rnd(i, 51) + 7 * Math.sin(life * 9 + i), y - spread * 1.1 * life, size * (1.3 - .6 * life), 0, 7);
      ctx.fill();
    }
  },

  lamp: (height = 190) => (ctx, time, world) => {
    const sway = Math.sin(time / 900) * .06;
    ctx.fillStyle = "#0c0915";
    ctx.fillRect(-4, -height, 8, height + 20);
    ctx.fillRect(-4, -height, 44, 6);
    ctx.translate(36, -height + 4);
    ctx.rotate(sway);
    world.glow(0, 34, 170, "#ffa94d", .55);
    ctx.fillStyle = "#0c0915";
    ctx.fillRect(-1.5, 0, 3, 16);
    ctx.fillRect(-15, 14, 30, 6);
    ctx.fillRect(-13, 50, 26, 5);
    ctx.fillStyle = "#ffcf7d";
    ctx.fillRect(-11, 20, 22, 30);
    ctx.fillStyle = "#0c0915";
    ctx.fillRect(-1, 20, 2, 30);
  },

  cottage: (scale = 1, flip = 1) => (ctx, time, world) => {
    ctx.scale(scale * flip, scale);
    ctx.fillStyle = "#0e0a18";
    ctx.fillRect(-80, -84, 160, 110);
    ctx.fill(new Path2D("M-100 -78L-52 -158H52L100 -78z"));
    ctx.fillRect(38, -190, 22, 60);
    for (const [x, y, w, h] of [[-54, -62, 30, 30], [20, -62, 30, 30]]) {
      world.glow(x + w / 2, y + h / 2, 62, "#ff9d45", .6 + .08 * Math.sin(time / 210 + x));
      ctx.fillStyle = "#ffc46b";
      ctx.fillRect(x, y, w, h);
      ctx.fillStyle = "#3a2418";
      ctx.fillRect(x + w / 2 - 1.5, y, 3, h);
      ctx.fillRect(x, y + h / 2 - 1.5, w, 3);
    }
  },

  windmill: (scale = 1) => (ctx, time, world) => {
    ctx.scale(scale, scale);
    ctx.fillStyle = "#0e0a18";
    ctx.fill(new Path2D("M-46 24L-30 -190Q0 -226 30 -190L46 24z"));
    world.glow(0, -92, 60, "#ff9d45", .6);
    ctx.fillStyle = "#ffc46b";
    ctx.fillRect(-9, -106, 18, 26);
    ctx.fillStyle = "#3a2418";
    ctx.fillRect(-1, -106, 2, 26);
    ctx.translate(0, -186);
    ctx.rotate(time / 2600);
    ctx.fillStyle = ctx.strokeStyle = "#0b0813";
    ctx.lineWidth = 4;
    for (let i = 0; i < 4; i++) {
      ctx.rotate(Math.PI / 2);
      ctx.fillRect(-3, 0, 6, 160);
      ctx.globalAlpha = .75;
      ctx.fillRect(3, 34, 34, 122);
      ctx.globalAlpha = 1;
    }
  },

  /** Der Marktstand des Fischhändlers. */
  stall: (ctx, time, world) => {
    world.glow(0, -70, 190, "#ffa94d", .38);
    ctx.fillStyle = "#120d1d";
    ctx.fillRect(-96, -150, 8, 170);
    ctx.fillRect(88, -150, 8, 170);
    ctx.fillStyle = "#2a1a24";
    ctx.fillRect(-104, -58, 208, 72);
    ctx.fillStyle = "#3a2430";
    ctx.fillRect(-110, -64, 220, 10);
    for (let i = 0; i < 8; i++) {
      const x = -112 + i * 28, wave = 3 * Math.sin(time / 420 + i * .8);
      ctx.fillStyle = i % 2 ? "#e9dcc6" : "#c9622f";
      ctx.beginPath();
      ctx.moveTo(x + 8 - i * 2 + 6, -196);
      ctx.lineTo(x + 36 - i * 2 + 6, -196);
      ctx.lineTo(x + 28, -146 + wave);
      ctx.arc(x + 14, -146 + wave, 14, 0, Math.PI);
      ctx.fill();
    }
    ctx.fillStyle = "#8fb3c4";
    for (let i = 0; i < 5; i++) {
      ctx.beginPath();
      ctx.ellipse(-76 + i * 38, -70, 15, 6, .1, 0, 7);
      ctx.fill();
      ctx.beginPath();
      ctx.moveTo(-90 + i * 38, -71); ctx.lineTo(-100 + i * 38, -79); ctx.lineTo(-99 + i * 38, -63);
      ctx.fill();
    }
  },

  crystals: (ctx, time, world) => {
    const beat = .7 + .3 * Math.sin(time / 620);
    world.glow(0, -90, 330, "#9d7bff", .5 * beat);
    for (const [x, w, h, lean] of [[-84, 40, 130, -.22], [70, 46, 160, .2], [-14, 64, 250, .02], [34, 30, 96, .35], [-52, 28, 84, -.38]]) {
      ctx.save();
      ctx.translate(x, 14);
      ctx.rotate(lean);
      const body = ctx.createLinearGradient(0, -h, 0, 0);
      body.addColorStop(0, "#d9ccff");
      body.addColorStop(.4, "#8f6ff0");
      body.addColorStop(1, "#2d2057");
      ctx.fillStyle = body;
      ctx.beginPath();
      ctx.moveTo(-w / 2, 0); ctx.lineTo(-w / 2, -h * .72); ctx.lineTo(0, -h); ctx.lineTo(w / 2, -h * .72); ctx.lineTo(w / 2, 0);
      ctx.fill();
      ctx.fillStyle = "rgba(255, 255, 255, .2)";
      ctx.beginPath();
      ctx.moveTo(-w / 2, 0); ctx.lineTo(-w / 2, -h * .72); ctx.lineTo(0, -h); ctx.lineTo(-w * .1, -h * .68); ctx.lineTo(-w * .1, 0);
      ctx.fill();
      ctx.restore();
    }
  },

  /** Das Ende der Nacht: drei Freunde am Lagerfeuer. */
  campfire: (scale = 1) => (ctx, time, world) => {
    const seconds = time / 1000;
    ctx.scale(scale, scale);
    world.glow(0, -20, 380, "#ff9a45", .55 + .06 * Math.sin(seconds * 9), .6);
    const sitting = (x, tint, face) => {
      ctx.save();
      ctx.translate(x, 6);
      ctx.scale(face, 1);
      ctx.rotate(.02 * Math.sin(seconds * 1.4 + x));
      ctx.fillStyle = "#1d1220";
      ctx.fillRect(-46, -10, 78, 16);
      ctx.fillStyle = tint;
      ctx.fill(new Path2D("M-34 -8C-36 -52 -24 -78 0 -78S30 -54 28 -34L56 -26Q64 -24 62 -8z"));
      ctx.beginPath(); ctx.arc(2, -98, 23, 0, 7); ctx.fill();
      ctx.fillStyle = "rgba(255, 190, 110, .35)";
      ctx.fill(new Path2D("M14 -74Q32 -52 28 -34L56 -26Q64 -24 62 -8H52Q54 -18 46 -20L18 -28Q20 -54 14 -74z"));
      ctx.beginPath(); ctx.arc(9, -98, 17, -1.2, 1.2); ctx.fill();
      ctx.restore();
    };
    sitting(-170, "#5d5884", 1);
    sitting(-292, "#7c5a72", 1);
    sitting(172, "#94592f", -1);
    ctx.fillStyle = "#1d1220";
    for (const turn of [-.35, .35]) {
      ctx.save(); ctx.translate(0, 0); ctx.rotate(turn); ctx.fillRect(-46, -9, 92, 14); ctx.restore();
    }
    for (const [w, h, colour, speed] of [[34, 104, "#e8662a", 7], [24, 76, "#ff9d3c", 9], [13, 46, "#ffe08a", 12]]) {
      const lick = 10 * Math.sin(seconds * speed), rise = h * (1 + .1 * Math.sin(seconds * speed * 1.3 + 1));
      ctx.fillStyle = colour;
      ctx.beginPath();
      ctx.moveTo(-w, -8);
      ctx.quadraticCurveTo(-w * 1.1, -rise * .5, lick * .8, -rise);
      ctx.quadraticCurveTo(w * 1.1 + lick * .3, -rise * .45, w, -8);
      ctx.fill();
    }
    PROPS.embers(ctx, seconds, 0, -40, 130, 20, 2.6);
  },
};

/** Eine Figur wie in den README-Bildern. */
const FIGURE = {
  body: new Path2D("M3 45c0-15 5-24 14-24s14 9 14 24c-8 2.5-20 2.5-28 0z"),
  hair: new Path2D("M7.5 12a9.5 9.5 0 0 1 19 0c-4-3-7-6.5-9-6.5s-6 4-10 6.5z"),
};
function figure(ctx, name, tint, scale, { label = 1, bob = 0, size = 30 } = {}) {
  ctx.save();
  ctx.scale(scale, scale);
  ctx.translate(-17, -45);
  ctx.fillStyle = "rgba(0, 0, 0, .42)";
  ctx.beginPath(); ctx.ellipse(17, 45, 15, 4, 0, 0, 7); ctx.fill();
  ctx.translate(0, bob);
  ctx.fillStyle = tint;
  ctx.fill(FIGURE.body);
  ctx.beginPath(); ctx.arc(17, 12, 9.5, 0, 7); ctx.fill();
  ctx.fillStyle = "rgba(0, 0, 0, .27)";
  ctx.fill(FIGURE.hair);
  ctx.restore();
  if (!label) return;
  ctx.font = `600 ${size}px UI`;
  ctx.textAlign = "center";
  ctx.lineWidth = size * .2;
  ctx.lineJoin = "round";
  ctx.strokeStyle = `rgba(10, 8, 18, ${.75 * label})`;
  ctx.fillStyle = `rgba(247, 247, 247, ${label})`;
  const y = -46 * scale - size * .35 + bob * scale;
  ctx.strokeText(name, 0, y);
  ctx.fillText(name, 0, y);
}
