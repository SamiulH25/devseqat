// Small authoring kit for Blockbench sources: builds .bbmodel meshes from lofted rings, plates and solids.
// 16 units = 1 m, +Y up, +Z forward. Every face is wound outward from the point it is told is inside.
import { writeFileSync, readFileSync } from 'node:fs';
import { randomUUID, createHash } from 'node:crypto';
import { deflateSync, crc32 } from 'node:zlib';

const sub = (a, b) => [a[0]-b[0], a[1]-b[1], a[2]-b[2]];
const add = (a, b) => [a[0]+b[0], a[1]+b[1], a[2]+b[2]];
const mul = (a, s) => a.map(v => v * s);
const dot = (a, b) => a[0]*b[0] + a[1]*b[1] + a[2]*b[2];
const cross = (a, b) => [a[1]*b[2]-a[2]*b[1], a[2]*b[0]-a[0]*b[2], a[0]*b[1]-a[1]*b[0]];
const norm = a => { const l = Math.hypot(...a) || 1; return a.map(v => v / l); };
const mean = ps => mul(ps.reduce(add, [0, 0, 0]), 1 / ps.length);
export const V = { sub, add, mul, dot, cross, norm, mean };

const uid = s => { const h = createHash('md5').update(s).digest('hex'); return `${h.slice(0,8)}-${h.slice(8,12)}-4${h.slice(13,16)}-8${h.slice(17,20)}-${h.slice(20)}`; };
function png([r, g, b]) {
  const n = 16, raw = Buffer.alloc(n * (1 + n * 4));
  for (let y = 0; y < n; y++) for (let x = 0; x < n; x++) raw.set([r, g, b, 255], y * (1 + n * 4) + 1 + x * 4);
  const chunk = (t, d) => { const o = Buffer.alloc(12 + d.length); o.writeUInt32BE(d.length); o.write(t, 4); d.copy(o, 8); o.writeUInt32BE(crc32(o.subarray(4, 8 + d.length)) >>> 0, 8 + d.length); return o; };
  const ih = Buffer.alloc(13); ih.writeUInt32BE(n, 0); ih.writeUInt32BE(n, 4); ih[8] = 8; ih[9] = 6;
  return 'data:image/png;base64,' + Buffer.concat([Buffer.from([137,80,78,71,13,10,26,10]), chunk('IHDR', ih), chunk('IDAT', deflateSync(raw)), chunk('IEND', Buffer.alloc(0))]).toString('base64');
}

export class Mesh {
  constructor(name) { this.name = name; this.verts = []; this.faces = []; this.at = new Map(); }
  v(p) { const k = p.map(c => c.toFixed(3)).join(); if (!this.at.has(k)) { this.at.set(k, this.verts.length); this.verts.push(p.map(c => +c.toFixed(4))); } return this.at.get(k); }
  /// One face of 3 or 4 points, wound so it looks away from `inside`.
  f(ps, mat, inside) {
    const uniq = ps.filter((p, i) => !ps.slice(0, i).some(q => Math.hypot(...sub(p, q)) < 1e-3));
    if (uniq.length < 3) return;
    const n = uniq.length === 4 ? cross(sub(uniq[2], uniq[0]), sub(uniq[3], uniq[1])) : cross(sub(uniq[1], uniq[0]), sub(uniq[2], uniq[0]));
    if (Math.hypot(...n) < 1e-5) return;
    const o = dot(n, sub(mean(uniq), inside)) < 0 ? [...uniq].reverse() : uniq;
    this.faces.push({ v: o.map(p => this.v(p)), mat });
  }
  /// Skin between successive rings. mat(i, j) gives the slot; `inside(i)` defaults to the rings' shared middle.
  loft(rings, mat, { closed = true, capA = null, capB = null, inside = null } = {}) {
    const m = typeof mat === 'function' ? mat : () => mat;
    for (let i = 0; i + 1 < rings.length; i++) {
      const a = rings[i], b = rings[i + 1], c = inside ? inside(i) : mul(add(mean(a), mean(b)), 0.5);
      for (let j = 0; j < a.length - (closed ? 0 : 1); j++) { const k = (j + 1) % a.length; this.f([a[j], a[k], b[k], b[j]], m(i, j), c); }
    }
    const cap = (r, o, s) => { const c = mean(r); for (let j = 0; j < r.length; j++) this.f([r[j], r[(j + 1) % r.length], c], s, o); };
    if (capA !== null) cap(rings[0], mean(rings[1]), capA);
    if (capB !== null) cap(rings.at(-1), mean(rings.at(-2)), capB);
  }
  /// A tapered limb, horn or shaft along a list of points with radii.
  tube(pts, radii, mat, { n = 6, capA = true, capB = true, flat = 1, up = [0, 0, 1], spin = 0 } = {}) {
    const rings = pts.map((p, i) => {
      const d = norm(sub(pts[Math.min(i + 1, pts.length - 1)], pts[Math.max(i - 1, 0)]));
      let x = cross(d, up); if (Math.hypot(...x) < 1e-3) x = cross(d, [1, 0, 0]); x = norm(x);
      const y = norm(cross(x, d)), r = radii[i];
      return Array.from({ length: n }, (_, k) => { const a = (k + spin) / n * Math.PI * 2; return add(p, add(mul(x, Math.cos(a) * r), mul(y, Math.sin(a) * r * flat))); });
    });
    const m0 = typeof mat === 'function' ? mat(0, 0) : mat, m1 = typeof mat === 'function' ? mat(rings.length - 2, 0) : mat;
    this.loft(rings, mat, { capA: capA ? m0 : null, capB: capB ? m1 : null });
  }
  /// A slab: a convex outline and the same outline pushed along `d`, with a rim.
  slab(outline, d, mat, rim = mat, back = true) {
    const far = outline.map(p => add(p, d)), c = mean([...outline, ...far]);
    const face = (o, s) => { const m = mean(o); if (o.length <= 4) this.f(o, s, c); else for (let i = 0; i < o.length; i++) this.f([o[i], o[(i + 1) % o.length], m], s, c); };
    face(far, mat); if (back) face(outline, rim);
    for (let i = 0; i < outline.length; i++) { const k = (i + 1) % outline.length; this.f([outline[i], outline[k], far[k], far[i]], rim, c); }
  }
  /// Repeat everything added by `draw` on both sides of x = 0.
  both(draw) { for (const s of [-1, 1]) draw(p => [p[0] * s, p[1], p[2]], s); }
  /// Copy faces from another .bbmodel mesh: pick(slot) keeps them, move(p) places them.
  take(src, pick, move = p => p) { for (const { ps, mat } of src) if (pick(mat)) { const q = ps.map(move), o = q; this.faces.push({ v: o.map(p => this.v(p)), mat }); } }
  shift(dx) { this.verts = this.verts.map(([x, y, z]) => [x + dx, y, z]); return this; }
}

