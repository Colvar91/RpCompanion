// Kamera, Licht und "Entwicklung" des Films: Die Szene wird mit großem Helligkeitsumfang gezeichnet,
// dann kommen Tiefenunschärfe, Lichtschein, Farbstimmung, Randabdunkelung und Korn dazu.

import * as THREE from "three";
import { FullScreenQuad } from "three/addons/postprocessing/Pass.js";

const VERTEX = `varying vec2 at; void main() { at = uv; gl_Position = vec4(position.xy, 0., 1.); }`;
const pass = (uniforms, fragmentShader) => new FullScreenQuad(new THREE.ShaderMaterial({
  uniforms: Object.fromEntries(Object.entries(uniforms).map(([name, value]) => [name, { value }])),
  vertexShader: VERTEX, fragmentShader, depthTest: false, depthWrite: false }));

export class Stage {
  constructor(canvas, width, height, ratio = 1) {
    this.width = width; this.height = height;
    const renderer = this.renderer = new THREE.WebGLRenderer({ canvas, antialias: false, preserveDrawingBuffer: true });
    renderer.setPixelRatio(1);
    renderer.setSize(Math.round(width * ratio), Math.round(height * ratio), false);
    renderer.shadowMap.enabled = true;
    renderer.shadowMap.type = THREE.PCFShadowMap;
    renderer.localClippingEnabled = true;   // für die geteilte Kulisse
    renderer.toneMapping = THREE.NoToneMapping;
    renderer.outputColorSpace = THREE.LinearSRGBColorSpace;
    renderer.autoClear = true;

    const scene = this.scene = new THREE.Scene();
    scene.background = new THREE.Color("#07060d");
    this.camera = new THREE.PerspectiveCamera(30, width / height, .5, 60);

    // Hauptlicht mit Schatten: eine Lampe links über dem Tisch.
    const key = this.key = new THREE.DirectionalLight("#ffd9a8", 2.6);
    key.position.set(-5.2, 8.6, 6.4);
    key.castShadow = true;
    key.shadow.mapSize.set(2048, 2048);
    Object.assign(key.shadow.camera, { left: -4.4, right: 4.4, top: 4.6, bottom: -4.2, near: 2, far: 22 });
    key.shadow.bias = -.0006;
    key.shadow.normalBias = .012;
    key.shadow.radius = 4;
    this.fill = new THREE.HemisphereLight("#5a62b0", "#3a2018", 1.0);
    this.rim = new THREE.DirectionalLight("#7d8cff", 1.3);
    this.rim.position.set(5, 5, -6);
    this.heart = new THREE.PointLight("#ff9a45", 0, 7, 1.7);     // das Licht der Kulisse
    this.candle = new THREE.PointLight("#ff8a35", 7, 9, 1.8);
    this.magic = new THREE.PointLight("#ffd28a", 0, 9, 1.6);     // Schein des Fensters über dem Buch
    scene.add(key, key.target, this.fill, this.rim, this.heart, this.candle, this.magic);

    const size = (scale, options = {}) => new THREE.WebGLRenderTarget(Math.round(width * ratio * scale), Math.round(height * ratio * scale),
      { type: THREE.HalfFloatType, depthBuffer: false, ...options });
    this.raw = size(1, { depthBuffer: true, samples: 4, depthTexture: new THREE.DepthTexture(1, 1, THREE.UnsignedIntType) });
    this.half = size(.5); this.soft = size(.5); this.print = size(1, { type: THREE.UnsignedByteType });
    this.bloom = [.25, .125, .0625, .03125].map(scale => [size(scale), size(scale)]);

    const depth = `uniform sampler2D depth; uniform float near, far, focus, blur, tilt;
      float away(vec2 p) { float z = texture2D(depth, p).r * 2. - 1.; return 2. * near * far / (far + near - z * (far - near)); }
      float circle(vec2 p) { return clamp(abs(1. / focus - 1. / away(p)) * blur * focus, 0., 1.); }`;
    this.prepare = pass({ picture: null, depth: null, near: 0, far: 0, focus: 10, blur: 2, tilt: 0, texel: new THREE.Vector2() }, `varying vec2 at; uniform sampler2D picture; uniform vec2 texel; ${depth}
      void main() { vec3 c = vec3(0.); for (int i = 0; i < 4; i++) { vec2 o = vec2(float(i & 1) - .5, float(i >> 1) - .5) * texel; c += min(texture2D(picture, at + o).rgb, vec3(14.)); }
        gl_FragColor = vec4(c * .25, circle(at)); }`);
    this.gather = pass({ picture: null, reach: new THREE.Vector2() }, `varying vec2 at; uniform sampler2D picture; uniform vec2 reach;
      void main() { vec4 mid = texture2D(picture, at); vec3 sum = mid.rgb; float total = 1.;
        for (int i = 1; i < 34; i++) { float r = sqrt(float(i) / 33.), a = float(i) * 2.39996; vec4 s = texture2D(picture, at + vec2(cos(a), sin(a)) * r * reach);
          // Scharfes darf nicht in den unscharfen Hintergrund auslaufen.
          float w = smoothstep(r - .25, r + .05, max(s.a, 0.) ) * (.25 + s.a) ; w = mix(w, 1., step(s.a, mid.a) * smoothstep(r - .3, r, s.a)); sum += s.rgb * w; total += w; }
        gl_FragColor = vec4(sum / total, mid.a); }`);
    this.bright = pass({ picture: null, edge: 1. }, `varying vec2 at; uniform sampler2D picture; uniform float edge;
      void main() { vec3 c = texture2D(picture, at).rgb; float l = max(c.r, max(c.g, c.b)); gl_FragColor = vec4(c * smoothstep(edge * .7, edge * 1.9, l), 1.); }`);
    this.smear = pass({ picture: null, way: new THREE.Vector2() }, `varying vec2 at; uniform sampler2D picture; uniform vec2 way;
      void main() { vec3 c = texture2D(picture, at).rgb * .2270270; vec2 a = way * 1.3846153, b = way * 3.2307692;
        c += (texture2D(picture, at + a).rgb + texture2D(picture, at - a).rgb) * .3162162 + (texture2D(picture, at + b).rgb + texture2D(picture, at - b).rgb) * .0702702; gl_FragColor = vec4(c, 1.); }`);
    this.develop = pass({ picture: null, soft: null, depth: null, near: 0, far: 0, focus: 10, blur: 2, tilt: 0, b0: null, b1: null, b2: null, b3: null, glow: .5, exposure: 1, fade: 0, texel: new THREE.Vector2(),
      shade: new THREE.Color("#000"), low: new THREE.Color("#101028"), high: new THREE.Color("#fff1dc"), edge: .55 }, `varying vec2 at;
      uniform sampler2D picture, soft, b0, b1, b2, b3; uniform vec2 texel; uniform float glow, exposure, fade, edge; uniform vec3 shade, low, high; ${depth}
      vec3 film(vec3 x) { x *= .82; return clamp((x * (2.51 * x + .03)) / (x * (2.43 * x + .59) + .14), 0., 1.); }
      void main() {
        vec4 s = texture2D(soft, at);
        // Der Übergang von scharf zu unscharf wird über die Nachbarn gemittelt, sonst bekämen Kanten Treppen.
        float c = (circle(at) * 2. + circle(at + vec2(texel.x, 0.)) + circle(at - vec2(texel.x, 0.)) + circle(at + vec2(0., texel.y)) + circle(at - vec2(0., texel.y))) / 6.; c = max(c, s.a * .6);
        vec3 x = mix(texture2D(picture, at).rgb, s.rgb, smoothstep(.06, .28, c));
        x += glow * (texture2D(b0, at).rgb * .32 + texture2D(b1, at).rgb * .30 + texture2D(b2, at).rgb * .30 + texture2D(b3, at).rgb * .34);
        vec2 m = (at - vec2(.5, .42)) * vec2(1.05, .92); x *= 1. - edge * smoothstep(.18, .78, length(m)) ;
        x = film(x * exposure);
        float l = dot(x, vec3(.2126, .7152, .0722));
        x = mix(vec3(l), x, 1.13);
        x = mix(x, x + low * (1. - l) * (1. - l) * .18, 1.); x *= mix(vec3(1.), high, smoothstep(.2, 1., l));
        x = mix(x, shade, fade);
        x = mix(x * 12.92, 1.055 * pow(max(x, 0.), vec3(1. / 2.4)) - .055, step(.0031308, x));
        gl_FragColor = vec4(x, dot(x, vec3(.299, .587, .114))); }`);
    // Kantenglättung nach der Tonwertkurve (FXAA), danach das Korn.
    this.finish = pass({ picture: null, texel: new THREE.Vector2(), seed: 0 }, `varying vec2 at; uniform sampler2D picture; uniform vec2 texel; uniform float seed;
      float grain(vec2 p) { return fract(sin(dot(p + seed, vec2(12.9898, 78.233))) * 43758.5453); }
      vec4 t(vec2 o) { return texture2D(picture, at + o * texel); }
      void main() {
        vec4 m = t(vec2(0.)); float nw = t(vec2(-1., -1.)).a, ne = t(vec2(1., -1.)).a, sw = t(vec2(-1., 1.)).a, se = t(vec2(1., 1.)).a;
        float low = min(m.a, min(min(nw, ne), min(sw, se))), top = max(m.a, max(max(nw, ne), max(sw, se)));
        vec3 x = m.rgb;
        if (top - low > max(.035, top * .09)) {
          vec2 way = vec2(-((nw + ne) - (sw + se)), (nw + sw) - (ne + se));
          way = clamp(way / (min(abs(way.x), abs(way.y)) + max((nw + ne + sw + se) * .03, .0078)), -8., 8.);
          vec3 a = .5 * (t(way * (1. / 3. - .5)).rgb + t(way * (2. / 3. - .5)).rgb), b = a * .5 + .25 * (t(way * -.5).rgb + t(way * .5).rgb);
          float l = dot(b, vec3(.299, .587, .114)); x = l < low || l > top ? a : b;
        }
        gl_FragColor = vec4(x + (grain(gl_FragCoord.xy) - .5) * .022, 1.); }`);
  }

