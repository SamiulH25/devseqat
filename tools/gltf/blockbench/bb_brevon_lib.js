// Shapes and pixel textures for Brevon's Blockbench models (gen_brevon_oriflamme.js). 16 units = 1 m, +Y up, +Z forward.
// Evaluates to a function that clears the open "free" project and returns the helpers.
// Given a sink (export_brevon_kits.js) it leaves the project alone: faces go into sink.faces, tagged with the game part
// named by into(), the textures into sink.canvases, and sink.level 1 or 2 builds the same shapes coarser.
(sink = null) => {
  if (!sink) {
    [...Mesh.all].forEach(m => m.remove());
    [...Texture.all].forEach(t => t.remove(true));
    Project.texture_width = Project.texture_height = 64;
  }
  const level = sink?.level ?? 0;
  let tag = '';
  /// Name the game part the next faces belong to; returns the one before.
  const into = t => { const was = tag; tag = t; return was; };

  // ---------- vectors ----------
  const sub = (a, b) => [a[0] - b[0], a[1] - b[1], a[2] - b[2]];
  const add = (a, b) => [a[0] + b[0], a[1] + b[1], a[2] + b[2]];
  const mul = (a, s) => [a[0] * s, a[1] * s, a[2] * s];
  const dot = (a, b) => a[0] * b[0] + a[1] * b[1] + a[2] * b[2];
  const cross = (a, b) => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]];
  const len = a => Math.hypot(a[0], a[1], a[2]);
  const norm = a => mul(a, 1 / (len(a) || 1));
  const mean = ps => mul(ps.reduce(add, [0, 0, 0]), 1 / ps.length);
  const mix = (a, b, t) => add(a, mul(sub(b, a), t));

  // ---------- pixel textures, 64x64, named m<colour slot>_<name> ----------
  let seed = 7;
  const rand = () => (seed = (seed * 16807) % 2147483647) / 2147483647;
  const hex = c => [1, 3, 5].map(i => parseInt(c.slice(i, i + 2), 16));
  const tint = (c, k) => 'rgb(' + hex(c).map(v => Math.max(0, Math.min(255, Math.round(v * k)))).join(',') + ')';
  const tex = {};
  const paint = (key, name, base, draw) => {
    const c = document.createElement('canvas'); c.width = c.height = 64;
    const g = c.getContext('2d');
    const px = (x, y, k, w = 1, h = 1) => { g.fillStyle = tint(base, k); g.fillRect(x, y, w, h); };
    px(0, 0, 1, 64, 64);
    draw(px);
    if (sink) sink.canvases[key] = { canvas: c, base };
    else tex[key] = new Texture({ name }).fromDataURL(c.toDataURL()).add(false);
  };
  const speckle = (px, n, ks) => { for (let i = 0; i < n; i++) px(rand() * 64 | 0, rand() * 64 | 0, ks[rand() * ks.length | 0]); };
  const cloth = px => {
    for (let x = 0; x < 64; x++) { const k = [1, 1, 1.05, 1.05, 1, 0.94, 0.9, 0.95][(x + 3) % 8]; if (k !== 1) px(x, 0, k, 1, 64); }
    speckle(px, 260, [0.9, 0.95, 1.08]);
  };
  const polished = px => {
    for (let x = 0; x < 64; x += 16) { px(x + 3, 0, 1.22, 2, 64); px(x + 5, 0, 1.10, 1, 64); px(x + 11, 0, 0.84, 3, 64); px(x + 14, 0, 0.93, 1, 64); }
    for (let y = 7; y < 64; y += 19) px(0, y, 1.08, 64, 1);
    speckle(px, 70, [0.82, 0.92, 1.18]);
  };
  paint('blue', 'm1_blue', '#2c55a4', cloth);
  paint('navy', 'm2_navy', '#1b2f66', cloth);
  paint('white', 'm3_white', '#e6e2d4', cloth);
  paint('steel', 'm4_steel', '#c0c9d7', polished);
  paint('steeldk', 'm4_steel_dark', '#7b8390', px => speckle(px, 220, [0.85, 1.12, 1.25]));
  paint('gold', 'm6_gold', '#d8a736', polished);
  paint('golddk', 'm6_gold_dark', '#9a7122', px => speckle(px, 220, [0.85, 1.15, 1.3]));
  paint('mail', 'm5_mail', '#8d949e', px => {
    for (let y = 0; y < 64; y += 3) for (let x = (y / 3 % 2) * 2; x < 64; x += 4) {
      px(x, y, 1.28, 2, 1); px(x, y + 1, 0.72, 1, 1); px(x + 1, y + 1, 0.62, 1, 1); px(x + 2, y + 1, 0.9, 1, 1); px(x + 3, y + 2, 0.74, 1, 1);
    }
    speckle(px, 90, [0.8, 1.15]);
  });
  paint('leather', 'm7_leather', '#7d5030', px => {
    speckle(px, 520, [0.84, 0.92, 1.1]);
    for (let y = 6; y < 64; y += 16) for (let x = 0; x < 64; x += 4) px(x, y, 1.35, 2, 1);
  });
  paint('leatherdk', 'm7_leather_dark', '#4a2f1d', px => speckle(px, 420, [0.8, 1.18]));
  paint('wood', 'm8_wood', '#86592f', px => { for (let x = 0; x < 64; x += 8) { px(x, 0, 0.6, 1, 64); px(x + 1, 0, 1.15, 1, 64); } });
  paint('red', 'm13_red', '#b42a24', cloth);
  paint('reddk', 'm13_red_dark', '#7c1a1a', cloth);
  paint('black', 'm13_black', '#17120f', () => {});
  paint('skin', 'm9_skin', '#c99572', px => speckle(px, 160, [0.93, 1.06]));
  // undyed cloth keeps its own colour in every army
  paint('linen', 'm0_linen', '#c4b48e', cloth);
  paint('russet', 'm0_russet', '#765038', cloth);
  // soot-blackened iron
  paint('soot', 'm0_soot', '#37312d', px => speckle(px, 300, [0.8, 1.2, 1.45]));

  // ---------- meshes ----------
  let mesh, keys, offset = [0, 0, 0];
  /// One mesh, `at` moving everything built in it.
  const part = (name, at, build) => {
    mesh = new Mesh({ name, vertices: {} });
    keys = new Map();
    offset = at;
    build();
    mesh.init();
    return mesh;
  };
  const vert = p => {
    const k = p.map(v => v.toFixed(3)).join();
    if (!keys.has(k)) keys.set(k, mesh.addVertices(add(p, offset).map(v => +v.toFixed(3)))[0]);
    return keys.get(k);
  };
  const DENSITY = 4; // texture pixels a unit
  let dyes = {};
  /// Build with some materials swapped, e.g. { gold: 'steel' }: the same piece for another rank.
  const dye = (map, build) => { const was = dyes; dyes = { ...was, ...map }; build(); dyes = was; };
  /// One face of 3 or 4 points, turned to look away from `inside`, textured flat on its widest plane.
  const face = (ps, mat, inside) => {
    mat = dyes[mat] ?? mat;
    ps = ps.filter((p, i) => !ps.slice(0, i).some(q => len(sub(p, q)) < 1e-3));
    if (ps.length < 3) return;
    let n = ps.length === 4 ? cross(sub(ps[2], ps[0]), sub(ps[3], ps[1])) : cross(sub(ps[1], ps[0]), sub(ps[2], ps[0]));
    if (len(n) < 1e-5) return;
    if (dot(n, sub(mean(ps), inside)) < 0) { ps = [...ps].reverse(); n = mul(n, -1); }
    const an = n.map(Math.abs), axis = an.indexOf(Math.max(...an));
    const flat = ps.map(p => axis === 0 ? [p[2], -p[1]] : axis === 1 ? [p[0], p[2]] : [p[0], -p[1]]);
    const lo = [0, 1].map(i => Math.min(...flat.map(f => f[i]))), span = [0, 1].map(i => (Math.max(...flat.map(f => f[i])) - lo[i]) * DENSITY);
    const fit = [0, 1].map(i => Math.min(1, 64 / (span[i] || 1)));
    const at = [0, 1].map(i => Math.min(((lo[i] * DENSITY) % 64 + 64) % 64, Math.max(0, 64 - span[i])));
    const uvs = flat.map(f => [0, 1].map(j => at[j] + (f[j] - lo[j]) * DENSITY * fit[j]));
    if (sink) { sink.faces.push({ tag, mat, ps, uvs }); return; }
    const ks = ps.map(vert);
    const uv = {};
    ks.forEach((k, i) => uv[k] = uvs[i]);
    mesh.addFaces(new MeshFace(mesh, { vertices: ks, uv, texture: tex[mat].uuid }));
  };
  /// At most `most` of the indices 0..n-1, both ends kept.
  const pick = (n, most) => n <= most ? Array.from({ length: n }, (_, i) => i) : Array.from({ length: most }, (_, i) => Math.round(i * (n - 1) / (most - 1)));
  /// The middle one of the bands a coarse band covers, to take its colour from.
  const between = (a, b) => Math.floor((a + b - 1) / 2);
  /// Skin between rings of equal length. mat may be (band, side) => key.
  const loft = (rings, mat, { capA = null, capB = null, closed = true } = {}) => {
    const m = typeof mat === 'function' ? mat : () => mat;
    const n = rings[0].length;
    const rows = pick(rings.length, [rings.length, 12, 6][level]);
    const most = [n, 6, 4][level];
    const cols = n <= most ? pick(n, n) : closed ? Array.from({ length: most }, (_, k) => Math.round(k * n / most)) : pick(n, most);
    rings = rows.map(i => cols.map(j => rings[i][j]));
    for (let i = 0; i + 1 < rings.length; i++) {
      const a = rings[i], b = rings[i + 1], c = mean([...a, ...b]);
      for (let j = 0; j < a.length - (closed ? 0 : 1); j++) {
        const k = (j + 1) % a.length;
        face([a[j], a[k], b[k], b[j]], m(between(rows[i], rows[i + 1]), between(cols[j], cols[j + 1] ?? n)), c);
      }
    }
    const cap = (r, other, key) => { const c = mean(r); r.forEach((p, j) => face([p, r[(j + 1) % r.length], c], key, mean(other))); };
    if (capA) cap(rings[0], rings[1], capA);
    if (capB) cap(rings[rings.length - 1], rings[rings.length - 2], capB);
  };
  /// A level ring: n corners, a flat side to the front.
  const ring = (y, rx, rz, n = 12, cx = 0, cz = 0) => Array.from({ length: n }, (_, k) => {
    const a = (k + 0.5) * 2 * Math.PI / n;
    return [cx + rx * Math.sin(a), y, cz + rz * Math.cos(a)];
  });
  /// Part of a level ring, from a0 to a1 degrees (0 = front).
  const arc = (y, r, a0, a1, n) => Array.from({ length: n + 1 }, (_, k) => {
    const a = (a0 + (a1 - a0) * k / n) * Math.PI / 180;
    return [r * Math.sin(a), y, r * Math.cos(a)];
  });
  /// A ring square to the direction `dir`, at point p.
  const around = (p, dir, r, n, flat = 1) => {
    const d = norm(dir);
    let x = cross([0, 0, 1], d); if (len(x) < 0.2) x = cross([1, 0, 0], d); x = norm(x);
    const z = norm(cross(d, x));
    return Array.from({ length: n }, (_, k) => { const t = (k + 0.5) * 2 * Math.PI / n; return add(p, add(mul(x, Math.cos(t) * r), mul(z, Math.sin(t) * r * flat))); });
  };
  /// A limb from a to b with [how far along, radius] stations.
  const thin = radii => level === 2 && Math.max(...radii) < 0.25;
  const limb = (a, b, stations, mat, n = 8, o = {}) => thin(stations.map(s => s[1])) || loft(stations.map(([t, r]) => around(mix(a, b, t), sub(b, a), r, n)), mat, o);
  /// A tube along a path.
  const tube = (pts, radii, mat, n = 6, o = {}) => thin(radii) || loft(pts.map((p, i) => around(p, sub(pts[Math.min(i + 1, pts.length - 1)], pts[Math.max(i - 1, 0)]), radii[i], n)), mat, o);
  /// A box from its middle, half sizes along three unit axes.
  const box = (c, h, mat, ax = [1, 0, 0], ay = [0, 1, 0], az = [0, 0, 1]) => {
    if (Math.max(...h) < [0, 0.3, 0.7][level]) return; // rivets and slits are lost at a distance
    const p = (i, j, k) => add(c, add(mul(ax, i * h[0]), add(mul(ay, j * h[1]), mul(az, k * h[2]))));
    for (const s of [-1, 1]) {
      face([p(s, -1, -1), p(s, 1, -1), p(s, 1, 1), p(s, -1, 1)], mat, c);
      face([p(-1, s, -1), p(1, s, -1), p(1, s, 1), p(-1, s, 1)], mat, c);
      face([p(-1, -1, s), p(1, -1, s), p(1, 1, s), p(-1, 1, s)], mat, c);
    }
  };
  /// A flat plate: a 2D outline (may be hollow) placed by to(u, v, t), t from -half to half.
  const plate = (outline, to, half, mat, rim = mat) => {
    const tris = THREE.ShapeUtils.triangulateShape(outline.map(([u, v]) => new THREE.Vector2(u, v)), []);
    const area = outline.reduce((s, [u, v], i) => { const [u2, v2] = outline[(i + 1) % outline.length]; return s + u * v2 - u2 * v; }, 0);
    for (const t of tris)
      for (const s of [-1, 1]) {
        const ps = t.map(i => to(...outline[i], s * half));
        face(ps, mat, mean(t.map(i => to(...outline[i], -s * half))));
      }
    if (level < 2) outline.forEach(([u, v], i) => { // far off a plate needs no edge
      const [u2, v2] = outline[(i + 1) % outline.length];
      const out = area > 0 ? [v2 - v, u - u2] : [v - v2, u2 - u], l = Math.hypot(...out) || 1;
      const inside = to((u + u2) / 2 - out[0] / l * 0.2, (v + v2) / 2 - out[1] / l * 0.2, 0);
      face([to(u, v, -half), to(u2, v2, -half), to(u2, v2, half), to(u, v, half)], rim, inside);
    });
  };
  /// Cloth: a grid of points, seen from both sides. n: the way the front looks.
  const cloth2 = (grid, mat, n, thick = 0.1, backMat = null) => {
    const m = typeof mat === 'function' ? mat : () => mat;
    const rows = pick(grid.length, [grid.length, 5, 3][level]), cols = pick(grid[0].length, [grid[0].length, 5, 3][level]);
    for (let i = 0; i + 1 < rows.length; i++)
      for (let j = 0; j + 1 < cols.length; j++) {
        const q = [grid[rows[i]][cols[j]], grid[rows[i]][cols[j + 1]], grid[rows[i + 1]][cols[j + 1]], grid[rows[i + 1]][cols[j]]];
        const key = m(between(rows[i], rows[i + 1]), between(cols[j], cols[j + 1]));
        face(q, key, sub(mean(q), n));
        const back = q.map(p => sub(p, mul(n, thick)));
        face(back, backMat || key, add(mean(back), n));
      }
  };

  return { sink, paint, speckle, dye, into, sub, add, mul, dot, cross, len, norm, mean, mix, part, face, loft, ring, arc, around, limb, tube, box, plate, cloth: cloth2 };
}
