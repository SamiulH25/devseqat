// Every hull in Data/ships.json (docs/post-demo/NAVAL.md): writes Data/meshes/ships.bin (what the game draws), Data/meshes/ships_tex.png
// (their painted textures) and production/ships.bbmodel (to look at). Run in Blockbench through its MCP server (risky_eval) with an
// empty "free" project open:
//   eval(requireNativeModule('fs').readFileSync('<repo>/tools/gltf/blockbench/gen_ships.js','utf8'))('<repo>')
// Metres, +Y up, bow +Z, waterline y 0. The deck from -length/2 to length/2 is the sim's own outline (Vessel.HalfAt) and men walk
// anywhere inside it, so nothing solid stands on it below head height (flat things only): castles ride on posts (the game raises the
// deck under them to their floor and draws the stair up: Vessel.Rise, BattleScreen.Sea.cs), clutter hugs the
// rail. Stem and stern run on past the deck to a point. Sails and yards are the game's (BattleScreen.Sails.cs); masts are here.
// shortcut: the bin is written from these meshes, so a hand edit in Blockbench does not reach the game; change the script.
(repo) => {
  const fs = requireNativeModule('fs');
  const hulls = JSON.parse(fs.readFileSync(repo + '/Data/ships.json', 'utf8').replace(/^\s*\/\/.*$/gm, '')).hulls;
  let seed = 1;
  const rnd = () => (seed = (seed * 48271) % 2147483647) / 2147483647;

  // ---- textures: 64 px grey tiles of 2 m, multiplied over the colour at twice their value (128 = unchanged) ----
  const TILES = ['deck', 'planks', 'lap', 'grain', 'canvas', 'iron', 'rope', 'carve', 'boards', 'reeds', 'scales', 'tar', 'paint', 'thatch', 'weave', 'plain'];
  const FIRST = 104; // first free cell of the painted atlas (Data/meshes/units3d_tex.png is 8x16 cells, rows 13-15 free)
  const sheet = document.createElement('canvas'); sheet.width = 512; sheet.height = 192;
  const g = sheet.getContext('2d');
  const paint = (name, fn) => {
    const i = TILES.indexOf(name), ox = (i % 8) * 64, oy = Math.floor(i / 8) * 64, img = g.createImageData(64, 64);
    seed = 97 + i * 131;
    const noise = Array.from({ length: 4096 }, () => rnd() - 0.5);
    const lines = Array.from({ length: 64 }, () => rnd() - 0.5);
    for (let y = 0; y < 64; y++) for (let x = 0; x < 64; x++) {
      const v = Math.max(20, Math.min(235, Math.round(fn(x, y, noise[y * 64 + x], lines))));
      const o = (y * 64 + x) * 4;
      img.data[o] = img.data[o + 1] = img.data[o + 2] = v; img.data[o + 3] = 255;
    }
    g.putImageData(img, ox, oy);
  };
  const hash = (a, b) => { const s = Math.sin(a * 127.1 + b * 311.7) * 43758.5453; return s - Math.floor(s); };
  // boards 8 px wide: a dark seam, a light edge, grain along them, a butt joint with two nails, each board its own tone
  const boards = (across, along, n, L) => {
    const b = Math.floor(across / 8), e = across % 8, joint = Math.floor(hash(b, 3) * 64), d = (along - joint + 64) % 64;
    if (e === 0) return 74;
    if (d === 0) return 80;
    if ((d === 2 || d === 62) && (e === 2 || e === 6)) return 64;
    return 130 + (hash(b, 1) - 0.5) * 34 + L[(across * 3 + b) % 64] * 20 * (hash(b, Math.floor(along / 9 + across)) > 0.25 ? 1 : 0.2) + n * 9 + (e === 1 ? 16 : e === 7 ? -8 : 0);
  };
  paint('deck', (x, y, n, L) => { // broad quiet boards, half a metre: wide soft seams, since a thin dark one breaks into dots at a distance
    const b = Math.floor(x / 16), e = x % 16, d = (y - Math.floor(hash(b, 3) * 64) + 64) % 64;
    if (e < 3) return 110;
    if (d < 2) return 114;
    return 133 + (hash(b, 1) - 0.5) * 20 + L[(b * 17 + Math.floor(x / 3)) % 64] * 8;
  });
  paint('planks', (x, y, n, L) => boards(y, x, n, L));
  paint('lap', (x, y, n, L) => { // four overlapping strakes: a shadow under each lip, a lit edge, rivets
    const e = y % 16;
    if (e >= 14) return 66;
    if (e === 0) return 176;
    if (e === 11 && x % 8 === 3) return 188;
    if (e === 12 && x % 8 === 3) return 62;
    return 134 - e * 1.2 + L[(y * 7) % 64] * 22 + n * 12 + (hash(Math.floor(y / 16), Math.floor(x / 21)) - 0.5) * 18;
  });
  paint('grain', (x, y, n, L) => 130 + L[x] * 38 + (L[(x * 5 + Math.floor(y / 11)) % 64]) * 14 + n * 8);
  paint('canvas', (x, y, n) => (x % 16 === 0 ? 96 : x % 16 === 1 || x % 16 === 15 ? (y % 4 < 2 ? 160 : 112) : 133 + ((x + y) % 2 ? 5 : -5) + n * 12 + Math.sin(x * 0.2 + y * 0.09) * 6));
  paint('iron', (x, y, n) => { const r = (x % 16 - 8) ** 2 + (y % 16 - 8) ** 2; return r < 5 ? 190 - r * 8 : r < 10 ? 78 : 126 + n * 34 + Math.sin(x * 0.35) * 8; });
  paint('rope', (x, y, n) => { const t = (x + y * 2) % 10; return t < 2 ? 80 : t < 4 ? 170 : 130 + n * 20; });
  paint('carve', (x, y, n) => { // two ribbons plaited, bordered
    if (y < 3 || y > 60) return 170; if (y < 6 || y > 57) return 70;
    const a = 32 + Math.sin(x * Math.PI / 16) * 18, b = 32 - Math.sin(x * Math.PI / 16) * 18, over = Math.floor(x / 16) % 2;
    const first = over ? a : b, second = over ? b : a;
    if (Math.abs(y - first) < 5) return Math.abs(y - first) < 3 ? 178 : 80;
    if (Math.abs(y - second) < 5) return Math.abs(y - second) < 3 ? 156 : 76;
    return 104 + n * 14;
  });
  paint('boards', (x, y, n, L) => boards(x, y, n, L));
  paint('reeds', (x, y, n, L) => (y % 21 < 3 ? (y % 21 === 1 ? 174 : 74) : x % 4 === 0 ? 82 : 134 + L[x] * 44 + n * 16));
  paint('scales', (x, y, n) => { const row = Math.floor(y / 8), sx = (x + (row % 2) * 5) % 10, d = Math.hypot(sx - 5, (y % 8) - 1); return d > 6.4 ? 66 : d > 5 ? 172 : 124 + (y % 8) * 4 + n * 12; });
  paint('tar', (x, y, n, L) => 112 + n * 46 + L[(y * 3) % 64] * 20 + (hash(Math.floor(x / 5), Math.floor(y / 4)) > 0.86 ? 52 : 0));
  paint('paint', (x, y, n) => (hash(Math.floor(x / 3), Math.floor(y / 2)) > 0.95 ? 90 : 134 + n * 12));
  paint('thatch', (x, y, n, L) => (y % 12 === 0 ? 76 : 130 + L[x] * 50 + n * 22 - (y % 12) * 2));
  paint('weave', (x, y, n) => ((Math.floor(x / 4) + Math.floor(y / 4)) % 2 ? 150 : 108) + n * 14);
  paint('plain', (x, y, n) => 128 + n * 6);
  fs.writeFileSync(repo + '/Data/meshes/ships_tex.png', Buffer.from(sheet.toDataURL('image/png').split(',')[1], 'base64'));

  const colours = {
    plank: '#6d4529', plankDark: '#4a2d1a', plankLight: '#8a5f38', tar: '#2a211b', deck: '#b98f5a', deckDark: '#a47d4c', spar: '#573820',
    black: '#1c1612', rope: '#b9a477', cloth: '#e6dabb', iron: '#59606c', steel: '#9aa3b0', gold: '#d9a63f', red: '#a3302a',
    reed: '#c0a251', reedDark: '#957a36', green: '#2f6f55', white: '#e4ded0', clay: '#a85f37', bone: '#d9ceb0', eye: '#f4d24a',
    blue: '#2d5d86', felt: '#c9bb9a', team: '#ffffff'
  };
  const METAL = new Set(['iron', 'steel', 'gold']);
  const rgb = c => [1, 3, 5].map(i => parseInt(c.slice(i, i + 2), 16));

  // Blockbench textures only to look at the models with
  const tex = {};
  for (const [name, colour] of Object.entries(colours)) {
    let t = Texture.all.find(x => x.name === name);
    if (!t) {
      const c = document.createElement('canvas'); c.width = c.height = 16;
      const cg = c.getContext('2d'); cg.fillStyle = name === 'team' ? '#2a62b0' : colour; cg.fillRect(0, 0, 16, 16);
      t = new Texture({ name }).fromDataURL(c.toDataURL()).add(false);
    }
    t.render_sides = 'double';
    tex[name] = t;
  }
  [...Mesh.all].forEach(m => m.remove());

  // ---- vectors ----
  const add = (a, b) => [a[0] + b[0], a[1] + b[1], a[2] + b[2]];
  const sub = (a, b) => [a[0] - b[0], a[1] - b[1], a[2] - b[2]];
  const mul = (a, k) => [a[0] * k, a[1] * k, a[2] * k];
  const dot = (a, b) => a[0] * b[0] + a[1] * b[1] + a[2] * b[2];
  const cross = (a, b) => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]];
  const len = a => Math.hypot(a[0], a[1], a[2]);
  const unit = a => mul(a, 1 / (len(a) || 1));
  const lerp = (a, b, t) => add(a, mul(sub(b, a), t));
  const clamp = (v, a, b) => Math.min(b, Math.max(a, v));
  const range = (a, b, n) => Array.from({ length: n + 1 }, (_, i) => a + (b - a) * i / n);

  const style = {
    Skar: { skin: ['plankDark', 'plank'], lap: 0.09, sheer: 2.0, trim: 'spar', skinTex: 'lap', band: 'carve', accent: 'gold' },
    Brevon: { skin: ['plank', 'plankDark', 'plank', 'plankLight'], lap: 0.025, sheer: 1.1, trim: 'plankDark', skinTex: 'planks', band: 'paint', accent: 'gold' },
    Brinemere: { skin: ['plankDark', 'plankDark', 'green'], lap: 0.02, sheer: 0.7, trim: 'green', skinTex: 'planks', band: 'carve', accent: 'gold' },
    Qadir: { skin: ['plank', 'plankLight', 'white'], lap: 0.02, sheer: 1.8, trim: 'red', skinTex: 'planks', band: 'weave', accent: 'gold' },
    Naryn: { skin: ['plank', 'plankLight'], lap: 0.05, sheer: 0.9, trim: 'spar', skinTex: 'lap', band: 'weave', accent: 'red' },
    Vespra: { skin: ['plank', 'plank', 'red'], lap: 0.02, sheer: 1.0, trim: 'red', skinTex: 'planks', band: 'carve', accent: 'gold' }
  };

  const bins = new Map(), stats = {};
  const build = h => {
    seed = 5 + h.length * 17 + h.beam * 3;
    const st = style[h.people], HL = h.length / 2, HB = h.beam / 2, D = h.deck, KEEL = -Math.min(1.5, 0.55 + h.draft * 0.38), RAIL = 0.85;
    const reed = h.id === 'reed_skiff';
    const E = Math.min(3.2, h.length * 0.11); // how far stem and stern run on past the walkable deck
    const out = []; // [pos, normal, material, uv in tiles, shade, tile]

    // ---- emit ----
    const tri = (p, n, mat, uv, ao, t) => {
      const span = k => Math.max(uv[0][k], uv[1][k], uv[2][k]) - Math.min(uv[0][k], uv[1][k], uv[2][k]);
      if (span(0) > 0.98 || span(1) > 0.98) { // a face may not run past one tile: split its longest side in the texture
        let a = 0, best = -1;
        for (let i = 0; i < 3; i++) { const d = Math.hypot(uv[i][0] - uv[(i + 1) % 3][0], uv[i][1] - uv[(i + 1) % 3][1]); if (d > best) { best = d; a = i; } }
        const b = (a + 1) % 3, c = (a + 2) % 3;
        const mp = lerp(p[a], p[b], 0.5), mn = unit(add(n[a], n[b])), mu = [(uv[a][0] + uv[b][0]) / 2, (uv[a][1] + uv[b][1]) / 2], mo = (ao[a] + ao[b]) / 2;
        tri([p[a], mp, p[c]], [n[a], mn, n[c]], mat, [uv[a], mu, uv[c]], [ao[a], mo, ao[c]], t);
        tri([mp, p[b], p[c]], [mn, n[b], n[c]], mat, [mu, uv[b], uv[c]], [mo, ao[b], ao[c]], t);
        return;
      }
      const base = [0, 1].map(k => Math.floor(Math.min(uv[0][k], uv[1][k], uv[2][k])));
      for (let i = 0; i < 3; i++) out.push([p[i], n[i], mat, [uv[i][0] - base[0], uv[i][1] - base[1]], ao[i], t]);
    };
    // metres on the plane the face lies in, for faces that bring no texture co-ordinates of their own
    const planar = (p, n) => {
      const a = n.map(Math.abs);
      return a[1] >= a[0] && a[1] >= a[2] ? [p[0] / 2, p[2] / 2] : a[0] >= a[2] ? [p[2] / 2, p[1] / 2] : [p[0] / 2, p[1] / 2];
    };
    // a flat face turned so its front looks away from `inside`
    const poly = (pts, mat, inside, o = {}) => {
      let n = unit(cross(sub(pts[1], pts[0]), sub(pts[2], pts[0])));
      const mid = mul(pts.reduce(add, [0, 0, 0]), 1 / pts.length);
      if (dot(n, sub(mid, inside)) < 0) n = mul(n, -1);
      const uv = o.uv || pts.map(p => planar(p, n)), shade = o.ao || pts.map(() => 1), t = o.tex || 'grain';
      for (let i = 1; i + 1 < pts.length; i++) tri([pts[0], pts[i], pts[i + 1]], [n, n, n], mat, [uv[0], uv[i], uv[i + 1]], [shade[0], shade[i], shade[i + 1]], t);
    };
    // a round, smooth tube along a path; radii taper along it
    const tube = (pts, radii, mat, o = {}) => {
      const sides = o.sides || 8, t = o.tex || 'grain';
      let run = 0, up = null;
      const rings = pts.map((p, i) => {
        const d = unit(sub(pts[Math.min(pts.length - 1, i + 1)], pts[Math.max(0, i - 1)]));
        up = up ? unit(sub(up, mul(d, dot(up, d)))) : unit(cross(d, Math.abs(d[1]) > 0.9 ? [1, 0, 0] : [0, 1, 0]));
        const v = cross(d, up);
        if (i) run += len(sub(p, pts[i - 1]));
        const r = typeof radii === 'number' ? radii : radii.length === pts.length ? radii[i] : radii[0] + (radii[1] - radii[0]) * i / (pts.length - 1);
        return range(0, 1, sides).map((a, k) => {
          const n = add(mul(up, Math.cos(a * Math.PI * 2)), mul(v, Math.sin(a * Math.PI * 2)));
          return { p: add(p, mul(n, r)), n, uv: [k / sides * Math.max(1, Math.round(r * 6)) * 0.5, run / 2], ao: n[1] < -0.3 ? 0.78 : 1 };
        });
      });
      for (let i = 0; i + 1 < rings.length; i++)
        for (let k = 0; k < sides; k++) {
          const q = [rings[i][k], rings[i][k + 1], rings[i + 1][k + 1], rings[i + 1][k]];
          for (const f of [[0, 1, 2], [0, 2, 3]]) tri(f.map(j => q[j].p), f.map(j => q[j].n), mat, f.map(j => q[j].uv), f.map(j => q[j].ao), t);
        }
      if (o.caps !== false)
        for (const [ring, i, j] of [[rings[0], 0, 1], [rings[rings.length - 1], pts.length - 1, pts.length - 2]])
          poly(ring.slice(0, sides).map(r => r.p), mat, pts[j], { tex: t });
    };
    const rod = (a, b, r, mat, o = {}, r2 = r) => tube([a, b], [r, r2], mat, { sides: 6, ...o });
    const ball = (c, r, mat, o = {}) => tube([add(c, [0, -r, 0]), add(c, [0, -r * 0.7, 0]), c, add(c, [0, r * 0.7, 0]), add(c, [0, r, 0])], [r * 0.15, r * 0.72, r, r * 0.72, r * 0.15], mat, o);
    const box = (a, b, mat, o = {}) => {
      const c = mul(add(a, b), 0.5);
      const v = (x, y, z) => [x ? b[0] : a[0], y ? b[1] : a[1], z ? b[2] : a[2]];
      for (const f of [[[0, 0, 0], [0, 0, 1], [0, 1, 1], [0, 1, 0]], [[1, 0, 0], [1, 1, 0], [1, 1, 1], [1, 0, 1]], [[0, 0, 0], [1, 0, 0], [1, 0, 1], [0, 0, 1]],
        [[0, 1, 0], [0, 1, 1], [1, 1, 1], [1, 1, 0]], [[0, 0, 0], [0, 1, 0], [1, 1, 0], [1, 0, 0]], [[0, 0, 1], [1, 0, 1], [1, 1, 1], [0, 1, 1]]]) {
        const pts = f.map(p => v(...p)), under = pts.every(p => p[1] === a[1]);
        poly(pts, mat, c, { tex: o.tex, ao: pts.map(p => under ? 0.6 : p[1] === a[1] ? 0.8 : 1) });
      }
    };

    // ---- the lines of the hull ----
    const halfAt = z => HB * (1 - 0.6 * clamp((Math.abs(z) / HL - 0.6) / 0.4, 0, 1)); // Vessel.HalfAt
    const past = z => clamp((Math.abs(z) - HL) / E, 0, 1);
    const width = z => Math.abs(z) <= HL ? halfAt(z) : halfAt(HL) * Math.pow(Math.max(0, 1 - Math.pow(past(z), 1.7)), 0.8) + 0.04;
    const end = z => clamp((Math.abs(z) / HL - 0.55) / 0.45, 0, 1);
    const sheer = z => Math.pow(end(z), 2.2) * st.sheer * 0.34 + past(z) * st.sheer * 0.55;
    const keelAt = z => KEEL + (D - 0.35 - KEEL) * Math.pow(clamp((Math.abs(z) - HL * 0.6) / (HL * 0.4 + E), 0, 1), 2.4);
    const zs = [...new Set([...range(-HL - E, -HL, 5), ...range(-HL, HL, 30), ...range(HL, HL + E, 5)].map(z => +z.toFixed(4)))];
    // the side: from the keel (s 0) out to the gunwale strake (s 1), a little above the deck
    const topY = z => D + 0.18 + sheer(z);
    const side = (z, s, k, out2 = 0) => {
      const y = keelAt(z) + (topY(z) - keelAt(z)) * s;
      const bilge = 0.14 + 0.86 * Math.pow(Math.sin(clamp(s * 1.12, 0, 1) * Math.PI / 2), 0.62);
      return [k * (width(z) * bilge + 0.1 * s + out2), y, z];
    };
    const sideNormal = (z, s, k) => {
      const dz = sub(side(z + 0.2, s, k), side(z - 0.2, s, k)), ds = sub(side(z, Math.min(1, s + 0.04), k), side(z, Math.max(0, s - 0.04), k));
      let n = unit(cross(dz, ds));
      if (n[0] * k < 0) n = mul(n, -1);
      return n;
    };

    // ---- planking ----
    const strakes = reed ? 6 : 8;
    for (const k of [-1, 1])
      for (let n = 0; n < strakes; n++) {
        const lo = n / strakes, hi = (n + 1) / strakes, wet = n < 2;
        const mat = reed ? (n % 2 ? 'reed' : 'reedDark') : wet ? 'tar' : st.skin[n % st.skin.length];
        const t = reed ? 'reeds' : wet ? 'tar' : st.skinTex;
        const tone = 0.9 + rnd() * 0.18, aoLo = (0.55 + 0.45 * lo) * tone, aoHi = (0.55 + 0.45 * hi) * tone;
        for (let i = 0; i + 1 < zs.length; i++) {
          const a = zs[i], b = zs[i + 1];
          const q = [[a, lo, st.lap], [b, lo, st.lap], [b, hi, 0], [a, hi, 0]];
          const p = q.map(([z, s, lip]) => side(z, s, k, lip)), nn = q.map(([z, s]) => sideNormal(z, s, k));
          const row = t === 'lap' ? (n % 4) * 0.25 : (n % 8) * 0.125, band = t === 'lap' ? 0.25 : 0.25;
          const uv = q.map(([z, s]) => [z / 2, s === lo ? row + band : row]);
          const ao = [aoLo, aoLo, aoHi, aoHi];
          for (const f of [[0, 1, 2], [0, 2, 3]]) tri(f.map(j => p[j]), f.map(j => nn[j]), mat, f.map(j => uv[j]), f.map(j => ao[j]), t);
          // the underside of the lip
          if (st.lap > 0.03 && n > 0) poly([side(a, lo, k), side(b, lo, k), p[1], p[0]], 'black', add(side(a, lo, k), [0, 1, 0]), { tex: 'plain' });
        }
      }
    // wales: the thick timbers that take the knocks, and the gunwale
    for (const k of [-1, 1]) {
      for (const [s, r, mat] of [[0.56, 0.1, 'plankDark'], [0.8, 0.13, reed ? 'rope' : 'spar'], [1, 0.14, reed ? 'rope' : st.trim]])
        tube(zs.map(z => side(z, s, k, 0.04)), r, mat, { sides: 6, tex: reed ? 'rope' : 'grain' });
      // the side's colour in a painted strake between the wales
      for (let i = 0; i + 1 < zs.length; i++) {
        const a = zs[i], b = zs[i + 1];
        poly([side(a, 0.84, k, 0.05), side(b, 0.84, k, 0.05), side(b, 0.97, k, 0.04), side(a, 0.97, k, 0.04)], 'team', [0, D, (a + b) / 2],
          { tex: st.band, uv: [[a / 2, 1], [b / 2, 1], [b / 2, 0], [a / 2, 0]].map(([u, v]) => [u, v * 0.98]) });
      }
    }
    // iron nail heads along the wale
    for (const k of [-1, 1]) for (let z = -HL + 0.5; z < HL; z += 1.15) {
      const p = side(z, 0.69, k, st.lap);
      box([p[0] - 0.05, p[1] - 0.05, z - 0.05], [p[0] + 0.05, p[1] + 0.05, z + 0.05], 'iron', { tex: 'iron' });
    }

    // ---- the deck: boards fore and aft, darker where they meet the sides, and on to the ends ----
    for (let i = 0; i + 1 < zs.length; i++) {
      const a = zs[i], b = zs[i + 1], N = 8;
      for (let k = 0; k < N; k++) {
        const f = j => (j / N) * 2 - 1, at = (z, j) => [width(z) * f(j), D, z];
        const p = [at(a, k), at(b, k), at(b, k + 1), at(a, k + 1)];
        const ao = [k, k, k + 1, k + 1].map(j => 1 - 0.34 * Math.pow(Math.abs(f(j)), 6));
        poly(p, reed ? 'reed' : (Math.abs(a) > HL * 0.62 ? 'deckDark' : 'deck'), [0, D - 1, (a + b) / 2], { tex: reed ? 'reeds' : 'deck', ao });
      }
    }
    // flat things men walk over: the mast partners, hatches with gratings, coils of line
    const mastZ = -HL * 0.35;
    const flat = (x0, z0, x1, z1, y, mat, t, ao = 1) => poly([[x0, y, z0], [x1, y, z0], [x1, y, z1], [x0, y, z1]], mat, [0, y - 1, z0], { tex: t, ao: [ao, ao, ao, ao] });
    if (!reed) {
      // the deck laid out as a working deck: dark waterways at the sides, a king plank down the middle, rowing thwarts or beams across
      for (let z = -HL * 0.93, i = 0; z < HL * 0.92; z += 1.2, i++) {
        const z1 = Math.min(HL * 0.93, z + 1.2);
        for (const k of [-1, 1]) {
          const a = k * halfAt(z), b = k * halfAt(z1);
          poly([[a - k * 0.52, D + 0.006, z], [a - k * 0.04, D + 0.006, z], [b - k * 0.04, D + 0.006, z1], [b - k * 0.52, D + 0.006, z1]], 'plankDark', [0, D - 1, z], { tex: 'planks' });
          poly([[a - k * 0.62, D + 0.008, z], [a - k * 0.52, D + 0.008, z], [b - k * 0.52, D + 0.008, z1], [b - k * 0.62, D + 0.008, z1]], 'spar', [0, D - 1, z], { tex: 'grain' });
        }
        flat(-0.28, z, 0.28, z1, D + 0.007, i % 2 ? 'plank' : 'plankDark', 'planks');
      }
      for (let z = -HL * 0.74, n = 0; z <= HL * 0.74; z += h.oars >= 3 ? 1.55 : 3.1, n++) {
        const w = halfAt(z) - 0.62;
        flat(-w, z - 0.14, w, z + 0.14, D + 0.01, 'plank', 'grain', 0.92);
        flat(-w, z + 0.14, w, z + 0.21, D + 0.009, 'spar', 'grain', 0.7); // its shadow
        for (const k of [-1, 1]) flat(k * (w - 0.2) - 0.05, z - 0.05, k * (w - 0.2) + 0.05, z + 0.05, D + 0.016, 'iron', 'iron');
      }
      flat(-0.8, mastZ - 0.8, 0.8, mastZ + 0.8, D + 0.012, 'spar', 'planks');
      for (const [z, w] of [[HL * 0.22, HB * 0.32], [-HL * 0.62, HB * 0.24]]) {
        flat(-w, z - 1.1, w, z + 1.1, D + 0.014, 'plankDark', 'boards', 0.9);
        flat(-w + 0.18, z - 0.92, w - 0.18, z + 0.92, D + 0.02, 'black', 'plain');
        for (let x = -w + 0.3; x < w - 0.25; x += 0.34) flat(x, z - 0.92, x + 0.1, z + 0.92, D + 0.03, 'plank', 'grain');
        for (let zz = z - 0.7; zz < z + 0.8; zz += 0.45) flat(-w + 0.18, zz, w - 0.18, zz + 0.09, D + 0.035, 'plankLight', 'grain');
      }
    }
    for (const [x, z] of [[HB * 0.45, HL * 0.55], [-HB * 0.5, -HL * 0.1], [HB * 0.55, -HL * 0.5]])
      for (let r = 0.16; r < 0.5; r += 0.13)
        tube(range(0, 1, 12).map(a => [x * 0.9 + Math.cos(a * Math.PI * 2) * r, D + 0.045, z + Math.sin(a * Math.PI * 2) * r]), 0.045, 'rope', { sides: 4, tex: 'rope', caps: false });

    // ---- gear stowed hard against the sides, out of the men's way ----
    {
      const barrel = (x, z) => {
        const y = D + 0.03;
        tube([[x, y, z], [x, y + 0.28, z], [x, y + 0.55, z], [x, y + 0.82, z]], [0.27, 0.34, 0.34, 0.27], 'plank', { sides: 10, tex: 'planks' });
        for (const dy of [0.12, 0.68]) tube([[x, y + dy, z], [x, y + dy + 0.07, z]], 0.345, 'iron', { sides: 10, tex: 'iron' });
      };
      const chest = (x, z, w) => {
        box([x - 0.3, D + 0.02, z - w], [x + 0.3, D + 0.46, z + w], 'plankDark', { tex: 'planks' });
        box([x - 0.33, D + 0.46, z - w - 0.03], [x + 0.33, D + 0.55, z + w + 0.03], 'plank', { tex: 'planks' });
        for (const dz of [-w * 0.6, w * 0.6]) box([x - 0.34, D + 0.02, z + dz - 0.05], [x + 0.34, D + 0.57, z + dz + 0.05], 'iron', { tex: 'iron' });
      };
      let n = 0;
      for (let z = -HL * 0.68; z <= HL * 0.68; z += 1.9) {
        if (Math.abs(z) < 2.0) continue;
        const k = n % 2 ? 1 : -1, x = k * (halfAt(z) - 0.52), what = (n + h.length) % 4;
        if (what === 0) { barrel(x, z); barrel(x, z + 0.72); }
        else if (what === 1) chest(x, z, 0.55);
        else if (what === 2) for (const dx of [0, 0.2, 0.4]) tube([[x - k * dx, D + 0.1, z - 1.3], [x - k * dx, D + 0.1, z + 1.3]], 0.055, 'plankLight', { sides: 5 });
        else { chest(x, z - 0.3, 0.3); barrel(x, z + 0.55); }
        n++;
      }
    }

    // ---- rail: posts and a cap, open so the men show, with the boarding gate amidships (Vessel.Gate) ----
    for (const k of [-1, 1]) {
      const at = (z, up) => [k * (halfAt(z) - 0.05), D + up + sheer(z), z];
      for (const [a, b] of [[-HL, -1.6], [1.6, HL]]) {
        const rows = range(a, b, Math.max(3, Math.round((b - a) / 1.05)));
        tube(rows.map(z => at(z, RAIL)), 0.1, st.trim, { sides: 6 });
        if (!reed) tube(rows.map(z => at(z, RAIL * 0.55)), 0.045, 'spar', { sides: 4 });
        rows.forEach(z => tube([at(z, 0), at(z, RAIL * 0.5), at(z, RAIL)], [0.1, 0.055, 0.07], 'spar', { sides: 6 }));
      }
      for (const z of [-1.6, 1.6]) { tube([at(z, 0), at(z, RAIL + 0.45)], [0.17, 0.12], 'spar'); ball(at(z, RAIL + 0.55), 0.15, st.accent, { tex: 'iron' }); }
    }

    // ---- stem and stern posts ----
    const tipY = D + 0.18 + sheer(HL + E);
    const post = (e, rise) => tube([[0, keelAt(HL * 0.7), e * HL * 0.7], [0, keelAt(e * (HL + E * 0.45)) - 0.05, e * (HL + E * 0.45)], [0, D * 0.55, e * (HL + E * 0.9)],
      [0, tipY, e * (HL + E + 0.08)], [0, tipY + rise, e * (HL + E)]], [0.16, 0.22, 0.22, 0.2, 0.12], reed ? 'reed' : 'spar', { sides: 8 });
    tube(range(-HL * 0.8, HL * 0.8, 12).map(z => [0, keelAt(z) - 0.05, z]), 0.2, 'spar'); // the keel
    post(1, 0.5); post(-1, 0.5);

    // ---- mast (the yard and sail are the game's: same foot, height 7 + length * 0.12) ----
    const mastH = 7 + h.length * 0.12, mastR = 0.14 + h.length * 0.004, top = D + mastH;
    tube([[0, D, mastZ], [0, D + mastH * 0.5, mastZ], [0, top + 0.5, mastZ]], [mastR, mastR * 0.8, mastR * 0.45], 'spar', { sides: 10 });
    for (const y of [D + 2.4, D + 2.65, D + mastH * 0.55]) tube([[0, y, mastZ], [0, y + 0.14, mastZ]], mastR + 0.035, 'iron', { sides: 10, tex: 'iron' });
    ball([0, top + 0.62, mastZ], 0.14, st.accent, { tex: 'iron' });
    // stays to stem and stern, shrouds to the rails with their deadeyes
    const line = (a, b, r = 0.032) => rod(a, b, r, 'rope', { sides: 4, tex: 'rope', caps: false });
    line([0, top, mastZ], [0, tipY + 0.4, HL + E]);
    line([0, top, mastZ], [0, tipY + 0.4, -HL - E]);
    for (const k of [-1, 1]) for (const dz of [-1.5, -0.5]) {
      const z = clamp(mastZ + dz * 1.3, -HL, HL), foot = [k * (halfAt(z) + 0.1), D + RAIL + sheer(z), z];
      line([0, top - 0.3, mastZ], foot);
      ball(add(foot, [0, 0.05, 0]), 0.09, 'black', { sides: 6 });
    }
    for (const k of [-1, 1]) { // ratlines: rungs between each side's pair of shrouds
      const head = [0, top - 0.3, mastZ];
      const feet = [-1.5, -0.5].map(dz => { const z = clamp(mastZ + dz * 1.3, -HL, HL); return [k * (halfAt(z) + 0.1), D + RAIL + sheer(z), z]; });
      for (let t = 0.12; t < 0.8; t += 0.075) line(lerp(feet[0], head, t), lerp(feet[1], head, t), 0.022);
    }
    if (h.length >= 34 && h.oars < 3) { // a fighting top on the great sailing hulls
      const y = D + mastH * 0.72;
      tube([[0, y, mastZ], [0, y + 0.12, mastZ]], 0.8, 'plankDark', { sides: 12, tex: 'planks' });
      tube([[0, y + 0.12, mastZ], [0, y + 0.7, mastZ]], [0.82, 0.95], 'team', { sides: 12, tex: 'boards', caps: false });
      tube([[0, y + 0.68, mastZ], [0, y + 0.76, mastZ]], 0.98, st.accent, { sides: 12, caps: false });
    }

    // ---- steering ----
    if (h.people === 'Skar' || h.people === 'Naryn') { // a steering oar on the starboard quarter
      const z = -HL * 0.84, x = halfAt(z) + 0.45;
      tube([[x - 0.5, D + 1.2, z], [x, D, z - 0.15], [x + 0.15, -0.3, z - 0.5]], [0.08, 0.1, 0.1], 'plankLight');
      poly([[x + 0.12, 0.1, z - 0.2], [x + 0.18, -1.1, z - 0.35], [x + 0.18, -1.0, z - 1.0], [x + 0.12, 0.2, z - 0.75]], 'plankLight', [x - 1, 0, z]);
      rod([x - 0.5, D + 1.15, z], [x - 1.3, D + 1.2, z], 0.05, 'plank');
    } else {
      const z = -HL - E - 0.12;
      box([-0.07, KEEL + 0.1, z - 0.7], [0.07, 0.5, z], 'plankDark', { tex: 'planks' });
      tube([[0, 0.3, z - 0.1], [0, D + 0.9, z + 0.15]], 0.1, 'spar');
      rod([0, D + 0.85, z + 0.15], [0, D + 1.15, z + 1.7], 0.07, 'plank');
      for (const y of [-0.2, 0.3]) box([-0.11, y, z - 0.55], [0.11, y + 0.1, z + 0.05], 'iron', { tex: 'iron' });
    }

    // ---- oar ports (the oars are the game's: BattleScreen.Oars.cs, so they row, are run in, and break) ----
    if (h.oars >= 3 && !reed) {
      const step = 1.55;
      for (const k of [-1, 1]) for (let z = -HL * 0.64; z <= HL * 0.64; z += step) {
        if (Math.abs(z) < 1.8) continue;
        const port = side(z, 0.7, k, st.lap);
        tube(range(0, 1, 8).map(a => [port[0] + k * 0.02, port[1] + Math.sin(a * Math.PI * 2) * 0.14, z + Math.cos(a * Math.PI * 2) * 0.14]), 0.04, 'iron', { sides: 4, tex: 'iron', caps: false });
      }
    }
    if (h.ram >= 0.8) { // the iron-shod spur
      const z = HL + E - 0.6, far = HL + E + 0.9 + h.ram;
      tube([[0, 0.05, z - 1], [0, 0.1, z + 0.6], [0, 0.16, far]], [0.5, 0.36, 0.05], 'iron', { sides: 8, tex: 'iron' });
      for (const dz of [0, 0.5]) tube([[0, 0.08 + dz * 0.06, z + dz], [0, 0.09 + dz * 0.06, z + dz + 0.14]], 0.46 - dz * 0.16, 'gold', { sides: 10, tex: 'iron' });
      for (const k of [-1, 1]) tube([[k * 0.35, 0.35, z - 0.4], [k * 0.08, 0.2, z + 1.1]], [0.12, 0.04], 'steel', { tex: 'iron' });
    }

    // ---- shields ----
    const shield = (x, y, z, k, r, face, n) => {
      const at = (rr, a, d) => [x + k * d, y + rr * Math.cos(a), z + rr * Math.sin(a)];
      const S = 16;
      for (let i = 0; i < S; i++) {
        const a = i / S * Math.PI * 2, b = (i + 1) / S * Math.PI * 2;
        const quarter = Math.floor(i / 4 + (n % 2) * 0.5) % 2;
        const mat = n % 3 === 2 ? (i % 2 ? face : 'cloth') : quarter ? face : 'cloth';
        poly([at(0, 0, 0.1), at(r * 0.86, a, 0.05), at(r * 0.86, b, 0.05)], mat, [x - k, y, z], { tex: 'boards' });
        poly([at(r * 0.86, a, 0.05), at(r, a, 0.03), at(r, b, 0.03), at(r * 0.86, b, 0.05)], 'iron', [x - k, y, z], { tex: 'iron' });
      }
      tube([at(0, 0, 0.07), at(0, 0, 0.17), at(0, 0, 0.22)], [0.16, 0.12, 0.02], 'steel', { sides: 8, tex: 'iron' });
    };

    // ---- beast heads and scrolls ----
    const spiral = (z, y, r, turns, k, mat, w) => tube(range(0, 1, 18).map(a => {
      const ang = -Math.PI / 2 + a * turns * Math.PI * 2, rr = r * (1 - a * 0.72);
      return [0, y + r + Math.sin(ang) * rr, z + k * Math.cos(ang) * rr];
    }), [w, w * 0.35], mat, { sides: 8, tex: 'carve' });
    const dragon = (big) => {
      const z0 = HL + E, y0 = tipY + 0.2;
      const neck = [[0, y0 - 0.2, z0], [0, y0 + 0.65 * big, z0 + 0.15 * big], [0, y0 + 1.3 * big, z0 + 0.05 * big], [0, y0 + 1.85 * big, z0 + 0.15 * big], [0, y0 + 2.1 * big, z0 + 0.55 * big]];
      tube(neck, [0.26 * big, 0.25 * big, 0.2 * big, 0.18 * big, 0.2 * big], 'plankDark', { sides: 10, tex: 'scales' });
      const H = neck[4];
      const at = (dy, dz) => add(H, [0, dy * big, dz * big]);
      tube([at(0, -0.15), at(0.06, 0.15), at(0.02, 0.5), at(-0.02, 0.85), at(0.02, 1.0)], [0.22 * big, 0.27 * big, 0.17 * big, 0.12 * big, 0.06 * big], 'plankDark', { sides: 8, tex: 'scales' });
      tube([at(-0.16, 0.05), at(-0.34, 0.45), at(-0.42, 0.8)], [0.15 * big, 0.09 * big, 0.04 * big], 'plankDark', { sides: 6, tex: 'scales' });
      tube([at(-0.12, 0.2), at(-0.22, 0.7), at(-0.16, 1.05), at(-0.24, 1.2)], [0.05 * big, 0.045 * big, 0.03 * big, 0.01], 'red', { sides: 5, tex: 'paint' });
      for (let i = 0; i < 4; i++) for (const [dy, dz, up] of [[-0.1, 0.45 + i * 0.13, -1], [-0.27 - i * 0.03, 0.35 + i * 0.13, 1]])
        for (const k of [-1, 1]) rod(add(at(dy, dz), [k * 0.09 * big, 0, 0]), add(at(dy + up * 0.12, dz + 0.02), [k * 0.09 * big, 0, 0]), 0.03 * big, 'bone', {}, 0.005);
      for (const k of [-1, 1]) {
        ball(add(at(0.14, 0.28), [k * 0.2 * big, 0, 0]), 0.075 * big, 'eye', { tex: 'plain' });
        rod(add(at(0.14, 0.34), [k * 0.25 * big, 0, 0]), add(at(0.14, 0.38), [k * 0.28 * big, 0, 0]), 0.03 * big, 'black');
        tube([add(at(0.24, 0.1), [k * 0.12 * big, 0, 0]), add(at(0.52, -0.2), [k * 0.28 * big, 0, 0]), add(at(0.55, -0.55), [k * 0.34 * big, 0, 0]), add(at(0.7, -0.75), [k * 0.34 * big, 0, 0])],
          [0.08 * big, 0.06 * big, 0.04 * big, 0.008], 'bone', { sides: 6 });
        ball(add(at(0.05, 0.98), [k * 0.07 * big, 0, 0]), 0.045 * big, 'black', { tex: 'plain' });
      }
      for (let i = 1; i < neck.length; i++) for (const t of [0.2, 0.7]) { // the mane
        const p = lerp(neck[i - 1], neck[i], t), s = (0.26 + i * 0.03) * big;
        poly([add(p, [0, 0.12 * big, -0.18 * big]), add(p, [0, -0.12 * big, -0.2 * big]), add(p, [0, 0.14 * big, -0.2 * big - s])], 'gold', add(p, [1, 0, 0]), { tex: 'carve' });
      }
      for (const y of [y0 + 0.1, y0 + 0.5 * big]) tube([[0, y, z0 + 0.1], [0, y + 0.12, z0 + 0.12]], 0.3 * big, 'gold', { sides: 10, tex: 'carve' });
    };
    // carved and gilded beasts for the stems that carry no dragon: a lion for the cogs, an eagle for the southern peoples
    const beastHead = (kind) => {
      const z0 = HL + E - 0.05, y0 = tipY + 0.15, s = Math.max(1, Math.min(1.35, h.length / 28));
      const P = (x, y, z) => [x * s, y0 + y * s, z0 + z * s];
      tube([P(0, -0.5, -0.1), P(0, 0.35, 0.15), P(0, 0.95, 0.2), P(0, 1.35, 0.4)], [0.24, 0.26, 0.2, 0.2].map(r => r * s), kind === 'lion' ? 'gold' : 'plankDark', { sides: 10, tex: 'scales' });
      for (const y of [0.1, 0.55]) tube([P(0, y, 0.07 + y * 0.12), P(0, y + 0.1, 0.09 + y * 0.12)], 0.3 * s, 'red', { sides: 10, tex: 'carve' });
      if (kind === 'lion') {
        for (let i = 0; i < 12; i++) { // the mane, a ruff of carved locks
          const a = i / 12 * Math.PI * 2;
          tube([P(Math.cos(a) * 0.17, 1.42 + Math.sin(a) * 0.17, 0.34), P(Math.cos(a) * 0.46, 1.42 + Math.sin(a) * 0.46, 0.12)], [0.14 * s, 0.02], i % 2 ? 'gold' : 'clay', { sides: 6, tex: 'carve' });
        }
        ball(P(0, 1.45, 0.42), 0.27 * s, 'gold', { tex: 'carve' });
        tube([P(0, 1.42, 0.55), P(0, 1.38, 0.9)], [0.17 * s, 0.11 * s], 'gold', { sides: 8, tex: 'carve' }); // muzzle
        tube([P(0, 1.22, 0.5), P(0, 1.12, 0.84)], [0.12 * s, 0.07 * s], 'gold', { sides: 8 });            // jaw
        tube([P(0, 1.27, 0.62), P(0, 1.2, 0.96)], [0.05 * s, 0.02], 'red', { sides: 5, tex: 'paint' });   // tongue
        ball(P(0, 1.47, 0.93), 0.07 * s, 'black', { tex: 'plain' });
        for (const k of [-1, 1]) {
          ball(P(k * 0.16, 1.56, 0.62), 0.055 * s, 'eye', { tex: 'plain' });
          tube([P(k * 0.17, 1.66, 0.38), P(k * 0.25, 1.88, 0.34)], [0.09 * s, 0.01], 'gold', { sides: 6 });
          rod(P(k * 0.07, 1.31, 0.83), P(k * 0.07, 1.2, 0.84), 0.025 * s, 'bone', {}, 0.004);
          // forepaws gripping the stem
          tube([P(k * 0.2, 0.45, 0.15), P(k * 0.3, 0.3, 0.55), P(k * 0.3, 0.05, 0.62)], [0.11 * s, 0.09 * s, 0.1 * s], 'gold', { sides: 7, tex: 'carve' });
        }
      } else {
        ball(P(0, 1.45, 0.45), 0.25 * s, 'white', { tex: 'carve' });
        tube([P(0, 1.48, 0.62), P(0, 1.45, 0.88), P(0, 1.28, 0.98), P(0, 1.14, 0.94)], [0.14, 0.1, 0.06, 0.008].map(r => r * s), 'gold', { sides: 7 }); // hooked beak
        for (const k of [-1, 1]) {
          ball(P(k * 0.17, 1.55, 0.6), 0.05 * s, 'black', { tex: 'plain' });
          for (let i = 0; i < 6; i++) // wings swept back along the bow
            tube([P(k * 0.2, 0.75 - i * 0.07, 0.1), P(k * (0.62 + i * 0.05), 1.5 - i * 0.24, -0.55 - i * 0.2)], [0.12 * s, 0.015], i % 2 ? 'gold' : 'clay', { sides: 6, tex: 'carve' });
        }
      }
    };
    const finial = (e, mat) => { spiral(e * (HL + E - 0.25), tipY + 0.25, 0.55, 1.4, e, mat, 0.15); ball([0, tipY + 0.82, e * (HL + E - 0.25)], 0.12, 'gold', { tex: 'iron' }); };
    const lantern = (x, y, z) => {
      rod([x, y - 0.9, z], [x, y, z], 0.05, 'iron', { tex: 'iron' });
      tube([[x, y, z], [x, y + 0.1, z], [x, y + 0.42, z], [x, y + 0.5, z]], [0.07, 0.2, 0.2, 0.06], 'eye', { sides: 6, tex: 'plain' });
      for (const dy of [0.08, 0.44]) tube([[x, y + dy, z], [x, y + dy + 0.06, z]], 0.23, 'iron', { sides: 6, tex: 'iron' });
      tube([[x, y + 0.5, z], [x, y + 0.7, z]], [0.22, 0.02], 'gold', { sides: 6, tex: 'iron' });
    };

    if (h.people === 'Skar') {
      for (const k of [-1, 1]) for (let z = -HL * 0.72, n = 0; z <= HL * 0.72; z += 1.28, n++) {
        if (Math.abs(z) < 2.1) continue;
        shield(k * (halfAt(z) + 0.18), D + 0.42 + sheer(z), z, k, 0.56, 'team', n);
      }
      const big = h.id === 'great_drake' ? 1.4 : h.id === 'longship' ? 1.1 : 0.85;
      dragon(big);
      if (h.id === 'great_drake') for (const k of [-1, 1]) { // her flanks scaled in gold and red, her tail forked
        for (let z = -HL * 0.8, n = 0; z <= HL * 0.8; z += 0.62, n++)
          poly([side(z - 0.34, 0.9, k, 0.1), side(z + 0.34, 0.9, k, 0.1), side(z, 0.66, k, 0.13)], n % 2 ? 'gold' : 'red', [0, D, z], { tex: 'carve' });
        tube([[0, tipY + 0.2, -(HL + E) + 0.1], [k * 0.5, tipY + 1.1, -(HL + E) - 0.45], [k * 0.85, tipY + 1.75, -(HL + E) - 0.2]], [0.17, 0.1, 0.01], 'gold', { sides: 7, tex: 'scales' });
      }
      spiral(-(HL + E - 0.15), tipY + 0.35, 0.62 * big, 1.35, -1, 'plankDark', 0.2 * big);
      for (const t of [0.3, 0.55, 0.8]) ball([0, tipY + 0.35 + 1.3 * big * t, -(HL + E) + 0.2], 0.09, 'gold', { tex: 'iron' });
    }

    if (h.people === 'Brevon') {
      // fighting castles on posts over bow and stern: head room under them
      const castle = (z0, z1, y, inner) => { // inner: the end the stair comes up to, left open
        const half = z => width(clamp(z, -HL, HL)) + 0.28;
        const zz = range(z0, z1, 6);
        for (let i = 0; i + 1 < zz.length; i++) {
          const a = zz[i], b = zz[i + 1];
          poly([[-half(a), y, a], [half(a), y, a], [half(b), y, b], [-half(b), y, b]], 'plankLight', [0, y - 1, a], { tex: 'deck' });
          poly([[-half(a), y - 0.14, a], [half(a), y - 0.14, a], [half(b), y - 0.14, b], [-half(b), y - 0.14, b]], 'plankDark', [0, y + 1, a], { tex: 'planks', ao: [0.65, 0.65, 0.65, 0.65] });
        }
        for (let z = z0 + 0.5; z < z1; z += 0.9) rod([-half(z), y - 0.24, z], [half(z), y - 0.24, z], 0.1, 'spar'); // joists
        for (const k of [-1, 1]) {
          for (const z of [z0 + 0.2, z1 - 0.2]) {
            const x = k * (halfAt(clamp(z, -HL, HL)) - 0.2);
            tube([[x, D, z], [x, y - 0.2, z]], 0.17, 'spar');
            rod([x, y - 1.2, z], [x - k * 1.0, y - 0.28, z], 0.08, 'spar');
            rod([x, y - 1.2, z], [x, y - 0.28, z + (z < (z0 + z1) / 2 ? 1 : -1)], 0.08, 'spar');
          }
          for (let i = 0; i + 1 < zz.length; i++) {
            const a = zz[i], b = zz[i + 1], xa = k * half(a), xb = k * half(b);
            poly([[xa, y - 0.34, a], [xb, y - 0.34, b], [xb, y + 0.6, b], [xa, y + 0.6, a]], i % 2 ? 'team' : 'cloth', [0, y, a], { tex: 'boards' });
            // merlons
            poly([[xa, y + 0.6, a], [lerp([xa, 0, a], [xb, 0, b], 0.6)[0], y + 0.6, a + (b - a) * 0.6], [lerp([xa, 0, a], [xb, 0, b], 0.6)[0], y + 1.05, a + (b - a) * 0.6], [xa, y + 1.05, a]],
              i % 2 ? 'team' : 'cloth', [0, y, a], { tex: 'boards' });
            tube([[xa, y - 0.34, a], [xa, y + 1.1, a]], 0.09, 'spar', { sides: 6 });
          }
          tube(zz.map(z => [k * half(z), y - 0.36, z]), 0.11, 'gold', { sides: 6, tex: 'carve' });
          tube(zz.map(z => [k * half(z), y + 0.6, z]), 0.07, 'spar', { sides: 6 });
          for (const z of range(z0 + 0.9, z1 - 0.9, Math.max(1, Math.round((z1 - z0) / 2.2)))) shield(k * (half(z) + 0.05), y + 0.12, z, k, 0.34, 'red', Math.round(z * 3) & 3);
        }
        for (const z of [z0, z1]) {
          if (z === inner) continue;
          const w = half(z), mid = (z0 + z1) / 2;
          poly([[-w, y - 0.34, z], [w, y - 0.34, z], [w, y + 0.6, z], [-w, y + 0.6, z]], 'plank', [0, y, mid], { tex: 'boards' });
          for (let x = -w; x < w - 0.5; x += 1.1) poly([[x, y + 0.6, z], [x + 0.6, y + 0.6, z], [x + 0.6, y + 1.05, z], [x, y + 1.05, z]], 'plank', [0, y, mid], { tex: 'boards' });
          rod([-w, y - 0.36, z], [w, y - 0.36, z], 0.11, 'gold', { tex: 'carve' });
        }
      };
      // under each castle the side is planked up to its floor, framed, with a row of small ports: a house, not a scaffold
      const house = (z0, z1, y) => {
        const zz = range(z0, z1, Math.max(2, Math.round((z1 - z0) / 1.2)));
        for (const k of [-1, 1]) for (let i = 0; i + 1 < zz.length; i++) {
          const a = zz[i], b = zz[i + 1], xa = k * (halfAt(clamp(a, -HL, HL)) - 0.08), xb = k * (halfAt(clamp(b, -HL, HL)) - 0.08);
          const lo = z => D + sheer(z) - 0.05, top = y - 0.34;
          poly([[xa, lo(a), a], [xb, lo(b), b], [xb, top, b], [xa, top, a]], i % 3 === 1 ? 'plankDark' : 'plank', [0, D, a], { tex: 'planks' });
          tube([[xa * 1.01, lo(a), a], [xa * 1.01, top, a]], 0.11, 'spar', { sides: 6 });
          const m = (a + b) / 2, xm = (xa + xb) / 2 + k * 0.04, wy = D + sheer(m) + (top - D) * 0.55;
          if (i % 2 === 0) {
            poly([[xm, wy - 0.22, m - 0.18], [xm, wy - 0.22, m + 0.18], [xm, wy + 0.22, m + 0.18], [xm, wy + 0.22, m - 0.18]], 'black', [0, wy, m], { tex: 'plain' });
            rod([xm + k * 0.03, wy + 0.27, m - 0.24], [xm + k * 0.03, wy + 0.27, m + 0.24], 0.05, 'gold', { tex: 'carve' });
          }
        }
      };
      const turret = (x, y, z) => {
        tube([[x, y - 1.2, z], [x, y - 0.3, z]], [0.1, 0.5], 'spar', { sides: 8 });
        tube([[x, y - 0.3, z], [x, y + 1.25, z]], 0.62, 'cloth', { sides: 8, tex: 'boards' });
        for (const dy of [-0.3, 0.6, 1.25]) tube([[x, y + dy, z], [x, y + dy + 0.1, z]], 0.68, 'gold', { sides: 8, tex: 'carve' });
        tube([[x, y + 1.35, z], [x, y + 2.5, z]], [0.8, 0.02], 'team', { sides: 8, tex: 'boards' });
        ball([x, y + 2.55, z], 0.11, 'gold', { tex: 'iron' });
      };
      const tall = h.id === 'castled_cog' ? 3.9 : 3;
      if (h.id !== 'balinger') castle(HL * 0.68, HL + E * 0.45, D + tall, HL * 0.68);
      const aft = D + (h.id === 'balinger' ? 2.8 : tall + 0.4);
      castle(-HL - E * 0.45, -HL * 0.64, aft, -HL * 0.64);
      if (h.id !== 'balinger') house(HL * 0.7, HL * 0.93, D + tall);
      house(-HL * 0.93, -HL * 0.66, aft);
      if (h.id === 'castled_cog') for (const k of [-1, 1]) turret(k * (halfAt(-HL * 0.9) + 0.35), aft, -HL * 0.93);
      lantern(0, aft + 1.9, -HL - E * 0.45);
      beastHead('lion');
      for (const k of [-1, 1]) for (let z = -HL * 0.55; z <= HL * 0.55; z += 2.1) // the frames standing proud of a cog's side
        tube([side(z, 0.24, k, 0.05), side(z, 0.52, k, 0.07), side(z, 0.8, k, 0.07)], 0.09, 'spar', { sides: 5 });
    }

    if (h.people === 'Brinemere' || h.people === 'Vespra') {
      const z0 = -HL + 0.4, z1 = -HL * 0.7, y = D + 2.8;
      for (let i = 0; i < 8; i++) { // a striped, sagging awning over the helm
        const w = z => halfAt(z) * (i / 4 - 1), w2 = z => halfAt(z) * ((i + 1) / 4 - 1);
        const lift = x => 0.45 * (1 - Math.pow(Math.abs(x) / HB, 2));
        const zm = (z0 + z1) / 2;
        for (const [a, b] of [[z0, zm], [zm, z1]])
          poly([[w(a), y + lift(w(a)), a], [w2(a), y + lift(w2(a)), a], [w2(b), y + lift(w2(b)), b], [w(b), y + lift(w(b)), b]], i % 2 ? 'team' : 'cloth', [0, y - 2, zm], { tex: 'canvas' });
        for (const z of [z0, z1]) poly([[w(z), y + lift(w(z)), z], [w2(z), y + lift(w2(z)), z], [(w(z) + w2(z)) / 2, y + lift(w(z)) - 0.4, z]], i % 2 ? 'cloth' : 'team', [0, y, zm], { tex: 'canvas' });
      }
      for (const k of [-1, 1]) for (const z of [z0, z1]) { tube([[k * (halfAt(z) - 0.12), D, z], [k * (halfAt(z) - 0.12), y + 0.05, z]], 0.08, 'gold', { tex: 'carve' }); ball([k * (halfAt(z) - 0.12), y + 0.16, z], 0.12, 'gold', { tex: 'iron' }); }
      lantern(0, tipY + 1.9, -HL - E + 0.2);
      finial(-1, st.trim);
      // a gilt beak for a stem head
      tube([[0, tipY + 0.2, HL + E], [0, tipY + 0.95, HL + E + 0.15], [0, tipY + 1.25, HL + E + 0.75], [0, tipY + 1.05, HL + E + 1.25]], [0.18, 0.2, 0.13, 0.02], 'gold', { sides: 8, tex: 'carve' });
      for (const k of [-1, 1]) {
        ball([k * 0.16, tipY + 1.2, HL + E + 0.5], 0.07, 'black', { tex: 'plain' });
        for (let i = 0; i < 4; i++) poly([[k * 0.15, tipY + 0.5 + i * 0.16, HL + E - 0.05], [k * (0.65 - i * 0.07), tipY + 0.75 + i * 0.22, HL + E - 0.7], [k * 0.15, tipY + 0.7 + i * 0.16, HL + E]], 'gold', [0, tipY, HL], { tex: 'carve' });
      }
      for (const k of [-1, 1]) for (let z = -HL * 0.6; z <= HL * 0.6; z += 2.4) if (Math.abs(z) > 2) shield(k * (halfAt(z) + 0.2), D + 0.4 + sheer(z), z, k, 0.46, 'team', Math.round(z) & 3);
    }
    if (h.id === 'lagoon_barge')
      for (const k of [-1, 1]) for (let z = -HL * 0.55; z <= HL * 0.55; z += 2.4) { // fenders of bundled reed
        const x = k * (halfAt(z) + 0.4);
        tube([[x, 0.15, z - 0.95], [x, 0.15, z - 0.6], [x, 0.15, z + 0.6], [x, 0.15, z + 0.95]], [0.12, 0.34, 0.34, 0.12], 'reedDark', { sides: 8, tex: 'reeds' });
        for (const dz of [-0.45, 0.45]) { tube([[x, 0.15, z + dz], [x, 0.15, z + dz + 0.1]], 0.36, 'rope', { sides: 8, tex: 'rope' }); line([x, 0.45, z + dz], [k * halfAt(z), D + 0.2, z + dz]); }
      }

    if (h.people === 'Qadir') {
      for (const k of [-1, 1]) { // painted eyes at the bows
        const z = HL * 0.74, c = side(z, 0.66, k, 0.12);
        const almond = (w, ht, d, mat) => poly(range(0, 1, 12).slice(0, 12).map(a => [c[0] + k * d, c[1] + Math.sin(a * Math.PI * 2) * ht, z + Math.cos(a * Math.PI * 2) * w]), mat, [c[0] - k, c[1], z], { tex: 'plain' });
        almond(0.7, 0.32, 0, 'black'); almond(0.6, 0.24, 0.02, 'white'); almond(0.2, 0.2, 0.04, 'blue'); almond(0.1, 0.1, 0.06, 'black');
        lantern(k * (halfAt(-HL + 0.5) - 0.2), D + RAIL + 1.2, -HL + 0.5);
      }
      finial(-1, 'red');
      tube([[0, tipY + 0.2, -HL - E], [0, tipY + 1.4, -HL - E - 0.7], [0, tipY + 2.3, -HL - E - 0.5]], [0.2, 0.14, 0.04], 'red', { tex: 'weave' });
      tube([[0, tipY, HL + E], [0, tipY + 0.45, HL + E + 0.9], [0, tipY + 0.9, HL + E + 2.1]], [0.17, 0.11, 0.04], 'spar');
      ball([0, tipY + 0.95, HL + E + 2.15], 0.13, 'gold', { tex: 'iron' });
    }

    if (h.id === 'horse_barge')
      for (const k of [-1, 1]) for (const [a, b] of [[-HL * 0.6, -1.8], [1.8, HL * 0.6]]) { // a pen of tall rails
        for (const y of [1.25, 1.6]) tube(range(a, b, 4).map(z => [k * (halfAt(z) - 0.06), D + y, z]), 0.07, 'spar', { sides: 5 });
        for (const z of range(a, b, 4)) tube([[k * (halfAt(z) - 0.06), D + RAIL, z], [k * (halfAt(z) - 0.06), D + 1.7, z]], 0.075, 'spar', { sides: 5 });
      }
    if (h.people === 'Naryn') {
      for (const k of [-1, 1]) { // horsetail standards at the stern
        const z = -HL + 0.5, x = k * (halfAt(z) - 0.2);
        tube([[x, D, z], [x, D + 3.6, z]], 0.07, 'spar');
        tube([[x, D + 3.35, z], [x, D + 2.9, z], [x, D + 2.1, z - 0.15]], [0.1, 0.3, 0.06], 'black', { tex: 'thatch' });
        tube([[x, D + 3.35, z], [x, D + 3.45, z]], 0.2, 'gold', { tex: 'iron' });
        rod([x, D + 3.6, z], [x, D + 4.0, z], 0.06, 'steel', { tex: 'iron' }, 0.005);
      }
      finial(1, reed ? 'reed' : 'red'); finial(-1, reed ? 'reed' : 'plankDark');
      for (const k of [-1, 1]) for (let z = -HL * 0.6; z <= HL * 0.6; z += 2.2) if (Math.abs(z) > 2 && !reed) shield(k * (halfAt(z) + 0.18), D + 0.4 + sheer(z), z, k, 0.4, 'team', Math.round(z) & 3);
    }
    if (reed) for (const z of range(-HL * 0.8, HL * 0.8, 7)) for (const k of [-1, 1]) // the lashings round the bundles
      tube(range(0, 1, 5).map(s => side(z, s, k, 0.12)), 0.06, 'rope', { sides: 4, tex: 'rope' });

    if (h.pots > 0) // fire-pots racked against the rail
      for (const k of [-1, 1]) for (let i = 0; i < Math.min(4, h.pots); i++) {
        const z = -HL * 0.55 + i * 0.6, x = k * (halfAt(z) - 0.38);
        tube([[x, D, z], [x, D + 0.12, z], [x, D + 0.32, z], [x, D + 0.5, z], [x, D + 0.58, z]], [0.14, 0.25, 0.26, 0.1, 0.13], 'clay', { sides: 8, tex: 'plain' });
        tube([[x, D + 0.56, z], [x, D + 0.72, z]], [0.07, 0.01], 'cloth', { sides: 4, tex: 'weave' });
      }
    for (const k of [-1, 1]) { // the side's cloth hung over the quarters
      const z = -HL * 0.86, x = k * (halfAt(z) + 0.28), y = D + sheer(z);
      poly([[x, y + 0.6, z - 0.75], [x, y + 0.6, z + 0.75], [x, y - 0.75, z + 0.75], [x, y - 1.15, z], [x, y - 0.75, z - 0.75]], 'team', [0, D, z], { tex: 'canvas' });
      poly([[x + k * 0.02, y + 0.2, z - 0.28], [x + k * 0.02, y + 0.2, z + 0.28], [x + k * 0.02, y - 0.45, z]], 'gold', [0, D, z], { tex: 'carve' });
      rod([x, y + 0.64, z - 0.9], [x, y + 0.64, z + 0.9], 0.05, 'spar');
    }

    // ---- pack: 36 bytes a vertex; aux is 0 or the painted cell and u, v in 256ths of a tile (Mesh3D.PaintedUv) ----
    const buf = Buffer.alloc(out.length * 36);
    out.forEach(([p, n, mat, uv, ao, t], i) => {
      const o = i * 36, cell = FIRST + TILES.indexOf(t);
      const q = k => clamp(Math.round(uv[k] * 256), 0, 511);
      let aux = 1 + (cell & 63) + q(0) * 64 + q(1) * 32768;
      if (cell >= 64) aux = -aux;
      [p[0], p[1], p[2], n[0], n[1], n[2], mat === 'team' ? 1 : METAL.has(mat) ? 2 : 0, aux].forEach((v, j) => buf.writeFloatLE(v, o + j * 4));
      rgb(colours[mat]).forEach((c, j) => buf[o + 32 + j] = clamp(Math.round(c * ao), 0, 255));
      buf[o + 35] = 255;
    });
    bins.set('ship_' + h.id, buf);
    stats[h.id] = out.length / 3;

    const mesh = new Mesh({ name: 'ship_' + h.id, vertices: {} });
    const keys = new Map(), faces = [];
    const key = p => {
      const s = p.map(v => (v * 16).toFixed(2)).join();
      let k = keys.get(s);
      if (!k) { k = 'v' + keys.size.toString(36); keys.set(s, k); mesh.vertices[k] = p.map(v => +(v * 16).toFixed(3)); }
      return k;
    };
    for (let i = 0; i < out.length; i += 3) {
      const vk = [0, 1, 2].map(j => key(out[i + j][0]));
      if (new Set(vk).size === 3) faces.push(new MeshFace(mesh, { vertices: vk, texture: tex[out[i][2]].uuid }));
    }
    mesh.addFaces(...faces);
    mesh.init();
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
