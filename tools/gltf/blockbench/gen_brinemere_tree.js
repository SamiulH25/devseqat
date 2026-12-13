// Brinemere's whole tree as studies, a line at a time, not yet in the game: run through Blockbench MCP in a "free"
// project, eval(fs.readFileSync(repo + '/tools/gltf/blockbench/gen_brinemere_tree.js', 'utf8'))(repo, line).
// Lines: spear, crossbow, guard, horse, noble, and fen (the Fenmen, I to III). Left to right is rank. Names and ranks are not yet the owner's final word.
(repo, line, shared = null) => {
  const fs = requireNativeModule('fs');
  const F = eval(fs.readFileSync(repo + '/tools/gltf/blockbench/gen_brinemere_figures.js', 'utf8'))(repo, true, shared);
  const { H, HEAD, CHEST, leg, arm, torso, neck, whiskers, belt, strap, pouch, coil, skirt, emblem, tower, shell } = F;
  const { loft, ring, arc, limb, tube, box, plate, cloth, dye, part } = H.lib;
  const { bust, domes, fin, rivets, scallop, horn } = H;
  const iron = { brass: 'steeldk', golddk: 'steeldk', gold: 'steeldk' };

  // ---------- helms, cut about the middle of the head at (0, 0, 0) ----------
  /// The recruit's cap: ribbed leather with an iron brow and a shell badge.
  const cap = () => {
    bust('black');
    loft([[1, 2.75], [2.7, 2.6], [3.9, 1.7], [4.4, 0.4]].map(([y, r]) => ring(y, r, r * 1.05, 16)), (i, j) => j % 2 ? 'leather' : 'leatherdk', { capB: 'leather' });
    loft([ring(0.95, 2.9, 3.02, 16), ring(1.75, 2.88, 3, 16)], 'steeldk');
    scallop((u, v, t) => [u, 1.7 + v, 3.15 - v * 0.3 + t], 0, 1.7, -1.2, 1.2, 5, ['steel', 'steeldk'], 0.22);
    for (const s of [-1, 1]) plate([[1, 1], [-1.2, 1], [-1, -1.6], [0.2, -2.2]], (u, v, t) => [s * 2.8 + t, v, u], 0.16, 'leather', 'leatherdk');
  };
  const morion = () => dye(iron, H.morion);
  const morionIII = () => dye(iron, () => {
    H.morion();
    for (const s of [-1, 1]) scallop((u, v, t) => [s * (3 + t), 0.4 + v, u * s], 0, -3.2, -0.8, 0.8, 5, ['steel', 'steeldk'], 0.26);
  });
  const kettleII = () => dye({ sea: 'russet', seadk: 'leatherdk' }, H.warHat);
  /// The best crossbowmen: the same kettle with a bevor to the lip and a second, taller shell.
  const kettleIV = () => {
    H.warHat();
    loft([arc(-0.9, 3.15, -80, 80, 8), arc(-2.4, 2.9, -80, 80, 8), arc(-4.2, 3.6, -80, 80, 8)], (i, j) => j % 2 ? 'steel' : 'steeldk', { closed: false });
    scallop((u, v, t) => [t, 3.6 + v, -u], 0.6, 4, -1.1, 1.5, 7, ['sea', 'seadk'], 0.5, 'steel');
  };
  /// The plain guard: a round iron skull, a ridge and shell ear flaps.
  const pot = () => {
    bust('seadk');
    domes([[0.9, 2.95], [2.9, 2.75], [4.2, 1.8], [4.8, 0.4]], 'steeldk');
    loft([ring(0.85, 3.1, 3.3, 16), ring(1.6, 3.06, 3.24, 16)], 'steel');
    rivets(1.2, 3.14, 10);
    fin([[2.8, 2.6], [1.6, 5.4], [-1, 5.8], [-3.2, 3.6], [-2.4, 3], [-0.4, 4.6], [1.4, 4.2]], 'steel', 0, 0.35, 'steeldk');
    for (const s of [-1, 1]) scallop((u, v, t) => [s * (2.9 + t), 1 + v, u], 0, -3.6, -0.75, 0.75, 5, ['steel', 'steeldk'], 0.28);
  };
  /// The riders: an open sallet drawn out to a long tail, a fin streaming.
  const sallet = (wings) => () => {
    bust('black');
    domes([[0.9, 2.95], [2.8, 2.75], [4, 1.9], [4.6, 0.5]], 'steel');
    loft([ring(0.8, 3.1, 3.3, 16), ring(1.5, 3.05, 3.22, 16)], 'leatherdk');
    for (let i = 0; i < 3; i++) loft([arc(1.1 - i * 1.1, 3.05 + i * 0.4, 100, 260, 8), arc(-0.2 - i * 1.2, 3.7 + i * 0.75, 100, 260, 8)], i % 2 ? 'steeldk' : 'steel', { closed: false });
    fin([[2.6, 3], [0.6, 6], [-2.6, 6.6], [-6.8, 5], [-5, 4.4], [-6, 3], [-3.4, 3.4], [-0.8, 4.6], [1.4, 4]], 'sea', 0, 0.3, 'steeldk');
    if (wings) for (const s of [-1, 1]) scallop((u, v, t) => [s * (3 + t), 0.6 + v, -u], 0.5, 4.6, 0.1, 1.9, 6, ['sea', 'seadk'], 0.24, 'steel');
  };
  /// A house heir: a gilded sallet, the face open, the house swordfish small on top.
  const heirHelm = () => {
    bust('seadk');
    domes([[0.9, 3], [2.8, 2.8], [4, 1.9], [4.6, 0.6]], 'steel');
    loft([ring(0.8, 3.15, 3.35, 16), ring(1.6, 3.1, 3.28, 16)], 'gold');
    loft([arc(-3.4, 3.1, 75, 285, 10), arc(-1, 2.95, 70, 290, 10), arc(0.9, 3.05, 70, 290, 10)], 'steel', { closed: false });
    loft([arc(-3.4, 3.1, 75, 285, 10), arc(-4, 3.5, 75, 285, 10)], 'gold', { closed: false });
    for (const s of [-1, 1]) scallop((u, v, t) => [s * (2.9 + t), 0.9 + v, u * s], 0, -3.6, -0.75, 0.75, 5, ['steel', 'gold'], 0.26);
    loft([ring(4.4, 1.2, 1.3, 10), ring(5, 1.25, 1.35, 10)], (i, j) => j % 2 ? 'sea' : 'linen', { capB: 'sea' });
  };

  // ---------- arms ----------
  const spear = (x, z, top, lean = 0, pennant = null) => {
    limb([x, 0, z], [x + lean, top, z], [[0, 0.34], [1, 0.3]], 'wood', 8, { capA: 'steeldk' });
    plate([[-0.3, 0], [-1, 1.6], [0, 4.6], [1, 1.6], [0.3, 0]], (u, v, t) => [x + lean + u, top + v, z + t], 0.18, 'steel', 'steeldk');
    loft([ring(top - 0.7, 0.55, 0.55, 8, x + lean, z), ring(top + 0.2, 0.45, 0.45, 8, x + lean, z)], 'steeldk');
    if (pennant) cloth([[[x + lean, top - 1, z], [x + lean + 5, top - 2.2, z]], [[x + lean, top - 4, z], [x + lean + 3.4, top - 3.8, z]]], pennant, [0, 0, 1], 0.15);
  };
  const crossbow = (nose, butt) => {
    limb(butt, nose, [[0, 0.75], [0.3, 0.5], [1, 0.55]], 'wood', 6, { capA: 'leatherdk', capB: 'steeldk' });
    const [x, y, z] = nose, prod = [[x + 2.2, y + 4.6, z - 1], [x + 0.6, y + 3, z + 0.4], [x, y, z + 0.8], [x + 0.2, y - 3.4, z + 0.4], [x + 1.6, y - 5.4, z - 1]];
    tube(prod, [0.26, 0.45, 0.62, 0.45, 0.26], 'steeldk', 6);
    tube([prod[0], [x + 4.7, y - 1.6, z + 0.7], prod[4]], [0.11, 0.11, 0.11], 'linen', 4);
  };
  const boltBag = () => {
    loft([ring(8.4, 0.95, 0.75, 8, -3.9, 0.9), ring(13.4, 1.25, 1, 8, -3.7, 0.6)], 'leather', { capA: 'leatherdk', capB: 'leatherdk' });
    for (const [dx, dz] of [[-0.5, -0.3], [0.45, -0.35], [0, 0.35]]) {
      limb([-3.7 + dx, 13, 0.6 + dz], [-4 + dx * 1.6, 15.6, 0.7 + dz * 1.6], [[0, 0.14], [1, 0.14]], 'wood', 4);
      box([-3.96 + dx * 1.55, 15.3, 0.69 + dz * 1.55], [0.42, 0.55, 0.06], 'linen');
    }
  };
  const breast = (mat, rib, trim = 'leather') => {
    loft([[14.4, 3.05, 2.2], [16, 3.1, 2.35], [19.1, 3.6, 2.65], [21, 3.65, 2.25]].map(([y, a, b]) => [[-a, y, 0], [-a * 0.7, y, b * 0.85], [0, y - 0.3, b + 0.6], [a * 0.7, y, b * 0.85], [a, y, 0]]), mat, { closed: false });
    for (const u of [-1, -0.5, 0, 0.5, 1]) tube([[u * 0.5, 14.5, 2.9 - Math.abs(u) * 0.4], [u * 1.7, 17.6, 3.3 - Math.abs(u) * 0.6], [u * 2.8, 20.6, 3 - Math.abs(u) * 0.8]], [0.14, 0.24, 0.3], rib, 5);
    belt(13.6, 3.3, trim);
  };
  const jack = (a, b) => loft(CHEST.slice(0, 6).map(([y, x, z]) => ring(y, x + 0.2, z + 0.2, 14)), (i, j) => j % 2 ? a : b, { capB: a });
  const shoulder = (s, r, mats) => scallop((u, v, t) => [s * (3.7 + t), 20.2 + v, u], 0, r, -1.35, 1.35, 5, mats, 0.34);

  /// A plain round board, rimmed in iron, a small shell painted on it.
  const round = (cx, cy, z, r, field) => {
    const at = (q, d) => Array.from({ length: 16 }, (_, k) => [cx + q * Math.sin(k * Math.PI / 8), cy + q * Math.cos(k * Math.PI / 8), z + d]);
    loft([at(r, 0), at(r * 0.55, 0.7), at(r * 0.15, 1)], (i, j) => j % 2 ? field : 'leatherdk', { capB: 'steeldk' });
    loft([at(r, 0), at(r + 0.35, -0.15)], 'steeldk');
    emblem(cx, cy - r * 0.45, z + 1.1, r * 0.75, 0.4, ['linen'], 'steeldk');
  };

  // ---------- the men ----------
  const recruit = () => {
    leg(-1, 'linen', false, 0.8); leg(1, 'russet', false, -0.6); neck(); whiskers('leather');
    torso('linen'); skirt(12.4, 2, 3, 1.5, ['linen']);
    belt(13.6, 3.3, 'leatherdk'); strap([[-3.3, 21.2, 1.3], [-1, 18.6, 2.5], [1.4, 16.2, 2.4], [3, 14.4, 1.9]], 'sea', 0.55);
    box([1.4, 11, 2.9], [0.8, 0.9, 0.12], 'russet'); pouch(-2.4, 12.8, 2.2, 0.7);
    arm(1, [5.2, 16.6, 0.6], [5.6, 14, 3], 'linen'); spear(5.6, 3, 31);
    arm(-1, [-5.4, 16.6, 0.4], [-5.2, 14.6, 3], 'russet');
    round(-5.6, 14.4, 3.8, 3, 'wood');
  };
  const pikeII = () => {
    leg(-1, 'seadk', false, -0.8); leg(1, 'linen', false, 1.4); neck(); whiskers('leatherdk', 1.2);
    torso('leather'); skirt(12.4, 2, 3.05, 1.5, ['leather', 'leatherdk']);
    breast('steeldk', 'steel');
    arm(1, [5.4, 16.8, 0.8], [5, 15.4, 3.6], 'sea'); arm(-1, [-5, 16.4, 0.6], [-2.6, 13.6, 3.4], 'linen');
    coil(-3.9, 11.6, 0.4); pouch(2.4, 12.9, 2.4, 0.7);
    spear(5, 3.6, 43, 0, 'sea');
  };
  const pikeIII = () => {
    leg(-1, 'seadk', false, -1); leg(1, 'seadk', false, 1.8); neck(); whiskers('wood', 2.2);
    torso('mail'); skirt(12.4, 3, 3.05, 1.35, ['mail', 'steeldk']);
    breast('steel', 'steeldk');
    for (const s of [-1, 1]) { shoulder(s, 2.7, ['steeldk', 'steel']); shoulder(s, 1.8, ['steel', 'steeldk']); }
    arm(1, [5.4, 16.8, 0.8], [5, 15.4, 3.6], 'mail', true); arm(-1, [-5, 16.4, 0.6], [-2.6, 13.6, 3.4], 'sea');
    pouch(2.4, 12.9, 2.6, 0.7);
    spear(5, 3.6, 43, 0, 'sea');
    for (const s of [-1, 1]) horn([[5, 41.6, 3.6], [5 + s * 1.8, 42, 3.6], [5 + s * 2.4, 43.8, 3.6]], 0.45, 'steel');
  };
  const crossbowII = () => {
    leg(-1, 'russet', false, 1.2); leg(1, 'linen', false, -0.8); neck(); whiskers('leather', 0);
    torso('linen'); jack('linen', 'russet'); skirt(12.6, 2, 3, 1.5, ['linen', 'russet']);
    belt(13.6, 3.35, 'leatherdk'); boltBag(); pouch(2.4, 12.9, 2.5);
    crossbow([-6.2, 16.2, 3.2], [2.6, 14.2, 3.6]);
    arm(1, [4.9, 16.4, 0.6], [1.4, 14.2, 3.7], 'linen'); arm(-1, [-5.3, 16.8, 0.4], [-3.4, 15.2, 3.5], 'sea');
    const front = tower(9, -0.4, 3.4, 16.5, (i, j) => j % 4 < 2 ? 'wood' : 'sea', 'leatherdk');
    emblem(9, 6.4, front + 0.3, 3, 0.7, ['linen'], 'steeldk');
  };
  const crossbowIV = () => {
    leg(-1, 'seadk', false, 1.6); leg(1, 'seadk', false, -0.8); neck(); whiskers('leatherdk', 1.6);
    torso('mail'); skirt(12.6, 3, 3.05, 1.4, ['mail', 'sea', 'mail']);
    breast('steel', 'steeldk'); boltBag(); coil(3.9, 11.6, 0.4);
    for (const s of [-1, 1]) shoulder(s, 2.5, ['steel', 'steeldk']);
    crossbow([-6.2, 16.6, 3.4], [2.6, 14.4, 3.8]);
    tube([[2.6, 14.4, 3.8], [3.9, 13.4, 4.4], [3.9, 15.6, 4.4], [2.6, 14.4, 3.8]], [0.22, 0.22, 0.22, 0.22], 'steel', 5);
    arm(1, [4.9, 16.4, 0.6], [1.4, 14.4, 3.9], 'mail', true); arm(-1, [-5.3, 16.8, 0.4], [-3.4, 15.6, 3.7], 'mail', true);
    const front = tower(9.6, -0.4, 4.4, 22, (i, j) => j < 2 || j > 9 ? 'seadk' : 'sea', 'steel');
    emblem(9.6, 8.4, front + 0.3, 4.2, 1, ['linen'], 'steel');
  };
  const guardII = () => {
    leg(-1, 'russet', false, -0.8); leg(1, 'seadk', false, 1.6); neck(); whiskers('leather', 0);
    torso('linen'); jack('sea', 'seadk'); skirt(12.6, 2, 3.05, 1.5, ['sea', 'seadk']);
    belt(13.6, 3.35, 'leather'); strap([[3.2, 21.4, 1.4], [1.2, 19, 2.8], [-1.4, 16.4, 2.7], [-3, 14.4, 2]], 'leatherdk', 0.45);
    shoulder(1, 2.4, ['steeldk', 'steel']);
    arm(1, [5.6, 16.8, 0.8], [5.2, 14.6, 3.6], 'linen');
    limb([5.2, 14, 3.4], [5.2, 16, 3.8], [[0, 0.42], [1, 0.42]], 'leatherdk', 6, { capA: 'steeldk' });
    plate([[-0.6, 0], [-0.5, 4], [0.4, 6.4], [2.6, 8], [2, 5.4], [1.8, 0]], (u, v, t) => [5.2 + u, 15.6 + v, 3.7 + v * 0.12 + t], 0.22, 'steel', 'steeldk');
    arm(-1, [-5.6, 16.4, 0.6], [-5.8, 15.2, 3.4], 'sea');
    round(-6.2, 15, 4.2, 4, 'wood');
  };
  /// A horse under a rider: saddle at about 15, the cloth in Brinemere's green.
  const horse = (coat, barded) => {
    loft([[-9, 1.5, 1.8, 13], [-7, 3.4, 3.8, 12.8], [-2, 3.3, 3.6, 12.2], [4, 3.7, 4.2, 12.6], [7.6, 2.4, 3, 13.4]].map(([z, a, b, y]) => Array.from({ length: 10 }, (_, k) => [a * Math.sin(k * Math.PI / 5), y + b * Math.cos(k * Math.PI / 5), z])), coat, { capA: coat, capB: coat });
    tube([[0, 14, 6], [0, 18.6, 9.6], [0, 22.4, 11]], [2.7, 1.8, 1.3], coat, 8);
    tube([[0, 22.6, 10.6], [0, 21.4, 13], [0, 18.8, 15]], [1.6, 1.3, 0.8], coat, 8, { capB: 'leatherdk' });
    for (const s of [-1, 1]) { horn([[s * 0.8, 23.6, 10.4], [s * 1.1, 25.4, 10]], 0.5, coat); box([s * 1.45, 22, 11.6], [0.15, 0.3, 0.35], 'black'); }
    tube([[0, 23.6, 10.2], [0, 21, 8.2], [0, 17.6, 6]], [0.5, 0.8, 0.5], 'leatherdk', 5);
    tube([[0, 14.6, -8.6], [0, 12, -11], [0, 6, -11.4]], [1, 1.3, 0.4], 'leatherdk', 6);
    for (const s of [-1, 1]) for (const [z, knee] of [[5.4, 0.8], [-7, -0.8]]) {
      limb([s * 2.2, 11, z], [s * 2.1, 5.8, z + knee], [[0, 1.6], [1, 0.8]], coat, 8);
      limb([s * 2.1, 5.8, z + knee], [s * 2.1, 1.2, z], [[0, 0.75], [1, 0.65]], coat, 8);
      loft([ring(0, 1.15, 1.3, 8, s * 2.1, z + 0.2), ring(1.3, 0.8, 0.85, 8, s * 2.1, z)], 'leatherdk', { capA: 'leatherdk' });
    }
    loft([[-5, 3.55], [1.6, 3.75]].map(([z, a]) => Array.from({ length: 9 }, (_, k) => { const t = (k - 4) * Math.PI / 6.4; return [a * Math.sin(t), 12.4 + (a + 0.45) * Math.cos(t), z]; })), 'sea', { closed: false });
    box([0, 16.9, -1.6], [1.9, 0.5, 2.4], 'leather');
    if (barded) scallop((u, v, t) => [u, 9.8 + v, 7.7 + t], 0, 4.6, -1.3, 1.3, 7, ['steel', 'steeldk'], 0.35);
  };
  const UP = 4.6; // how far a mounted man sits above where he stands
  /// A rider's seat: thighs forward round the barrel, boots down.
  const seat = (hose) => {
    for (const s of [-1, 1]) {
      limb([s * 1.8, 13.2, 0], [s * 4.3, 11, 3.6], [[0, 1.5], [1, 1.05]], hose, 8, { capA: hose });
      limb([s * 4.3, 11, 3.6], [s * 4.6, 5.4, 2.4], [[0, 1.1], [0.5, 1.3], [1, 0.95]], 'leatherdk', 8, { capA: 'leatherdk', capB: 'leatherdk' });
      box([s * 4.6, 4.8, 3], [0.9, 0.7, 1.6], 'leather');
    }
  };
  const javelins = (n) => { for (let i = 0; i < n; i++) {
    const at = [-4.2 - i * 0.6, 21 + i * 0.7, -3.4 - i * 0.6];
    limb([-3.2, 10, -1.6], at, [[0, 0.2], [1, 0.2]], 'wood', 5);
    plate([[-0.45, 0], [0, 2.4], [0.45, 0]], (u, v, t) => [at[0] - v * 0.09 + u, at[1] + v, at[2] - v * 0.16 + t], 0.13, 'steel', 'steeldk');
  } };
  const horseII = () => {
    seat('russet'); neck(); whiskers('leather', 1);
    torso('linen'); jack('russet', 'leather'); skirt(12.6, 2, 3, 1.4, ['russet', 'leather']);
    belt(13.6, 3.3, 'leatherdk'); strap([[-3.3, 21.2, 1.3], [-1, 18.6, 2.6], [1.4, 16.2, 2.5], [3, 14.4, 2]], 'sea', 0.55);
    loft([ring(12, 1, 0.8, 8, -3.4, -2.2), ring(19, 1.3, 1, 8, -4, -3)], 'leather', { capA: 'leatherdk', capB: 'leatherdk' });
    javelins(3);
    arm(1, [6, 19, 1], [6.6, 22.4, 1.6], 'linen');
    limb([6.6, 24, -7], [6.6, 21.6, 8], [[0, 0.22], [1, 0.22]], 'wood', 6);
    plate([[-0.55, 0], [0, 2.8], [0.55, 0]], (u, v, t) => [6.6 + u, 21.6 - v * 0.15 + t, 8 + v], 0.14, 'steel', 'steeldk');
    arm(-1, [-4.6, 16.6, 1], [-1.6, 15, 4.6], 'sea');
  };
  const horseIII = () => {
    seat('seadk'); neck(); whiskers('leatherdk', 1.6);
    torso('mail'); skirt(12.6, 2, 3.05, 1.4, ['mail', 'sea']);
    breast('steeldk', 'steel');
    shoulder(-1, 3, ['steel', 'steeldk']); shoulder(1, 3, ['steel', 'steeldk']);
    javelins(3);
    arm(1, [6, 19, 1], [6.6, 22.4, 1.6], 'mail', true);
    limb([6.6, 24, -7], [6.6, 21.6, 8], [[0, 0.22], [1, 0.22]], 'wood', 6);
    plate([[-0.7, 0], [0, 3.2], [0.7, 0]], (u, v, t) => [6.6 + u, 21.6 - v * 0.15 + t, 8 + v], 0.14, 'steel', 'steeldk');
    arm(-1, [-5.2, 16.8, 0.8], [-5.4, 16, 3.6], 'mail', true);
    emblem(-6.2, 13.6, 4.4, 4.6, 1.4, ['sea'], 'steel');
  };
  const heir = () => {
    leg(-1, 'seadk', true, -0.6); leg(1, 'seadk', true, 1.6); neck(); whiskers('wood');
    torso('mail'); skirt(12.6, 3, 3.05, 1.4, ['sea', 'sea', 'seadk']);
    breast('steel', 'gold', 'gold');
    shoulder(-1, 2.9, ['steel', 'gold']); shoulder(1, 2.9, ['steel', 'gold']);
    arm(1, [5.4, 16.6, 0.6], [5.6, 14, 3], 'mail', true); arm(-1, [-5.6, 16.6, 0.6], [-5.6, 14.6, 3.2], 'sea', true);
    spear(5.6, 3, 31, 0, 'sea');
    plate([[0.2, 26], [3.4, 24.6], [4.2, 27.4], [3.4, 30], [0.2, 29]], (u, v, t) => [5.6 + u, v, 3 + t], 0.2, 'steel', 'gold');
    emblem(-6.4, 10.8, 4, 6.4, 1.8, ['sea'], 'gold');
  };
  const wardenIV = () => {
    leg(-1, 'steel', true, 1.4); leg(1, 'steel', true, -0.6); neck(); torso('steel', 0.1);
    skirt(12.6, 3, 3.1, 1.4, ['steel', 'sea', 'seadk']);
    breast('steel', 'gold', 'gold');
    for (const s of [-1, 1]) { shell(s, 2.3, 'steel', 'gold'); }
    arm(1, [5.4, 16.6, 0.6], [5.6, 14, 3], 'mail', true); arm(-1, [-6, 16.6, 0.8], [-7.6, 14, 2.4], 'mail', true);
    spear(5.6, 3, 31, 0, 'sea');
    plate([[0.2, 25.6], [3.8, 24], [4.8, 27.6], [3.8, 30.6], [0.2, 29.2]], (u, v, t) => [5.6 + u, v, 3 + t], 0.2, 'steel', 'gold');
    const front = tower(-9.4, -0.4, 4.2, 20.5, (i, j) => j < 2 || j > 9 ? 'seadk' : 'sea', 'gold');
    emblem(-9.4, 8, front + 0.3, 4, 1, ['linen'], 'gold');
  };

  // ---------- the Fenmen: reed, mud-dark cloth and eel skin, no iron fans ----------
  const straw = px => { for (let x = 0; x < 64; x += 2) for (let y = (x * 7) % 11 - 11; y < 64; y += 17) { px(x, y, 1.18, 1, 9); px(x + 1, y + 6, 0.72, 1, 11); } };
  H.lib.paint('reed', 'm1_reed', '#a89350', straw);
  H.lib.paint('reeddk', 'm1_reed_dark', '#6e6236', straw);
  H.lib.paint('mud', 'm1_mud', '#4c5040', straw);
  const { star } = H;
  /// A ragged ring of reed: tight at `top`, hanging in points at `foot`.
  const fringe = (top, foot, r0, r1, mat, squash = 0.72) =>
    loft([ring(top, r0, r0 * squash, 24), star(foot, r1, 0.45, 1.3, 24, squash)], (i, j) => j % 3 ? mat : mat === 'reed' ? 'reeddk' : 'reed');
  const fenHead = () => { bust('black'); };
  /// I: a plaited hood, open at the face.
  const hood = () => {
    fenHead();
    loft([[4.6, 0.3], [3.8, 1.9], [2.6, 2.9], [1.6, 3.15]].map(([y, r]) => ring(y, r, r * 1.05, 16)), (i, j) => j % 2 ? 'reed' : 'reeddk');
    loft([arc(1.6, 3.15, 60, 300, 10), arc(-1.4, 3.1, 55, 305, 10), arc(-4, 3.9, 55, 305, 10)], (i, j) => j % 2 ? 'reed' : 'reeddk', { closed: false });
  };
  /// III: a broad woven hat, one shell pinned at the front, a leather mask to the nose.
  const marshHat = () => {
    fenHead();
    loft([ring(5.6, 0.3, 0.3, 24), ring(3.6, 2.6, 2.7, 24), ring(2.3, 3.6, 3.8, 24), star(1.3, 6.6, 0.25, 0.5, 24, 1)], (i, j) => j % 2 ? 'reed' : 'reeddk');
    scallop((u, v, t) => [u, 2.3 + v, 4.1 - v * 0.55 + t], 0, 2.2, -1.2, 1.2, 7, ['linen', 'reeddk'], 0.4);
    loft([arc(-0.5, 3.05, -85, 85, 10), arc(-2, 2.85, -85, 85, 10), arc(-3.5, 1.9, -85, 85, 10)], (i, j) => j % 2 ? 'leather' : 'leatherdk', { closed: false });
  };
  const bareLeg = (s, hose, dz) => {
    const knee = [s * 2.15, 6.8, dz * 0.65], ankle = [s * 2.4, 1.5, dz];
    limb([s * 1.8, 13.2, 0], knee, [[0, 1.6], [0.5, 1.5], [1, 1.1]], hose, 8, { capA: hose });
    limb(knee, ankle, [[0, 1.05], [0.3, 1.2], [1, 0.65]], 'skin', 8, { capB: 'skin' });
    loft([ring(7.2, 1.35, 1.35, 10, knee[0], knee[2]), ring(5.9, 1.4, 1.4, 10, knee[0], knee[2])], hose);
    limb([s * 2.4, 0.9, dz - 0.8], [s * 2.5, 0.45, dz + 2.3], [[0, 0.65], [0.35, 0.95], [0.75, 0.9], [1, 0.45]], 'skin', 8, { capA: 'skin', capB: 'skin' });
  };
  const eelBelt = () => { belt(13.5, 3.25, 'mud'); tube([[-1.4, 13.4, 2.6], [-1.9, 11.4, 2.8], [-1.6, 9.6, 2.7]], [0.3, 0.24, 0.05], 'mud', 5); };
  const sinkers = () => {
    strap([[-3.2, 21.6, 1.6], [-1.4, 19.4, 3.4], [1.2, 18.4, 3.4], [3.2, 21.2, 1.8]], 'leatherdk', 0.16);
    for (const [u, y] of [[-1.7, 19], [0, 18.2], [1.7, 18.6]]) emblem(u, y - 1.1, 3.6, 1.1, 0.25, ['linen'], 'reeddk');
  };
  /// A sling hanging from the hand, a stone in its cradle.
  const sling = (x, y, z) => {
    tube([[x, y, z], [x - 0.5, y - 4, z + 0.5], [x - 0.1, y - 6, z + 0.6]], [0.13, 0.13, 0.13], 'linen', 4);
    tube([[x, y, z], [x + 0.9, y - 3.8, z + 0.5], [x + 0.5, y - 6, z + 0.6]], [0.13, 0.13, 0.13], 'linen', 4);
    loft([ring(y - 6, 0.75, 0.5, 8, x + 0.2, z + 0.6), ring(y - 6.8, 0.5, 0.35, 8, x + 0.2, z + 0.6)], 'leatherdk', { capA: 'steeldk', capB: 'leatherdk' });
  };
  const stoneBag = () => {
    loft([ring(12.8, 0.9, 0.7, 10, 3, 2), ring(11, 1.6, 1.3, 10, 3.2, 2.2), ring(9.8, 1.1, 0.9, 10, 3.2, 2.2)], 'leather', { capA: 'leatherdk', capB: 'leatherdk' });
    strap([[3.4, 21.4, 1.2], [1, 18, 2.6], [-1.6, 15, 2.6], [-3.2, 13.6, 1.8]], 'leatherdk', 0.3);
  };
  const fen1 = () => {
    bareLeg(-1, 'mud', 0.6); bareLeg(1, 'mud', -0.8); neck(); whiskers('wood');
    torso('mud'); skirt(12.4, 2, 2.95, 1.5, ['mud']); eelBelt(); stoneBag();
    arm(1, [5.2, 16.6, 0.6], [5.6, 14, 3], 'mud'); arm(-1, [-5.2, 16.6, 0.4], [-5.6, 14.2, 2.6], 'mud');
    sling(-5.6, 14.2, 2.8);
    fringe(22.4, 19.4, 2.2, 4.6, 'reeddk');
  };
  const fen2 = () => {
    bareLeg(-1, 'reeddk', -0.8); bareLeg(1, 'reeddk', 1.4); neck(); whiskers('leatherdk', 1.4);
    torso('mud'); skirt(12.4, 2, 3, 1.5, ['mud', 'leatherdk']); eelBelt(); pouch(2.4, 12.6, 2.4);
    arm(1, [5.4, 16.8, 0.8], [5.8, 15, 3.4], 'mud'); arm(-1, [-5.2, 16.6, 0.4], [-5.6, 14.2, 2.8], 'mud');
    fringe(21, 15.4, 4, 6, 'reeddk'); fringe(22.6, 18, 2.2, 5.4, 'reed');
    sinkers(); sling(-5.6, 14.2, 3);
    limb([5.8, 0, 3.4], [5.8, 38, 3.4], [[0, 0.38], [1, 0.32]], 'wood', 8, { capB: 'leatherdk' });
    loft([ring(3.4, 0.6, 0.6, 8, 5.8, 3.4), ring(1.4, 0.75, 0.75, 8, 5.8, 3.4)], 'steeldk');
    for (const s of [-1, 1]) horn([[5.8, 2, 3.4], [5.8 + s * 1.5, 1.2, 3.4], [5.8 + s * 1.7, -0.2, 3.4]], 0.45, 'steeldk');
  };
  const fen3 = () => {
    bareLeg(-1, 'leatherdk', 1.2); bareLeg(1, 'leatherdk', -0.8); neck();
    torso('leather'); skirt(12.4, 3, 3, 1.3, ['reeddk', 'mud', 'reeddk']); eelBelt(); stoneBag();
    arm(1, [5.6, 16.8, 0.8], [6, 15, 3.4], 'mud'); arm(-1, [-6.6, 17.2, 0.6], [-8.2, 15.4, 2.6], 'mud');
    fringe(17.4, 9.4, 4.4, 6.2, 'reeddk'); fringe(20, 13.6, 3.8, 6.4, 'reed'); fringe(22.8, 17.6, 2.2, 5.8, 'reeddk');
    sinkers();
    // the eel spear: three barbed tines
    limb([6, 0, 3.4], [6, 30, 3.4], [[0, 0.36], [1, 0.32]], 'wood', 8);
    box([6, 30.2, 3.4], [1.9, 0.35, 0.35], 'steeldk');
    for (const u of [-1.7, 0, 1.7]) {
      limb([6 + u, 30, 3.4], [6 + u * 1.15, 35.4, 3.4], [[0, 0.28], [0.7, 0.22], [1, 0.02]], 'steel', 6);
      horn([[6 + u * 1.12, 34.4, 3.4], [6 + u * 1.12 + 0.7, 33.4, 3.4]], 0.22, 'steel');
    }
    // the staff sling, held upright in the off hand
    limb([-8.2, 7, 2.6], [-9.2, 30, 2.6], [[0, 0.3], [1, 0.24]], 'wood', 6);
    sling(-9.2, 30, 2.8);
  };

  // gen_brinemere_kit.js takes the pieces and builds nothing
  if (shared) return { ...F, cap, morion, morionIII, kettleII, kettleIV, pot, sallet, heirHelm, spear, crossbow, boltBag, breast, jack, shoulder, round,
    fringe, eelBelt, sinkers, stoneBag, sling, hood, marshHat };

  // ---------- [body, helm, crest, mounted] ----------
  const LINES = {
    fen: [[fen1, hood], [fen2, hood], [fen3, marshHat]],
    spear: [[recruit, cap], [pikeII, morion], [pikeIII, morionIII]],
    crossbow: [[crossbowII, kettleII], [F.crossbowman, H.warHat], [crossbowIV, kettleIV]],
    guard: [[guardII, pot], [F.guard, H.barbute]],
    horse: [[horseII, sallet(false), null, ['leather', false]], [horseIII, sallet(true), null, ['leatherdk', true]]],
    noble: [[heir, heirHelm, [H.swordfish, 0.85, 0.4, true]], [wardenIV, H.armet], [F.warden, H.warden, [H.kraken, 0.85, -0.3]]],
  };
  const men = LINES[line], gap = line === 'horse' ? 30 : 28;
  const turn = line === 'horse' ? -0.75 : -0.35, c = Math.cos(turn), n = Math.sin(turn);
  const each = (m, fn) => { for (const k in m.vertices) m.vertices[k] = fn(...m.vertices[k]); return m; };
  Undo.initEdit({ elements: [], outliner: true, textures: [] });
  const made = men.flatMap(([body, helm, crest, mount], i) => {
    const x = (i - (men.length - 1) / 2) * gap, up = mount ? UP : 0, name = line + i;
    // the helm studies' heads are bigger than the game's: fit them about the middle of the head
    const fit = (m, w, h, lift) => each(m, (vx, vy, vz) => [vx * w, HEAD + lift + (vy - HEAD) * h, vz * w]);
    // gold is the houses' alone
    const out = [part(name, [0, 0, 0], line === 'noble' ? body : () => dye(iron, body)), fit(part(name + '_helm', [0, HEAD, 0], helm), 0.8, 0.8, 0)];
    if (crest) out.push(fit(part(name + '_crest', [0, HEAD, 0], crest[0]), crest[1], crest[1], crest[2]));
    // a long beast rides side on, or it reads as a lump
    if (crest?.[3]) each(out.at(-1), (vx, vy, vz) => [vz, vy, -vx]);
    if (up) out.forEach(m => each(m, (vx, vy, vz) => [vx, vy + up, vz - 1]));
    if (mount) out.push(part(name + '_horse', [0, 0, 0], () => horse(...mount)));
    return out.map(m => each(m, (vx, vy, vz) => [x + vx * c - vz * n, vy, vx * n + vz * c]));
  });
  Undo.finishEdit('Brinemere ' + line + ' studies', { elements: made, outliner: true, textures: Texture.all });
  Canvas.updateAll();
  return made.length;
}