  /** look: wohin die Kamera blickt; away, turn, rise (Grad): von wo; focus: Abstand der Schärfe (sonst look). */
  aim({ look = [0, 1, 0], away = 12, turn = 0, rise = 24, lens = 30, roll = 0, shift = 0 }) {
    const { camera } = this, a = turn * Math.PI / 180, b = rise * Math.PI / 180;
    camera.position.set(look[0] + away * Math.sin(a) * Math.cos(b), look[1] + away * Math.sin(b), look[2] + away * Math.cos(a) * Math.cos(b));
    camera.up.set(0, 1, 0);
    camera.lookAt(...look);
    camera.rotateZ(roll * Math.PI / 180);
    camera.fov = lens;
    // Die Kulisse sitzt im unteren Teil des Bildes, ohne dass die Kamera nach oben kippt.
    camera.setViewOffset(this.width, this.height, 0, -shift * this.height, this.width, this.height);
    camera.updateProjectionMatrix();
    camera.updateMatrixWorld(true);
    this.distance = away;
  }

  /** Wo ein Punkt der Kulisse im Bild liegt, in Bildpunkten. */
  screen(x, y, z) {
    const p = new THREE.Vector3(x, y, z).project(this.camera);
    return [(p.x + 1) * this.width / 2, (1 - p.y) * this.height / 2];
  }

