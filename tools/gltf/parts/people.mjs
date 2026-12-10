import { THREE, M, addPart } from '../geom.mjs';

// People: human heads, faces, hair and beards, and what women wear. The head is the painted portrait's own (PortraitBust.cs:
// `HeadHalf`, `Z`, `Hairline`): the same measures in portrait pixels turned into metres, so a face on the field is the face in
// the book. Men and women have their own heads, features and hair; origin at the head joint, +Z the face.
// Slots set per man in Puppet3D.Heads.cs: 0 eye white, 9 skin, 10 hair, 11 iris, 12 lips / scar, 13 lash and pupil.

const TOP = 17, EYE = 46, CHIN = 76;
const SX = 0.0062, UP = 0.0057, DOWN = 0.0060, EY = 0.020, SZ = 0.0068, Z0 = 0.016;
const G = (dx, dy, sx, sy) => Math.exp(-(dx * dx / (2 * sx * sx) + dy * dy / (2 * sy * sy)));
const lerp = (a, b, t) => a + (b - a) * t, clamp = (x, a, b) => Math.max(a, Math.min(b, x));
const hash = n => { const s = Math.sin(n * 127.1 + 311.7) * 43758.5453; return s - Math.floor(s); };
const rowY = r => EY + (r <= EYE ? (EYE - r) * UP : (EYE - r) * DOWN);

/// The measures of one head: jaw 0 broad, 1 plain, 2 narrow.
function measures(male, jaw = 1) {
  const m = {
    male, jaw, wd: (male ? 20.5 : 18.6) + (jaw === 0 ? 0.8 : jaw === 2 ? -0.8 : 0),
    chinW: (jaw === 0 ? 0.72 : jaw === 1 ? 0.60 : 0.47) - (male ? 0 : 0.10),
    jawE: jaw === 0 ? 2.5 : jaw === 1 ? 1.9 : 1.45, eyeDx: male ? 9.2 : 8.8, mouthW: male ? 7.4 : 6.2,
  };
  m.half = y => {
    if (y <= TOP) return 0; if (y >= CHIN) y = CHIN - 0.02;
    if (y <= EYE) { const t = (EYE - y) / (EYE - TOP); return m.wd * Math.pow(1 - Math.pow(t, 2.4), 1 / 2.4); }
    const s = (y - EYE) / (CHIN - EYE);
    return m.wd * lerp(1, m.chinW, Math.pow(s, m.jawE)) * Math.sqrt(1 - Math.pow(s, 8) * 0.8);
  };
  m.z = (x, y) => {
    const h = m.half(y), a = Math.abs(x); if (h < 0.5) return 0;
    const u = Math.min(1, a / h), vv = (y - 45) / 38;
    let z = 17 * Math.sqrt(Math.max(0, 1 - Math.pow(u, 2.2))) * Math.sqrt(Math.max(0.05, 1 - vv * vv));
    const in1 = 1 - Math.pow(u, 6);
    let f = (male ? 2.2 : 0.9) * G(a - m.eyeDx, y - (EYE - 6), 6.5, 2.2);
    f -= 2.4 * G(a - m.eyeDx, y - EYE - 0.5, 5.5, 3.2);
    f += 1.6 * G(a - 13, y - (EYE + 7), 6, 4.5);
    f -= (0.6 + (jaw === 2 ? 0.5 : 0)) * G(a - 12, y - 63, 4, 5);
    f += 1.3 * G(x, y - 64, 9, 5);
    f += (male ? 1.8 : 1.1) * G(x, y - (CHIN - 5), 5.5, 3.2);
    return z + f * in1;
  };
  return m;
}
/// How far the skull runs back of the ears at a row.
function backOf(r) {
  const y = rowY(r);
  if (r <= EYE + 4) return 0.150 * Math.pow(Math.max(0, 1 - Math.pow(clamp((y - 0.03) / 0.156, -1, 1), 2)), 0.5);
  return lerp(0.150, 0.005, Math.pow((r - EYE - 4) / (CHIN - EYE - 4), 1.5));
}
/// A point of the head: row, and the angle round it (0 = its +X ear, PI/2 the nose, PI the other ear), swollen by `out` metres.
function at(m, r, t, out = 0) {
  const c = Math.cos(t), s = Math.sin(t), h = m.half(r);
  const x = h * c * SX, y = rowY(r);
  const z = s >= 0 ? Z0 + m.z(h * c, r) * SZ : Z0 + s * backOf(r);
  if (!out) return [x, y, z];
  const n = [x, r < EYE ? (y - 0.02) * 0.9 : 0, z - Z0 * 0.5], l = Math.hypot(...n) || 1;
  return [x + n[0] / l * out, y + n[1] / l * out, z + n[2] / l * out];
}
const onFace = (m, px, r, out = 0.003) => [px * SX, rowY(r), Z0 + m.z(px, r) * SZ + out];

