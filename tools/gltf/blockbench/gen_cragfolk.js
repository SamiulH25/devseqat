// The Cragfolk studies, not in the game: Vespra's hired halberds, I to IV. Run through Blockbench MCP in a "free" project,
// eval(fs.readFileSync(repo + '/tools/gltf/blockbench/gen_cragfolk.js', 'utf8'))(repo).
// Slashed and puffed cloth in the company's colour, plumed hats, better steel with rank; the Old Company carry the clan
// standard on their backs. Every piece touches another. 16 units = 1 m, +Y up, +Z forward, his right is -X.
(repo, turn = 0.3, given = null) => {
  const fs = requireNativeModule('fs');
  const T = eval(fs.readFileSync(repo + '/tools/gltf/blockbench/gen_tarn_common.js', 'utf8'))(repo, 'kit', given);
  const { lib, archPts, rivet, horn } = T.K;
  const { paint, speckle, part, loft, ring, limb, tube, box, plate, cloth } = lib;
  const weave = px => speckle(px, 420, [0.82, 0.92, 1.08]);
  paint('field', 'm1_field', '#a02c28', weave);
  paint('arms', 'm1_arms', '#e8c56a', weave);
  paint('felt', 'm0_felt', '#6a4b34', weave);

  let PX = -6.2;
  const PZ = 3.4;
  const slashed = (a, b) => (i, j) => j % 2 ? b : a;

  // ---------- legs: each leg its own colour; breeches puffed and slashed from II ----------
  const legs = (rank) => {
    for (const s of [-1, 1]) {
      const x = s * 2.3, knee = [s * 2.15, 7, 0], ankle = [x, 1.8, 0];
      const hose = s < 0 ? 'field' : rank ? 'arms' : 'wooldk';
      limb([s * 1.8, 13.4, 0], knee, [[-0.05, 1.45], [0.4, 1.45], [1.02, 1.05]], hose, 8, { capA: hose, capB: hose });
      limb(knee, ankle, [[-0.02, 1.05], [0.3, 1.2], [1.05, 0.85]], rank ? hose : 'linen', 8, { capA: hose, capB: 'leather' });
      if (rank) {
        limb([s * 1.8, 13.2, 0], knee, [[0, 1.65], [0.3, 2.05], [0.62, 1.9], [0.82, 1.2]], slashed('field', 'arms'), 10, { capA: 'field', capB: 'leatherdk' });
        limb([s * 1.8, 13.2, 0], knee, [[0.8, 1.3], [0.9, 1.3]], 'leatherdk', 8, { capA: 'leatherdk', capB: 'leatherdk' });
      } else for (const y of [2.8, 4.1, 5.4]) loft([ring(y, 1.22, 1.22, 8, x * 0.96), ring(y + 0.45, 1.24, 1.24, 8, x * 0.96)], 'leatherdk');
      loft([[-1.15, 1, 2], [0, 1.2, 2.3], [1.3, 1.25, 1.7], [2.7, 0.9, 1]].map(([d, w, h]) => [[x - w, 0, d], [x + w, 0, d], [x + w * 0.85, h * 0.75, d], [x, h, d], [x - w * 0.85, h * 0.75, d]]), 'leatherdk', { capA: 'leatherdk', capB: 'leatherdk' });
    }
  };

  // ---------- arms ----------
  const arm = (s, elbow, hand, rank) => {
    const sh = [s * 3.8, 21, 0], sleeve = rank ? 'field' : 'wool';
    limb(sh, elbow, [[-0.05, 1.25], [1.05, 1]], sleeve, 8, { capA: sleeve, capB: sleeve });
    limb(elbow, hand, [[-0.05, 1], [0.35, 1.05], [1, 0.75]], rank > 2 ? 'iron' : sleeve, 8, { capA: sleeve, capB: sleeve });
    if (rank) {
      // the great puffed sleeve, slashed to show the other colour, tied under the elbow
      const big = 0.9 + rank * 0.07;
      limb(sh, elbow, [[-0.05, 1.4 * big], [0.3, 2.15 * big], [0.65, 1.9 * big], [0.9, 1.15]], slashed('field', 'arms'), 10, { capA: 'field', capB: 'field' });
      limb(sh, elbow, [[0.9, 1.22], [1.02, 1.22]], 'leatherdk', 8, { capA: 'leatherdk', capB: 'leatherdk' });
    }
    if (rank > 2) loft([ring(elbow[1] - 0.8, 0.8, 0.8, 10, elbow[0], elbow[2]), ring(elbow[1], 1.35, 1.35, 10, elbow[0], elbow[2]), ring(elbow[1] + 0.8, 0.8, 0.8, 10, elbow[0], elbow[2])], 'irondk', { capA: 'irondk', capB: 'irondk' });
    limb(elbow, hand, [[0.78, 1.0], [0.95, 0.95]], 'leatherdk', 8, { capA: 'leatherdk', capB: 'leatherdk' });
    box(hand, [0.85, 0.9, 0.9], 'leather');
  };
  const onPole = (rank) => { arm(-1, [-5.6, 17, 0.6], [PX, 16.6, PZ], rank); arm(1, [4.4, 15.8, 1.8], [PX + 4.4, 14, PZ + 0.8], rank); };
  const easy = (rank) => { arm(-1, [-6.6, 17, 0.6], [PX, 16.6, PZ], rank); arm(1, [5.2, 16.6, 0.3], [5.2, 13.2, 1.8], rank); };

  // ---------- bodies ----------
  const belt = () => { loft([ring(14, 3.35, 2.6, 16), ring(15.1, 3.35, 2.6, 16)], 'leatherdk'); box([0, 14.55, 2.7], [0.75, 0.65, 0.18], 'edge'); box([0, 14.55, 2.8], [0.35, 0.3, 0.18], 'leatherdk'); };
  const skirt = (mat, low) => {
    const hem = [0, 0.8, 0.2, 1, 0.4, 0.8, 0, 1.1, 0.3, 0.7, 0.1, 0.9, 0.4, 0.8, 0.2, 1];
    loft([ring(14.4, 3.3, 2.55, 16), ring(low, 4.1, 3.2, 16).map(([x, y, z], j) => [x, y + hem[j], z])], mat);
  };
  const herdsman = () => {
    T.trunk('wool'); skirt('wool', 9.4); belt();
    // a sheepskin vest, open down the front, toggled
    loft([[11.8, 3.55, 2.75], [17.4, 3.65, 2.95], [20.4, 4.1, 3], [22.2, 3.3, 2.4]].map(([y, a, b]) => Array.from({ length: 15 }, (_, k) => { const t = (20 + k * 22.86) * Math.PI / 180; return [a * Math.sin(t), y, b * Math.cos(t)]; })), 'fur', { closed: false });
    for (const y of [15.8, 17.8]) { tube([[-1.3, y, 2.9], [1.3, y, 2.9]], [0.18, 0.18], 'leatherdk', 4); box([1.1, y, 3.05], [0.45, 0.22, 0.18], 'bone'); }
    scarf(); cowbell(); pouch();
  };
  const jerkin = () => {
    T.trunk('leather'); skirt('leatherdk', 10); belt();
    for (const s of [-1, 1]) for (let i = 0; i < 4; i++) tube([[s * 0.6, 16 + i * 1.3, 2.95 + i * 0.08], [s * 2.2, 16.7 + i * 1.3, 2.6 + i * 0.08]], [0.2, 0.2], i % 2 ? 'arms' : 'field', 4);
    tube([[0, 15, 2.75], [0, 21.4, 2.9]], [0.18, 0.18], 'leatherdk', 4);
    scarf(); pouch(); shortSword();
  };
  const cuirass = (mat, rank) => {
    T.trunk('leather');
    loft([[14.6, 3.05, 2.35], [17.4, 3.45, 2.75], [20.2, 4.0, 2.95], [21.6, 3.8, 2.45]].map(([y, a, b]) => ring(y, a, b, 14).map(([x, h, z]) => [x, h, z > 0 ? z + 0.45 * Math.max(0, 1 - Math.abs(x) / 2.5) : z])), mat, { capB: mat });
    tube([[-3.6, 21.4, 1.6], [0, 21.6, 3.0], [3.6, 21.4, 1.6]], Array(3).fill(0.22), 'edge', 5);
    for (const x of [-2.9, -2.1, 2.1, 2.9]) rivet(x, 15.4, 2.9 - Math.abs(x) * 0.18, 0.28);
    belt();
    // tassets: two hinged fans of lames over the breeches
    for (const s of [-1, 1]) for (let i = 0; i < 3; i++) {
      const y = 14 - i * 1.25, w = 1.35 + i * 0.15, z = 3 + i * 0.28;
      plate([[-w, 0], [w, 0], [w + 0.12, -1.45], [-w - 0.12, -1.45]], (u, v, t) => [s * 2 + u, y + v, z - Math.abs(u) * 0.15 + t], 0.2, i % 2 ? mat : 'irondk', 'edge');
      rivet(s * 2, y - 0.6, z + 0.25, 0.26);
    }
    // a sash across the breast in the company's colours
    tube([[-3.5, 20.8, 2.5], [-1.4, 18.6, 3.45], [1.2, 16.4, 3.35], [3.4, 14.8, 2.4]], Array(4).fill(0.55), 'field', 6);
    tube([[-3.3, 21.3, 2.6], [-1.2, 19.1, 3.6], [1.4, 16.9, 3.5], [3.6, 15.3, 2.5]], Array(4).fill(0.18), 'arms', 4);
    loft([ring(21.6, 3.1, 2.55, 14), ring(23, 2.2, 2.2, 14), ring(24, 1.9, 2.0, 14)], rank > 2 ? mat : 'mail');
    pouch(); shortSword();
  };
  const scarf = () => {
    loft([ring(21.5, 3.0, 2.45, 14), ring(22.6, 2.3, 2.2, 14), ring(23.6, 1.7, 1.8, 14)], 'field');
    cloth([[[-0.9, 22.2, 2.35], [0.9, 22.2, 2.35]], [[-1.4, 20.4, 3.0], [1.4, 20.4, 3.0]], [[-0.2, 18.2, 3.2], [0.2, 18.2, 3.2]]], 'field', [0, 0, 1], 0.2, 'field');
  };
  const pouch = () => { box([-2.6, 13.3, -3], [1.3, 1.5, 0.75], 'leather'); box([-2.6, 14.1, -3.05], [1.45, 0.45, 0.85], 'leatherdk'); rivet(-2.6, 13.8, -3.85, 0.3); };
  const cowbell = () => {
    tube([[2.6, 14.4, 2], [3.4, 12.8, 2.5]], [0.2, 0.2], 'leatherdk', 5);
    loft([ring(13, 0.45, 0.35, 8, 3.5, 2.6), ring(12, 0.8, 0.65, 8, 3.55, 2.65), ring(10.4, 1.05, 0.85, 8, 3.6, 2.7)], 'edge', { capA: 'irondk', capB: 'black' });
  };
  /// The short broad sword with the S of its crossguard, slung across the front of the hip.
  const shortSword = () => {
    limb([1.2, 14.6, 3.3], [6.2, 10.2, 2.4], [[0, 0.55], [1, 0.45]], 'leatherdk', 6, { capB: 'edge' });
    tube([[0.2, 14.4, 3.4], [1.0, 14.1, 3.5], [1.6, 15.3, 3.5], [2.4, 15.2, 3.4]], Array(4).fill(0.22), 'edge', 5);
    limb([1.3, 14.7, 3.35], [0, 16, 3.45], [[0, 0.3], [1, 0.34]], 'leather', 6);
    box([-0.2, 16.2, 3.47], [0.55, 0.55, 0.45], 'edge');
  };

  // ---------- plumes and hats ----------
  /// A feather from its socket, up and over: thin at the root, full along the bend.
  const plume = (x, y, z, side, back, rise, mat, fat = 1) => {
    tube([[x, y, z], [x + side * 0.6, y + rise * 0.7, z - back * 0.2], [x + side * 1.7, y + rise, z - back * 0.7], [x + side * 2.7, y + rise * 0.5, z - back * 1.15], [x + side * 3.1, y - rise * 0.15, z - back * 1.3]], [0.25, 0.75 * fat, 0.95 * fat, 0.75 * fat, 0.12], mat, 6);
    loft([ring(y - 0.3, 0.45, 0.45, 8, x, z), ring(y + 0.6, 0.4, 0.4, 8, x, z)], 'edge', { capA: 'edge', capB: 'edge' });
  };
  const slouchHat = () => {
    loft([ring(26.6, 2.3, 2.4, 14), ring(27, 3.7, 3.8, 14, 0.3), ring(27.5, 3.6, 3.7, 14, 0.3), ring(28.7, 2.1, 2.2, 14, 0.6), ring(29.2, 0.3, 0.3, 14, 0.8)], 'felt', { capA: 'felt', capB: 'felt' });
    loft([ring(27.6, 2.95, 3.05, 14, 0.35), ring(28.1, 2.6, 2.7, 14, 0.45)], 'field');
    plume(2.3, 27.8, -0.4, 1, 2.2, 2.6, 'white', 0.7);
  };
  const ironCap = () => {
    loft([ring(26.3, 2.45, 2.5, 14), ring(28, 2.2, 2.3, 14), ring(29.1, 1.2, 1.35, 14), ring(29.5, 0.1, 0.15, 14)], 'iron', { capA: 'irondk' });
    loft([ring(26.2, 2.6, 2.65, 14), ring(26.9, 2.55, 2.6, 14)], 'irondk');
    for (let k = 0; k < 8; k++) { const a = (k + 0.5) * Math.PI / 4; rivet(2.6 * Math.sin(a), 26.55, 2.65 * Math.cos(a), 0.26); }
    plume(-2.3, 27, 0.2, -1, 1.8, 3.6, 'field'); plume(-2.1, 27, -0.9, -1, 2.8, 2.8, 'white', 0.8);
  };
  const warHat = () => {
    loft([ring(26.4, 2.45, 2.5, 14), ring(28.2, 2.25, 2.35, 14), ring(29.4, 1.2, 1.35, 14), ring(29.8, 0.1, 0.15, 14)], 'iron', { capA: 'irondk' });
    loft([ring(26.9, 2.5, 2.55, 16), ring(26.2, 4.4, 4.4, 16), ring(25.95, 4.45, 4.45, 16)], (i) => i ? 'edge' : 'irondk');
    tube([[0, 26.9, 2.55], [0, 28.6, 2.2], [0, 29.8, 0.8], [0, 29.8, -0.8], [0, 28.6, -2.2]], Array(5).fill(0.2), 'edge', 5);
    for (const s of [-1, 1]) for (let k = 0; k < 2; k++) plume(s * 2.2, 27.1, 0.3 - k * 1.3, s, 1.6 + k * 1.4, 4.2 - k * 0.9, k ? 'white' : 'field', 1 - k * 0.15);
  };
  /// The Old Company's: blackened, cheek plates, and a whole fan of feathers from brow to nape.
  const oldHelm = () => {
    loft([ring(26.3, 2.55, 2.6, 14), ring(28.3, 2.35, 2.45, 14), ring(29.5, 1.3, 1.45, 14), ring(30, 0.1, 0.15, 14)], 'irondk', { capA: 'irondk' });
    loft([ring(26.3, 2.68, 2.73, 14), ring(27.1, 2.62, 2.68, 14)], 'arms');
    plate([[-2.6, 0], [2.6, 0], [1.6, 0.6], [-1.6, 0.6]], (u, v, t) => [u, 27 - v * 0.6 + t, 2.3 + v * 1.8 - Math.abs(u) * 0.3], 0.25, 'irondk', 'edge');
    for (const s of [-1, 1]) { plate([[-1.2, 0.9], [1.3, 0.9], [1.1, -1.7], [0, -2.4], [-0.9, -1.2]], (u, v, t) => [s * (2.45 + t), 25.3 + v, u + 0.5], 0.22, 'irondk', 'edge'); rivet(s * 2.75, 25.9, 0.6, 0.45); }
    for (let k = 0; k < 4; k++) {
      const z = 1.4 - k * 1.15, mat = k % 2 ? 'white' : 'field';
      for (const s of [-1, 1]) plume(s * 0.7, 29.4 - Math.abs(k - 1) * 0.3, z, s * (1 + k * 0.12), 1 + k * 1.3, 5.4 - k * 0.65, mat, 1.2);
    }
    plume(0, 29.8, 0.2, 0, 3.4, 6.4, 'arms', 1.25);
  };

  // ---------- heads ----------
  const head = {
    1: () => { T.face('leather', 0.8); slouchHat(); },
    2: () => { T.face('leatherdk', 1.4); ironCap(); },
    3: () => { T.face('leatherdk', 2.6); warHat(); },
    4: () => { T.face('white', 4.2); oldHelm(); },
  };

  // ---------- pole arms ----------
  const shaft = (top) => { limb([PX, 0, PZ], [PX, top, PZ], [[0, 0.42], [1, 0.38]], 'wood', 8, { capA: 'irondk', capB: 'irondk' }); loft([ring(0, 0.6, 0.6, 8, PX, PZ), ring(1.4, 0.55, 0.55, 8, PX, PZ)], 'irondk', { capA: 'irondk' }); };
  const grip = () => { for (const y of [12.6, 17.6]) loft([ring(y, 0.56, 0.56, 8, PX, PZ), ring(y + 1.2, 0.56, 0.56, 8, PX, PZ)], 'leatherdk', { capA: 'leatherdk', capB: 'leatherdk' }); };
  const felling = () => {
    shaft(24);
    plate([[0.3, -1.6], [2.8, -2.6], [3.3, 0], [2.6, 2], [0.3, 1.2]], (u, v, t) => [PX - u, 22.4 + v, PZ + t], 0.25, 'edge', 'iron');
    loft([ring(21, 0.6, 0.6, 8, PX, PZ), ring(23.8, 0.6, 0.6, 8, PX, PZ)], 'irondk', { capA: 'irondk', capB: 'irondk' });
  };
  /// Axe blade, back hook and long spike; rank makes it longer, the blade wider, and hangs more on it.
  const halberd = (rank) => () => {
    const top = 28 + rank * 2.5, k = 0.75 + rank * 0.12;
    shaft(top); grip();
    loft([ring(top - 4, 0.55, 0.55, 8, PX, PZ), ring(top + 1, 0.5, 0.5, 8, PX, PZ)], 'irondk', { capA: 'irondk', capB: 'irondk' });
    plate([[0.3, -2.8], [3.1, -4], [3.9, -0.6], [3.3, 3.2], [0.3, 1.4]], (u, v, t) => [PX - u * k, top - 1 + v * k, PZ + t], 0.25, 'edge', 'iron');
    horn([[PX + 0.3, top - 0.6, PZ], [PX + 2.2 * k, top - 0.4, PZ], [PX + 2.9 * k, top - 2, PZ]], 0.5, 'iron');
    horn([[PX, top + 1, PZ], [PX, top + 3 + rank, PZ]], 0.5, 'edge');
    for (const d of [-0.4, 0.4]) tube([[PX + d, top - 3.8, PZ], [PX + d, top - 9, PZ]], [0.12, 0.12], 'irondk', 4);
    if (rank > 2) {
      // a horsetail-like tassel of red wool under the head
      loft([ring(top - 4.6, 0.5, 0.5, 10, PX, PZ), ring(top - 6.4, 1.3, 1.3, 10, PX, PZ), ring(top - 7.4, 1.15, 1.15, 10, PX, PZ)], slashed('field', 'arms'), { capA: 'field', capB: 'field' });
    }
  };

  // ---------- the Old Company's backs ----------
  /// Black bear-fur over the shoulders.
  const mantle = () => loft([[23.4, 2.5, 2.2], [22.2, 4.9, 3.3], [20.8, 4.8, 3.5]].map(([y, a, b], i) => Array.from({ length: 17 }, (_, k) => { const t = k * Math.PI / 8; return [a * Math.sin(t), y - (i === 2 && k % 2 ? 0.9 : 0), b * Math.cos(t) - 0.4]; })), 'fur', { closed: false });
  const pauldrons = () => {
    for (const s of [-1, 1]) for (let i = 0; i < 3; i++) {
      const c = s * (4.1 + i * 0.4), top = 23 - i * 0.95, w = 1.95 - i * 0.1;
      const rows = [[0, 0.35], [-0.35, 0.75], [-1, 1], [-1.55, 1.02]].map(([dy, k]) => ring(top + dy, w * k, w * k * 1.05, 12, c, 0));
      loft(rows, 'irondk', { capA: 'irondk' });
      tube([...rows[3], rows[3][0]], Array(13).fill(0.15), 'arms', 4);
    }
  };
  /// The clan's standard: a pole in an iron socket on the backplate, a cross-yard, the cloth hanging from it, a ram's skull on top.
  const standard = () => {
    const z = -4.3;
    box([0, 19, -3.2], [1.6, 2.6, 0.55], 'irondk'); for (const y of [17.4, 20.6]) box([0, y, -3.95], [0.7, 0.35, 0.5], 'iron');
    for (const s of [-1, 1]) tube([[s * 1.2, 20.8, -3.2], [s * 2.6, 23.2, -1], [s * 2.4, 21.6, 2.4], [s * 1.4, 18.8, 3.2]], Array(4).fill(0.3), 'leatherdk', 5);
    limb([0, 15, z], [0, 46, z], [[0, 0.45], [1, 0.38]], 'wood', 8, { capA: 'irondk' });
    limb([-5.4, 43, z], [5.4, 43, z], [[0, 0.3], [1, 0.3]], 'wood', 6, { capA: 'edge', capB: 'edge' });
    const rows = [[43, 0], [39, 0.5], [35, 0.2], [31, 0.7]].map(([y, sway], i) => Array.from({ length: 9 }, (_, j) => [(j / 4 - 1) * 5, y - (i === 3 ? [0, 2.4, 0.4, 1.6, 0, 1.6, 0.4, 2.4, 0][j] : 0), z - 0.35 - sway * (j % 2 ? 1 : 0.4)]));
    cloth(rows, (i, j) => i === 2 ? 'arms' : 'field', [0, 0, -1], 0.25, 'field');
    for (const s of [-1, 1]) { tube([[s * 5.2, 43, z], [s * 5.6, 40, z]], [0.14, 0.14], 'leatherdk', 4); loft([ring(38.6, 0.3, 0.3, 8, s * 5.6, z), ring(39.6, 0.75, 0.75, 8, s * 5.6, z), ring(40.2, 0.35, 0.35, 8, s * 5.6, z)], 'field', { capA: 'field', capB: 'field' }); }
    // the ram's skull and its horns, lashed to the head of the pole
    loft([[45.2, 0.5, 0.6], [46.2, 1.15, 1], [47.8, 1.25, 1.05], [48.4, 0.5, 0.5]].map(([y, a, b]) => ring(y, a, b, 8, 0, z)), 'bone', { capA: 'bone', capB: 'bone' });
    for (const s of [-1, 1]) {
      box([s * 0.55, 47, z - 1.02], [0.32, 0.4, 0.15], 'black');
      horn([[s * 0.9, 47.8, z], [s * 2.6, 49, z], [s * 3.9, 47.6, z], [s * 3.6, 45.8, z], [s * 2.6, 45.9, z]], 0.75, 'bonedk');
    }
    loft([ring(44.6, 0.65, 0.65, 8, 0, z), ring(45.4, 0.65, 0.65, 8, 0, z)], 'leatherdk', { capA: 'leatherdk', capB: 'leatherdk' });
  };
  /// The war horn the clan marches to, curled at his hip on its baldric.
  const warHorn = () => {
    tube([[3.4, 21.8, 1.6], [4.2, 17, 1.6], [4.6, 13.8, 0.8]], [0.26, 0.26, 0.26], 'leatherdk', 5);
    tube([[4.2, 14.6, -1.4], [4.8, 12.4, -0.2], [5.4, 11.8, 1.8], [6, 13, 3.8], [6.4, 15.2, 4.6]], [0.28, 0.55, 0.9, 1.25, 1.75], 'bone', 10, { capA: 'irondk', capB: 'black' });
  };

  // gen_folk_kit.js takes every piece and builds no study
  if (turn === 'kit') return { T, legs, herdsman, jerkin, cuirass, arm, pauldrons, mantle, warHorn, standard, head, halberd, PX: () => PX, PZ };

  // ---------- the men ----------
  const men = [
    () => { legs(0); herdsman(); onPole(0); felling(); head[1](); },
    () => { legs(1); jerkin(); onPole(1); halberd(1)(); head[2](); },
    () => { legs(2); cuirass('iron', 2); onPole(2); halberd(2)(); head[3](); },
    () => { PX = -9; legs(3); cuirass('irondk', 3); pauldrons(); mantle(); warHorn(); easy(3); halberd(4)(); standard(); head[4](); PX = -6.2; },
  ];
  const gap = 24, c = Math.cos(turn), n = Math.sin(turn);
  Undo.initEdit({ elements: [], outliner: true, textures: [] });
  const made = men.map((build, i) => {
    const x = (i - (men.length - 1) / 2) * gap;
    const m = part('crag' + (i + 1), [0, 0, 0], build);
    for (const k in m.vertices) { const [vx, vy, vz] = m.vertices[k]; m.vertices[k] = [x + vx * c - vz * n, vy, vx * n + vz * c]; }
    return m;
  });
  Undo.finishEdit('Cragfolk studies', { elements: made, outliner: true, textures: Texture.all });
  Canvas.updateAll();
  return made.map(m => Object.keys(m.faces).length);
}
