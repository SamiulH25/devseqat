// Every hull in Data/ships.json (docs/post-demo/NAVAL.md), written to Data/meshes/ships.bin (what the game draws) and to
// production/ships.bbmodel (to look at). Run in Blockbench through its MCP server (risky_eval) with an empty "free" project open:
//   eval(requireNativeModule('fs').readFileSync('<repo>/tools/gltf/blockbench/gen_ships.js','utf8'))('<repo>')
// Metres, +Y up, bow +Z, waterline y 0. The deck outline is the sim's own (Vessel.HalfAt) and men walk anywhere inside it, so
// nothing solid stands on it below head height: castles ride on posts, clutter hugs the rail. Masts and sails are the game's.
// shortcut: the bin is written from these meshes, so a hand edit in Blockbench does not reach the game; change the script.
(repo) => {
  const fs = requireNativeModule('fs');
  const hulls = JSON.parse(fs.readFileSync(repo + '/Data/ships.json', 'utf8').replace(/^\s*\/\/.*$/gm, '')).hulls;
  const colours = {
    plank: '#6e4a2e', plankDark: '#503420', plankLight: '#85603c', deck: '#b08d5c', deckDark: '#9a7a4e', spar: '#3b2819',
    rope: '#c9b98f', cloth: '#e3d8bb', iron: '#555b66', ironLight: '#8b929e', gold: '#d0a24a', red: '#9c2f28',
    reed: '#b79b4e', reedDark: '#8f7838', green: '#2f6b52', white: '#d9d4c4', clay: '#a5603a', team: '#ffffff'
  };
  const TEAM = new Set(['team']); // painted the side's colour by the game
  const tex = {};
  for (const [name, colour] of Object.entries(colours)) {
    let t = Texture.all.find(x => x.name === name);
    if (!t) {
      const c = document.createElement('canvas'); c.width = c.height = 16;
      const g = c.getContext('2d'); g.fillStyle = name === 'team' ? '#2a62b0' : colour; g.fillRect(0, 0, 16, 16);
      t = new Texture({ name }).fromDataURL(c.toDataURL()).add(false);
    }
    t.render_sides = 'double';
    tex[name] = t;
  }
  [...Mesh.all].forEach(m => m.remove());

  const sub = (a, b) => a.map((v, i) => v - b[i]);
  const dot = (a, b) => a[0] * b[0] + a[1] * b[1] + a[2] * b[2];
  const cross = (a, b) => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]];
  const unit = a => { const l = Math.hypot(...a) || 1; return a.map(v => v / l); };
  const mean = pts => [0, 1, 2].map(k => pts.reduce((s, p) => s + p[k], 0) / pts.length);
  const range = (a, b, n) => Array.from({ length: n + 1 }, (_, i) => a + (b - a) * i / n);

  const style = {
    Skar: { skin: ['plankDark', 'plank'], lap: 0.07, sheer: 1.9, trim: 'spar' },
    Brevon: { skin: ['plank', 'plankDark', 'plankLight'], lap: 0.02, sheer: 0.9, trim: 'spar' },
    Brinemere: { skin: ['plankDark', 'plankDark', 'green'], lap: 0.02, sheer: 0.5, trim: 'gold' },
    Qadir: { skin: ['plankLight', 'plank', 'white'], lap: 0.02, sheer: 1.5, trim: 'red' },
    Naryn: { skin: ['plank', 'plankLight'], lap: 0.04, sheer: 0.7, trim: 'spar' },
    Vespra: { skin: ['plank', 'plank', 'red'], lap: 0.02, sheer: 0.8, trim: 'gold' }
  };

  const bins = new Map(), stats = {};
  const build = h => {
    const st = style[h.people], HL = h.length / 2, HB = h.beam / 2, D = h.deck, KEEL = -Math.min(1.4, 0.5 + h.draft * 0.35), RAIL = 0.8;
    const reed = h.id === 'reed_skiff';
    const out = [];
    const mesh = new Mesh({ name: 'ship_' + h.id, vertices: {} });
    // a face turned so its front looks away from `inside`
    const poly = (pts, mat, inside) => {
      let n = unit(cross(sub(pts[1], pts[0]), sub(pts[2], pts[0])));
      if (dot(n, sub(mean(pts), inside)) < 0) { pts = [...pts].reverse(); n = n.map(v => -v); }
      mesh.addFaces(new MeshFace(mesh, { vertices: mesh.addVertices(...pts.map(p => p.map(v => +(v * 16).toFixed(3)))), texture: tex[mat].uuid }));
      for (let i = 1; i + 1 < pts.length; i++) for (const p of [pts[0], pts[i], pts[i + 1]]) out.push([p, n, mat]);
    };
    const beam = (a, b, w, mat, w2 = w) => {
      const d = unit(sub(b, a)), u = unit(cross(d, Math.abs(d[1]) > 0.9 ? [1, 0, 0] : [0, 1, 0])), v = cross(d, u);
      const ring = (p, k) => [[-1, -1], [1, -1], [1, 1], [-1, 1]].map(([i, j]) => p.map((c, n) => c + (u[n] * i + v[n] * j) * k / 2));
      const A = ring(a, w), B = ring(b, w2), mid = mean([a, b]);
      for (let i = 0; i < 4; i++) { const j = (i + 1) % 4; poly([A[i], A[j], B[j], B[i]], mat, mid); }
      poly(A, mat, mid); poly(B, mat, mid);
    };
    const path = (pts, w, mat, w2 = w) => {
      for (let i = 0; i + 1 < pts.length; i++) beam(pts[i], pts[i + 1], w + (w2 - w) * i / (pts.length - 1), mat, w + (w2 - w) * (i + 1) / (pts.length - 1));
    };
    const halfAt = z => HB * (1 - 0.6 * Math.min(1, Math.max(0, (Math.abs(z) / HL - 0.6) / 0.4)));
    const zs = [...range(-HL, HL, 20)];
    // the side: from the keel (s 0) out to the deck's edge (s 1)
    const side = (z, s, k) => [k * halfAt(z) * (0.35 + 0.65 * Math.pow(Math.sin(s * Math.PI / 2), 0.6)), KEEL + (D - KEEL) * s, z];

    const strakes = reed ? 4 : 5;
    for (const k of [-1, 1])
      for (let n = 0; n < strakes; n++) {
        const mat = reed ? (n % 2 ? 'reed' : 'reedDark') : st.skin[n % st.skin.length];
        const lip = p => [p[0] + k * st.lap, p[1], p[2]];
        for (let i = 0; i + 1 < zs.length; i++) {
          const a = zs[i], b = zs[i + 1], lo = n / strakes, hi = (n + 1) / strakes;
          poly([lip(side(a, lo, k)), lip(side(b, lo, k)), side(b, hi, k), side(a, hi, k)], mat, [0, D * 0.5, (a + b) / 2]);
        }
      }
    for (const z of [-HL, HL]) poly([side(z, 0, -1), side(z, 0, 1), side(z, 1, 1), side(z, 1, -1)], 'plankDark', [0, D / 2, 0]);
    // the deck, in strips fore and aft
    for (let i = 0; i + 1 < zs.length; i++)
      for (let k = 0; k < 8; k++) {
        const at = (z, f) => [halfAt(z) * (f / 4 - 1), D, z];
        poly([at(zs[i], k), at(zs[i + 1], k), at(zs[i + 1], k + 1), at(zs[i], k + 1)], reed ? (k % 2 ? 'reed' : 'reedDark') : k % 2 ? 'deck' : 'deckDark', [0, D - 1, zs[i]]);
      }
    // rail with the boarding gate amidships (Vessel.Gate), and the wale under it
    for (const k of [-1, 1]) {
      const at = (z, up) => [k * (halfAt(z) - 0.06), D + up, z];
      for (const [a, b] of [[-HL, -1.6], [1.6, HL]]) {
        const rows = range(a, b, 6);
        path(rows.map(z => at(z, RAIL)), 0.18, st.trim);
        rows.forEach(z => beam(at(z, 0), at(z, RAIL), 0.14, 'spar'));
      }
      for (const z of [-1.6, 1.6]) beam(at(z, 0), at(z, RAIL + 0.5), 0.26, 'spar', 0.2);
      path(zs.map(z => side(z, 1, k)), 0.3, reed ? 'rope' : 'spar');
      path(zs.map(z => side(z, 0.72, k).map((v, i) => i === 0 ? v + k * 0.08 : v)), 0.16, 'team');
    }
    // stem and stern posts, sweeping up
    const tip = st.sheer + RAIL;
    for (const e of [-1, 1]) path([[0, KEEL, e * (HL - 0.4)], [0, D * 0.4, e * (HL + 0.5)], [0, D + 0.4, e * (HL + 0.8)], [0, D + tip, e * (HL + 0.7)]], 0.5, reed ? 'reed' : 'spar', 0.26);

    const board = (z0, z1, y, mat, half) => { for (const [a, b] of [[z0, z1]]) poly([[-half(a), y, a], [half(a), y, a], [half(b), y, b], [-half(b), y, b]], mat, [0, y - 1, (a + b) / 2]); };

    if (h.oars >= 3 && !reed) { // banks of oars, down to the water
      const step = 1.7;
      for (const k of [-1, 1]) for (let z = -HL * 0.62; z <= HL * 0.62; z += step) {
        if (Math.abs(z) < 1.8) continue;
        const root = [k * halfAt(z), D - 0.25, z], blade = [k * (halfAt(z) + 3), -0.15, z - 0.5];
        beam(root, blade, 0.09, 'plankLight');
        beam(blade, [blade[0] + k * 0.55, blade[1] - 0.2, blade[2] - 0.1], 0.3, 'plankLight', 0.2);
      }
    }
    if (h.ram >= 0.8) { // the bronze-shod spur
      path([[0, 0.1, HL - 0.6], [0, 0.15, HL + 1.4 + h.ram]], 0.7, 'iron', 0.12);
      beam([0, 0.15, HL + 0.6], [0, 0.15, HL + 1.1], 0.8, 'gold', 0.6);
    }

    if (h.people === 'Skar') {
      // shields along the rail, a beast's head at the stem and a curled tail astern
      for (const k of [-1, 1]) for (let z = -HL * 0.7, n = 0; z <= HL * 0.7; z += 1.5, n++) {
        if (Math.abs(z) < 2.2) continue;
        const x = k * (halfAt(z) + 0.14), y = D + 0.35;
        const rim = r => range(0, 7, 7).map(i => [x, y + r * Math.cos(i * Math.PI / 4), z + r * Math.sin(i * Math.PI / 4)]);
        const disc = (cx, r, mat) => rim(r).forEach((p, i, all) => poly([[cx, y, z], [cx, p[1], p[2]], [cx, all[(i + 1) % 8][1], all[(i + 1) % 8][2]]], mat, [cx - k, y, z]));
        disc(x, 0.55, n % 2 ? 'team' : 'cloth');
        beam([x, y, z], [x + k * 0.14, y, z], 0.22, 'iron', 0.08);
      }
      const top = D + tip, big = h.id === 'great_drake' ? 1.5 : 1;
      path([[0, top, HL + 0.7], [0, top + 0.7 * big, HL + 1.0], [0, top + 0.9 * big, HL + 1.7 * big]], 0.5 * big, 'gold', 0.3);
      beam([0, top + 0.7 * big, HL + 1.6 * big], [0, top + 0.35 * big, HL + 2.2 * big], 0.3 * big, 'red', 0.1);
      for (const k of [-1, 1]) path([[k * 0.2, top + 0.9 * big, HL + 1.1], [k * 0.7 * big, top + 1.6 * big, HL + 0.7]], 0.2, 'cloth', 0.05);
      path([[0, top, -HL - 0.7], [0, top + 0.8, -HL - 0.9], [0, top + 1.0, -HL - 0.3], [0, top + 0.5, -HL - 0.1]], 0.34, 'spar', 0.14);
    }

    if (h.people === 'Brevon') {
      // fighting castles on posts over bow and stern: head room under them
      const castle = (z0, z1, y) => {
        const half = z => halfAt(z) + 0.25;
        board(z0, z1, y, 'plankLight', half);
        for (const k of [-1, 1]) {
          for (const z of [z0, z1]) beam([k * (halfAt(z) - 0.15), D, z], [k * (halfAt(z) - 0.15), y, z], 0.3, 'spar');
          poly([[k * half(z0), y - 0.35, z0], [k * half(z1), y - 0.35, z1], [k * half(z1), y + 0.35, z1], [k * half(z0), y + 0.35, z0]], 'team', [0, y, (z0 + z1) / 2]);
          for (const z of range(z0, z1, 4)) beam([k * half(z), y + 0.35, z], [k * half(z), y + 0.9, z], 0.5, 'plankDark');
          path([[k * half(z0), y - 0.35, z0], [k * half(z1), y - 0.35, z1]], 0.22, 'gold');
        }
        for (const z of [z0, z1]) path([[-half(z), y + 0.2, z], [half(z), y + 0.2, z]], 0.3, 'spar');
      };
      const tall = h.id === 'castled_cog' ? 3.9 : 3;
      if (h.id !== 'balinger') castle(HL * 0.68, HL + 0.3, D + tall);
      castle(-HL - 0.3, -HL * 0.66, D + (h.id === 'balinger' ? 2.7 : tall + 0.4));
      beam([0, D + tip, HL + 0.7], [0, D + tip + 0.9, HL + 1.1], 0.5, 'gold', 0.1);
      beam([0, -1, -HL - 0.9], [0, D + 0.4, -HL - 0.9], 0.3, 'spar'); // the rudder
    }

    if (h.people === 'Brinemere' || h.people === 'Vespra') {
      // a striped awning over the helm, a gilded finial
      const z0 = -HL + 0.4, z1 = -HL * 0.72, y = D + 2.7;
      for (let i = 0; i < 6; i++) {
        const w = z => halfAt(z) * (i / 3 - 1), w2 = z => halfAt(z) * ((i + 1) / 3 - 1);
        poly([[w(z0), y, z0], [w2(z0), y, z0], [w2(z1), y + 0.2, z1], [w(z1), y + 0.2, z1]], i % 2 ? 'team' : 'cloth', [0, y - 2, z0]);
      }
      for (const k of [-1, 1]) for (const z of [z0, z1]) beam([k * (halfAt(z) - 0.12), D, z], [k * (halfAt(z) - 0.12), y + (z === z1 ? 0.2 : 0), z], 0.14, 'gold');
      beam([0, D + tip, HL + 0.7], [0, D + tip + 0.8, HL + 1.2], 0.45, 'gold', 0.08);
    }
    if (h.people === 'Brinemere' && h.id === 'lagoon_barge')
      for (const k of [-1, 1]) for (let z = -HL * 0.55; z <= HL * 0.55; z += 2.2) beam([k * (halfAt(z) + 0.3), 0.1, z - 0.8], [k * (halfAt(z) + 0.3), 0.1, z + 0.8], 0.7, 'reedDark'); // fenders

    if (h.people === 'Qadir') {
      // painted eyes, a high carved stern with lamps
      for (const k of [-1, 1]) {
        const z = HL * 0.72, x = k * (halfAt(z) + 0.1), y = D - 0.35;
        beam([x, y, z - 0.45], [x, y, z + 0.45], 0.5, 'white', 0.1);
        beam([x + k * 0.06, y, z - 0.2], [x + k * 0.06, y, z + 0.05], 0.28, 'spar');
        const lz = -HL + 0.4;
        beam([k * (halfAt(lz) - 0.2), D + RAIL, lz], [k * (halfAt(lz) - 0.2), D + 2.4, lz], 0.12, 'spar');
        beam([k * (halfAt(lz) - 0.2), D + 2.4, lz], [k * (halfAt(lz) - 0.2), D + 2.85, lz], 0.45, 'gold', 0.2);
      }
      path([[0, D + tip, -HL - 0.7], [0, D + tip + 0.9, -HL - 1.4], [0, D + tip + 1.7, -HL - 1.1]], 0.4, 'red', 0.12);
      path([[0, D + tip, HL + 0.7], [0, D + tip + 0.4, HL + 2.2]], 0.3, 'spar', 0.08);
    }

    if (h.id === 'horse_barge') // a pen of tall rails down both sides, and a felt-roofed tent astern on posts
      for (const k of [-1, 1]) for (const [a, b] of [[-HL * 0.6, -1.8], [1.8, HL * 0.6]]) {
        path([[k * (halfAt(a) - 0.06), D + 1.5, a], [k * (halfAt(b) - 0.06), D + 1.5, b]], 0.14, 'spar');
        for (const z of range(a, b, 4)) beam([k * (halfAt(z) - 0.06), D + RAIL, z], [k * (halfAt(z) - 0.06), D + 1.55, z], 0.12, 'spar');
      }
    if (h.people === 'Naryn') // horsetail standards at the stern
      for (const k of [-1, 1]) {
        const z = -HL + 0.5, x = k * (halfAt(z) - 0.2);
        beam([x, D, z], [x, D + 3.4, z], 0.12, 'spar');
        beam([x, D + 3.2, z], [x, D + 2.2, z], 0.25, 'cloth', 0.6);
        beam([x, D + 3.4, z], [x, D + 3.65, z], 0.2, 'gold', 0.05);
      }

    if (h.pots > 0) // fire-pots racked against the rail
      for (const k of [-1, 1]) for (let i = 0; i < Math.min(4, h.pots); i++) {
        const z = -HL * 0.55 + i * 0.55, x = k * (halfAt(z) - 0.35);
        beam([x, D, z], [x, D + 0.3, z], 0.32, 'clay', 0.44);
        beam([x, D + 0.3, z], [x, D + 0.55, z], 0.44, 'clay', 0.16);
      }
    for (const k of [-1, 1]) { // the side's banner at the stern, whoever built her
      const z = -HL * 0.86, x = k * (halfAt(z) + 0.2);
      poly([[x, D + 0.5, z - 0.7], [x, D + 0.5, z + 0.7], [x, D - 0.7, z + 0.7], [x, D - 1.0, z], [x, D - 0.7, z - 0.7]], 'team', [0, D, z]);
    }

    mesh.init();

    const buf = Buffer.alloc(out.length * 36);
    out.forEach(([p, n, mat], i) => {
      const o = i * 36;
      [p[0], p[1], p[2], n[0], n[1], n[2], TEAM.has(mat) ? 1 : 0, 0].forEach((v, j) => buf.writeFloatLE(v, o + j * 4));
      const c = colours[mat];
      [1, 3, 5].forEach((at, j) => buf[o + 32 + j] = parseInt(c.slice(at, at + 2), 16));
      buf[o + 35] = 255;
    });
    bins.set(mesh.name, buf);
    stats[h.id] = out.length / 3;
  };
  hulls.forEach(build);

  const chunks = [Buffer.alloc(12)];
  chunks[0].write('IMSH', 0, 'ascii'); chunks[0].writeUInt32LE(1, 4); chunks[0].writeUInt32LE(bins.size, 8);
  for (const [name, data] of bins) {
    const head = Buffer.alloc(2 + name.length + 4);
    head.writeUInt16LE(name.length, 0); head.write(name, 2, 'utf8'); head.writeUInt32LE(data.length / 36, 2 + name.length);
    chunks.push(head, data);
  }
  fs.writeFileSync(repo + '/Data/meshes/ships.bin', Buffer.concat(chunks));
  Canvas.updateAll();
  fs.writeFileSync(repo + '/tools/gltf/blockbench/production/ships.bbmodel', Codecs.project.compile());
  return stats;
}