/// Triangles collected with a grey shade a corner; `smooth` keeps shared normals (soft skin), else each face is its own plane.
class Geo {
  constructor() { this.p = []; this.c = []; this.i = []; }
  v(p, s = 1) { this.p.push(...p); const k = clamp(s, 0.05, 1); this.c.push(k, k, k); return this.p.length / 3 - 1; }
  tri(a, b, c) { this.i.push(a, b, c); }
  quad(a, b, c, d) { this.i.push(a, b, c, a, c, d); }
  grid(rows, { closed = false, away = null } = {}) {
    const idx = rows.map(r => r.map(([p, s]) => this.v(p, s)));
    for (let i = 0; i + 1 < idx.length; i++) {
      const n = idx[i].length;
      for (let j = 0; j < n - (closed ? 0 : 1); j++) {
        const k = (j + 1) % n;
        this.face([idx[i][j], idx[i][k], idx[i + 1][k]], away); this.face([idx[i][j], idx[i + 1][k], idx[i + 1][j]], away);
      }
    }
    return this;
  }
  at(i) { return new THREE.Vector3(...this.p.slice(i * 3, i * 3 + 3)); }
  /// Wound to look away from `o` ([x,y,z], or null for +Z).
  face([a, b, c], o) {
    const A = this.at(a), B = this.at(b), C = this.at(c), n = B.clone().sub(A).cross(C.clone().sub(A));
    if (n.lengthSq() < 1e-13) return;
    const to = o ? A.clone().add(B).add(C).divideScalar(3).sub(new THREE.Vector3(...o)) : new THREE.Vector3(0, 0, 1);
    n.dot(to) < 0 ? this.tri(a, c, b) : this.tri(a, b, c);
  }
  geo(smooth) {
    const g = new THREE.BufferGeometry();
    g.setAttribute('position', new THREE.Float32BufferAttribute(this.p, 3));
    g.setAttribute('color', new THREE.Float32BufferAttribute(this.c, 3));
    g.setIndex(this.i);
    if (smooth) { g.computeVertexNormals(); const o = g.toNonIndexed(); return o; }
    const o = g.toNonIndexed(); o.computeVertexNormals(); return o;
  }
}
/// Turns a head's normals toward those of a plain egg. Lit by its own planes a face breaks into patches a pixel wide
/// (a speckled cheek, a mouth half in shade); lit nearly as one round thing it reads as a face.
function round(g, soft) {
  if (!soft) return g;
  const p = g.attributes.position, n = g.attributes.normal, a = new THREE.Vector3(), b = new THREE.Vector3();
  for (let i = 0; i < p.count; i++) {
    b.set(p.getX(i) / 0.016, (p.getY(i) - 0.03) / 0.034, p.getZ(i) / 0.018).normalize();
    a.set(n.getX(i), n.getY(i), n.getZ(i)).lerp(b, soft).normalize();
    n.setXYZ(i, a.x, a.y, a.z);
  }
  return g;
}
/// A part made of (Geo, material, smooth) pieces.
function part(root, name, build) {
  addPart(root, name, (mesh) => build((geo, mat, smooth = false, soft = 0) => { if (geo.i.length) mesh(round(geo.geo(smooth || soft > 0), soft), mat); }), { smooth: true });
}
/// A tapering lock or braid along points, an oval cross-section.
function lock(g, pts, { n = 5, shade = 1, tip = true } = {}) {
  const rings = pts.map(([x, y, z, rx, rz]) => Array.from({ length: n }, (_, k) => {
    const a = k / n * Math.PI * 2 + 0.3; return [[x + Math.cos(a) * rx, y, z + Math.sin(a) * rz], shade * (0.92 + 0.08 * Math.sin(a))];
  }));
  for (let i = 0; i + 1 < rings.length; i++) {
    const mid = [(pts[i][0] + pts[i + 1][0]) / 2, (pts[i][1] + pts[i + 1][1]) / 2, (pts[i][2] + pts[i + 1][2]) / 2];
    new Geo(); g.grid([rings[i], rings[i + 1]], { closed: true, away: mid });
  }
  if (tip) {
    const last = pts.at(-1), c = g.v([last[0], last[1], last[2]], shade * 0.8), r = rings.at(-1).map(([p, s]) => g.v(p, s * 0.85));
    for (let k = 0; k < n; k++) g.face([r[k], r[(k + 1) % n], c], [last[0], last[1] + 1, last[2]]);
  }
}

function head(put, m) {
  const g = new Geo(), male = m.male;
  const us = [0, 0.16, 0.34, 0.55, 0.76, 0.92], ts = [];
  for (const u of us) ts.push(Math.acos(u));                          // the nose out to the +X ear
  const ring = [0, ...ts.slice(1).reverse(), Math.PI / 2, ...ts.slice(1).map(t => Math.PI - t), Math.PI, ...[1, 2, 3, 4, 5].map(k => Math.PI + k * Math.PI / 6)];
  const rows = [17.15, 19.5, 24, 31, 38, 42, 46.5, 51, 56, 60.5, 65, 69.5, 73, 75.4];
  g.grid(rows.map(r => ring.map(t => {
    const p = at(m, r, t), x = p[0] / SX, a = Math.abs(x), face = Math.sin(t) > 0;
    let s = 1.0;
    if (face) {
      s -= (male ? 0.13 : 0.06) * G(a - m.eyeDx, r - (EYE - 2), 6, 3);
      s -= 0.14 * G(x, r - 58.5, 4, 1.6) + 0.12 * G(x, r - 69, 4, 1.5);
      s -= (male ? 0.09 : 0.04) * G(a - 14, r - 63, 4, 5);
    } else s -= 0.08;
    s -= 0.16 * clamp((r - 71) / 5, 0, 1);
    return [p, male ? s : lerp(s, 1, 0.25)];
  })), { closed: true, away: [0, 0.02, 0] });
  // Under the chin, back to the throat.
  const last = ring.map(t => g.v(at(m, 75.4, t), 0.72)), th = g.v([0, rowY(CHIN) + 0.020, 0.028], 0.62);
  for (let k = 0; k < ring.length; k++) g.face([last[k], last[(k + 1) % ring.length], th], [0, 0.02, 0.03]);
  put(g, M.skin, true, 0.7);
  // Neck: a man's thick, a woman's slender, leaning a little forward.
  const nk = new Geo(), nr = male ? (m.jaw === 0 ? 0.074 : 0.069) : 0.052;
  nk.grid([[-0.085, 1, 0.66, 0], [-0.17, 1, 0.74, -0.006], [-0.235, 1.02, 0.90, -0.014], [-0.325, male ? 1.5 : 1.75, 0.94, -0.02]].map(([y, k, s, z]) =>
    Array.from({ length: 8 }, (_, j) => { const a = (j + 0.5) / 8 * Math.PI * 2; return [[Math.cos(a) * nr * k, y, z + Math.sin(a) * nr * (k > 1.2 ? 1.1 : 1.02)], s]; })), { closed: true, away: [0, -0.2, -0.008] });
  put(nk, M.skin, true);
  // Ears.
  for (const k of [-1, 1]) {
    const e = new Geo(), hx = m.half(EYE + 4) * SX;
    const o = [[0, 5, 0.006], [0.012, -2, 0.004], [0.004, -7, -0.012], [-0.004, 4, -0.022]].map(([dx, dr, dz]) => e.v([k * (hx + dx), rowY(EYE + 4) - dr * -0.0048, Z0 - 0.004 + dz], 0.88));
    const c = e.v([k * (hx + 0.016), rowY(EYE + 3) + 0.004, Z0 - 0.008], 0.98);
    const ed = [[0.002, 0.026, -0.004], [0.013, 0.030, -0.016], [0.013, 0.004, -0.026], [0.004, -0.026, -0.010], [-0.002, -0.022, 0.006]].map(([dx, dy, dz]) => e.v([k * (hx + dx), rowY(EYE + 4) + dy, Z0 + dz], 0.86));
    e.i.length = 0;
    for (let j = 0; j < 5; j++) e.face([ed[j], ed[(j + 1) % 5], c], [0, 0.0, 0]);
    put(e, M.skin, false);
  }
  eyes(put, m); mouth(put, m);
}

