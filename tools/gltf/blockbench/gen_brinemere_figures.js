// Brinemere full-figure studies, not yet in the game: run through Blockbench MCP in a "free" project,
// eval(fs.readFileSync(repo + '/tools/gltf/blockbench/gen_brinemere_figures.js', 'utf8'))(repo).
// Left to right: pavise crossbowman, guard, Harbour Warden. 16 units = 1 m; the helms come from gen_brinemere_helms.js.
// With kit set (gen_brinemere_tree.js) nothing is built: the body pieces and the three showcase men are handed over.
(repo, kit = false, shared = null) => {
  const fs = requireNativeModule('fs');
  const H = eval(fs.readFileSync(repo + '/tools/gltf/blockbench/gen_brinemere_helms.js', 'utf8'))(repo, true, shared);
  const { part, face, loft, ring, arc, limb, tube, box, plate, cloth } = H.lib;
  const { star, horn, scallop } = H;
  const HEAD = 25.4; // the game's man: the same joints and girths as Brevon's kits (export_brevon_kits.js)

  /// A shell over the shoulder: ribbed, with a scalloped lip.
  const shell = (s, r, mat, lip) => {
    const rib = (y, a, cx, drop) => Array.from({ length: 20 }, (_, k) => {
      const t = k * Math.PI / 10, q = k % 2 ? 0.8 : 1.08;
      return [s * cx + a * q * Math.sin(t), y - (k % 2 ? 0 : drop), a * q * Math.cos(t)];
    });
    loft([rib(23, r * 0.2, 3.5, 0), rib(22.5, r * 0.7, 3.8, 0), rib(21.2, r, 4.1, 0.2), rib(19.8, r * 1.15, 4.35, 0.6)], mat, { capA: mat });
    loft([rib(19.8, r * 1.15, 4.35, 0.6), rib(19.45, r * 1.2, 4.4, 0.65)], lip);
  };
  /// Legs set apart, one foot forward: `dz` how far. Plated men wear sabatons, the hired wrapped shins and sea boots.
  const leg = (s, hose, plated, dz = 0) => {
    const x = s * 2.4, z = dz, hip = [s * 1.8, 13.2, 0], knee = [s * 2.15, 6.8, dz * 0.65], ankle = [x, 1.7, dz];
    const skin = plated ? 'steel' : 'leatherdk';
    const shoe = [[-1.15, 0.75, 1.45], [-0.55, 1.05, 2.15], [0.45, 1.12, 1.75], [1.55, 1.02, 1.2], [plated ? 3.1 : 2.45, plated ? 0.2 : 0.55, 0.75]];
    loft(shoe.map(([d, w, h]) => [[x - w, 0.35, z + d], [x + w, 0.35, z + d], [x + w * 0.92, h * 0.7, z + d], [x + w * 0.5, h, z + d], [x - w * 0.5, h, z + d], [x - w * 0.92, h * 0.7, z + d]]), skin, { capA: skin, capB: skin });
    loft([[-1.22, 0.75], [-0.55, 1.05], [0.45, 1.12], [1.55, 1.02], [2.55, 0.55]].map(([d, w]) => [[x - w - 0.1, 0, z + d], [x + w + 0.1, 0, z + d], [x + w + 0.1, 0.36, z + d], [x - w - 0.1, 0.36, z + d]]), 'leatherdk', { capA: 'leatherdk', capB: 'leatherdk' });
    limb(hip, knee, [[-0.05, 1.4], [0.2, 1.55], [0.65, 1.25], [1.04, 1.02]], plated ? 'steel' : hose, 8, { capA: hose, capB: hose });
    limb(knee, ankle, [[-0.04, 1.04], [0.25, 1.1], [0.8, 0.8], [1.16, 0.8]], plated ? 'steel' : hose, 8, { capA: hose });
    const front = [knee[0], knee[1], knee[2] + 1.05];
    if (plated) {
      scallop((u, v, t) => [front[0] + u, front[1] - 0.8 + v, front[2] + 0.15 + t], 0, 2, -1.25, 1.25, 5, ['steel', 'gold'], 0.2);
      limb(knee, ankle, [[0.82, 1.0], [0.92, 1.0]], 'gold');
    } else {
      for (const t of [0.12, 0.26, 0.4]) limb(knee, ankle, [[t, 1.24 - t * 0.3], [t + 0.09, 1.22 - t * 0.3]], 'linen');
      limb(knee, ankle, [[0.5, 1.28], [0.76, 1.04], [1.16, 0.95]], 'leather');
      limb(knee, ankle, [[0.46, 1.45], [0.6, 1.4]], 'leatherdk', 8, { capA: 'leatherdk' });
      box(front, [0.8, 0.7, 0.2], 'leather');
    }
  };
  /// Upper arm and forearm at the game's girths, a fist on the end. Hired sleeves are rolled over a bare forearm.
  const arm = (s, elbow, hand, sleeve, plated) => {
    const sh = [s * 3.7, 21.3, 0];
    limb(sh, elbow, [[-0.1, 0.55], [0.06, 1.4], [0.4, 1.36], [0.75, 1.12], [1.05, 0.98]], sleeve, 8, { capA: sleeve, capB: sleeve });
    limb(elbow, hand, [[-0.06, 0.95], [0.25, 1.08], [0.62, 0.88], [0.98, 0.66]], plated ? 'steel' : 'skin', 8, { capA: sleeve });
    if (plated) {
      limb(sh, elbow, [[0.82, 1.3], [1.12, 1.3]], 'gold');
      limb(elbow, hand, [[0.55, 1.22], [0.66, 1.18], [0.98, 0.74]], 'steel', 8, { capA: 'steeldk' });
    } else {
      limb(sh, elbow, [[0.86, 1.3], [1.08, 1.25]], 'linen');
      limb(elbow, hand, [[0.42, 1.14], [0.96, 0.86]], 'leather', 8, { capA: 'leatherdk' });
      for (const t of [0.52, 0.72]) limb(elbow, hand, [[t, 1.22 - t * 0.3], [t + 0.07, 1.2 - t * 0.3]], 'leatherdk');
    }
    box(hand, [0.75, 0.75, 0.8], plated ? 'steeldk' : 'skin');
  };
  const CHEST = [[12.4, 3.0, 2.15], [14.3, 2.85, 2.0], [16, 2.9, 2.1], [17.5, 3.12, 2.28], [19.1, 3.4, 2.38], [20.9, 3.5, 2.1], [22.3, 2.3, 1.55]];
  const torso = (mat, puff = 0) => loft(CHEST.map(([y, a, b]) => ring(y, a + puff, b + puff, 14)), mat, { capA: mat, capB: mat });
  const neck = () => limb([0, 21.8, 0], [0, 24, 0], [[0, 1.25], [1, 1.15]], 'skin', 8);
  /// A moustache with drooping ends, and a beard of `long` under it (none for a clean chin).
  const whiskers = (hair, long = 0) => {
    for (const s of [-1, 1]) tube([[0, 24.25, 2.35], [s * 0.8, 24.15, 2.25], [s * 1.35, 23.5, 1.9], [s * 1.5, 22.8, 1.75]], [0.34, 0.3, 0.2, 0.05], hair, 5);
    if (long) loft([ring(23.7, 1.5, 0.7, 10, 0, 1.55), ring(22.7, 1.45, 0.8, 10, 0, 1.75), ring(23.3 - long, 0.3, 0.25, 10, 0, 2.1)], hair, { capA: hair, capB: hair });
  };
  const belt = (y, r, mat) => loft([ring(y, r, r * 0.74, 16), ring(y + 1.1, r, r * 0.74, 16)], mat);
  const strap = (pts, mat, r = 0.4) => tube(pts, pts.map(() => r), mat, 5);
  const pouch = (x, y, z, w = 0.8) => { box([x, y, z], [w, 0.95, 0.55], 'leather'); box([x, y + 0.65, z + 0.1], [w + 0.1, 0.35, 0.62], 'leatherdk'); box([x, y + 0.4, z + 0.75], [0.14, 0.3, 0.08], 'steeldk'); };
  /// A coil of line hung flat at the hip.
  const coil = (cx, cy, cz) => { for (const [r, d] of [[1.4, 0], [1.15, 0.3], [0.9, 0.55]]) tube(Array.from({ length: 13 }, (_, k) => { const a = k * Math.PI / 6; return [cx + d * 0.4, cy + r * Math.cos(a), cz + r * Math.sin(a) * 0.8 + d * 0.3]; }), Array(13).fill(0.22), 'linen', 5); };
  /// A skirt cut in tongues, one row over the next.
  const skirt = (from, rows, r, drop, mats) => { for (let i = rows - 1; i >= 0; i--) { const y = from - i * drop, w = r + i * 0.45; loft([ring(y + drop * 0.8, w - 0.3, (w - 0.3) * 0.74, 20), star(y - drop * 0.25, w + 0.15, 0.2, drop * 0.45, 20, 0.74)], (a, j) => mats[(i + (j >> 1)) % mats.length]); } };
  /// A scallop shell standing out from whatever it is fixed to: hinge at (cx, cy, z), bulged `dome` deep, its two ears.
  const emblem = (cx, cy, z, r, dome, mats, ear) => {
    const to = (u, v, t) => [cx + u, cy + v, z + t + dome * Math.max(0, 1 - (u * u + (v - r * 0.55) ** 2) / (r * r * 0.75))];
    scallop(to, 0.2, a => r * (1 - 0.2 * a * a), -1.2, 1.2, 9, mats, r * 0.05, null, 0.07);
    for (const s of [-1, 1]) plate([[0, 0], [s * r * 0.34, r * 0.04], [s * r * 0.3, r * 0.3]], to, r * 0.05, ear, ear);
    limb(to(-r * 0.22, 0, 0), to(r * 0.22, 0, 0), [[0, r * 0.07], [1, r * 0.07]], ear, 6);
  };
  /// A tall shield: one bowed board with a scalloped head, rimmed all round. Returns the depth at its middle.
  const tower = (cx, z, w, h, field, rim) => {
    const cols = Array.from({ length: 13 }, (_, i) => i / 6 - 1);
    const x = c => cx + c * w * 1, bow = c => z + 1.4 * (1 - c * c);
    const top = (c, i) => h - 3.2 * c * c + (i % 2 ? 0 : 0.7) - (i % 4 === 0 ? 0 : 0.15);
    const grid = [() => 1, () => 2.6, () => h * 0.4, () => h * 0.7, top].map((y, r) => cols.map((c, i) => [x(c * (r === 0 ? 0.82 : 1)), y(c, i), bow(c)]));
    cloth(grid, field, [0, 0, 1], 0.55, 'wood');
    for (const pts of [grid[0], grid[4], grid.map(r => r[0]), grid.map(r => r[12])]) tube(pts, pts.map(() => 0.42), rim, 5);
    for (const c of [-0.8, 0, 0.8]) for (const y of [2.4, h - 4.6]) box([x(c), y, bow(c) + 0.25], [0.28, 0.28, 0.2], rim);
    return z + 1.4;
  };

  const crossbowman = () => {
    leg(-1, 'sea', false, 1.4); leg(1, 'linen', false, -0.8); neck();
    whiskers('leatherdk', 2);
    torso('linen');
    // a quilted leather jack, open at the throat, its skirt in two rows
    loft(CHEST.slice(0, 6).map(([y, a, b]) => ring(y, a + 0.2, b + 0.2, 14)), (i, j) => j % 2 ? 'leather' : 'leatherdk', { capB: 'leather' });
    skirt(12.6, 3, 3, 1.5, ['leather', 'leatherdk']);
    belt(13.6, 3.35, 'leatherdk'); box([0, 14.15, 2.6], [0.7, 0.65, 0.18], 'steeldk');
    strap([[-3.3, 21.2, 1.3], [-1, 18.6, 2.7], [1.4, 16.2, 2.6], [3, 14.4, 2]], 'sea', 0.55);
    strap([[3.3, 21.2, 1.3], [1, 18.6, 2.75], [-1.4, 16.2, 2.65], [-3, 14.4, 2]], 'leatherdk', 0.3);
    // bolts at his hip, a pouch and a coil of spare cord
    loft([ring(8.4, 0.95, 0.75, 8, -3.9, 0.9), ring(13.4, 1.25, 1, 8, -3.7, 0.6)], 'leather', { capA: 'leatherdk', capB: 'leatherdk' });
    for (const [dx, dz] of [[-0.5, -0.3], [0.45, -0.35], [0, 0.35], [-0.35, 0.4]]) {
      limb([-3.7 + dx, 13, 0.6 + dz], [-4 + dx * 1.6, 15.6, 0.7 + dz * 1.6], [[0, 0.14], [1, 0.14]], 'wood', 4);
      for (const t of [0, 1.57]) box([-3.96 + dx * 1.55, 15.3, 0.69 + dz * 1.55], [0.42, 0.55, 0.06], 'linen', [Math.cos(t), 0, Math.sin(t)], [0, 1, 0], [-Math.sin(t), 0, Math.cos(t)]);
    }
    pouch(2.4, 12.9, 2.5); coil(3.9, 11.6, 0.4);
    scallop((u, v, t) => [3.7 + t, 20.2 + v, u], 0, 2.6, -1.3, 1.3, 5, ['steeldk', 'steel'], 0.3);
    // the crossbow at the ready, both hands on it, its bow out to his right
    const nose = [-6.2, 17.2, 3.2], butt = [2.6, 14.2, 3.6];
    limb(butt, nose, [[0, 0.75], [0.3, 0.5], [1, 0.55]], 'wood', 6, { capA: 'leatherdk', capB: 'steeldk' });
    const prod = [[-4, 21.8, 2.2], [-5.6, 20.2, 3.6], [-6.2, 17.2, 4], [-6, 13.8, 3.6], [-4.6, 11.8, 2.2]];
    tube(prod, [0.26, 0.45, 0.62, 0.45, 0.26], 'steeldk', 6);
    tube([prod[0], [-1.5, 15.6, 3.9], prod[4]], [0.11, 0.11, 0.11], 'linen', 4);
    limb([-1.3, 15.75, 4.3], [2.4, 14.5, 4.4], [[0, 0.16], [1, 0.16]], 'steeldk', 4);
    tube([[-6.4, 17.9, 2.8], [-7.6, 18.2, 3.2], [-7.6, 16.8, 3.2], [-6.4, 16.3, 2.8]], [0.2, 0.2, 0.2, 0.2], 'steeldk', 5);
    arm(1, [4.9, 16.4, 0.6], [1.4, 14.2, 3.7], 'sea');
    arm(-1, [-5.3, 16.8, 0.4], [-3.4, 15.6, 3.5], 'sea');
    // the pavise beside him, on its spike
    const front = tower(9.2, -0.4, 3.9, 19.5, (i, j) => j < 2 || j > 9 ? 'seadk' : 'sea', 'steeldk');
    emblem(9.2, 7.5, front + 0.3, 3.7, 0.9, ['linen'], 'steeldk');
    limb([9.2, 1, 0.6], [9.2, -0.2, 0.6], [[0, 0.5], [1, 0.05]], 'steeldk');
  };

  const guard = () => {
    leg(-1, 'seadk', false, -1); leg(1, 'seadk', false, 1.8); neck();
    whiskers('wood');
    torso('mail');
    skirt(12.4, 3, 3.05, 1.35, ['mail', 'mail', 'steeldk']);
    // a fluted iron breastplate: the ribs spread from the waist like a shell's
    loft([[14.4, 3.05, 2.2], [16, 3.1, 2.35], [19.1, 3.6, 2.65], [21, 3.65, 2.25]].map(([y, a, b]) => [[-a, y, 0], [-a * 0.7, y, b * 0.85], [0, y - 0.3, b + 0.6], [a * 0.7, y, b * 0.85], [a, y, 0]]), 'steeldk', { closed: false });
    for (const u of [-1, -0.5, 0, 0.5, 1]) tube([[u * 0.5, 14.5, 2.9 - Math.abs(u) * 0.4], [u * 1.7, 17.6, 3.3 - Math.abs(u) * 0.6], [u * 2.8, 20.6, 3 - Math.abs(u) * 0.8]], [0.14, 0.24, 0.3], 'steel', 5);
    belt(13.6, 3.3, 'leather'); box([0, 14.15, 2.62], [0.75, 0.7, 0.18], 'steel');
    pouch(-2.6, 13, 2.2, 0.7); coil(3.9, 11.8, 0.2);
    cloth([[13.7, 0.9], [10.8, 1.2], [8, 1.5]].map(([y, w], i) => [-1, 0, 1].map(k => [k * w - 0.3, y - (i === 2 && k ? 0.8 : 0), 2.9 + i * 0.45])), (i, j) => j ? 'seadk' : 'sea', [0, 0, 1]);
    strap([[3.2, 21.4, 1.4], [1.2, 19, 3.1], [-1.4, 16.4, 3.1], [-3, 14.4, 2.2]], 'leather', 0.45);
    // shells over the shoulders
    for (const s of [-1, 1]) for (let i = 0; i < 2; i++) scallop((u, v, t) => [s * (3.5 + i * 0.75 + t), 20.4 - i * 1.3 + v, u], 0, 2.7 - i * 0.5, -1.35, 1.35, 5, i ? ['steel', 'steeldk'] : ['steeldk', 'steel'], 0.34);
    // the boarding cleaver, up and ready
    arm(1, [6, 17.6, 0.8], [5.6, 18, 4], 'sea');
    const hilt = [5.6, 18, 4], dir = [0.34, 0.92, -0.18], side = [0.92, -0.34, 0];
    const on = (s, u, t = 0) => [hilt[0] + dir[0] * s + side[0] * u, hilt[1] + dir[1] * s + side[1] * u, hilt[2] + dir[2] * s + t];
    limb(on(-1.8, 0), on(1.2, 0), [[0, 0.42], [1, 0.42]], 'leatherdk', 6, { capA: 'steeldk' });
    scallop((u, v, t) => on(1.1 + v, u, t), 0, 1.9, -1.35, 1.35, 5, ['steeldk', 'steel'], 0.55);
    plate([[-0.7, 2.4], [-0.6, 8], [0.2, 10.2], [3.2, 13.4], [2.4, 9.8], [2.9, 7.6], [1.6, 7], [1, 2.4]], (u, v, t) => on(v, u, t), 0.22, 'steel', 'steeldk');
    // a scallop for a shield, held forward
    arm(-1, [-5.6, 16.4, 0.6], [-5.8, 15.2, 3.4], 'mail', true);
    emblem(-7.2, 9.8, 4.4, 7.6, 2.4, ['sea'], 'steeldk');
    limb([-7.2, 14, 6.6], [-7.2, 14, 8], [[0, 1.2], [0.6, 0.75], [1, 0.08]], 'steel', 8);
  };

  const warden = () => {
    leg(-1, 'steel', true, 1.6); leg(1, 'steel', true, -0.6); neck(); torso('steel', 0.15);
    // ribs of gold spread from the waist across the breast
    for (const u of [-1, -0.5, 0, 0.5, 1]) tube([[u * 0.4, 14.6, 2.3], [u * 1.6, 17.8, 2.75 - Math.abs(u) * 0.4], [u * 2.8, 20.8, 2.45 - Math.abs(u) * 0.7]], [0.12, 0.22, 0.3], 'gold', 5);
    skirt(12.6, 3, 3.1, 1.4, ['steel', 'steel', 'seadk']);
    belt(13.6, 3.35, 'gold');
    scallop((u, v, t) => [u, 13.6 + v, 2.75 + t], 0, 1.5, -1.3, 1.3, 5, ['gold', 'golddk'], 0.3);
    for (const s of [-1, 1]) {
      shell(s, 2.6, 'steel', 'gold');
      scallop((u, v, t) => [s * (4 + t), 22 + v, u], 0.4, 3.4, -1.2, 1.2, 7, ['sea', 'seadk'], 0.36, 'gold');
    }
    // the halberd across him in both fists
    const low = [5, 8, 3.6], high = [-10.6, 24.6, 3.6];
    const d = [high[0] - low[0], high[1] - low[1], 0].map((v, _, a) => v / Math.hypot(...a)), side = [-d[1], d[0], 0];
    const on = (s, u, t = 0) => [low[0] + d[0] * s + side[0] * u, low[1] + d[1] * s + side[1] * u, low[2] + t];
    limb(on(-5, 0), on(23.6, 0), [[0, 0.4], [1, 0.4]], 'wood', 8, { capA: 'gold' });
    const head = outline => plate(outline, (u, v, t) => on(v, u, t), 0.2, 'steel', 'gold');
    head([[0.2, 19.4], [3.4, 18.2], [4.3, 21], [3.6, 24], [0.2, 22.8]]);
    limb(on(23.4, 0), on(29, 0), [[0, 0.75], [0.35, 0.5], [1, 0.03]], 'steel', 4);
    tube([on(22.8, -0.2), on(23, -2), on(21.6, -3), on(19.8, -2.6)], [0.42, 0.42, 0.32, 0.08], 'gold', 6);
    scallop((u, v, t) => on(17.6 + v, u, t), 0, 1.6, -1.4, 1.4, 5, ['gold', 'golddk'], 0.35);
    arm(1, [5.2, 16.8, 0.6], [1.2, 12.1, 3.6], 'mail', true);
    arm(-1, [-7, 16.6, 0.8], [-5.8, 19.5, 3.6], 'mail', true);
    // the house's great shell, planted at his side, the kraken on it
    const front = tower(10.6, -1.2, 4.6, 22.5, (i, j) => j < 2 || j > 9 ? 'seadk' : 'sea', 'gold');
    const k = [10.6, 13, front + 0.5], q = 0.95;
    loft([[0, 0.3, 0], [1.2, 1.6, 0.7], [3, 2.1, 0.9], [4.8, 1.5, 0.6], [5.8, 0.15, 0]].map(([y, a, b]) => ring(k[1] + y * q, a * q, b * q, 10, k[0], k[2])), 'gold');
    for (const s of [-1, 1]) {
      box([k[0] + s * 0.65, k[1] + 1.15, k[2] + 0.6], [0.32, 0.25, 0.12], 'black', [0.9, s * 0.42, 0], [-s * 0.42, 0.9, 0]);
      const limbs = [[[0.6, 0.2], [2, -1], [3.2, -0.4], [3.6, 1.4], [2.8, 2]], [[0.5, -0.1], [1.6, -2.6], [2.9, -3.6], [3.4, -2.2], [2.6, -1.9]], [[0.3, -0.2], [0.5, -3.4], [1.4, -6], [2.6, -6.4], [2.6, -5.2]]];
      for (const pts of limbs) tube(pts.map(([u, v]) => [k[0] + s * u * q, k[1] + v * q, k[2] + 0.1 - u * 0.12]), [0.52, 0.43, 0.33, 0.22, 0.09], 'gold', 6);
    }
  };

  if (kit) return { H, HEAD, CHEST, leg, arm, torso, neck, whiskers, belt, strap, pouch, coil, skirt, emblem, tower, shell, crossbowman, guard, warden };
  const c = Math.cos(-0.35), n = Math.sin(-0.35);
  const place = (m, x) => {
    for (const key in m.vertices) { const [vx, vy, vz] = m.vertices[key]; m.vertices[key] = [x + vx * c - vz * n, vy, vx * n + vz * c]; }
    return m;
  };
  const raise = (name, build) => part(name, [0, HEAD, 0], build);
  /// The studies were cut for a bigger head: `w` across and `h` up, about the middle of the head (`lift` for a crest).
  const fit = (m, w, h, lift = 0) => {
    for (const key in m.vertices) { const [vx, vy, vz] = m.vertices[key]; m.vertices[key] = [vx * w, HEAD + lift + (vy - HEAD) * h, vz * w]; }
    return m;
  };
  Undo.initEdit({ elements: [], outliner: true, textures: [] });
  const made = [['crossbowman', -25, crossbowman, H.warHat, 0.8], ['guard', 0, guard, H.barbute, 0.8], ['warden', 27, warden, H.warden, 0.8, H.kraken]]
    .flatMap(([name, x, body, helm, w, beast]) => {
      const hired = name === 'warden' ? body : () => H.lib.dye({ gold: 'steeldk' }, body);
      const out = [place(part(name, [0, 0, 0], hired), x), place(fit(raise(name + '_helm', helm), w, 0.8), x)];
      // the beast sits on the smaller crown
      if (beast) out.push(place(fit(raise(name + '_beast', beast), 0.85, 0.85, -0.3), x));
      return out;
    });
  Undo.finishEdit('Brinemere figure studies', { elements: made, outliner: true, textures: Texture.all });
  Canvas.updateAll();
  return made.map(m => [m.name, Object.keys(m.faces).length]);
}
