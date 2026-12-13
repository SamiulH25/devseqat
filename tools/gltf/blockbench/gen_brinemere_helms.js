// Brinemere helmet studies, not yet in the game: run through Blockbench MCP in an empty "free" project,
// eval(fs.readFileSync(repo + '/tools/gltf/blockbench/gen_brinemere_helms.js', 'utf8'))(repo).
// Top row: morion, war hat, barbute (the hired), armet (the houses). Bottom row: the Harbour Wardens' beasts.
// With figure set (gen_brinemere_figures.js) nothing is built: the helms are handed over, on a head without the bust.
(repo, figure = false, shared = null) => {
  const fs = requireNativeModule('fs');
  // shared: a kit export's lib; the helms then bring no head, the game draws its own
  const lib = shared ?? eval(fs.readFileSync(repo + '/tools/gltf/blockbench/bb_brevon_lib.js', 'utf8'))();
  const { paint, speckle, part, face, loft, ring, arc, limb, tube, box, plate, cloth, dye } = lib;
  const grain = px => speckle(px, 240, [0.86, 0.94, 1.1]);
  paint('sea', 'm1_sea', '#2f8f80', grain);
  paint('seadk', 'm1_sea_dark', '#185248', grain);
  paint('brass', 'm6_brass', '#c49a45', grain);

  /// Head and shoulders, so the helm has a man under it.
  const bust = (coat = 'black') => {
    if (shared) return;
    loft([[-3.4, 1.5], [-2.6, 2.1], [-1, 2.55], [1.2, 2.55], [2.4, 1.9], [2.8, 0.9]].map(([y, r]) => ring(y, r, r, 10)), 'skin', { capB: 'skin' });
    for (const x of [-1, 1]) box([x, 0, 2.5], [0.4, 0.28, 0.12], 'leatherdk');
    box([0, -0.9, 2.65], [0.28, 0.6, 0.25], 'skin');
    if (!figure) loft([[-9, 5, 2.8], [-6, 4.8, 2.9], [-4.4, 3, 2.2], [-3.2, 1.3, 1.3]].map(([y, a, b]) => ring(y, a, b, 10)), coat, { capA: coat, capB: coat });
  };
  const domes = (rows, mat, n = 14) => loft(rows.map(([y, r, rz]) => ring(y, r, rz ?? r * 1.06, n)), mat, { capB: mat });
  /// A helm open at the face: a shell from a0 round the back to 360 - a0.
  const shell = (rows, mat, a0, n = 14) => loft(rows.map(([y, r]) => arc(y, r, a0, 360 - a0, n)), mat, { closed: false });
  /// A fin in the upright plane through the crown: outline in [forward, up].
  const fin = (outline, mat, x = 0, half = 0.16, rim = 'brass') => plate(outline, (u, v, t) => [x + t, v, u], half, mat, rim);
  const rivets = (y, r, n = 10) => { for (let i = 0; i < n; i++) { const a = i * 2 * Math.PI / n; box([r * Math.sin(a), y, r * 1.06 * Math.cos(a)], [0.16, 0.16, 0.16], 'brass'); } };

  /// A ring with every other corner drawn out and down: flared, pointed edges.
  const star = (y, r, out, drop, n = 16, rz = 1.06) => Array.from({ length: n }, (_, k) => {
    const a = k * 2 * Math.PI / n, q = k % 2 ? 0 : 1, m = r + q * out;
    return [m * Math.sin(a), y - q * drop, m * rz * Math.cos(a)];
  });
  /// A swept horn or wave tip: thick at the root, to a point.
  const horn = (pts, r, mat) => tube(pts, pts.map((_, i) => r * (1 - i / (pts.length - 1)) + 0.04), mat, 6);

  const morion = () => {
    bust('seadk');
    domes([[1.1, 3], [2.8, 2.85], [4.2, 2], [5, 0.7]], 'steel');
    // the boat brim, drawn out to a long prow and stern
    const rim = (rx, rz, y, lift, reach) => Array.from({ length: 24 }, (_, k) => { const a = k * Math.PI / 12, c = Math.cos(a), e = Math.abs(c) ** 5; return [rx * Math.sin(a) * (1 - 0.3 * e), y + lift * e, c * (rz + reach * e)]; });
    loft([rim(3, 3.2, 1.3, 0, 0), rim(4.6, 5.6, 0, 4.4, 2.6)], 'steel');
    loft([rim(4.6, 5.6, 0, 4.4, 2.6), rim(4.75, 5.85, 0.6, 4.7, 2.8)], 'brass');
    for (const s of [-1, 1]) horn([[0, 4.7, s * 8.4], [0, 6.2, s * 8.9], [0, 7.2, s * 8], [0, 6.8, s * 7]], 0.45, 'brass');
    // the fin: a breaking wave
    fin([[2.8, 2.8], [4.2, 6.4], [2.4, 6], [2, 9.4], [0, 7.6], [-1.6, 11], [-2.8, 8], [-5.6, 9.8], [-4.8, 6.6], [-7.6, 6.2], [-4.4, 4.2], [-2.8, 2.6], [-1, 4.6], [1.2, 4.6]], 'sea', 0, 0.24);
    for (const [a, b] of [[[2, 9.4], [1, 4.4]], [[-1.6, 11], [-0.6, 4.6]], [[-5.6, 9.8], [-2, 3.8]], [[-7.6, 6.2], [-3, 3]]]) horn([[0, b[1], b[0]], [0, (a[1] + b[1]) / 2, (a[0] + b[0]) / 2], [0, a[1], a[0]]], 0.36, 'brass');
  };

  /// Brinemere's shape, the scallop: ribbed wedges between two angles, the outer edge bulging rib by rib. `to(u, v, t)`
  /// stands it in space (u across, v up, from the hinge), r0 to r1 the inner and outer edge, raised ribs thicker.
  const scallop = (to, r0, r1, a0, a1, n, mats, thick = 0.3, rib = null, bulge = 0.09) => {
    const at = (r, a) => [r * Math.sin(a), r * Math.cos(a)];
    for (let i = 0; i < n; i++) {
      const a = a0 + (a1 - a0) * i / n, b = a0 + (a1 - a0) * (i + 1) / n, m = (a + b) / 2;
      const edge = typeof r1 === 'function' ? r1 : () => r1;
      const outline = [at(r0, a), at(edge(a), a), at(edge(m) * (1 + bulge), m), at(edge(b), b), at(r0, b)];
      plate(outline, to, thick * (i % 2 ? 0.65 : 1), mats[i % mats.length], mats[i % mats.length]);
      if (rib) for (const s of [-1, 1]) limb(to(...at(r0, m), s * thick * (i % 2 ? 0.65 : 1)), to(...at(edge(m) * (1 + bulge * 0.7), m), s * thick), [[0, 0.1], [1, 0.22]], rib, 4);
    }
  };

  /// The crossbowman's kettle: a fluted skull and a scalloped brim that stops above his eyes, long over the neck.
  const warHat = () => {
    bust('black');
    loft([[1.4, 2.85], [2.9, 2.7], [4.2, 2], [5.1, 0.6]].map(([y, r]) => ring(y, r, r * 1.06, 16)), (i, j) => j % 2 ? 'steel' : 'steeldk', { capB: 'steeldk' });
    loft([ring(1.35, 2.95, 3.12, 16), ring(2.05, 2.93, 3.1, 16)], 'leatherdk');
    const brim = (y, r, front, back, wave) => Array.from({ length: 24 }, (_, k) => {
      const a = k * Math.PI / 12, c = Math.cos(a), f = Math.max(0, c) ** 4, t = Math.max(0, -c) ** 2, q = r * (k % 2 ? 1 : 1 + wave);
      return [q * Math.sin(a), y + front * 0.3 * f - back * t + (k % 2 ? wave * 3 : 0), q * 1.06 * c + front * f - back * t];
    });
    loft([brim(1.55, 2.9, 0, 0, 0), brim(0.8, 5.4, 1.4, 2.3, 0.1)], (i, j) => Math.floor(j / 2) % 2 ? 'steel' : 'steeldk');
    loft([brim(0.8, 5.4, 1.4, 2.3, 0.1), brim(0.35, 5.55, 1.5, 2.3, 0.1)], 'steeldk');
    // the neck curtain, strapped under the chin
    loft([arc(1.3, 2.75, 70, 290, 10), arc(-1, 2.9, 66, 294, 10), arc(-3.4, 3.4, 60, 300, 10)], (i, j) => j % 2 ? 'seadk' : 'sea', { closed: false });
    for (const s of [-1, 1]) limb([s * 2.6, 1.3, 0.9], [0, -3.1, 2.1], [[0, 0.18], [1, 0.18]], 'leatherdk', 4);
    // a small shell over the brow
    scallop((u, v, t) => [u, 2.1 + v, 3.2 - v * 0.35 + t], 0.2, 2.1, -1.1, 1.1, 5, ['sea', 'seadk'], 0.22);
  };

  /// The guard's sallet: a great scallop for a comb, fluted cheeks, a long tail, the face open in a T.
  const barbute = () => {
    bust('seadk');
    loft([[0.9, 3.05], [2.9, 2.9], [4.2, 1.9], [4.9, 0.5]].map(([y, r]) => ring(y, r, r * 1.08, 16)), 'steeldk', { capB: 'steeldk' });
    loft([arc(-3.6, 3.1, 24, 336, 14), arc(-1.6, 2.95, 24, 336, 14), arc(-0.5, 3.1, 24, 336, 14)], (i, j) => j % 2 ? 'steel' : 'steeldk', { closed: false });
    loft([arc(-0.5, 3.1, 55, 305, 14), arc(1, 3.1, 55, 305, 14)], 'steeldk', { closed: false });
    loft([ring(0.85, 3.22, 3.45, 16), ring(1.55, 3.18, 3.4, 16)], 'steel');
    box([0, 0.2, 3.35], [0.26, 1, 0.16], 'steel');
    // the tail, plate over plate
    for (let i = 0; i < 3; i++) loft([arc(-1.2 - i * 1.1, 3.05 + i * 0.35, 112, 248, 6), arc(-2.6 - i * 1.15, 3.55 + i * 0.6, 112, 248, 6)], i % 2 ? 'steeldk' : 'steel', { closed: false });
    // the comb: a shell standing fore and aft
    scallop((u, v, t) => [t, 2 + v, -u], 1.6, 5.6, -1.15, 1.75, 7, ['sea', 'seadk'], 0.55, 'steel');
  };

  /// The closed house helm: a wide brow over a narrow chin, a hawk's visor, angry slanted sights.
  const closedHelm = (mat, beak) => {
    loft([ring(-2, 2.3, 2.5, 14), ring(0, 2.9, 3, 14), ring(2.4, 3.3, 3.4, 14), ring(4.2, 2.4, 2.6, 14), ring(5.3, 0.25, 0.4, 14, 0, -0.5)], mat);
    loft([ring(-1.8, 2.4, 2.6, 16), ring(-3.2, 2.1, 2.3, 16)], mat);
    loft([star(-3.2, 2.1, 0, 0), star(-4.8, 3.9, 1.5, 1)], mat);
    loft([star(-4.8, 3.9, 1.5, 1), star(-5.2, 4, 1.6, 1.05)], 'gold');
    const at = (y, w, z, back = 1.3, dip = 0.4) => [[-w, y, 2], [-w * 0.55, y - dip * 0.4, z - back], [0, y - dip, z], [w * 0.55, y - dip * 0.4, z - back], [w, y, 2]];
    // the sight is a real opening: a lip below, a brow overhanging, and dark set back between them
    loft([at(-3, 1.5, 3), at(-1, 2.4, 3.6 + beak), at(0.95, 3.1, 4.3, 0.55, 0.95), at(1.2, 3.1, 3.85, 0.55, 0.95), at(1.45, 3.1, 3.85, 0.55, 0.95), at(1.7, 3.1, 4.35, 0.55, 0.95), at(2.6, 3.2, 3.6)],
      band => band === 2 || band === 3 || band === 4 ? 'black' : mat, { closed: false });
    // a bar down the middle parts the two eyes
    limb([0, -0.1, 4.35], [0, 0.9, 4.4], [[0, 0.34], [1, 0.34]], mat, 6);
    for (const s of [-1, 1]) {
      horn([[0, 1.45, 4.1], [s * 1.7, 2.1, 3.6], [s * 3.2, 3.2, 1.9], [s * 4.3, 4.8, -0.4]], 0.45, 'gold');
      plate([[0.6, -0.6], [-2.2, 1.6], [-5, 3.8], [-3.4, 1.2], [-4.6, 0.6], [-2.6, -0.2], [-3.4, -1.6], [-1, -1.6]], (u, v, t) => [s * (3 - u * 0.28) + t, v, u], 0.12, 'sea', 'gold');
    }
    horn([[0, 2, 3.7], [0, 4.4, 2.9], [0, 6, 1], [0, 6.2, -1]], 0.4, 'gold');
  };

  const armet = () => {
    bust('black');
    closedHelm('steel', 2);
    fin([[2.6, 3.4], [2.8, 7.4], [0.6, 6.6], [-0.4, 10.4], [-2.2, 7.8], [-4.8, 10], [-4.6, 6.6], [-7.6, 6.4], [-5, 4.4], [-6.4, 2], [-2.6, 3.6], [0, 4.8]], 'sea', 0, 0.3, 'gold');
  };

  /// The Harbour Warden's great helm, a wreath in the house colours and the mantle down the back.
  const warden = () => () => {
    bust('seadk');
    dye({ steel: 'steel' }, () => closedHelm('steel', 1.1));
    loft([ring(3.5, 2.75, 2.9, 14), ring(4.05, 2.85, 3, 14), ring(4.5, 2.2, 2.35, 14)], (i, j) => j % 2 ? 'sea' : 'linen');
    const cols = [-1, -0.6, -0.2, 0.2, 0.6, 1];
    cloth([[4.4, -2.3, 2.6], [2, -4.4, 4.2], [-2.6, -6.4, 6], [-7.4, -8.4, 8.4]].map(([y, z, w], i) => cols.map((c, j) => [c * w, y + (i === 3 && j % 2 ? 3 : 0), z - (j % 2 ? 0.55 : 0) + Math.abs(c) * 0.9])), (i, j) => i === 2 ? 'sea' : 'seadk', [0, 0, -1]);
  };

  const kraken = () => {
    loft([[4.3, 1.5, 0], [6, 2.1, -0.3], [8, 2, -0.9], [9.6, 1.1, -1.7], [10.2, 0.2, -2.3]].map(([y, r, z]) => ring(y, r, r, 10, 0, z)), 'gold');
    for (const s of [-1, 1]) { box([s * 1.2, 5.9, 1.5], [0.55, 0.55, 0.3], 'linen'); box([s * 1.2, 5.9, 1.85], [0.14, 0.45, 0.08], 'black'); }
    const arm = pts => tube(pts, pts.map((_, i) => 0.72 - i * 0.115), 'gold', 6, { capB: 'gold' });
    for (const s of [-1, 1]) {
      arm([[s * 0.8, 4.8, 1.6], [s * 2.4, 4.6, 3], [s * 3.5, 2.8, 2.9], [s * 4, 1.4, 2.2], [s * 4.9, 1.5, 2.4], [s * 5.1, 2.5, 2.8]]);
      arm([[s * 1.5, 5, 0], [s * 3.4, 4.6, 0], [s * 4.5, 3, -0.6], [s * 4.5, 1, -1], [s * 5.4, 0.3, -0.8], [s * 6, 1.2, -0.4]]);
      arm([[s * 0.9, 5, -1.6], [s * 2.2, 4.2, -3.4], [s * 2.6, 2.2, -4.4], [s * 2.4, 0.2, -5], [s * 3, -0.8, -5.6], [s * 3.8, -0.2, -5.6]]);
      arm([[s * 0.3, 4.9, 1.9], [s * 0.9, 5.2, 3.5], [s * 1.6, 6.6, 4.1], [s * 1.5, 7.8, 3.6], [s * 0.9, 7.6, 3.2], [s * 0.9, 7, 3.4]]);
    }
  };

  const heron = () => {
    for (const s of [-1, 1]) limb([s * 0.6, 4.3, 0], [s * 0.6, 6, 0], [[0, 0.22], [1, 0.26]], 'golddk', 6);
    tube([[0, 6.4, -2.6], [0, 6.6, -1.2], [0, 7, 0.2], [0, 7.4, 1.2]], [0.2, 1.1, 1.35, 0.7], 'linen', 8);
    tube([[0, 7.2, 1], [0, 8.8, 2.2], [0, 10, 1.6], [0, 11, 1.1], [0, 11.9, 1.8]], [0.6, 0.38, 0.34, 0.34, 0.6], 'linen', 7, { capB: 'linen' });
    limb([0, 11.9, 2], [0, 11, 5.4], [[0, 0.42], [1, 0.05]], 'gold', 6);
    for (const s of [-1, 1]) {
      box([s * 0.55, 12.1, 2], [0.1, 0.16, 0.16], 'black');
      // wings thrown up and back
      plate([[1, 6.6], [-0.6, 8.2], [-2, 11], [-4.6, 13], [-3.8, 11], [-5.4, 10.6], [-4, 9.4], [-5.2, 8.6], [-3.2, 7.8], [-3.6, 6.6], [-1.4, 6.3]],
        (u, v, t) => [s * (1 + (v - 6.3) * 0.5) + t, v, u], 0.14, 'linen', 'sea');
    }
    limb([0, 12.2, 1.6], [0, 12.8, -1], [[0, 0.18], [1, 0.04]], 'black', 5);
  };

  const swordfish = () => {
    tube([[0, 7.2, -5], [0, 5.6, -3.2], [0, 5.6, -1], [0, 6.2, 1.2], [0, 6.6, 3], [0, 6.8, 4.2]], [0.3, 0.7, 1.45, 1.55, 0.95, 0.45], 'sea', 8);
    limb([0, 6.8, 4], [0, 8, 10], [[0, 0.45], [1, 0.05]], 'gold', 6);
    fin([[2.4, 7.4], [1.2, 11.4], [-0.4, 9], [-2, 8.6], [-3.4, 6.2], [-1, 6.6]], 'gold', 0, 0.14, 'golddk');
    fin([[-4.4, 6.9], [-7.6, 10.4], [-6, 7.3], [-7.2, 4.4], [-4.4, 6]], 'gold', 0, 0.2, 'golddk');
    for (const s of [-1, 1]) {
      box([s * 1.05, 6.9, 2.8], [0.14, 0.32, 0.32], 'linen'); box([s * 1.2, 6.9, 2.85], [0.06, 0.15, 0.15], 'black');
      plate([[1.2, 0], [-1.6, -1.9], [-0.4, 0.1]], (u, v, t) => [s * (1.2 - v * 0.7), 5.6 + v + t, u], 0.12, 'gold', 'golddk');
      limb([s * 0.8, 3.9, 0], [s * 0.8, 4.9, 0], [[0, 0.3], [1, 0.3]], 'golddk', 6);
    }
  };

  if (figure) return { lib, bust, domes, shell, fin, rivets, morion, warHat, barbute, armet, warden: warden(), kraken, heron, swordfish, star, horn, scallop };
  // name: [x, y, helm, beast]; all turned three quarters to the viewer
  const all = { morion: [-30, 9, morion], war_hat: [-10, 9, warHat], barbute: [10, 9, barbute], armet: [30, 9, armet],
    warden_kraken: [-20, -16, warden, kraken], warden_heron: [0, -16, warden, heron], warden_swordfish: [20, -16, warden, swordfish] };
  const c = Math.cos(-0.65), n = Math.sin(-0.65);
  /// Grow a mesh about the crown, then turn it and stand it in its place.
  const place = (m, x, y, grow) => {
    for (const k in m.vertices) {
      const [vx, vy, vz] = m.vertices[k], px = vx * grow, pz = vz * grow;
      m.vertices[k] = [x + px * c - pz * n, y + 4.3 + (vy - 4.3) * grow, px * n + pz * c];
    }
    return m;
  };
  Undo.initEdit({ elements: [], outliner: true, textures: [] });
  const made = Object.entries(all).flatMap(([name, [x, y, build, beast]]) => [
    place(part(name, [0, 0, 0], beast ? build(beast) : build), x, y, 1),
    ...(beast ? [place(part(name + '_beast', [0, 0, 0], beast), x, y, 1.35)] : [])]);
  Undo.finishEdit('Brinemere helm studies', { elements: made, outliner: true, textures: Texture.all });
  Canvas.updateAll();
  return made.map(m => [m.name, Object.keys(m.faces).length]);
}