function eyes(put, m) {
  const white = new Geo(), iris = new Geo(), dark = new Geo(), male = m.male;
  for (const k of [-1, 1]) {
    const P = (j, r, o) => onFace(m, k * (m.eyeDx + j), r, o);
    const strip = (g, cols, o, s) => g.grid([cols.map(([j, a]) => [P(j, a, o), s]), cols.map(([j, , b]) => [P(j, b, o), s])]);
    // An almond under a heavy lid: the lid cuts the iris and the iris meets the lower lid, so no white shows above or
    // below it. The iris is drawn dark and the pupil broad: on the field an eye is only six or seven pixels across.
    const top = male ? 44.6 : 44.2, th = male ? 1.5 : 1.6;
    strip(white, [[-4.3, 46.6, 47.3], [-2.2, top + 0.5, 48.1], [0.2, top, 48.5], [2.5, top + 0.4, 48.3], [4.4, 46.1, 47.2]], 0.0055, 0.92);
    strip(iris, [[-2.1, top + 0.1, 48.2], [2.1, top + 0.1, 48.4]], 0.0082, 1);
    strip(dark, [[-1.1, top, 47.3], [1.1, top, 47.3]], 0.0104, 0.45);
    strip(dark, [[-4.6, 46.4 - th * 0.5, 46.8], [-2.3, top + 0.5 - th, top + 0.8], [0.2, top - th, top + 0.4], [2.6, top + 0.4 - th, top + 0.8], [male ? 4.7 : 5.6, 46.0 - th * 0.7, 46.5]], 0.0112, male ? 0.85 : 0.70);
  }
  put(white, M.neutral, true, 1); put(iris, M.coat, true, 1); put(dark, M.dark, true, 1);
}

/// Eyelids laid over the open eyes for a blink: `shut` 1 closed, 0.5 half way down. The lid is skin, its edge the lash line.
function lids(put, m, shut) {
  const skin = new Geo(), dark = new Geo(), top = m.male ? 44.6 : 44.2, th = m.male ? 1.5 : 1.6;
  const cols = [[-4.8, 46.2 - th * 0.5, 47.3], [-2.3, top + 0.4 - th, 48.3], [0.2, top - 0.1 - th, 48.8], [2.6, top + 0.3 - th, 48.6], [m.male ? 4.9 : 5.7, 45.8 - th * 0.7, 47.3]].map(([j, a, b]) => [j, a, lerp(Math.max(a + 0.6, top), b, shut)]);
  for (const k of [-1, 1]) {
    const row = (f, o, s) => cols.map(([j, a, b]) => [onFace(m, k * (m.eyeDx + j), f(a, b), o), s]);
    skin.grid([row(a => a, 0.0122, 0.90), row((a, b) => (a + b) / 2, 0.0138, 0.94), row((a, b) => b, 0.0128, 0.86)]);
    dark.grid([row((a, b) => b - (m.male ? 1.6 : 1.8), 0.0148, m.male ? 0.85 : 0.70), row((a, b) => b, 0.0146, m.male ? 0.85 : 0.70)]);
  }
  put(skin, M.skin, true, 1); put(dark, M.dark, true, 1);
}

function mouth(put, m) {
  const g = new Geo(), w = m.mouthW, full = m.male ? 0.8 : 1.0;
  const strip = (cols, o, s) => g.grid([cols.map(([j, a]) => [onFace(m, j, a, o), s]), cols.map(([j, , b]) => [onFace(m, j, b, o), s])]);
  strip([[-w * 0.8, 63.6, 64.1], [-w * 0.3, 64 - 1.7 * full, 64.1], [0, 64 - 1.25 * full, 64.1], [w * 0.3, 64 - 1.7 * full, 64.1], [w * 0.8, 63.6, 64.1]], 0.0060, 0.86);
  strip([[-w * 0.75, 64, 64.4], [-w * 0.35, 64, 64.6 + 1.5 * full], [w * 0.35, 64, 64.6 + 1.5 * full], [w * 0.75, 64, 64.4]], 0.0064, 1);
  strip([[-w, 63.6, 64.3], [0, 63.5, 64.6], [w, 63.6, 64.3]], 0.0080, 0.58);
  put(g, M.coatDark, true, 1);
}

