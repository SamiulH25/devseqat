// Example Skar longship (docs/post-demo/NAVAL.md), a look test only: the game does not load it. Run in Blockbench through its
// MCP server (risky_eval) in an empty "free" project:
//   eval(requireNativeModule('fs').readFileSync('<repo>/tools/gltf/blockbench/gen_longship.js','utf8'))('<repo>')
// Metres x16, +Y up, bow toward +Z, waterline at y 0. The hull and the flat walkable deck come from the same station table
// (halfAt, railAt, keelAt), as the planned HullDef must.
(repo) => {
  const colours = {
    plank: '#7a5232', plankDark: '#5f3f27', deck: '#a68457', deckDark: '#93734a', spar: '#4c3523', rope: '#c9b98f',
    sail: '#e3d8bb', stripe: '#a8352c', team: '#2a62b0', iron: '#6e737c', gold: '#b8934a', man: '#8a8f99', skin: '#c99a76'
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

  const LEN = 24, BEAM = 6.8, DECK = 0.9, END = 0.86;
  const halfAt = t => Math.max(0.1, BEAM / 2 * Math.pow(1 - Math.pow(Math.abs(t), 2.6), 0.8));
  const railAt = t => 1.55 + 1.7 * Math.pow(Math.abs(t), 4);
  const keelAt = t => -0.85 * (1 - Math.pow(Math.abs(t), 3));
  // the hull's side at station t, s from 0 (keel) to 1 (rail)
  const hullAt = (t, s, side) => [side * halfAt(t) * Math.pow(Math.sin(s * Math.PI / 2), 0.7), keelAt(t) + (railAt(t) - keelAt(t)) * s, t * LEN / 2];

  let mesh;
  const part = (name, build) => { mesh = new Mesh({ name, vertices: {} }); build(); mesh.init(); };
  const verts = pts => mesh.addVertices(...pts.map(p => p.map(v => +(v * 16).toFixed(3))));
  const poly = (pts, mat) => mesh.addFaces(new MeshFace(mesh, { vertices: verts(pts), texture: tex[mat].uuid }));
  const sub = (a, b) => a.map((v, i) => v - b[i]);
  const cross = (a, b) => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]];
  const unit = a => { const l = Math.hypot(...a) || 1; return a.map(v => v / l); };
  // a square timber from a to b, tapering from w to w2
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

  const N = 24, ts = Array.from({ length: N + 1 }, (_, i) => -1 + 2 * i / N);

  part('hull', () => {
    const strakes = 7;
    for (const side of [-1, 1])
      for (let k = 0; k < strakes; k++) {
        const lip = ([x, y, z]) => [x + side * 0.05, y, z]; // each plank's foot stands proud of the one below: clinker built
        for (let i = 0; i < N; i++) {
          const a = ts[i], b = ts[i + 1];
          poly([lip(hullAt(a, k / strakes, side)), lip(hullAt(b, k / strakes, side)), hullAt(b, (k + 1) / strakes, side), hullAt(a, (k + 1) / strakes, side)], k % 2 ? 'plank' : 'plankDark');
          poly([hullAt(a, k / strakes, side), hullAt(b, k / strakes, side), lip(hullAt(b, k / strakes, side)), lip(hullAt(a, k / strakes, side))], 'plankDark'); // the plank's edge, so no daylight shows through
        }
      }
    for (const side of [-1, 1]) path(ts.map(t => hullAt(t, 1, side)), 0.2, 'spar');
    path(ts.map(t => hullAt(t, 0, 1)), 0.22, 'spar');
  });

  // where the flat deck meets the inside of the hull at station t
  const deckHalf = t => {
    const s = (DECK - keelAt(t)) / (railAt(t) - keelAt(t));
    return Math.max(0, halfAt(t) * Math.pow(Math.sin(s * Math.PI / 2), 0.7) - 0.04);
  };
  const deckTs = ts.map(t => t * END);
  part('deck', () => {
    const strips = 10;
    for (let i = 0; i < N; i++)
      for (let k = 0; k < strips; k++) {
        const at = (t, f) => [deckHalf(t) * (f * 2 / strips - 1), DECK, t * LEN / 2];
        poly([at(deckTs[i], k), at(deckTs[i + 1], k), at(deckTs[i + 1], k + 1), at(deckTs[i], k + 1)], k % 2 ? 'deck' : 'deckDark');
      }
    for (const t of [-END, END]) poly([[-deckHalf(t), DECK, t * LEN / 2], [deckHalf(t), DECK, t * LEN / 2], hullAt(t, 1, 1), hullAt(t, 1, -1)], 'plankDark');
  });

  part('stems', () => {
    const bow = [[0, 0, 11.2], [0, 1.7, 12], [0, 3.2, 12.05], [0, 4.2, 12.4], [0, 4.85, 12.95]];
    path(bow, 0.42, 'spar', 0.26);
    // the beast's head: skull, jaws, horns
    beam([0, 4.9, 12.75], [0, 5.0, 13.65], 0.52, 'spar', 0.34);
    beam([0, 4.65, 13.0], [0, 4.45, 13.7], 0.24, 'spar', 0.14);
    for (const s of [-1, 1]) {
      beam([s * 0.16, 5.15, 12.85], [s * 0.34, 5.75, 12.35], 0.14, 'gold', 0.03);
      beam([s * 0.27, 5.05, 13.15], [s * 0.29, 5.08, 13.3], 0.1, 'gold');
    }
    path([[0, 0, -11.2], [0, 1.7, -12], [0, 3.3, -12.1], [0, 4.4, -12.4], [0, 4.9, -11.85], [0, 4.55, -11.45], [0, 4.2, -11.7]], 0.4, 'spar', 0.12);
  });

  const MZ = 0.6, TOP = 12.4, YARD = 11.4, FOOT = 4.4, W = 9.6;
  part('mast', () => {
    beam([0, DECK, MZ], [0, TOP, MZ], 0.36, 'spar', 0.2);
    beam([0, DECK, MZ], [0, DECK + 0.45, MZ], 0.8, 'plankDark');
    beam([-W / 2 - 0.3, YARD, MZ + 0.25], [W / 2 + 0.3, YARD, MZ + 0.25], 0.2, 'spar');
    beam([0, TOP, MZ], [0, 4.7, 12.4], 0.05, 'rope');
    beam([0, TOP, MZ], [0, 4.5, -12.2], 0.05, 'rope');
    for (const s of [-1, 1]) {
      for (const t of [-0.12, -0.22]) beam([0, TOP - 0.4, MZ], hullAt(t, 1, s), 0.045, 'rope');
      beam([s * W / 2 * 0.92, FOOT, MZ + 0.55], hullAt(-0.5, 1, s), 0.04, 'rope');
    }
    poly([[0, TOP + 0.05, MZ], [0, TOP + 0.75, MZ], [0, TOP + 0.45, MZ - 1.7]], 'team');
  });

  part('sail', () => {
    const cols = 12, rows = 8;
    const at = (i, j) => {
      const u = i / cols, v = j / rows;
      const belly = 1.5 * Math.sin(Math.PI * u) * Math.sin(Math.PI * (0.15 + 0.7 * v));
      return [(u - 0.5) * W * (1 - 0.08 * v), YARD - v * (YARD - FOOT), MZ + 0.25 + belly];
    };
    for (let i = 0; i < cols; i++)
      for (let j = 0; j < rows; j++) poly([at(i, j), at(i + 1, j), at(i + 1, j + 1), at(i, j + 1)], i % 4 < 2 ? 'stripe' : 'sail');
  });

  part('oars_shields', () => {
    for (const side of [-1, 1])
      for (let k = 0; k < 13; k++) {
        const t = -0.66 + k * 0.11;
        const port = hullAt(t, 0.72, side), tip = [port[0] + side * 3.0, -0.15, port[2] - 0.5];
        beam(port, tip, 0.09, 'rope');
        beam(tip, [tip[0] + side * 0.75, -0.4, tip[2] - 0.12], 0.22, 'plankDark', 0.3);
        // a round shield hung on the rail, face outward
        const c = hullAt(t + 0.055, 0.9, side), x = c[0] + side * 0.24;
        const ring = r => Array.from({ length: 10 }, (_, n) => [x, c[1] + r * Math.cos(n * Math.PI / 5), c[2] + r * Math.sin(n * Math.PI / 5)]);
        const rim = ring(0.46); // a fan: a mesh face takes four corners at most
        for (let n = 0; n < rim.length; n++) poly([[x, c[1], c[2]], rim[n], rim[(n + 1) % rim.length]], k % 2 ? 'team' : 'sail');
        beam([x, c[1], c[2]], [x + side * 0.1, c[1], c[2]], 0.2, 'iron', 0.1);
      }
    // the steering oar, on the right-hand side aft
    path([[-2.0, 2.5, -9.2], [-2.55, 1.0, -9.35], [-2.75, -0.9, -9.7]], 0.16, 'spar');
    beam([-2.65, 0, -9.5], [-2.85, -1.2, -9.85], 0.4, 'plankDark', 0.55);
    beam([-2.0, 2.5, -9.2], [-1.1, 2.45, -9.1], 0.09, 'spar');
  });

  // a 1.75 m man for scale (delete before any export)
  part('scale_man', () => {
    const x = 1.2, z = -4;
    for (const s of [-1, 1]) beam([x + s * 0.12, DECK, z], [x + s * 0.12, DECK + 0.85, z], 0.17, 'spar');
    beam([x, DECK + 0.85, z], [x, DECK + 1.5, z], 0.42, 'team');
    beam([x, DECK + 1.5, z], [x, DECK + 1.78, z], 0.26, 'skin');
  });

  Canvas.updateAll();
  const dir = repo + '/tools/gltf/blockbench/ships';
  const fs = requireNativeModule('fs');
  fs.mkdirSync(dir, { recursive: true });
  fs.writeFileSync(dir + '/longship_example.bbmodel', Codecs.project.compile());
  const area = deckTs.slice(0, -1).reduce((a, t, i) => a + (deckHalf(t) + deckHalf(deckTs[i + 1])) * (deckTs[i + 1] - t) * LEN / 2, 0);
  return { parts: Mesh.all.length, faces: Mesh.all.reduce((a, m) => a + Object.keys(m.faces).length, 0), deckArea: +area.toFixed(1), deckLength: +(2 * END * LEN / 2).toFixed(1) };
}
