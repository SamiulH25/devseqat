// Builds the battlefield props (docs/pre-demo/BATTLEFIELDS.md) as meshes in Blockbench and saves them. Run in Blockbench through
// its MCP server (risky_eval) with a "free" project:
//   eval(requireNativeModule('fs').readFileSync('<repo>/tools/gltf/blockbench/gen_field_props.js','utf8'))('<repo>')
// then:  node tools/gltf/bbmodel_to_imsh.mjs tools/gltf/blockbench/production/field_props.bbmodel Data/meshes/field_props.bin --verify
// A mesh is named fp_<id>, in metres x16, standing on y 0. Texture m<N> is colour slot N (FieldProps3D picks the colour):
// 1 the main stuff (rock, snow, leaf), 2 its lighter top, 3 its shade, 4 wood or bone, 5 water or ice.
(repo) => {
  const slots = { 1: '#8a877c', 2: '#aaa696', 3: '#5e5b52', 4: '#d8cfb4', 5: '#7fa8bc' };
  [...Mesh.all].forEach(m => m.remove());
  const tex = {};
  for (const [slot, colour] of Object.entries(slots)) {
    let t = Texture.all.find(x => x.name === 'm' + slot);
    if (!t) {
      const c = document.createElement('canvas'); c.width = c.height = 16;
      const g = c.getContext('2d'); g.fillStyle = colour; g.fillRect(0, 0, 16, 16);
      t = new Texture({ name: 'm' + slot }).fromDataURL(c.toDataURL()).add(false);
    }
    tex[slot] = t;
  }
  let seed = 7;
  const rnd = () => (seed = (seed * 16807) % 2147483647) / 2147483647;
  const jit = a => 1 + (rnd() - 0.5) * 2 * a;
  let mesh;
  const verts = pts => mesh.addVertices(...pts.map(p => p.map(v => +(v * 16).toFixed(3))));
  const face = (keys, mat) => mesh.addFaces(new MeshFace(mesh, { vertices: keys, texture: tex[mat].uuid }));
  const tri = (a, b, c, mat) => face(verts([a, b, c]), mat);
  // A broken column: rings of [y, radius x, radius z, mat], every corner knocked about; the cap closes the top.
  const rock = (cx, cz, n, rings, rough, cap = 2) => {
    const turn = rnd() * 6.28;
    const R = rings.map(([y, rx, rz], i) => Array.from({ length: n }, (_, k) => {
      const a = turn + k * 6.2832 / n + (rnd() - 0.5) * 0.35;
      return [cx + Math.cos(a) * rx * jit(rough), y + (i ? (rnd() - 0.5) * rough * 0.6 : 0), cz + Math.sin(a) * rz * jit(rough)];
    }));
    for (let i = 0; i + 1 < R.length; i++)
      for (let k = 0; k < n; k++) {
        const l = (k + 1) % n, m = rings[i][3] ?? (k % 3 === 0 ? 3 : 1);
        tri(R[i][k], R[i + 1][k], R[i + 1][l], m); tri(R[i][k], R[i + 1][l], R[i][l], m);
      }
    const top = R[R.length - 1];
    const mid = [0, 1, 2].map(j => top.reduce((s, p) => s + p[j], 0) / n);
    mid[1] += rough * 0.3;
    for (let k = 0; k < n; k++) tri(top[k], mid, top[(k + 1) % n], cap);
  };
  const box = (cx, cy, cz, sx, sy, sz, mat, yaw = 0, lean = 0) => {
    const c = Math.cos(yaw), s = Math.sin(yaw);
    const at = (x, y, z) => { const lx = x + lean * (y + sy / 2); return [cx + lx * c - z * s, cy + y, cz + lx * s + z * c]; };
    const x = sx / 2, y = sy / 2, z = sz / 2;
    const v = verts([at(-x, -y, -z), at(x, -y, -z), at(x, -y, z), at(-x, -y, z), at(-x, y, -z), at(x, y, -z), at(x, y, z), at(-x, y, z)]);
    for (const q of [[0, 1, 2, 3], [4, 7, 6, 5], [1, 5, 6, 2], [0, 3, 7, 4], [3, 2, 6, 7], [0, 4, 5, 1]]) face(q.map(i => v[i]), mat);
  };
  const part = (id, s, build) => {
    seed = s;
    mesh = new Mesh({ name: 'fp_' + id, vertices: {} });
    build();
    mesh.init();
  };

  // an outcrop: three broken blocks leaning on each other
  part('outcrop', 11, () => {
    rock(0, 0, 7, [[-0.4, 2.2, 1.7], [0.9, 2.0, 1.5], [2.1, 1.2, 1.0]], 0.28);
    rock(1.9, 0.7, 6, [[-0.4, 1.3, 1.2], [0.8, 1.1, 1.0], [1.3, 0.6, 0.6]], 0.3);
    rock(-1.8, -0.5, 6, [[-0.4, 1.1, 1.3], [0.5, 0.9, 1.1], [0.9, 0.4, 0.5]], 0.3);
  });
  // a crag: a tall sheer face with banded strata, for the flanks of passes and hills
  part('crag', 23, () => {
    rock(0, 0, 8, [[-1.5, 3.4, 2.4, 3], [1.6, 3.0, 2.1], [1.9, 3.25, 2.3, 3], [4.2, 2.6, 1.8], [4.5, 2.8, 1.9, 2], [6.4, 1.8, 1.2]], 0.2);
    rock(3.0, 0.8, 6, [[-1.5, 1.8, 1.6, 3], [2.0, 1.4, 1.2], [3.4, 0.9, 0.7]], 0.25);
    rock(-2.9, -0.4, 6, [[-1.5, 1.6, 1.5, 3], [1.4, 1.1, 1.1], [2.2, 0.6, 0.6]], 0.25);
  });
  // a cairn of stacked stones
  part('cairn', 31, () => {
    let y = 0;
    for (const r of [1.0, 0.82, 0.66, 0.5, 0.36, 0.24]) { rock(0, 0, 7, [[y - 0.05, r, r], [y + 0.18, r * 1.08, r * 1.08], [y + 0.34, r * 0.8, r * 0.8]], 0.18); y += 0.3; }
  });
  // a burial mound ringed with kerb stones, a standing stone on its crown
  part('kurgan', 41, () => {
    rock(0, 0, 14, [[-0.4, 6.5, 6.5, 6 && 3], [0.9, 5.2, 5.2, 3], [1.9, 3.4, 3.4, 3], [2.4, 1.6, 1.6, 3]], 0.06, 3);
    for (let k = 0; k < 11; k++) { const a = k * 6.2832 / 11; rock(Math.cos(a) * 6.3, Math.sin(a) * 6.3, 5, [[-0.2, 0.45, 0.35], [0.55, 0.35, 0.28]], 0.25); }
    rock(0, 0, 5, [[2.2, 0.45, 0.28], [3.6, 0.4, 0.24], [4.4, 0.18, 0.14]], 0.12);
  });
  // the stump of a tower: broken walls with a doorway, fallen blocks about
  part('ruin', 53, () => {
    const hs = [2.8, 3.6, 4.4, 3.0, 1.6, 0.9, 0, 0, 1.2, 2.0, 2.4, 1.8];
    hs.forEach((h, k) => {
      if (!h) return;
      const a = k * 6.2832 / hs.length;
      box(Math.cos(a) * 2.6, h / 2 - 0.2, Math.sin(a) * 2.6, 0.62, h, 1.42, k % 3 ? 1 : 2, a);
      if (h > 2.5) box(Math.cos(a) * 2.6, h - 0.05, Math.sin(a) * 2.6, 0.66, 0.5, 0.55, 1, a);
    });
    for (let i = 0; i < 8; i++) { const a = rnd() * 6.28, d = 2.8 + rnd() * 2.2; box(Math.cos(a) * d, 0.16, Math.sin(a) * d, 0.75, 0.42, 0.5, i % 2 ? 1 : 3, rnd() * 3, 0.15); }
  });
  // the ribs, spine and skull of some great beast
  part('bones', 61, () => {
    for (let i = 0; i < 6; i++) {
      const x = i * 0.55 - 1.4, r = 0.95 - Math.abs(i - 2.5) * 0.12;
      for (const side of [-1, 1]) {
        let prev = [x, 0.62 * r, 0];
        for (let j = 1; j <= 4; j++) {
          const a = j / 4 * 2.3, now = [x - j * 0.04, 0.62 * r + Math.sin(a) * 0.5 * r - j * j * 0.045 * r, side * (1 - Math.cos(a)) * 0.55 * r];
          const w = 0.09 - j * 0.012;
          tri([prev[0] - w, prev[1], prev[2]], [prev[0] + w, prev[1], prev[2]], now, 4);
          tri([prev[0], prev[1] - w, prev[2]], [prev[0], prev[1] + w, prev[2]], now, 4);
          prev = now;
        }
      }
      box(x, 0.62 * r, 0, 0.42, 0.14, 0.14, 4);
    }
    rock(2.25, 0, 7, [[0.0, 0.42, 0.3, 4], [0.35, 0.46, 0.36, 4], [0.58, 0.24, 0.22, 4]], 0.1, 4);
    box(2.75, 0.12, 0, 0.6, 0.2, 0.28, 4);
  });
  // a snow drift: a long low lens with a sharp lee edge, its rim sunk into the ground
  part('drift', 71, () => {
    rock(0, 0, 14, [[-0.18, 4.2, 2.0, 1], [0.12, 3.3, 1.55, 1], [0.36, 2.0, 0.9, 2], [0.5, 0.8, 0.35, 2]], 0.14, 2);
    rock(2.4, 0.9, 10, [[-0.15, 2.0, 1.2, 1], [0.14, 1.3, 0.8, 2], [0.26, 0.5, 0.3, 2]], 0.18, 2);
  });
  // a still pool: a ragged sheet of water or ice in a dark margin
  part('pool', 83, () => {
    const n = 18, edge = Array.from({ length: n }, (_, k) => { const a = k * 6.2832 / n, r = jit(0.28); return [Math.cos(a) * r, Math.sin(a) * r]; });
    for (let k = 0; k < n; k++) {
      const [x0, z0] = edge[k], [x1, z1] = edge[(k + 1) % n];
      tri([x0 * 3.6, 0.07, z0 * 2.5], [0, 0.07, 0], [x1 * 3.6, 0.07, z1 * 2.5], 5);
      tri([x0 * 3.6, 0.07, z0 * 2.5], [x1 * 3.6, 0.07, z1 * 2.5], [x1 * 4.3, -0.04, z1 * 3.1], 3);
      tri([x0 * 3.6, 0.07, z0 * 2.5], [x1 * 4.3, -0.04, z1 * 3.1], [x0 * 4.3, -0.04, z0 * 3.1], 3);
    }
  });
  // a clump of leafage: many small broken tufts, so a bush or a hedge has a ragged outline and not a pill's
  part('leafclump', 97, () => {
    for (let i = 0; i < 46; i++) {
      const a = rnd() * 6.28, d = Math.sqrt(rnd()) * 0.8, y = 0.2 + rnd() * 0.85 * (1 - d * 0.5);
      const c = [Math.cos(a) * d, y, Math.sin(a) * d], r = 0.2 + rnd() * 0.16, m = y > 0.75 ? 2 : y < 0.4 ? 3 : 1;
      const p = [0, 1, 2, 3].map(k => { const b = k * 1.571 + rnd(); return [c[0] + Math.cos(b) * r, c[1] + (rnd() - 0.5) * r, c[2] + Math.sin(b) * r]; });
      const top = [c[0] + (rnd() - 0.5) * 0.2, c[1] + r * 1.1, c[2] + (rnd() - 0.5) * 0.2];
      for (let k = 0; k < 4; k++) tri(p[k], top, p[(k + 1) % 4], m);
      tri(p[0], p[1], p[2], 3); tri(p[0], p[2], p[3], 3);
    }
  });
  Canvas.updateAll();
  const fs = requireNativeModule('fs');
  fs.writeFileSync(repo + '/tools/gltf/blockbench/production/field_props.bbmodel', Codecs.project.compile({ compressed: false }));
  return Mesh.all.map(m => m.name + ':' + Object.keys(m.faces).length);
}