const slotNames = ['bone', 'cloth', 'cloth_dark', 'trim', 'steel', 'mail', 'brass', 'leather', 'wood', 'skin', 'hair', 'body', 'accent', 'dark'];
const slotCol = [[226,216,192],[54,92,172],[34,54,104],[232,196,84],[176,182,192],[104,110,120],[196,136,44],[110,72,44],[126,88,54],[214,168,134],[84,58,38],[150,112,78],[92,66,46],[48,38,34]];
export function readFaces(path, meshName) {
  const d = JSON.parse(readFileSync(path, 'utf8')), slot = {};
  d.textures.forEach((t, i) => { slot[i] = slot[t.uuid] = +/^m(\d+)/.exec(t.name)[1]; });
  const e = d.elements.find(x => x.name === meshName);
  return Object.values(e.faces).map(f => ({ ps: f.vertices.map(k => add(e.vertices[k], e.origin)), mat: slot[f.texture] }));
}
export function saveModel(path, name, meshes, coats = {}) {
  const used = [...new Set(meshes.flatMap(m => m.faces.map(f => f.mat)))].sort((a, b) => a - b);
  const textures = used.map((s, i) => ({ name: `m${s}_${slotNames[s]}`, id: String(i), width: 16, height: 16, uv_width: 16, uv_height: 16, render_mode: 'default', render_sides: 'auto', visible: true, internal: true, saved: true, uuid: uid(`${name}/t${s}`), source: png(coats[s] ?? slotCol[s]) }));
  const elements = meshes.map(m => ({
    name: m.name, color: 0, origin: [0, 0, 0], rotation: [0, 0, 0], shading: 'flat', export: true, visibility: true, locked: false, type: 'mesh', uuid: uid(`${name}/${m.name}`),
    vertices: Object.fromEntries(m.verts.map((p, i) => ['v' + i, p])),
    faces: Object.fromEntries(m.faces.map((f, i) => ['f' + i, { uv: Object.fromEntries(f.v.map((k, j) => ['v' + k, [[2,2],[14,2],[14,14],[2,14]][j % 4]])), vertices: f.v.map(k => 'v' + k), texture: used.indexOf(f.mat) }])),
  }));
  writeFileSync(path, JSON.stringify({ meta: { format_version: '5.0', model_format: 'free', box_uv: false }, name, resolution: { width: 16, height: 16 }, elements, groups: [], outliner: elements.map(e => e.uuid), textures }));
  console.log(path, meshes.map(m => `${m.name}:${m.faces.reduce((s, f) => s + f.v.length - 2, 0)}`).join(' '));
}
