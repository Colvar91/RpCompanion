// Die Viera, die durch das Video führt. Aus zwei stehenden Bildern (viera.js) wird Bewegung, indem
// ein Shader sie je Bild verformt: Lippen, Lider, Brauen, Blick, Kopf, Ohren, Atem und Arm.
// Die Lippen folgen den Lauten aus narration.js. Alle Maße im Shader sind Bildpunkte in viera.js.

const Presenter = (() => {

const SHADER = `
precision highp float;
uniform sampler2D body, arm;
uniform vec2 size, origin, anchor;
uniform float pixel, zoom, turn, breath, head, blink, brow, reach, elbow, wrist, shade;
uniform vec2 nod, gaze, ears;
uniform vec4 mouth;    // wie weit offen, gerundet, breit, Zähne
uniform float press;

mat2 rotate(float a) { float c = cos(a), s = sin(a); return mat2(c, s, -s, c); }
vec4 pick(sampler2D image, vec2 p) {
  vec2 inside = step(vec2(0.), p) * step(p, vec2(1060., 1080.));
  return texture2D(image, p / vec2(1060., 1080.)) * inside.x * inside.y;
}

// Ein Ohr biegt sich um seine Wurzel, zur Spitze hin stärker.
vec2 ear(vec2 p, vec2 root, vec2 tip, float angle) {
  vec2 axis = normalize(tip - root), d = p - root;
  float along = dot(d, axis) / length(tip - root), side = abs(d.x * axis.y - d.y * axis.x);
  return root + rotate(-angle * smoothstep(0., .8, along) * (1. - smoothstep(85., 110., side))) * d;
}

// Lider, Blick und Braue eines Auges; gerechnet wird in Achsen, die mit dem Gesicht geneigt sind.
vec2 eye(vec2 p, vec2 centre, float middle, float width, float low) {
  vec2 e = rotate(.28) * (p - centre);
  float x = (e.x - middle) / width, bow = 1. - x * x;
  if (abs(e.x) < 30. && e.y > -36. && e.y < 14.) {
    e.y += brow * smoothstep(-36., -24., e.y) * (1. - smoothstep(-16., -9., e.y)) * (1. - smoothstep(20., 30., abs(e.x)));
    if (bow > 0.) {
      float top = 2. - 12. * bow, lash = 4.6 * min(1., bow * 2.), inner = top + lash, bottom = 3. + low * bow;
      float lid = mix(inner, max(inner, bottom - .4), blink), crease = -15.;
      if (e.y < lid && e.y > crease) {
        float d = lid - e.y;
        e.y = d < lash ? inner - d : crease + (e.y - crease) * (top - crease) / max(.5, lid - lash - crease);
      } else if (e.y >= lid) {
        e -= gaze * (1. - smoothstep(.25, 1., pow((e.x - middle) / 13., 2.) + pow((e.y - 1.5) / 7., 2.)));
      }
    }
  }
  return centre + rotate(-.28) * e;
}

vec4 figure(vec2 p) {
  p.y += 2.6 * breath * exp(-pow((p.y - 640.) / 170., 2.));
  p.x += (p.x - 430.) * .007 * breath * exp(-pow((p.y - 690.) / 130., 2.));

  // Der Arm liegt unter dem Umhang.
  vec2 a = vec2(566., 556.), along = vec2(.707, .707);
  vec2 q = a + rotate(reach) * (p - a);
  q = a + vec2(204., 204.) + rotate(elbow * smoothstep(210., 360., dot(q - a, along))) * (q - a - vec2(204., 204.));
  q = a + vec2(336., 326.) + rotate(wrist * smoothstep(440., 520., dot(q - a, along))) * (q - a - vec2(336., 326.));
  vec4 below = pick(arm, q);

  vec2 neck = vec2(335., 520.);
  float hold = smoothstep(0., 85., dot(p - neck, vec2(-.324, -.946)));
  p = neck + rotate(-head * hold) * (p - neck) - nod * hold;
  if (p.y < 330.) {
    p = ear(p, vec2(200., 275.), vec2(60., 90.), ears.x);
    p = ear(p, vec2(270., 245.), vec2(230., 15.), ears.y);
  }
  p = eye(p, vec2(249., 351.), -1., 18.5, 5.6);
  p = eye(p, vec2(320., 329.), -.5, 16., 5.);

  // Mund: u läuft die Lippen entlang, v quer dazu; v = 0 ist die Linie zwischen den Lippen.
  vec2 centre = vec2(307., 394.), m = rotate(.33) * (p - centre);
  vec4 inside = vec4(0.);
  if (abs(m.x) < 75. && m.y > -24. && m.y < 95.) {
    float near = exp(-pow(m.x / 32., 2.) - pow((m.y - 1.) / 20., 2.));
    m.x *= 1. + near * (.42 * mouth.y - .10 * mouth.z);
    m.y *= 1. + near * .28 * press;
    float bow = max(0., 1. - pow((m.x + 1.) / 21.5, 2.)), gap = mouth.x * pow(bow, .75), up = .26 * gap, low = .74 * gap;
    float jaw = .62 * mouth.x * exp(-pow(m.x / 40., 2.));
    if (gap > .3) {
      float edge = .55, v = m.y;
      float hole = smoothstep(-up - edge, -up + edge, v) * (1. - smoothstep(low - edge, low + edge, v)), deep = (v + up) / max(gap, .01);
      vec3 colour = mix(vec3(.10, .015, .02), vec3(.30, .07, .07), smoothstep(.3, 1., deep));
      float tongue = smoothstep(5., 10., mouth.x) * (1. - smoothstep(.6, 1., pow((m.x + 1.) / 13., 2.) + pow((v - low) / (.42 * gap + .01), 2.)));
      colour = mix(colour, vec3(.60, .22, .21), tongue);
      float drop = min(4.6, gap * mix(.42, .95, mouth.w)), sides = 1. - smoothstep(.55, .95, abs(m.x + 1.) / 21.5);
      float teeth = (1. - smoothstep(drop - .7, drop + .3, v + up)) * sides * smoothstep(1., 2.4, gap);
      colour = mix(colour, vec3(.90, .84, .79) * (.72 + .28 * smoothstep(0., 2., v + up)), teeth);
      inside = vec4(colour, hole);
    }
    if (m.y < -up) m.y = -21. + (m.y + 21.) * 21. / (21. - up);
    else {
      float drop = mix(low, jaw, smoothstep(low, low + 16., m.y)) * (1. - smoothstep(48., 92., m.y));
      m.y = m.y > low ? m.y - drop : 0.;
    }
    p = centre + rotate(-.33) * m;
  }
  vec4 above = pick(body, p);
  above.rgb = mix(above.rgb, inside.rgb * above.a, inside.a);
  return above + below * (1. - above.a);
}

void main() {
  vec2 spot = vec2(gl_FragCoord.x, size.y - gl_FragCoord.y) / pixel + origin;
  vec2 p = rotate(-turn) * (spot - anchor) / zoom + vec2(412., 1079.);
  vec4 colour = figure(p);
  // Sie steht in der Nacht: etwas gedämpft, nach unten dunkler.
  colour.rgb *= mix(vec3(1.), vec3(.90, .83, .91), shade) * (1. - .55 * shade * smoothstep(1500., 1920., spot.y));
  gl_FragColor = colour;
}`;

// Je Laut: wie weit offen, gerundet, breit, Zähne. Zwei Einträge, wenn der Laut wandert (wie in "I").
const SHAPES = {
  "ɑ": [[14, 0, 0, 0]], "a": [[14, 0, 0, 0]], "æ": [[13, 0, .5, .1]], "ʌ": [[9.5, 0, 0, 0]], "ɔ": [[11, .5, 0, 0]], "ɒ": [[12, .3, 0, 0]],
  "ɛ": [[9, 0, .4, .1]], "ə": [[5, .1, 0, .2]], "ᵊ": [[3, .1, 0, .2]], "ɜ": [[5.5, .5, 0, .1]], "ɪ": [[5, 0, .5, .3]], "ᵻ": [[4.5, 0, .4, .3]],
  "i": [[4, 0, 1, .7]], "u": [[3.6, 1, 0, 0]], "ʊ": [[4.6, .7, 0, 0]],
  "A": [[9.5, 0, .5, .1], [4.5, 0, .9, .5]], "I": [[14, 0, .1, 0], [5, 0, .8, .4]], "O": [[9.5, .55, 0, 0], [3.6, 1, 0, 0]], "W": [[14, .1, 0, 0], [4, .9, 0, 0]],
  "ɹ": [[3.6, .7, 0, .2]], "w": [[2.4, 1, 0, 0]], "j": [[3.4, 0, .7, .5]], "l": [[5.5, 0, .3, .3]], "h": [[6, 0, .1, .1]],
  "n": [[3.2, 0, .3, .7]], "t": [[3, 0, .3, .9]], "d": [[3.2, 0, .3, .9]], "s": [[2.5, 0, .6, 1]], "z": [[2.5, 0, .6, 1]],
  "ʃ": [[3.4, .8, 0, 1]], "ʒ": [[3.4, .8, 0, 1]], "ʧ": [[3.4, .8, 0, 1]], "ʤ": [[3.4, .8, 0, 1]], "θ": [[3.4, 0, .2, .8]], "ð": [[3.4, 0, .2, .8]],
  "f": [[2.1, 0, .1, 1]], "v": [[2.1, 0, .1, 1]], "k": [[4.5, 0, .1, .2]], "ɡ": [[4.5, 0, .1, .2]], "ŋ": [[4, 0, .1, .2]], "ʔ": [[3, 0, .3, .4]],
};
const CLOSED = "mbp", REST = [0, 0, 0, 0];

class Presenter {
  /** L: Maße des Formats; box: der Ausschnitt des Videos, in dem sie sich aufhält. */
  constructor(box) {
    this.box = box;
    this.canvas = el("canvas", "viera");
    this.sounds = [];     // [Laut, Beginn, Ende, betont] in Zeiten des Films
    this.tracks = {};     // je Größe die Schritte [ab wann, wie lange, wohin]
  }

  async load() {
    const [left, top, width, height] = this.box, { canvas } = this, pixel = Math.min(2, window.devicePixelRatio || 1);
    Object.assign(canvas.style, { left: `${left}px`, top: `${top}px`, width: `${width}px`, height: `${height}px` });
    Object.assign(canvas, { width: Math.round(width * pixel), height: Math.round(height * pixel) });
    const gl = this.gl = canvas.getContext("webgl", { premultipliedAlpha: true, preserveDrawingBuffer: true, antialias: false });
    if (!gl) throw new Error("Der Browser kann kein WebGL");
    const program = gl.createProgram();
    for (const [kind, source] of [[gl.VERTEX_SHADER, "attribute vec2 at; void main() { gl_Position = vec4(at, 0., 1.); }"], [gl.FRAGMENT_SHADER, SHADER]]) {
      const shader = gl.createShader(kind);
      gl.shaderSource(shader, source);
      gl.compileShader(shader);
      if (!gl.getShaderParameter(shader, gl.COMPILE_STATUS)) throw new Error(gl.getShaderInfoLog(shader));
      gl.attachShader(program, shader);
    }
    gl.linkProgram(program);
    gl.useProgram(program);
    gl.bindBuffer(gl.ARRAY_BUFFER, gl.createBuffer());
    gl.bufferData(gl.ARRAY_BUFFER, new Float32Array([-1, -1, 3, -1, -1, 3]), gl.STATIC_DRAW);
    gl.enableVertexAttribArray(0);
    gl.bindAttribLocation(program, 0, "at");
    gl.vertexAttribPointer(gl.getAttribLocation(program, "at"), 2, gl.FLOAT, false, 0, 0);
    gl.pixelStorei(gl.UNPACK_PREMULTIPLY_ALPHA_WEBGL, true);
    for (const [unit, name] of ["body", "arm"].entries()) {
      const image = new Image();
      image.src = VIERA[name];
      await image.decode();
      gl.activeTexture(gl.TEXTURE0 + unit);
      gl.bindTexture(gl.TEXTURE_2D, gl.createTexture());
      gl.texImage2D(gl.TEXTURE_2D, 0, gl.RGBA, gl.RGBA, gl.UNSIGNED_BYTE, image);
      for (const [key, value] of [["WRAP_S", "CLAMP_TO_EDGE"], ["WRAP_T", "CLAMP_TO_EDGE"], ["MIN_FILTER", "LINEAR"], ["MAG_FILTER", "LINEAR"]])
        gl.texParameteri(gl.TEXTURE_2D, gl[`TEXTURE_${key}`], gl[value]);
      gl.uniform1i(gl.getUniformLocation(program, name), unit);
    }
    this.set = (name, ...values) => gl[`uniform${values.length}f`](this.places[name] ??= gl.getUniformLocation(program, name), ...values);
    this.places = {};
    this.set("size", canvas.width, canvas.height);
    this.set("origin", left, top);
    this.set("pixel", pixel);
  }

  say(sounds, at) { this.sounds.push(...sounds.map(([sound, start, end, strong]) => [sound, at + start, at + end, strong])); }

  /** Neue Ziele, z. B. act(1000, 400, { arm: 60 }). */
  act(at, duration, goals) {
    for (const [name, goal] of Object.entries(goals)) (this.tracks[name] ??= []).push([at, duration, goal]);
  }

  value(name, time, start = 0) {
    const steps = this.tracks[name];
    if (!steps) return start;
    if (!steps.sorted) { steps.sort((a, b) => a[0] - b[0]); steps.sorted = true; }
    return steps.reduce((now, [at, duration, goal]) => {
      const t = clamp((time - at) / duration, 0, 1);
      return lerp(now, goal, t < .5 ? 4 * t * t * t : 1 - (-2 * t + 2) ** 3 / 2);
    }, start);
  }

  shape(time) {
    const now = this.sounds.find(([, start, end]) => time >= start && time < end);
    if (!now) return REST;
    const [sound, start, end] = now, shape = SHAPES[sound];
    if (!shape) return REST;
    const [from, to = from] = shape, t = smooth((time - start) / (end - start));
    return from.map((value, i) => lerp(value, to[i], t));
  }

  /** Die Lippen sind immer schon unterwegs zum nächsten Laut, darum über gut 100 ms gemittelt. */
  mouth(time) {
    const sum = [0, 0, 0, 0];
    let weight = 0;
    for (let step = -5; step <= 5; step++) {
      const w = Math.exp(-((step / 2.6) ** 2)), shape = this.shape(time + 22 + step * 12);
      weight += w;
      shape.forEach((value, i) => { sum[i] += value * w; });
    }
    const result = sum.map(value => value / weight);
    let press = 0;
    for (const [sound, start, end] of this.sounds) {
      if (!CLOSED.includes(sound) || time < start - 90 || time > end + 90) continue;
      press = Math.max(press, smooth((time - start + 55) / 55) * (1 - smooth((time - end + 25) / 60)));
    }
    result[0] *= 1.12 * (1 - press);
    return { shape: result, press };
  }

  draw(time) {
    const { gl, canvas } = this, y = this.value("y", time), shown = y < 1;
    canvas.style.display = shown ? "" : "none";
    if (!shown) return;
    const { shape, press } = this.mouth(time);
    // Betonte Silben gehen durch den ganzen Kopf.
    let beat = 0, talking = 0;
    for (const [, start, end, strong] of this.sounds) {
      if (time > start - 500 && time < end + 500) talking = Math.max(talking, 1 - clamp(Math.max(start - time, time - end) / 400, 0, 1));
      if (strong) beat += Math.exp(-(((time - start - 50) / 95) ** 2));
    }
    // Blinzeln: alle zwei bis vier Sekunden, dazu wo eine Szene es will.
    let blink = this.value("lids", time);
    for (let i = 0, at = 900; at < time + 300; at += 1900 + 2100 * rnd(i++, 91)) {
      const t = time - at;
      blink = Math.max(blink, t < 0 ? 0 : t < 70 ? t / 70 : t < 110 ? 1 : 1 - (t - 110) / 110);
    }
    const twitch = (seed, pace) => {   // Ohren zucken, wenn es keiner erwartet
      let sum = 0;
      for (let i = 0, at = 400 + 700 * seed; at < time; at += pace + pace * rnd(i++, 92 + seed)) {
        const t = (time - at) / 1000;
        if (t < 1.2) sum += Math.exp(-5 * t) * Math.sin(24 * t);
      }
      return sum;
    };
    const wave = (period, phase = 0) => Math.sin(time / period + phase), rad = Math.PI / 180;
    const arm = this.value("arm", time), ears = this.value("ears", time);
    const x = this.value("x", time), scale = this.value("scale", time), [ax, ay] = [x, this.value("floor", time) + y * 1100];
    this.set("anchor", ax + 4 * wave(1500), ay);
    this.set("zoom", scale);
    this.set("turn", (this.value("lean", time) + .9 * wave(1500) + .35 * wave(830, 2)) * rad);
    this.set("breath", .5 + .5 * wave(620));
    this.set("head", (this.value("head", time) + 1.5 * wave(1130, 1) + .8 * wave(610, 3) * talking - 1.1 * beat) * rad);
    this.set("nod", .8 * wave(900, 2), 3.2 * beat + 1.2 * wave(700));
    this.set("ears", (ears + 2.2 * wave(1010, 1) + 6 * twitch(0, 2600) - 1.5 * beat) * rad, (-ears * .7 + 1.8 * wave(930, 2) + 6 * twitch(1, 3100) + 1.2 * beat) * rad);
    this.set("blink", clamp(blink, 0, 1));
    this.set("brow", this.value("brow", time) + 1.6 * Math.min(1, beat));
    this.set("gaze", this.value("lookX", time) + .5 * wave(2100), this.value("lookY", time));
    this.set("mouth", ...shape);
    this.set("press", press * .8);
    this.set("reach", (arm + 1.6 * wave(1200, 1) + 3 * beat * talking) * rad);
    this.set("elbow", (this.value("elbow", time) + 1.5 * wave(1000, 2)) * rad);
    this.set("wrist", (this.value("wrist", time) + 3 * wave(760) + 4 * beat * talking) * rad);
    this.set("shade", this.value("shade", time));
    gl.viewport(0, 0, canvas.width, canvas.height);
    gl.drawArrays(gl.TRIANGLES, 0, 3);
  }
}

return Presenter;
})();