/// Nose: 0 short, 1 straight, 2 long. A bridge and a tip with wings; the underside is in its own shadow.
function nose(put, m, kind) {
  const g = new Geo(), tip = EYE + 9.5 + kind * 2.2, male = m.male, hi = male ? 1 : 0.82, wing = (male ? 4.6 : 3.7) + (kind === 0 ? 0.3 : 0);
  const R = (r, w, z, s) => [[-w, 0.96], [-w * 0.34, 1], [w * 0.34, 1], [w, 0.96]].map(([x, k], i) => {
    const p = onFace(m, x, r, i === 0 || i === 3 ? -0.002 : z * hi); return [p, s * (i === 3 ? 0.88 : i === 0 ? 0.92 : 1)];
  });
  const rows = [R(40.5, 2.0, 0.003, 0.97), R(46, 2.2, 0.013, 0.98), R(tip - 4.5, 2.8, 0.024, 1), R(tip - 1, wing, 0.031 + kind * 0.003, 1), R(tip + 0.9, wing * 0.96, 0.027 + kind * 0.002, 0.80)];
  g.grid(rows);
  const a = rows.at(-1).map(([p]) => g.v(p, 0.64)), c = g.v(onFace(m, 0, tip + 2.4, 0.003), 0.68);
  for (let k = 0; k < 3; k++) g.face([a[k], a[k + 1], c], [0, rowY(tip - 6), Z0 + 0.12]);
  put(g, M.skin, true, 0.55);
}

function brows(put, m, kind) {
  const g = new Geo(), male = m.male, th = (kind === 0 ? 2.2 : kind === 1 ? 2.8 : 3.6) * (male ? 1 : 0.7);
  for (const k of [-1, 1]) {
    const cols = [[-5.2, 0.2, 0.8], [-2, -0.9, 1], [2.4, -1.3, 1], [6.2, 0.8, kind === 2 ? 0.75 : 0.4]];
    const P = (j, r, o) => onFace(m, k * (m.eyeDx + j), r, o);
    const by = EYE - (male ? 5.8 : 6.2);
    g.grid([cols.map(([j, d, t]) => [P(j, by + d - th * t, 0.004), 0.62]), cols.map(([j, d, t]) => [P(j, by + d - th * t * 0.4, 0.009), 0.60]), cols.map(([j, d]) => [P(j, by + d, 0.004), 0.50])]);
  }
  put(g, M.hair, true, 0.8);
}

/// Where hair stops on the brow, in portrait rows, `dx` pixels from the middle (PortraitBust.Hairline).
function hairline(cut, male, dx, wd) {
  const a = Math.abs(dx);
  let hl = cut === 'long' ? TOP + 8.5 + a * 0.45 : cut === 'tied' ? TOP + 7.5 + a * a * 0.012 : cut === 'cropped' ? TOP + 9 - Math.max(0, 2 - a) : cut === 'mane' ? TOP + 7 + a * a * 0.016 : TOP + 11.5 - (dx + 8) * 0.16;
  if (a > wd - 6.5) hl += (a - (wd - 6.5)) * 3.6;
  return hl;
}

/// The mass of hair over the skull: strand by strand from crown to hairline, ears and nape.
function cap(put, m, cut, vol, side, nape, seed = 1) {
  const g = new Geo(), N = 22, ks = [0.004, 0.02, 0.08, 0.2, 0.42, 0.7, 1];
  const strands = Array.from({ length: N }, (_, j) => 0.84 + 0.16 * hash(seed * 17 + j * 3.1));
  const edge = t => {
    const c = Math.cos(t), s = Math.sin(t);
    if (s > 0.02 && Math.abs(c) < 0.97) return Math.min(side, hairline(cut, m.male, m.wd * c, m.wd));
    if (s >= -0.02) return side;
    return lerp(side, nape, clamp(-s * 1.5, 0, 1));
  };
  for (let j = 0; j < N; j++) {
    const cols = [j, j + 1].map(q => {
      const t = q / N * Math.PI * 2, e = edge(t), w = cut === 'short' ? 1 + 0.28 * (hash(seed + (q % N) * 7.7) - 0.5) : cut === 'long' ? 1 + 0.16 * (hash(seed + (q % N) * 5.3) - 0.5) : 1;
      const front = Math.sin(t) > 0.3 ? 1 : 0, lift = cut === 'short' && front ? 0.015 : 0;
      const out = ks.map((k, i) => { const r = lerp(TOP, e, k); return [at(m, Math.max(TOP + 0.04, r), t, (vol * w + lift * k) * (i === ks.length - 1 && cut !== 'cropped' ? 0.86 : 1)), strands[j] * (0.86 + 0.14 * (1 - k)) + (i === 3 || i === 2 ? 0.06 : 0)]; });
      out.push([at(m, e - 0.4, t, 0.0015), 0.72]);
      return out;
    });
    g.grid(cols, { away: [0, 0.0, -0.005] });
  }
  put(g, M.hair);
}

