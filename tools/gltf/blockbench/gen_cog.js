// Example Brevon war cog (docs/post-demo/NAVAL.md), a look and layout test only: the game does not load it. Run in Blockbench
// through its MCP server (risky_eval) in an empty "free" project:
//   eval(requireNativeModule('fs').readFileSync('<repo>/tools/gltf/blockbench/gen_cog.js','utf8'))('<repo>')
// Metres x16, +Y up, bow toward +Z, waterline at y 0. Style: chunky and heroic with a touch of fantasy (owner, 2026-12-04).
// Boarding shapes the layout: a flat open waist, a 3.2 m gate in each bulwark, stairs to both castles, clutter at the edges only.
// shortcut: the mesh helpers are copied from gen_longship.js; share them in one file once a second ship is kept.
(repo) => {
  const colours = {
    plank: '#6e4a2e', plankDark: '#503420', plankLight: '#85603c', deck: '#b08d5c', deckDark: '#9a7a4e', spar: '#3b2819',
    rope: '#c9b98f', sail: '#e8dfc4', team: '#2a4f9e', teamDark: '#1e3a76', iron: '#555b66', ironLight: '#8b929e',
    gold: '#d0a24a', red: '#9c2f28', glow: '#ffd36a', water: '#2f5f74', foam: '#cfe3e6', man: '#2a62b0', skin: '#c99a76'
  };
  [...Mesh.all].forEach(m => m.remove());
  const tex = {};
  for (const [name, colour] of Object.entries(colours)) {
    let t = Texture.all.find(x => x.name === name);
    if (!t) {
      const c = document.createElement('canvas'); c.width = c.height = 16;
      const g = c.getContext('2d'); g.fillStyle = colour; g.fillRect(0, 0, 16, 16);
      t = new Texture({ name }).fromDataURL(c.toDataURL()).add(false);
    }
    t.render_sides = 'double';
    tex[name] = t;
  }

  let mesh;
  const part = (name, build) => { mesh = new Mesh({ name, vertices: {} }); build(); mesh.init(); };
  const verts = pts => mesh.addVertices(...pts.map(p => p.map(v => +(v * 16).toFixed(3))));
  const poly = (pts, mat) => mesh.addFaces(new MeshFace(mesh, { vertices: verts(pts), texture: tex[mat].uuid }));
  const fan = (centre, rim, mat) => rim.forEach((p, i) => poly([centre, p, rim[(i + 1) % rim.length]], mat));
  const sub = (a, b) => a.map((v, i) => v - b[i]);
  const cross = (a, b) => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]];
  const unit = a => { const l = Math.hypot(...a) || 1; return a.map(v => v / l); };
  const beam = (a, b, w, mat, w2 = w) => {
    const d = unit(sub(b, a)), u = unit(cross(d, Math.abs(d[1]) > 0.9 ? [1, 0, 0] : [0, 1, 0])), v = cross(d, u);
    const ring = (p, k) => [[-1, -1], [1, -1], [1, 1], [-1, 1]].map(([i, j]) => p.map((c, n) => c + (u[n] * i + v[n] * j) * k / 2));
    const A = ring(a, w), B = ring(b, w2);
    for (let i = 0; i < 4; i++) { const j = (i + 1) % 4; poly([A[i], A[j], B[j], B[i]], mat); }
    poly(A, mat); poly([...B].reverse(), mat);
  };
  const path = (pts, w, mat, w2 = w) => {
    for (let i = 0; i + 1 < pts.length; i++) beam(pts[i], pts[i + 1], w + (w2 - w) * i / (pts.length - 1), mat, w + (w2 - w) * (i + 1) / (pts.length - 1));
  };
  const box = (x0, y0, z0, x1, y1, z1, mat) => {
    const v = [[x0, y0, z0], [x1, y0, z0], [x1, y0, z1], [x0, y0, z1], [x0, y1, z0], [x1, y1, z0], [x1, y1, z1], [x0, y1, z1]];
    for (const q of [[0, 1, 2, 3], [4, 5, 6, 7], [0, 1, 5, 4], [2, 3, 7, 6], [1, 2, 6, 5], [3, 0, 4, 7]]) poly(q.map(i => v[i]), mat);
  };

  // ---- the station table: the hull and every deck come from it
  const Z0 = -19, Z1 = 18, BEAM = 13.4, KEEL = -1.7, DECK = 1.8, RAIL = 2.75, FORE = 4.1, AFT = 4.5;
  const FORE_Z = 9, AFT_Z = -9, GATE = 1.6; // the castles' inner faces, and half the boarding gate
  const halfAt = z => {
    const t = (z - (Z0 + Z1) / 2) / ((Z1 - Z0) / 2);
    const end = t > 0 ? 0.7 : 2.7; // a pointed bow, a broad flat stern
    return end + (BEAM / 2 - end) * Math.pow(Math.max(0, 1 - Math.pow(Math.abs(t), 2.6)), 0.7);
  };
  const keelAt = z => { const t = (z - (Z0 + Z1) / 2) / ((Z1 - Z0) / 2); return KEEL + 1.4 * Math.pow(Math.abs(t), 4); };
  const side = (z, s, k) => [k * halfAt(z) * Math.pow(Math.sin(Math.max(0.04, s) * Math.PI / 2), 0.55), keelAt(z) + (DECK - keelAt(z)) * s, z];
  const range = (a, b, n) => Array.from({ length: n + 1 }, (_, i) => a + (b - a) * i / n);
  const zs = range(Z0, Z1, 40);

  part('hull', () => {
    const strakes = 7;
    for (const k of [-1, 1]) {
      const lip = ([x, y, z]) => [x + k * 0.1, y, z];
      for (let n = 0; n < strakes; n++)
        for (let i = 0; i + 1 < zs.length; i++) {
          const a = zs[i], b = zs[i + 1], lo = n / strakes, hi = (n + 1) / strakes;
          poly([lip(side(a, lo, k)), lip(side(b, lo, k)), side(b, hi, k), side(a, hi, k)], ['plankDark', 'plank', 'plankDark', 'plank', 'plankLight', 'plank', 'plankDark'][n]);
          poly([side(a, lo, k), side(b, lo, k), lip(side(b, lo, k)), lip(side(a, lo, k))], 'spar');
        }
      path(zs.map(z => side(z, 1, k)), 0.45, 'spar');   // the wale at deck height
      path(zs.map(z => side(z, 0.55, k).map((v, i) => i === 0 ? v + k * 0.1 : v)), 0.34, 'spar');
      for (let z = -15; z <= 15; z += 3) path(range(0.15, 1, 5).map(s => side(z, s, k).map((v, i) => i === 0 ? v + k * 0.2 : v)), 0.28, 'iron');
    }
    for (let i = 0; i + 1 < zs.length; i++) poly([side(zs[i], 0, -1), side(zs[i], 0, 1), side(zs[i + 1], 0, 1), side(zs[i + 1], 0, -1)], 'spar');
    for (const z of [Z0, Z1]) for (let n = 0; n < strakes; n++) poly([side(z, n / strakes, -1), side(z, n / strakes, 1), side(z, (n + 1) / strakes, 1), side(z, (n + 1) / strakes, -1)], 'plankDark');
  });

  const inner = z => halfAt(z) - 0.3;
  part('main_deck', () => {
    const rows = range(AFT_Z, FORE_Z, 18), strips = 16;
    for (let i = 0; i + 1 < rows.length; i++)
      for (let k = 0; k < strips; k++) {
        const at = (z, f) => [inner(z) * (f * 2 / strips - 1), DECK, z];
        poly([at(rows[i], k), at(rows[i + 1], k), at(rows[i + 1], k + 1), at(rows[i], k + 1)], k % 2 ? 'deck' : 'deckDark');
      }
    box(-1.1, DECK, 1.7, 1.1, DECK + 0.06, 3.9, 'spar'); // the hatch, flush enough to walk over
    for (let x = -0.9; x <= 0.9; x += 0.45) box(x - 0.06, DECK + 0.06, 1.85, x + 0.06, DECK + 0.1, 3.75, 'plankLight');
  });

  part('bulwarks', () => {
    for (const k of [-1, 1]) {
      for (const [a, b] of [[AFT_Z, -GATE], [GATE, FORE_Z]]) {
        const rows = range(a, b, 7), x = z => k * (halfAt(z) - 0.12);
        for (let i = 0; i + 1 < rows.length; i++)
          poly([[x(rows[i]), DECK, rows[i]], [x(rows[i + 1]), DECK, rows[i + 1]], [x(rows[i + 1]), RAIL, rows[i + 1]], [x(rows[i]), RAIL, rows[i]]], 'plank');
        path(rows.map(z => [x(z), RAIL, z]), 0.3, 'spar');
        rows.forEach(z => beam([x(z), DECK, z], [x(z), RAIL + 0.12, z], 0.26, 'spar'));
        // shields hung outboard
        for (let z = a + 0.7; z < b - 0.3; z += 1.35) {
          const cx = x(z) + k * 0.32, cy = DECK + 0.45;
          const rim = r => range(0, 9, 9).map(n => [cx, cy + r * Math.cos(n * Math.PI / 5), z + r * Math.sin(n * Math.PI / 5)]);
          fan([cx, cy, z], rim(0.6), 'iron');
          fan([cx + k * 0.05, cy, z], rim(0.48), Math.round(z) % 2 ? 'team' : 'sail');
          beam([cx, cy, z], [cx + k * 0.22, cy, z], 0.24, 'gold', 0.1);
        }
      }
      for (const z of [-GATE, GATE]) { // the gate posts, tall enough to find at a glance
        const x = k * (halfAt(z) - 0.12);
        beam([x, DECK, z], [x, RAIL + 0.8, z], 0.45, 'spar');
        beam([x, RAIL + 0.8, z], [x, RAIL + 1.15, z], 0.5, 'gold', 0.06);
      }
    }
  });

  // a castle: walls standing a little proud of the hull, a flat deck, merlons all round, a stair down into the waist
  const castle = (name, from, to, top, face) => part(name, () => {
    const rows = range(from, to, 10), w = z => halfAt(z) + 0.3;
    for (let i = 0; i + 1 < rows.length; i++) {
      const a = rows[i], b = rows[i + 1];
      for (const k of [-1, 1]) {
        poly([[k * w(a), DECK, a], [k * w(b), DECK, b], [k * w(b), top, b], [k * w(a), top, a]], i % 2 ? 'plank' : 'plankLight');
        poly([[k * w(a), top, a], [k * w(b), top, b], [k * w(b), top + 0.55, b], [k * w(a), top + 0.55, a]], 'plankDark');
        beam([k * w(a), DECK - 0.2, a], [k * w(a), top + 0.55, a], 0.26, 'spar');
        beam([k * w(a), top + 0.8, a], [k * w(a), top + 1.15, a], 0.55, 'spar'); // merlon
        poly([[k * w(a), top - 0.55, a], [k * w(b), top - 0.55, b], [k * w(b), top - 0.15, b], [k * w(a), top - 0.15, a]].map(p => [p[0] + k * 0.04, p[1], p[2]]), i % 2 ? 'team' : 'gold');
      }
      poly([[-w(a), top, a], [w(a), top, a], [w(b), top, b], [-w(b), top, b]], i % 2 ? 'deck' : 'deckDark');
    }
    path(rows.map(z => [-w(z), DECK + 0.1, z]), 0.4, 'spar'); path(rows.map(z => [w(z), DECK + 0.1, z]), 0.4, 'spar');
    for (const z of [from, to]) {
      const inward = z === face;
      poly([[-w(z), DECK, z], [w(z), DECK, z], [w(z), top, z], [-w(z), top, z]], 'plank');
      for (let x = -w(z); x <= w(z) + 0.01; x += w(z) / 3) {
        beam([x, DECK, z], [x, top, z], 0.26, 'spar');
        if (!inward || x < w(z) / 3) box(x - 0.28, top, z - 0.14, x + 0.28, top + 1.05, z + 0.14, 'spar'); // a gap left at the stair head
      }
    }
  });
  castle('forecastle', FORE_Z, Z1 + 0.4, FORE, FORE_Z);
  castle('sterncastle', Z0 - 0.4, AFT_Z, AFT, AFT_Z);

  part('stairs', () => {
    for (const [z, top, dir] of [[FORE_Z, FORE, -1], [AFT_Z, AFT, 1]]) {
      const steps = 8, run = 2.8, x0 = 1.5, x1 = 3.7;
      for (let i = 0; i < steps; i++) {
        const y = top - (top - DECK) * (i + 0.5) / steps, a = z + dir * run * i / steps, b = z + dir * run * (i + 1) / steps;
        box(x0, y - 0.14, Math.min(a, b), x1, y, Math.max(a, b), i % 2 ? 'deck' : 'plankLight');
      }
      for (const x of [x0, x1]) beam([x, top, z], [x, DECK, z + dir * run], 0.22, 'spar');
    }
    box(-1.6, DECK, AFT_Z - 0.02, 0.2, DECK + 2.1, AFT_Z + 0.12, 'spar'); // the cabin door
    box(-1.4, DECK, AFT_Z + 0.1, 0, DECK + 1.9, AFT_Z + 0.16, 'plankDark');
  });

  // the fantasy touch: a great gilded stag's head over an iron beak, lanterns like beacons
  part('prow', () => {
    path([[0, -0.9, 17.40], [0, 0.3, 19.40], [0, 0.55, 21.20]], 1.1, 'iron', 0.12);
    for (const k of [-1, 1]) path([[k * 0.8, 0.2, 17.60], [k * 0.4, 0.45, 19.20]], 0.35, 'ironLight', 0.1);
    path([[0, 2.4, 18.20], [0, 3.4, 19.50], [0, 4.5, 20.10]], 1.0, 'spar', 0.75);
    beam([0, 4.5, 19.80], [0, 4.55, 21.10], 0.95, 'gold', 0.75);
    beam([0, 4.45, 20.90], [0, 3.9, 21.90], 0.7, 'gold', 0.34);
    for (const k of [-1, 1]) {
      path([[k * 0.35, 4.9, 20.10], [k * 1.3, 5.9, 19.80], [k * 2.1, 7.1, 19.90], [k * 2.2, 8.2, 20.50]], 0.58, 'sail', 0.14); // antlers
      path([[k * 1.3, 5.9, 19.80], [k * 1.2, 6.9, 20.60], [k * 1.35, 7.6, 21.10]], 0.36, 'sail', 0.1);
      path([[k * 2.1, 7.1, 19.90], [k * 2.9, 7.6, 20.20]], 0.34, 'sail', 0.1);
      beam([k * 0.5, 4.75, 20.65], [k * 0.52, 4.75, 20.85], 0.2, 'glow');
      beam([k * 0.45, 4.9, 20.00], [k * 0.9, 5.25, 19.70], 0.25, 'gold', 0.05); // ears
    }
  });

  const MZ = -0.4, TOP = 23, YARD = 20.4, FOOT = 8, W = 16;
  part('mast', () => {
    beam([0, DECK, MZ], [0, TOP, MZ], 0.85, 'spar', 0.4);
    beam([0, DECK, MZ], [0, DECK + 0.5, MZ], 1.5, 'plankDark', 1.3);
    for (const y of [3.2, 5.0]) beam([0, y, MZ], [0, y + 0.22, MZ], 0.9, 'iron');
    // the crow's nest
    const nest = range(0, 9, 9).map(n => [1.15 * Math.cos(n * Math.PI / 5), YARD + 0.8, MZ + 1.15 * Math.sin(n * Math.PI / 5)]);
    fan([0, YARD + 0.8, MZ], nest, 'plankDark');
    nest.forEach((p, i) => { const q = nest[(i + 1) % nest.length]; poly([p, q, [q[0], YARD + 1.7, q[2]], [p[0], YARD + 1.7, p[2]]], i % 2 ? 'plank' : 'team'); });
    path([[-W / 2 - 0.5, YARD, MZ + 0.5], [0, YARD + 0.1, MZ + 0.55], [W / 2 + 0.5, YARD, MZ + 0.5]], 0.42, 'spar');
    beam([0, TOP - 0.5, MZ], [0, FORE + 0.5, Z1], 0.13, 'rope');
    beam([0, TOP - 0.5, MZ], [0, AFT + 0.5, Z0], 0.13, 'rope');
    for (const k of [-1, 1]) for (const z of [-7.8, -6.4]) beam([0, YARD + 0.6, MZ], [k * (halfAt(z) - 0.1), RAIL, z], 0.12, 'rope');
    poly([[0, TOP + 0.1, MZ], [0, TOP + 1.3, MZ], [0, TOP + 0.8, MZ - 3.2]], 'team');
    beam([0, TOP, MZ], [0, TOP + 1.5, MZ], 0.16, 'gold');
  });

  part('sail', () => {
    const cols = 22, rows = 20;
    const at = (u, v, lift = 0) => {
      const belly = 2.2 * Math.sin(Math.PI * (0.06 + 0.88 * u)) * Math.sin(Math.PI * (0.1 + 0.75 * v));
      return [(u - 0.5) * W * (1 - 0.06 * v), YARD - v * (YARD - FOOT), MZ + 0.55 + belly + lift];
    };
    // the arms: a gold chevron on team blue, a pale border
    const colour = (u, v) => u < 0.06 || u > 0.94 || v < 0.08 || v > 0.92 ? 'sail' : Math.abs(v - 0.34 - 0.95 * Math.abs(u - 0.5)) < 0.09 ? 'gold' : u < 0.5 ? 'team' : 'teamDark';
    for (let i = 0; i < cols; i++)
      for (let j = 0; j < rows; j++) {
        const u = i / cols, u2 = (i + 1) / cols, v = j / rows, v2 = (j + 1) / rows;
        poly([at(u, v), at(u2, v), at(u2, v2), at(u, v2)], colour((u + u2) / 2, (v + v2) / 2));
      }
  });

  part('fittings', () => {
    const barrel = (x, z) => { beam([x, DECK, z], [x, DECK + 0.9, z], 0.6, 'plankLight'); beam([x, DECK + 0.2, z], [x, DECK + 0.3, z], 0.64, 'iron'); beam([x, DECK + 0.6, z], [x, DECK + 0.7, z], 0.64, 'iron'); };
    for (const [x, z] of [[-5.5, 8.4], [-4.8, 8.5], [-5.7, 7.6], [-5.6, -8.4]]) barrel(x, z);
    box(5, DECK, -8.5, 6, DECK + 0.65, -7.5, 'plank');
    const lantern = (x, y, z) => { beam([x, y, z], [x, y + 1.3, z], 0.18, 'iron'); box(x - 0.3, y + 1.3, z - 0.3, x + 0.3, y + 1.95, z + 0.3, 'glow'); beam([x, y + 1.95, z], [x, y + 2.35, z], 0.75, 'iron', 0.08); };
    for (const x of [-2.4, 2.4]) lantern(x, AFT + 0.55, Z0 - 0.2);
    // banners on the sterncastle
    for (const k of [-1, 1]) {
      const x = k * (halfAt(AFT_Z) + 0.1);
      beam([x, AFT, AFT_Z - 0.4], [x, AFT + 4.2, AFT_Z - 0.4], 0.18, 'spar');
      poly([[x, AFT + 4.1, AFT_Z - 0.4], [x, AFT + 2.6, AFT_Z - 0.4], [x, AFT + 2.9, AFT_Z - 2.6], [x, AFT + 3.8, AFT_Z - 2.6]], k > 0 ? 'team' : 'red');
    }
    // anchors at the bow, the rudder astern
    for (const k of [-1, 1]) {
      const x = k * (halfAt(12) + 0.45);
      beam([x, 2.2, 12], [x, 0.2, 12], 0.22, 'iron');
      path([[x, 0.8, 11.2], [x, 0.2, 12], [x, 0.8, 12.8]], 0.2, 'iron');
    }
    box(-0.18, -1.5, Z0 - 1.2, 0.18, 1.5, Z0 - 0.1, 'spar');
    // boarding bridges stood up inside the gates, spiked to bite the enemy's deck
    for (const k of [-1, 1]) {
      const x = k * (halfAt(0) - 0.3);
      for (const z of [-1.25, 1.25]) beam([x, RAIL + 0.1, z], [x + k * 0.9, RAIL + 3.0, z], 0.24, 'spar');
      for (let n = 0; n <= 6; n++) { const f = n / 6; beam([x + k * 0.9 * f, RAIL + 0.1 + 2.9 * f, -1.35], [x + k * 0.9 * f, RAIL + 0.1 + 2.9 * f, 1.35], 0.22, n % 2 ? 'plank' : 'plankLight'); }
      beam([x + k * 0.9, RAIL + 3.0, 0], [x + k * 1.75, RAIL + 3.15, 0], 0.3, 'ironLight', 0.04);
      for (const z of [-1.25, 1.25]) beam([x + k * 0.9, RAIL + 3.0, z], [0, 9.5, MZ], 0.07, 'rope');
    }
  });

  part('water', () => {
    box(-20, -0.12, -28, 20, -0.1, 31, 'water');
    for (const k of [-1, 1]) path(zs.map(z => [k * (Math.abs(side(z, (0 - keelAt(z)) / (DECK - keelAt(z)), 1)[0]) + 0.25), -0.05, z]), 0.28, 'foam');
  });

  part('scale_men', () => {
    // a full company of 65 on the waist, at the line spacing the sim uses (Squad.Spacing 1.3 m): the capacity check
    const men = [];
    for (let row = 0; row < 11; row++)
      for (const x of [-4.2, -2.9, -1.6, 1.6, 2.9, 4.2]) if (men.length < 65) men.push([x, DECK, -6.9 + row * 1.3]);
    for (const [x, y, z] of [...men, [0, FORE, 13], [1.2, AFT, -13]]) {
      for (const k of [-1, 1]) beam([x + k * 0.12, y, z], [x + k * 0.12, y + 0.85, z], 0.17, 'spar');
      beam([x, y + 0.85, z], [x, y + 1.5, z], 0.46, 'man');
      beam([x, y + 1.5, z], [x, y + 1.8, z], 0.28, 'skin');
    }
  });

  Canvas.updateAll();
  const dir = repo + '/tools/gltf/blockbench/ships';
  const fs = requireNativeModule('fs');
  fs.mkdirSync(dir, { recursive: true });
  fs.writeFileSync(dir + '/cog_example.bbmodel', Codecs.project.compile());
  const area = (a, b) => range(a, b, 20).slice(0, -1).reduce((s, z) => s + 2 * inner(z + (b - a) / 40) * (b - a) / 20, 0);
  return { faces: Mesh.all.reduce((a, m) => a + Object.keys(m.faces).length, 0), waist: +area(AFT_Z, FORE_Z).toFixed(1), fore: +area(FORE_Z, Z1).toFixed(1), aft: +area(Z0, AFT_Z).toFixed(1) };
}