  /** Der Punkt der Kulisse hinter einer Bildstelle, in der Ebene mit dieser Tiefe z. */
  world(px, py, z) {
    const { camera } = this, p = new THREE.Vector3(px / this.width * 2 - 1, 1 - py / this.height * 2, .5).unproject(camera).sub(camera.position);
    return camera.position.clone().addScaledVector(p, (z - camera.position.z) / p.z).toArray();
  }

  draw({ focus = this.distance, blur = 2.2, glow = .55, exposure = 1, fade = 0, shade = "#000", low = "#14143a", high = "#fff1dc", edge = .55, seed = 0 } = {}) {
    const { renderer, raw, half, soft, camera } = this;
    const into = (quad, target, values) => {
      for (const [name, value] of Object.entries(values)) {
        const uniform = quad.material.uniforms[name];
        if (uniform.value?.isColor) uniform.value.set(value);
        else if (uniform.value?.isVector2) uniform.value.set(...value);
        else uniform.value = value;
      }
      renderer.setRenderTarget(target);
      quad.render(renderer);
    };
    renderer.setRenderTarget(raw);
    renderer.render(this.scene, camera);
    const lens = { depth: raw.depthTexture, near: camera.near, far: camera.far, focus, blur };
    into(this.prepare, half, { picture: raw.texture, texel: [1 / raw.width, 1 / raw.height], ...lens });
    into(this.gather, soft, { picture: half.texture, reach: [.017, .017 * raw.width / raw.height] });
    let from = half.texture;
    this.bloom.forEach(([a, b], i) => {
      if (i) into(this.smear, a, { picture: from, way: [.5 / a.width, .5 / a.height] });
      else into(this.bright, a, { picture: from, edge: 1.05 });
      for (let turn = 0; turn < 2; turn++) {
        into(this.smear, b, { picture: a.texture, way: [(1 + turn) / a.width, 0] });
        into(this.smear, a, { picture: b.texture, way: [0, (1 + turn) / a.height] });
      }
      from = a.texture;
    });
    const [b0, b1, b2, b3] = this.bloom.map(([a]) => a.texture);
    into(this.develop, this.print, { picture: raw.texture, soft: soft.texture, b0, b1, b2, b3, glow, exposure, fade, shade, low, high, edge, texel: [1 / raw.width, 1 / raw.height], ...lens });
    into(this.finish, null, { picture: this.print.texture, texel: [1 / raw.width, 1 / raw.height], seed: seed % 97 });
  }
}