/// Long hair: locks before the shoulders and a mane down the back (`under` a helm: no crown).
function longHair(put, m, endY, topY = 0.06) {
  const g = new Geo(), w = m.wd * SX, male = m.male;
  for (const k of [-1, 1]) {
    const L = (x, z, end, ez, rx, rz, s, ex = x) => lock(g, [[k * x, topY, z - 0.02, rx * 0.6, rz * 0.7], [k * (x + 0.010), topY - 0.075, z, rx, rz], [k * (x + 0.012), lerp(topY, endY, 0.6), lerp(z, ez, 0.45), rx, rz], [k * ex, end + 0.05, ez, rx * 0.92, rz * 0.9], [k * ex, end, ez - 0.004, rx * 0.45, rz * 0.5]], { shade: s });
    L(w + 0.008, 0.052, endY + 0.012 * (k > 0 ? 1 : 0), male ? 0.085 : 0.165, 0.017, 0.024, 0.98, w + 0.004);
    L(w + 0.012, 0.018, endY + 0.028, male ? 0.05 : 0.12, 0.024, 0.032, 0.86, w + 0.008);
    L(w + 0.010, -0.030, endY + 0.05, -0.05, 0.026, 0.036, 0.94, w + 0.004);
  }
  const N = 8;
  for (let j = 0; j < N; j++) {
    const col = q => { const t = Math.PI + (q + 0.0) / N * Math.PI, c = Math.cos(t), s = Math.sin(t), e = endY - 0.015 * hash(j * 3 + 1) + 0.02 * Math.abs(c);
      return [[topY + 0.03, 1.0, 0.148], [topY - 0.09, 1.06, 0.160], [lerp(topY, endY, 0.62), 1.04, 0.158], [e, 0.90, 0.150]].map(([y, kx, d], i) => [[c * (w + 0.014) * kx, y, Z0 - 0.01 + s * d], (0.80 + 0.16 * hash(j * 5.1)) * (1 - i * 0.05)]); };
    g.grid([col(j), col(j + 1)], { away: [0, -0.1, 0] });
  }
  put(g, M.hair);
}

/// The war mane: thick locks swept back off the temples and crown, down past the shoulders (`under` a helm: the ends only).
function mane(put, m, under) {
  const g = new Geo(), N = 7, male = m.male;
  for (let j = 0; j < N; j++) {
    const t = Math.PI - 0.15 + j / (N - 1) * (Math.PI + 0.3), c = Math.cos(t), s = Math.sin(t);
    const [x, y, z] = at(m, under ? EYE - 4 : 26, t, 0.012), end = (male ? -0.235 : -0.30) - 0.05 * hash(j * 3.7 + 2), rr = 0.044 + 0.012 * hash(j * 1.9);
    lock(g, [[x, y, z, rr * 0.6, rr * 0.6],
      [x + c * 0.080, y - (under ? 0.05 : 0.025), z + s * 0.05 - 0.02, rr, rr],
      [x * 1.15 + c * 0.095, lerp(y, end, 0.55), z + s * 0.045 - 0.05, rr, rr],
      [x * 1.3 + c * 0.11, end, z + s * 0.03 - 0.07, rr * 0.3, rr * 0.3]], { shade: 0.82 + 0.18 * hash(j * 5.3) });
  }
  put(g, M.hair);
}

/// A braid along a path: plaited beads narrowing to a tie of brass and a short tuft.
function braid(g, ring, from, to, r, n = 6) {
  for (let i = 0; i < n; i++) {
    const f = i / (n - 1), step = Math.hypot(to[0] - from[0], to[1] - from[1], to[2] - from[2]) / (n - 1), rr = r * (1 - f * 0.3);
    ball(g, [lerp(from[0], to[0], f) + (i % 2 ? 0.004 : -0.004), lerp(from[1], to[1], f), lerp(from[2], to[2], Math.sqrt(f))], [rr, step * 0.75, rr], 6, 3, i % 2 ? 0.80 : 1);
  }
  ball(ring, [to[0], to[1] - r * 0.9, to[2]], [r * 0.85, r * 0.5, r * 0.85], 6, 2, 1);
  lock(g, [[to[0], to[1] - r * 1.2, to[2], r * 0.55, r * 0.55], [to[0], to[1] - r * 3, to[2], r * 0.75, r * 0.6]], { shade: 0.9 });
}

/// Long hair with a plait before each shoulder.
function braids(put, m, topY, under) {
  const male = m.male, end = male ? -0.17 : -0.24, g = new Geo(), t = new Geo(), w = m.wd * SX, N = 8;
  for (let j = 0; j < N; j++) {
    const col = q => { const a = Math.PI + q / N * Math.PI, c = Math.cos(a), s = Math.sin(a);
      return [[topY + 0.03, 1.0, 0.148], [topY - 0.09, 1.08, 0.168], [end - 0.015 * hash(q * 3 + 1), 0.92, 0.160]].map(([y, kx, d], i) => [[c * (w + 0.016) * kx, y, Z0 - 0.01 + s * d], (0.82 + 0.16 * hash(j * 5.1)) * (1 - i * 0.05)]); };
    g.grid([col(j), col(j + 1)], { away: [0, -0.1, 0] });
  }
  for (const k of [-1, 1]) braid(g, t, [k * (w + 0.014), under ? -0.03 : 0.035, 0.035], [k * (male ? 0.115 : 0.10), male ? -0.30 : -0.34, male ? 0.175 : 0.165], 0.027, 7);
  put(g, M.hair); put(t, M.brass);
}

/// The braided beard: the full beard with two plaits off the chin.
function braidedBeard(put) {
  beard(put, 1);
  const m = measures(true, 0), g = new Geo(), t = new Geo(), ch = onFace(m, 0, 74, 0);
  for (const k of [-1, 1]) braid(g, t, [k * 0.032, ch[1] - 0.035, ch[2] + 0.004], [k * 0.052, ch[1] - 0.125, ch[2] + 0.065], 0.034, 4);
  put(g, M.hair); put(t, M.brass);
}

function ball(g, c, r, n, rows, shade) {
  const R = []; for (let i = 0; i <= rows; i++) { const a = i / rows * Math.PI; R.push(Array.from({ length: n }, (_, j) => { const b = j / n * Math.PI * 2; return [[c[0] + Math.sin(a) * Math.cos(b) * r[0], c[1] + Math.cos(a) * r[1], c[2] + Math.sin(a) * Math.sin(b) * r[2]], shade * (0.84 + 0.16 * hash(j * 2.3 + i))]; })); }
  g.grid(R, { closed: true, away: c });
}

/// Hair tied up: a man's topknot in its cord; a woman's coil and the braid over her shoulder.
function tied(put, m) {
  cap(put, m, 'tied', m.male ? 0.013 : 0.016, EYE - 1, 63, 5);
  const g = new Geo(), t = new Geo(), w = m.wd * SX;
  if (m.male) {
    t.grid([[0.182, 0.032], [0.200, 0.030]].map(([y, r]) => Array.from({ length: 8 }, (_, j) => [[Math.cos(j / 8 * 6.2832) * r, y, -0.035 + Math.sin(j / 8 * 6.2832) * r], 0.95])), { closed: true, away: [0, 0.19, -0.035] });
    ball(g, [0, 0.215, -0.040], [0.036, 0.028, 0.036], 8, 4, 1);
  } else {
    ball(g, [0, 0.208, -0.045], [0.052, 0.036, 0.050], 9, 4, 1);
    const x = -(w + 0.006), k = -1; // over her right shoulder, as painted
    for (let i = 0; i < 8; i++) { const f = i / 7, y = -0.025 - i * 0.040, z = lerp(0.018, 0.165, clamp(f * 1.35, 0, 1)), rr = 0.0235 - f * 0.005; ball(g, [k * (x - 0.012 * f + (i % 2 ? 0.004 : -0.004)), y, z], [rr, 0.026, rr], 6, 3, i % 2 ? 0.86 : 1); }
    ball(t, [k * (x - 0.012), -0.335, 0.164], [0.018, 0.013, 0.018], 6, 2, 1);
  }
  put(g, M.hair); put(t, M.trim);
}

/// Bald: a fringe round the ears and nape.
function fringe(put, m) {
  const g = new Geo(), N = 14;
  for (let j = 0; j < N; j++) {
    const col = q => { const t = lerp(Math.PI - 0.42, Math.PI * 2 + 0.42, q / N), mid = Math.sin((q / N) * Math.PI), e = lerp(EYE, 61, clamp(mid * 1.5, 0, 1));
      return [[EYE - 11 + mid * 2, 0.004], [EYE - 8, 0.018], [EYE - 1, 0.019], [e, 0.015], [e + 0.8, 0.002]].map(([r, o]) => [at(m, r, t, o), 0.78 + 0.2 * hash(j * 4.7)]); };
    g.grid([col(j), col(j + 1)], { away: [0, 0, 0] });
  }
  put(g, M.hair);
}

/// Beard: 1 full, 2 a moustache, 3 a moustache and a forked chin beard.
function beard(put, kind) {
  const m = measures(true, 0), g = new Geo(), tip = EYE + 11;
  const tash = [[-8.4, 64.5, 67], [-6.4, 61.6, 65.6], [-2.8, 60.2, 63.2], [0, 60.8, 62.6], [2.8, 60.2, 63.2], [6.4, 61.6, 65.6], [8.4, 64.5, 67]];
  g.grid([tash.map(([x, a]) => [onFace(m, x, a, 0.004), 0.90]), tash.map(([x, a, b], i) => [onFace(m, x, (a + b) / 2, 0.016), 0.98 - (i % 2) * 0.1]), tash.map(([x, , b]) => [onFace(m, x, b, 0.005), 0.74])]);
  if (kind === 1) {
    const N = 16;
    for (let j = 0; j < N; j++) {
      const col = q => {
        const t = lerp(-0.12, Math.PI + 0.12, q / N), c = Math.cos(t), a = Math.abs(c);
        // The cheek line climbs to the ears and passes under the lip.
        const top = a > 0.93 ? EYE + 3 : lerp(68.0, EYE + 9, Math.pow(a / 0.93, 1.6));
        const hang = 0.072 * Math.pow(1 - a, 0.6), jag = 0.010 * (hash(q * 9.3) - 0.5);
        const s = 0.80 + 0.18 * hash(j * 6.1 + 2);
        const P = (r, o, k) => [at(m, r, t, o), s * k];
        const rows = [P(top - 0.3, 0.001, 0.95), P(top + 1.2, 0.010, 1), P(lerp(top, 75, 0.5), 0.016, 1), P(73.5, 0.018, 0.95)];
        const b = at(m, 75.2, t, 0.012); rows.push([[b[0] * 0.92, b[1] - hang * 0.55, b[2] * 0.97], s * 0.88]);
        rows.push([[b[0] * 0.55, b[1] - hang - jag, b[2] * 0.86], s * 0.72]); rows.push([[b[0] * 0.2, b[1] - hang * 0.5, b[2] * 0.4], 0.5]);
        return rows;
      };
      g.grid([col(j), col(j + 1)], { away: [0, 0.0, 0.0] });
    }
  }
  if (kind === 3) {
    const ch = onFace(m, 0, 71.5, 0);
    ball(g, [0, ch[1] - 0.004, ch[2] - 0.014], [0.046, 0.028, 0.026], 8, 4, 0.96);
    for (const k of [-1, 1]) lock(g, [[k * 0.020, ch[1] - 0.012, ch[2] - 0.016, 0.026, 0.022], [k * 0.026, ch[1] - 0.05, ch[2] - 0.012, 0.020, 0.018], [k * 0.032, ch[1] - 0.092, ch[2] - 0.016, 0.007, 0.007]], { shade: 0.92 });
  }
  put(g, M.hair);
}

function scar(put, kind) {
  const m = measures(true, 1), g = new Geo();
  const run = (pts, w, along) => g.grid([pts.map(([x, r]) => [onFace(m, x - (along ? 0 : w), r - (along ? w : 0), 0.0105), 1]), pts.map(([x, r]) => [onFace(m, x + (along ? 0 : w), r + (along ? w : 0), 0.0105), 1])]);
  if (kind === 1) { run([[13.2, 33], [11.8, 38], [10.8, 43]], 0.8, false); run([[9.4, 49], [8.2, 55]], 0.8, false); }
  else run([[-17, 52], [-13, 54.8], [-9, 57.5]], 0.8, true);
  put(g, M.coatDark);
}

/// A ruler's circlet: a gold band with points and stones, over any hair.
function crown(put, m) {
  const g = new Geo(), st = new Geo(), N = 28;
  const P = (j, r, o) => at(m, r, j / N * Math.PI * 2, o);
  for (let j = 0; j < N; j++) {
    const sp = q => (q % 4 === 3 ? 7 : q % 2 === 0 ? 3.2 : 1.4);
    const col = q => { const s = Math.sin(q / N * 6.2832), b = 28 - s * 1.2; return [[P(q, b, 0.033), 0.82], [P(q, b - 4.4, 0.036), 1], [(p => [p[0] * 1.04, p[1] + sp(q) * UP, p[2] * 1.04])(P(q, b - 4.4, 0.036)), 1]]; };
    g.grid([col(j), col(j + 1)], { away: [0, 0.1, 0] });
  }
  for (const j of [7, 4, 10]) { const t = j / N * Math.PI * 2, b = 28 - Math.sin(t) * 1.2; ball(st, at(m, b - 2.2, t, 0.038), [0.009, 0.010, 0.006], 5, 2, 1); }
  put(g, M.brass); put(st, M.trim);
}

// ---------- what women wear (body space: EmitLocal scales x .84, y .96, z .88) ----------

/// The fitted bodice of a gown: scooped neck with a hem of trim, laced panel down the front.
function gownChest(put) {
  const N = 20, rings = [[0.790, 0.228, 0.168, 0.004], [0.865, 0.196, 0.146, 0.004], [0.935, 0.176, 0.132, 0.006], [1.02, 0.188, 0.138, 0.008], [1.085, 0.204, 0.142, 0.010], [1.15, 0.212, 0.142, 0.008], [1.22, 0.216, 0.132, 0.000], [1.29, 0.220, 0.118, -0.008], [1.335, 0.196, 0.104, -0.014], [1.375, 0.140, 0.084, -0.018]];
  const bust = (x, y, z) => z > 0 ? 0.052 * (G(Math.abs(x) - 0.082, y - 1.125, 0.054, 0.052)) : 0;
  const pt = (i, t, o = 0) => { const [y, rx, rz, oz] = rings[i], x = Math.cos(t) * (rx + o), z0 = Math.sin(t) * (rz + o) + oz; return [x, y, z0 + bust(x, y, z0)]; };
  // Skin under it, shoulders and collarbones.
  const skin = new Geo();
  skin.grid([6, 7, 8, 9].map(i => Array.from({ length: N }, (_, j) => [pt(i, j / N * 6.2832, -0.006), 0.95])), { closed: true, away: [0, 1.2, 0] });
  const top = Array.from({ length: N }, (_, j) => skin.v(pt(9, j / N * 6.2832, -0.006), 0.95)), tc = skin.v([0, 1.39, -0.018], 0.86);
  for (let j = 0; j < N; j++) skin.face([top[j], top[(j + 1) % N], tc], [0, 1.2, -0.02]);
  put(skin, M.skin, true);
  const cloth = new Geo(), dark = new Geo(), trim = new Geo();
  const edge = t => { const s = Math.sin(t), c = Math.abs(Math.cos(t)); return s > 0 ? 1.225 + 0.105 * Math.pow(c, 3) : 1.345 - 0.02 * c; };
  const level = (y, t, o = 0) => { let i = 0; while (i < rings.length - 2 && rings[i + 1][0] < y) i++; const k = clamp((y - rings[i][0]) / (rings[i + 1][0] - rings[i][0]), 0, 1), a = pt(i, t, o), b = pt(i + 1, t, o); return [lerp(a[0], b[0], k), lerp(a[1], b[1], k), lerp(a[2], b[2], k)]; };
  for (let j = 0; j < N; j++) {
    const t0 = j / N * 6.2832, t1 = (j + 1) / N * 6.2832, panel = j === 4 || j === 5, g = panel ? dark : cloth;
    const ys = [0.79, 0.865, 0.935, 1.02, 1.085, 1.15];
    const col = t => { const e = edge(t); return [...ys, lerp(1.15, e, 0.55), e].map(y => [level(y, t, 0.003), 0.86 + 0.14 * clamp((y - 0.8) / 0.35, 0, 1) - 0.12 * G(y - 1.05, Math.cos(t) * (Math.sin(t) > 0 ? 1 : 9), 0.03, 0.8)]); };
    g.grid([col(t0), col(t1)], { away: [0, 1.0, 0] });
    const hem = t => { const e = edge(t); return [[level(e - 0.022, t, 0.008), 0.9], [level(e + 0.003, t, 0.008), 1]]; };
    trim.grid([hem(t0), hem(t1)], { away: [0, 1.1, 0] });
  }
  for (let i = 0; i < 4; i++) { const y = 0.90 + i * 0.066, a = Math.PI * 0.5; trim.grid([[a + 0.30, y], [a, y + 0.026], [a - 0.30, y]].map(([t, yy]) => [[level(yy, t, 0.009), 0.95], [level(yy + 0.012, t, 0.009), 0.95]]), { away: [0, yyMid(y), 0] }); }
  put(cloth, M.cloth, true); put(dark, M.clothDark, true); put(trim, M.trim);
}
const yyMid = y => y;

/// A gown's skirt to the ground, hung in folds, a band of trim at the hem.
function gownSkirt(put) {
  const N = 24, rows = [[0.835, 0.196, 0.146, 0], [0.77, 0.234, 0.180, 0.1], [0.62, 0.262, 0.210, 0.45], [0.35, 0.300, 0.252, 0.8], [0.06, 0.338, 0.296, 1], [-0.085, 0.356, 0.316, 1.05], [-0.140, 0.362, 0.322, 1.05]];
  const P = (i, j) => { const [y, rx, rz, f] = rows[i], t = j / N * 6.2832, k = 1 + (j % 2 ? -0.048 : 0.034) * f + 0.02 * f * Math.sin(j * 2.6); return [[Math.cos(t) * rx * k, y, Math.sin(t) * rz * k - 0.006 * f], (j % 2 ? 0.80 : 1) * lerp(1, 0.88, i / 6)]; };
  const g = new Geo(), tr = new Geo();
  for (let j = 0; j < N; j++) {
    g.grid([0, 1, 2, 3, 4, 5].map(i => [P(i, j), P(i, (j + 1) % N)]), { away: [0, 0.3, 0] });
    tr.grid([5, 6].map(i => [P(i, j), P(i, (j + 1) % N)]), { away: [0, 0.0, 0] });
  }
  put(g, M.cloth); put(tr, M.trim);
}

/// A narrow girdle low on the hips, its end hanging down the front.
function girdle(put) {
  const N = 16, g = new Geo(), b = new Geo();
  const P = (j, up) => { const t = j / N * 6.2832, dip = Math.sin(t) > 0 ? 0.045 * Math.pow(Math.sin(t), 2) : 0; return [[Math.cos(t) * 0.214, 0.838 - dip + up, Math.sin(t) * 0.166 + 0.004], 0.95]; };
  for (let j = 0; j < N; j++) g.grid([[P(j, -0.014), P(j, 0.014)], [P(j + 1, -0.014), P(j + 1, 0.014)]], { away: [0, 0.83, 0] });
  g.grid([[[-0.016, 0.79, 0.186], 1], [[-0.014, 0.52, 0.262], 0.9], [[-0.012, 0.40, 0.286], 0.85]].map(([p, s]) => [[p, s], [[-p[0], p[1], p[2]], s]]));
  ball(b, [0, 0.795, 0.184], [0.024, 0.022, 0.010], 6, 2, 1); ball(b, [0, 0.395, 0.288], [0.017, 0.022, 0.010], 6, 2, 1);
  put(g, M.trim); put(b, M.brass);
}

export function buildPeople(root) {
  for (const male of [true, false]) {
    const s = male ? '' : 'f_', m = measures(male, 1);
    ['broad', 'plain', 'narrow'].forEach((n, j) => part(root, `head_${s}${n}`, p => head(p, measures(male, j))));
    ['short', 'plain', 'long'].forEach((n, j) => part(root, `nose_${s}${n}`, p => nose(p, m, j)));
    ['fine', 'plain', 'heavy'].forEach((n, j) => part(root, `brow_${s}${n}`, p => brows(p, m, j)));
    part(root, `lid_${s}half`, p => lids(p, m, 0.5)); part(root, `lid_${s}shut`, p => lids(p, m, 1));
    part(root, `hair_${s}long`, p => { cap(p, m, 'long', male ? 0.020 : 0.023, EYE + 2, 64, 3); longHair(p, m, male ? -0.235 : -0.335, 0.075); });
    part(root, `hair_${s}long_under`, p => longHair(p, m, male ? -0.235 : -0.335, 0.045));
    part(root, `hair_${s}tied`, p => tied(p, m));
    part(root, `hair_${s}mane`, p => { cap(p, m, 'mane', male ? 0.040 : 0.042, EYE + 1, 64, 11); mane(p, m, false); });
    part(root, `hair_${s}mane_under`, p => mane(p, m, true));
    part(root, `hair_${s}braids`, p => { cap(p, m, 'long', male ? 0.022 : 0.024, EYE + 2, 64, 13); braids(p, m, 0.075, false); });
    part(root, `hair_${s}braids_under`, p => braids(p, m, 0.045, true));
    part(root, `hair_${s}short`, p => cap(p, m, 'short', 0.026, EYE + 1, 62, 2));
    part(root, `hair_${s}cropped`, p => cap(p, m, 'cropped', 0.009, EYE - 2, 62, 7));
  }
  const m = measures(true, 1);
  part(root, 'hair_bald_fringe', p => fringe(p, m));
  ['full', 'moustache', 'forked'].forEach((n, j) => part(root, `beard_${n}`, p => beard(p, j + 1)));
  part(root, 'beard_braided', braidedBeard);
  part(root, 'scar_brow', p => scar(p, 1)); part(root, 'scar_cheek', p => scar(p, 2));
  part(root, 'crown', p => crown(p, m)); part(root, 'crown_f', p => crown(p, measures(false, 1)));
  part(root, 'chest_gown', gownChest); part(root, 'skirt_gown', gownSkirt); part(root, 'belt_girdle', girdle);
}
