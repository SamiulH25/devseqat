// Tarn's common lines as studies, not in the game: run through Blockbench MCP in a "free" project,
// eval(fs.readFileSync(repo + '/tools/gltf/blockbench/gen_tarn_common.js', 'utf8'))(repo, line).
// Lines: pike (Novice, then II to IV), lamp, bow, horse (II, III each); slayer and chaplain (III, IV; tier V is in
// gen_tarn_demo.js), warden (the Pass-Wardens: Gate Watch, Pass Bill, Gate Halberd, Pass Bow, Canyon Arbalest). Plainer than the two tier V men: rank reads as
// grey wool, then half plate, then full plate, then the white mantle. Every piece touches another.
(repo, line, given = null) => {
  const fs = requireNativeModule('fs');
  const K = eval(fs.readFileSync(repo + '/tools/gltf/blockbench/gen_tarn_demo.js', 'utf8'))(repo, 'kit', given);
  let faces = true; // off for the game's open helms: the man's own face shows
  const { lib, archPts, lancet, rivet, horn, prayer } = K;
  const { part, loft, ring, arc, limb, tube, box, plate, cloth } = lib;

  // ---------- legs ----------
  /// 0: wool hose and boots. 1: iron greaves and knee cops. 2: plate from the hip.
  const legs = (rank) => {
    if (rank > 1) return [-1, 1].forEach(K.leg);
    for (const s of [-1, 1]) {
      const x = s * 2.3, knee = [s * 2.1, 7, 0], ankle = [x, 1.8, 0];
      limb([s * 1.8, 13.4, 0], knee, [[-0.05, 1.45], [0.3, 1.55], [1.02, 1.05]], 'wooldk', 8, { capA: 'wooldk', capB: 'wooldk' });
      limb(knee, ankle, [[-0.02, 1.05], [0.28, 1.2], [1.05, 0.85]], rank ? 'iron' : 'wool', 8, { capA: 'wooldk', capB: 'leather' });
      if (rank) loft([ring(6.3, 1.15, 1.15, 10, knee[0], 0.15), ring(7, 1.4, 1.55, 10, knee[0], 0.25), ring(7.7, 1.15, 1.15, 10, knee[0], 0.15)], 'iron', { capA: 'iron', capB: 'iron' });
      else for (const y of [3.4, 4.6, 5.8]) loft([ring(y, 1.22, 1.22, 8, x * 0.96), ring(y + 0.45, 1.24, 1.24, 8, x * 0.96)], 'leatherdk');
      loft([[-1.15, 0.95, 2], [0, 1.1, 2.3], [1.3, 1.15, 1.7], [2.7, 0.75, 0.9]].map(([d, w, h]) => [[x - w, 0, d], [x + w, 0, d], [x + w * 0.85, h * 0.75, d], [x, h, d], [x - w * 0.85, h * 0.75, d]]), 'leatherdk', { capA: 'leatherdk', capB: 'leatherdk' });
    }
  };

  // ---------- bodies ----------
  const belt = () => { loft([ring(14.1, 3.2, 2.45, 16), ring(15, 3.2, 2.45, 16)], 'leatherdk'); box([0, 14.55, 2.55], [0.65, 0.55, 0.18], 'edge'); };
  const coat = (top, hemY, mat) => {
    const hem = [0, 0.8, 0.2, 1, 0.4, 0.8, 0, 1.1, 0.3, 0.7, 0.1, 0.9, 0.4, 0.8, 0.2, 1];
    loft([ring(top, 3.3, 2.55, 16), ring((top + hemY) / 2, 3.8, 2.95, 16), ring(hemY, 4.15, 3.25, 16).map(([x, y, z], j) => [x, y + hem[j], z])], (i, j) => j % 4 < 2 ? mat : 'wooldk');
  };
  const trunk = (mat) => loft([[11.8, 3.15, 2.3], [14.4, 2.9, 2.15], [17.4, 3.2, 2.5], [20.2, 3.75, 2.65], [21.8, 3.6, 2.3], [23, 2.0, 1.6]].map(([y, a, b]) => ring(y, a, b, 14)), mat, { capA: mat, capB: mat });
  const breast = (from) => loft([[from, 3.0, 2.3], [17.4, 3.35, 2.65], [20.2, 3.9, 2.8], [21.5, 3.7, 2.4]].map(([y, a, b]) => ring(y, a, b, 14).map(([x, h, z]) => [x, h, z > 0 ? z + 0.4 * Math.max(0, 1 - Math.abs(x) / 2.4) : z])), 'iron', { capB: 'iron' });
  const gorgetMail = () => loft([ring(21.6, 3.1, 2.55, 14), ring(23, 2.2, 2.2, 14), ring(24, 1.9, 2.0, 14)], 'mail');
  /// I: a grey tunic with one small plate tied over the heart.
  const novice = () => {
    trunk('wool'); coat(14.4, 9.2, 'wool'); belt();
    plate(lancet(1.6, 2.2, 1.6), (u, v, t) => [u, 18.2 + v, 2.95 - Math.abs(u) * 0.2 + t], 0.22, 'iron', 'irondk');
    for (const s of [-1, 1]) tube([[s * 1.5, 19.4, 2.8], [s * 2.5, 22.4, 1.4], [s * 2.3, 22.6, -1.4], [-s * 2.5, 15, -2.4]], Array(4).fill(0.22), 'leatherdk', 5);
  };
  /// II: mail, a breastplate, a short coat.
  const half = () => { trunk('mail'); breast(15.4); coat(14.4, 8.6, 'wool'); belt(); gorgetMail(); };
  /// III: back and breast, waist lames, a longer coat.
  const full = () => {
    trunk('mail'); breast(14.8); gorgetMail();
    for (let i = 0; i < 3; i++) loft([ring(12 + i * 0.85, 3.6 - i * 0.2, 2.75 - i * 0.16, 14), ring(13.1 + i * 0.85, 3.35 - i * 0.2, 2.55 - i * 0.16, 14)], i % 2 ? 'irondk' : 'iron');
    coat(12.4, 7.4, 'wool'); belt();
    tube(archPts(1.4, 2.2).map(([u, v]) => [u, 17.8 + v, 2.65 + 0.4 * Math.max(0, 1 - Math.abs(u) / 2.4) - Math.abs(u) * 0.14]), Array(17).fill(0.13), 'irondk', 5);
  };
  /// The white mantle, clasped on both shoulders.
  const mantle = () => {
    const rows = [[22.2, 3.4, -2.3], [17, 4.3, -3.4], [11, 4.9, -4], [5.5, 5.3, -4.3]];
    cloth(rows.map(([y, w, z], i) => Array.from({ length: 9 }, (_, j) => { const k = j / 4 - 1; return [k * w, y - (i === 3 ? [1, 0, 1.2, 0.3, 0.8, 0, 1.3, 0.3, 0.9][j] : 0), z + k * k * 1.4]; })), (i, j) => j % 3 ? 'white' : 'wool', [0, 0, -1], 0.25, 'wool');
    for (const s of [-1, 1]) { tube([[s * 3.2, 21.8, -1.8], [s * 3, 23, 0], [s * 2.6, 21.6, 2.6]], [0.5, 0.5, 0.5], 'white', 6); rivet(s * 2.6, 21.6, 3, 0.45); }
  };
  const salt = () => loft([ring(11.6, 0.4, 0.35, 8, -3.3, 1.9), ring(12.4, 0.9, 0.75, 8, -3.35, 1.95), ring(13.6, 0.6, 0.5, 8, -3.2, 1.85), ring(14.6, 0.25, 0.25, 8, -2.9, 1.6)], 'linen', { capA: 'linen', capB: 'leatherdk' });
  const tags = (n) => { for (let i = 0; i < n; i++) { const x = 1.6 + i * 0.8; cloth([[[x - 0.3, 20.4, 3.2 - x * 0.12], [x + 0.3, 20.4, 3.14 - x * 0.12]], [[x - 0.3, 17 + i * 0.6, 3.25 - x * 0.12], [x + 0.3, 16.8 + i * 0.6, 3.19 - x * 0.12]]], 'bone', [0, 0, 1], 0.14); rivet(x, 20.4, 3.3 - x * 0.12, 0.26); } };

  // ---------- arms and shoulders ----------
  const arm = (s, elbow, hand, upper, fore) => {
    limb([s * 3.8, 21, 0], elbow, [[-0.05, 1.3], [0.5, 1.2], [1.05, 1]], upper, 8, { capA: upper, capB: upper });
    limb(elbow, hand, [[-0.05, 1], [0.3, 1.1], [0.8, 0.85], [1, 0.75]], fore, 8, { capA: fore, capB: fore });
    if (fore === 'iron') loft([ring(elbow[1] - 0.8, 0.8, 0.8, 10, elbow[0], elbow[2]), ring(elbow[1], 1.35, 1.35, 10, elbow[0], elbow[2]), ring(elbow[1] + 0.8, 0.8, 0.8, 10, elbow[0], elbow[2])], 'iron', { capA: 'iron', capB: 'iron' });
    for (const t of [0.45, 0.68]) limb(elbow, hand, [[t, 1.14], [t + 0.07, 1.12]], fore === 'iron' ? 'edge' : 'leatherdk', 8, { capA: 'leatherdk', capB: 'leatherdk' });
    limb([s * 3.8, 21, 0], elbow, [[0.6, 1.26], [0.7, 1.22]], 'leatherdk', 8, { capA: 'leatherdk', capB: 'leatherdk' });
    if (fore === 'iron') { rivet(elbow[0] + s * 1.3, elbow[1], elbow[2], 0.26); limb(elbow, hand, [[0.82, 1.2], [1, 0.95]], 'iron', 8, { capA: 'irondk', capB: 'irondk' }); }
    box(hand, [0.8, 0.85, 0.85], fore === 'iron' ? 'irondk' : 'leather');
  };
  const pauldron = (s, n) => {
    for (let i = 0; i < n; i++) {
      const c = s * (3.7 + i * 0.4), top = 22.8 - i * 0.95, w = 1.85 - i * 0.1;
      const rows = [[0, 0.35], [-0.35, 0.75], [-1, 1], [-1.55, 1.02]].map(([dy, k]) => ring(top + dy, w * k, w * k * 1.05, 12, c, 0));
      loft(rows, i % 2 ? 'irondk' : 'iron', { capA: 'iron' });
      tube([...rows[3], rows[3][0]], Array(13).fill(0.14), 'edge', 4);
      rivet(c, top - 0.6, w * 1.05, 0.24); rivet(c, top - 0.6, -w * 1.05, 0.24);
    }
  };
  /// Right hand out on a pole, left hand easy at his side.
  const holding = (upper, fore) => { arm(-1, [-5.4, 16.8, 0.6], [-6.2, 16.6, 3.4], upper, fore); arm(1, [5, 16.6, 0.3], [5, 13.2, 1.8], upper, fore); };

  // ---------- what every man carries over his armour ----------
  /// A raised pointed arch standing off the shoulder: the Chapter's shape.
  const haute = (s) => {
    plate(archPts(1.7, 2.1), (u, v, t) => [s * (3.9 + v * 0.18 + t), 22.2 + v, u], 0.28, 'iron', 'edge');
    tube(archPts(1.7, 2.1).map(([u, v]) => [s * (4.05 + v * 0.18), 22.2 + v, u]), Array(17).fill(0.2), 'edge', 4);
  };
  /// The company's surcoat: a long panel front and back in its colours, the arch on the breast, belted.
  const surcoat = (len) => {
    const front = [[21.3, 3.0], [20.2, 3.5], [17.4, 3.4], [15, 3.0], [12.6, 3.25], [len, 3.75]];
    for (const [side, w] of [[1, 1.35], [-1, 1.5]]) {
      const rows = front.map(([y, z]) => [[-w, y, side * z], [-w / 3, y, side * (z + 0.05)], [w / 3, y, side * (z + 0.05)], [w, y, side * z]]);
      rows.push([[-w, len - 1.3, side * 3.8], [-w / 3, len - 0.2, side * 3.85], [w / 3, len - 1.3, side * 3.85], [w, len - 0.2, side * 3.8]]);
      cloth(rows, (i, j) => 'field', [0, 0, side], 0.18, 'field');
      for (const u of [-w, w]) tube(front.map(([y, z]) => [u, y, side * (z + 0.08)]), Array(6).fill(0.13), 'arms', 4);
    }
    // the pointed arch with a lamp in the doorway
    tube([[-0.95, 16.9, 3.55], [-0.95, 18.4, 3.62], [-0.55, 19.3, 3.66], [0, 19.9, 3.68], [0.55, 19.3, 3.66], [0.95, 18.4, 3.62], [0.95, 16.9, 3.55]], Array(7).fill(0.18), 'arms', 4);
    tube([[-1.1, 16.9, 3.58], [1.1, 16.9, 3.58]], [0.16, 0.16], 'arms', 4);
    box([0, 17.9, 3.68], [0.5, 0.75, 0.12], 'ember');
    loft([ring(14.1, 3.35, 3.15, 16), ring(15.1, 3.35, 3.15, 16)], 'leatherdk');
    box([0, 14.6, 3.25], [0.75, 0.65, 0.2], 'edge'); box([0, 14.6, 3.3], [0.35, 0.3, 0.2], 'leatherdk');
    tube([[0.9, 14.2, 3.3], [1.1, 12.4, 3.5], [1.0, 11.2, 3.55]], [0.22, 0.2, 0.18], 'leatherdk', 4);
  };
  /// Knife and hatchet, pouch and waterskin: a hunter is away for weeks.
  const kit = () => {
    limb([3.7, 14.4, 0.9], [4.6, 9, -0.6], [[0, 0.55], [1, 0.25]], 'leatherdk', 6, { capA: 'edge' });
    limb([3.55, 15.4, 1.05], [3.7, 14.4, 0.9], [[0, 0.28], [1, 0.3]], 'wood', 6, { capA: 'edge' });
    box([-2.4, 13.4, -3.2], [1.4, 1.7, 0.8], 'leather'); box([-2.4, 14.2, -3.25], [1.55, 0.5, 0.9], 'leatherdk'); rivet(-2.4, 13.8, -3.7, 0.25);
    loft([ring(11.4, 0.5, 0.4, 8, 1.9, -3.2), ring(12.6, 1.0, 0.75, 8, 2, -3.3), ring(13.8, 0.6, 0.5, 8, 1.9, -3.15), ring(14.5, 0.25, 0.25, 8, 1.8, -2.9)], 'fur', { capA: 'fur', capB: 'leatherdk' });
  };
  /// A blanket rolled and strapped across the back.
  const bedroll = () => {
    limb([-3.6, 20.6, -3.7], [3.6, 20.6, -3.7], [[0, 1.05], [1, 1.05]], 'linen', 10, { capA: 'leatherdk', capB: 'leatherdk' });
    for (const x of [-2.2, 2.2]) { limb([x - 0.25, 20.6, -3.7], [x + 0.25, 20.6, -3.7], [[0, 1.14], [1, 1.14]], 'leatherdk', 10); tube([[x, 21.6, -3.4], [x * 1.05, 23, -1], [x, 21.4, 2.7], [x * 0.7, 19.4, 3.3]], Array(4).fill(0.24), 'leatherdk', 5); rivet(x * 0.85, 20.3, 3.3, 0.3); }
  };
  /// The older men's fur collar, taken from their own kills.
  const collar = () => loft([[23.2, 2.4, 2.1], [22.2, 4.0, 3.0], [21.2, 3.9, 3.15]].map(([y, a, b], i) => Array.from({ length: 17 }, (_, k) => { const t = k * Math.PI / 8; return [a * Math.sin(t), y - (i === 2 && k % 2 ? 0.7 : 0), b * Math.cos(t) - 0.2]; })), 'fur', { closed: false });
  /// Rivets and a bright rolled edge on the plate.
  const trim = () => {
    tube([[-3.6, 21.4, 1.6], [-2, 21.6, 2.75], [0, 21.6, 3.0], [2, 21.6, 2.75], [3.6, 21.4, 1.6]], Array(5).fill(0.2), 'edge', 5);
    for (const x of [-2.8, -2.1, 2.1, 2.8]) rivet(x, 15.9, 2.9 - Math.abs(x) * 0.18, 0.26);
    for (const x of [-2.9, 2.9]) rivet(x, 20.4, 2.45, 0.34);
  };
  const dress = (rank) => {
    if (!rank) {
      surcoat(9.6); kit();
      for (const s of [-1, 1]) box([s * 2.15, 7.2, 1.25], [0.9, 1.1, 0.3], 'leather');
      return;
    }
    surcoat(rank > 1 ? 7.6 : 8.6); trim(); kit(); bedroll();
    if (rank > 1) { collar(); haute(-1); haute(1); }
  };

  // ---------- heads ----------
  const face = (beard, long = 2) => {
    if (!faces) return;
    loft([ring(23.6, 1.3, 1.4, 12), ring(24.6, 1.95, 2.1, 12), ring(26.4, 2.05, 2.15, 12), ring(27.4, 1.5, 1.6, 12), ring(27.9, 0.5, 0.5, 12)], 'skin', { capA: 'skin', capB: 'skin' });
    for (const s of [-1, 1]) box([s * 0.75, 25.8, 2.12], [0.32, 0.22, 0.1], 'black');
    box([0, 25, 2.25], [0.26, 0.6, 0.25], 'skin');
    tube([[0.4, 26.8, 2.05], [1.1, 25.2, 2.0]], [0.06, 0.1], 'leather', 4);
    if (beard) loft([ring(24.3, 1.35, 0.6, 8, 0, 1.6), ring(23.4, 1.2, 0.65, 8, 0, 2), ring(24.3 - long - 0.9, 0.15, 0.15, 8, 0, 2.3)], beard, { capA: beard });
  };
  /// A grey hood over the shoulders, open at the face.
  const hood = () => {
    loft([arc(22.2, 2.9, 40, 320, 12), arc(24.4, 2.45, 55, 305, 12), arc(26.6, 2.5, 55, 305, 12), arc(28.1, 1.7, 40, 320, 12)], 'wooldk', { closed: false });
    loft([ring(28.1, 1.7, 1.7, 12), ring(28.7, 0.3, 0.3, 12, 0, -0.5)], 'wooldk', { capB: 'wooldk' });
  };
  /// An iron skull drawn to the arch's point.
  const skull = (brim) => {
    loft([ring(26.5, 2.4, 2.45, 14), ring(27.8, 2.05, 2.15, 14), ring(29, 1.1, 1.25, 14), ring(29.9, 0.1, 0.15, 14)], 'iron', { capA: 'irondk' });
    loft([ring(26.3, 2.5, 2.55, 14), ring(26.9, 2.45, 2.5, 14)], 'irondk');
    if (brim) loft([ring(26.6, 2.4, 2.45, 16), ring(26.1, 4.2, 4.2, 16), ring(25.9, 4.25, 4.25, 16)], (i) => i ? 'edge' : 'irondk');
    tube([[0, 26.6, 2.6], [0, 27.8, 2.2], [0, 29, 1.3], [0, 29.9, 0]], [0.14, 0.16, 0.14, 0.1], 'edge', 5);
    // a tall comb from brow to nape, an arched brow plate, rivets round the band
    plate([[2.3, 27.2], [1.6, 29.6], [0, 30.9], [-1.6, 29.6], [-2.3, 27.2], [-1, 28.6], [0, 29.4], [1, 28.6]], (u, v, t) => [t, v, u], 0.3, 'irondk', 'edge');
    plate(archPts(1.1, 1.5), (u, v, t) => [u, 26.5 + v, 2.62 - v * 0.3 + t], 0.2, 'edge', 'irondk');
    for (let k = 0; k < 10; k++) { const a = (k + 0.5) * Math.PI / 5; rivet(2.55 * Math.sin(a), 26.6, 2.6 * Math.cos(a), 0.24); }
  };
  const curtain = () => loft([arc(22.3, 3, 55, 305, 12), arc(24.4, 2.4, 60, 300, 12), arc(26.5, 2.45, 60, 300, 12)], 'mail', { closed: false });
  const visored = () => {
    const Y = 25.4;
    loft([ring(22.2, 3.2, 2.65, 14), ring(23.2, 2.55, 2.45, 14), ring(24.6, 2.35, 2.4, 14)], 'mail');
    loft([ring(Y - 1, 2.4, 2.5, 14), ring(Y + 1.6, 2.5, 2.6, 14), ring(Y + 3, 1.95, 2.15, 14), ring(Y + 4.2, 1, 1.2, 14, 0, -0.35), ring(Y + 5, 0.1, 0.15, 14, 0, -0.55)], 'iron', { capA: 'iron' });
    const vis = (y, r, out) => Array.from({ length: 11 }, (_, k) => { const t = (-80 + k * 16) * Math.PI / 180; return [r * Math.sin(t), y, r * Math.cos(t) + out * Math.max(0, Math.cos(t)) ** 3]; });
    loft([vis(Y - 2, 2.55, 0.2), vis(Y - 0.7, 2.7, 1), vis(Y + 0.3, 2.75, 0.5)], 'iron', { closed: false });
    loft([vis(Y + 0.3, 2.62, 0.4), vis(Y + 0.85, 2.62, 0.35)], 'black', { closed: false });
    loft([vis(Y + 0.85, 2.76, 0.45), vis(Y + 1.5, 2.7, 0.2)], 'edge', { closed: false });
    plate([[2.4, 27.3], [1.7, 30], [0, 31.8], [-1.7, 30], [-2.4, 27.3], [-1, 28.8], [0, 30], [1, 28.8]], (u, v, t) => [t, v, u - 0.2], 0.34, 'irondk', 'edge');
    for (const s of [-1, 1]) { rivet(s * 2.75, Y + 1, 0.6, 0.5); for (let i = 0; i < 3; i++) box([s * (0.8 + i * 0.45), Y - 1.1, 3.0 - i * 0.35], [0.14, 0.5, 0.14], 'black'); }
  };
  const H = {
    novice: () => { face('leather', 1); hood(); },
    pike2: () => { face('leatherdk', 2.4); curtain(); skull(true); },
    pike3: () => { face('wool', 2.8); curtain(); skull(true); for (const s of [-1, 1]) plate(lancet(0.9, 1.2, 1), (u, v, t) => [s * (2.5 + t), 24.4 + v, u + 0.6], 0.2, 'iron', 'edge'); },
    warden: visored,
    lamp2: () => { face('leather', 1.8); hood(); skull(false); },
    lamp3: () => { face('wool', 2.6); curtain(); skull(false); hood(); },
    bow2: () => { face('leatherdk', 1.4); hood(); skull(true); },
    bow3: () => { face('wool', 1.8); curtain(); skull(false); plate([[-2.3, 0], [2.3, 0], [1.3, 1.1], [0, 1.9], [-1.3, 1.1]], (u, v, t) => [u, 26.6 - v * 0.25 + t, 2.2 + v - Math.abs(u) * 0.2], 0.22, 'irondk', 'edge'); },
    track2: () => { face('leather', 1.6); hood(); loft([ring(26.6, 2.6, 2.65, 12), ring(28.4, 1.9, 2, 12), ring(29.1, 0.3, 0.3, 12)], 'fur', { capB: 'fur' }); },
    track3: () => { face('wool', 2.4); curtain(); skull(false); loft([ring(26.2, 2.75, 2.8, 14), ring(27.3, 2.5, 2.55, 14)], 'fur'); },
  };

  // ---------- weapons: the pole stands in his right hand ----------
  const PX = -6.2, PZ = 3.4;
  const shaft = (top, r = 0.36) => { limb([PX, 0, PZ], [PX, top, PZ], [[0, r], [1, r * 0.9]], 'wood', 8, { capA: 'irondk' }); };
  const socket = (y) => loft([ring(y - 1, 0.55, 0.55, 8, PX, PZ), ring(y + 0.2, 0.45, 0.45, 8, PX, PZ)], 'irondk', { capA: 'irondk', capB: 'irondk' });
  /// A boar spear: a long leaf, and a crossbar so the beast cannot run up the shaft.
  const boar = (top, wide) => () => {
    shaft(top, 0.42); socket(top);
    plate([[-0.3, 0], [-wide, 1.8], [0, 5.4], [wide, 1.8], [0.3, 0]], (u, v, t) => [PX + u, top + v, PZ + t], 0.2, 'edge', 'iron');
    tube([[PX - wide - 1.2, top - 1.4, PZ], [PX + wide + 1.2, top - 1.4, PZ]], [0.32, 0.32], 'irondk', 6);
  };
  const staff = () => { shaft(29, 0.45); loft([ring(27.6, 0.7, 0.7, 8, PX, PZ), ring(29.4, 0.75, 0.75, 8, PX, PZ)], 'irondk', { capA: 'irondk', capB: 'irondk' }); };
  /// A lamp on a pole, under an iron hook.
  const lampPole = (top, rags) => () => {
    shaft(top);
    tube([[PX, top - 0.3, PZ], [PX, top + 1.2, PZ], [PX + 1.4, top + 1.8, PZ], [PX + 2.6, top + 1, PZ]], [0.3, 0.3, 0.3, 0.2], 'irondk', 6);
    const x = PX + 2.6;
    tube([[x, top + 1, PZ], [x, top - 0.2, PZ]], [0.13, 0.13], 'edge', 4);
    loft([ring(top - 2.8, 0.85, 0.85, 6, x, PZ), ring(top - 0.9, 0.85, 0.85, 6, x, PZ)], 'ember');
    for (let k = 0; k < 6; k++) { const a = (k + 0.5) * Math.PI / 3, dx = 0.92 * Math.sin(a), dz = 0.92 * Math.cos(a); tube([[x + dx, top - 2.9, PZ + dz], [x + dx, top - 0.8, PZ + dz]], [0.14, 0.14], 'irondk', 4); }
    loft([ring(top - 3.4, 0.3, 0.3, 6, x, PZ), ring(top - 2.8, 1.1, 1.1, 6, x, PZ)], 'irondk', { capA: 'irondk', capB: 'irondk' });
    loft([ring(top - 0.9, 1.15, 1.15, 6, x, PZ), ring(top, 0.25, 0.25, 6, x, PZ)], 'irondk', { capA: 'irondk', capB: 'irondk' });
    for (let i = 0; i < rags; i++) {
      const y = top - 4 - i * 3, x = PX + (i ? -0.2 : 0.2);
      prayer(x, y, PZ + 0.5, 4, -0.7);
      loft([ring(y - 0.35, 0.6, 0.6, 8, PX, PZ), ring(y + 0.35, 0.6, 0.6, 8, PX, PZ)], 'leatherdk', { capA: 'leatherdk', capB: 'leatherdk' });
    }
  };
  /// A flanged mace hanging from the belt by its loop.
  const mace = () => {
    const x = 3.4, z = 1.7;
    limb([x, 14.2, z], [x + 0.4, 7.6, z], [[0, 0.35], [1, 0.35]], 'wood', 6, { capA: 'irondk' });
    for (let k = 0; k < 4; k++) { const a = k * Math.PI / 4; plate([[-1.2, -1.4], [-1.2, 0.8], [0, 1.6], [1.2, 0.8], [1.2, -1.4], [0, -0.8]], (u, v, t) => [x + 0.4 + u * Math.cos(a) - t * Math.sin(a), 7.6 + v, z + u * Math.sin(a) + t * Math.cos(a)], 0.16, 'iron', 'edge'); }
    tube([[x - 0.6, 14.6, z], [x + 0.3, 13.6, z + 0.2]], [0.22, 0.22], 'leatherdk', 5);
  };
  /// A crossbow held across him, both hands on the stock and tiller.
  const crossbow = (span, heavy) => () => {
    arm(-1, [-5.2, 16.6, 0.8], [-2.6, 15.2, 4], heavy ? 'irondk' : 'mail', heavy ? 'iron' : 'leather');
    arm(1, [5.2, 16.8, 0.8], [2.6, 16.4, 4.2], heavy ? 'irondk' : 'mail', heavy ? 'iron' : 'leather');
    const butt = [-4.6, 14.4, 4.1], nose = [6.4, 18, 4.4];
    limb(butt, nose, [[0, 0.8], [0.3, 0.55], [1, 0.6]], 'wood', 8, { capA: 'leatherdk', capB: 'irondk' });
    const prod = [[5, 18 + span, 3.4], [6.3, 18 + span * 0.55, 4.5], [6.6, 18, 4.9], [6.3, 18 - span * 0.55, 4.5], [5, 18 - span, 3.4]];
    tube(prod, [0.26, 0.46, 0.66, 0.46, 0.26], 'irondk', 7);
    tube([prod[0], [1, 16.3, 4.8], prod[4]], [0.12, 0.12, 0.12], 'linen', 4);
    limb([1, 16.4, 4.9], [8.6, 18.8, 4.9], [[0, 0.22], [1, 0.22]], 'wood', 5);
    horn([[8.4, 18.75, 4.9], [10.2, 19.3, 4.9]], 0.5, 'edge');
    if (heavy) for (const s of [-1, 1]) horn([[8.6, 18.8, 4.9], [7.6, 18.5 + s * 1.1, 4.9]], 0.25, 'edge');
  };
  const quiver = () => {
    loft([ring(8.6, 0.8, 0.65, 8, 3.8, 1), ring(13.8, 1.1, 0.9, 8, 3.4, 1)], 'leather', { capA: 'leatherdk', capB: 'leatherdk' });
    tube([[3.4, 13.6, 1.2], [3, 14.6, 1.8]], [0.2, 0.2], 'leatherdk', 5);
    for (const [dx, dz] of [[-0.4, -0.2], [0.4, -0.25], [0, 0.3]]) { limb([3.4 + dx, 13.6, 1 + dz], [3.1 + dx * 1.5, 16, 1 + dz * 1.5], [[0, 0.14], [1, 0.14]], 'wood', 4); box([3.13 + dx * 1.45, 15.7, 1 + dz * 1.45], [0.34, 0.45, 0.07], 'linen'); }
  };
  const coil = () => { for (const [r, d] of [[1.6, 0], [1.3, 0.35]]) tube(Array.from({ length: 13 }, (_, k) => { const a = k * Math.PI / 6; return [-3.9 - d, 12 + r * Math.cos(a), r * Math.sin(a) * 0.8]; }), Array(13).fill(0.26), 'linen', 5); tube([[-3.5, 14.4, 0.6], [-4.1, 13.4, 0.4]], [0.24, 0.24], 'leatherdk', 5); };
  /// A tall shield the shape of a chapel door, stood on the ground under his left hand.
  const door = () => {
    const x = 7, z = 3, pts = [[-3.4, -13], ...archPts(3.4, 5), [3.4, -13]];
    const to = (u, v, t) => [x + u, 13 + v, z + t - u * u * 0.06];
    plate(pts, (u, v, t) => to(u, v, t), 0.35, 'field', 'irondk');
    tube(pts.map(([u, v]) => to(u, v, 0.35)), pts.map(() => 0.34), 'irondk', 5);
    tube(archPts(2.1, 3.2).map(([u, v]) => to(u, v - 1.5, 0.55)), Array(17).fill(0.24), 'white', 5);
    box(to(0, -6, 0.55), [0.24, 4.5, 0.15], 'white');
    for (const u of [-2.6, 2.6]) for (const v of [-10, -5, 0]) rivet(...to(u, v, 0.55), 0.32);
  };

  // ---------- the hunters' horses ----------
  const horse = (coatM, barded) => {
    loft([[-9, 1.5, 1.8, 13], [-7, 3.4, 3.8, 12.8], [-2, 3.3, 3.6, 12.2], [4, 3.7, 4.2, 12.6], [7.6, 2.4, 3, 13.4]].map(([z, a, b, y]) => Array.from({ length: 10 }, (_, k) => [a * Math.sin(k * Math.PI / 5), y + b * Math.cos(k * Math.PI / 5), z])), coatM, { capA: coatM, capB: coatM });
    tube([[0, 14, 6], [0, 18.6, 9.6], [0, 22.4, 11]], [2.7, 1.8, 1.3], coatM, 8);
    tube([[0, 22.6, 10.6], [0, 21.4, 13], [0, 18.8, 15]], [1.6, 1.3, 0.8], coatM, 8, { capB: 'leatherdk' });
    for (const s of [-1, 1]) { horn([[s * 0.8, 23.6, 10.4], [s * 1.1, 25.4, 10]], 0.5, coatM); box([s * 1.45, 22, 11.6], [0.15, 0.3, 0.35], 'black'); }
    tube([[0, 23.6, 10.2], [0, 21, 8.2], [0, 17.6, 6]], [0.5, 0.8, 0.5], 'black', 5);
    tube([[0, 14.6, -8.6], [0, 12, -11], [0, 6, -11.4]], [1, 1.3, 0.4], 'black', 6);
    for (const s of [-1, 1]) for (const [z, knee] of [[5.4, 0.8], [-7, -0.8]]) {
      limb([s * 2.2, 11, z], [s * 2.1, 5.8, z + knee], [[0, 1.6], [1, 0.85]], coatM, 8);
      limb([s * 2.1, 5.8, z + knee], [s * 2.1, 1.2, z], [[0, 0.8], [1, 0.75]], coatM, 8);
      loft([ring(0, 1.2, 1.35, 8, s * 2.1, z + 0.2), ring(1.4, 0.85, 0.9, 8, s * 2.1, z)], 'leatherdk', { capA: 'leatherdk' });
    }
    loft([[-5, 3.55], [1.6, 3.75]].map(([z, a]) => Array.from({ length: 9 }, (_, k) => { const t = (k - 4) * Math.PI / 6.4; return [a * Math.sin(t), 12.4 + (a + 0.45) * Math.cos(t), z]; })), 'wooldk', { closed: false });
    box([0, 16.9, -1.6], [1.9, 0.5, 2.4], 'leather');
    // saddlecloth in company colours, reins, breast strap and a bedroll behind the saddle
    for (const x of [-1, 1]) {
      cloth([[[x * 3.6, 15, -5.4], [x * 3.9, 15, 0], [x * 3.7, 15, 1.8]], [[x * 3.75, 9.8, -5.6], [x * 4.05, 9.2, -1.8], [x * 3.85, 9.8, 2]]], 'field', [x, 0, 0], 0.2, 'field');
      tube([[x * 3.95, 10.2, -5.4], [x * 4.25, 9.6, -1.8], [x * 4.05, 10.2, 1.8]], [0.2, 0.2, 0.2], 'arms', 4);
      tube(archPts(1.1, 1.8).map(([u, v]) => [x * 4.2, 11.4 + v, u - 3]), Array(17).fill(0.2), 'arms', 4);
      tube([[x * 1.2, 19.6, 14.4], [x * 3, 18, 9], [x * 1.6, 17.8, 3.6]], [0.18, 0.18, 0.18], 'leatherdk', 4);
      tube([[x * 3.6, 13.4, 4], [x * 2.6, 13, 8.2], [0, 12.4, 9.4]], [0.3, 0.3, 0.3], 'leatherdk', 4);
    }
    limb([-2.6, 17.4, -5.6], [2.6, 17.4, -5.6], [[0, 1], [1, 1]], 'linen', 10, { capA: 'leatherdk', capB: 'leatherdk' });
    if (barded) { plate(lancet(1.5, 3, 1.5), (u, v, t) => [u, 21.2 + v * 0.55, 12.6 - v * 0.6 + t], 0.3, 'iron', 'edge'); plate(lancet(3.2, 3.4, 2.4), (u, v, t) => [u, 12 + v, 8.4 - Math.abs(u) * 0.35 + t], 0.35, 'iron', 'edge'); }
  };
  const UP = 4.6;
  const rider = (rank, body) => () => {
    for (const s of [-1, 1]) {
      limb([s * 1.8, 13.2, 0], [s * 4.3, 11, 3.6], [[0, 1.45], [1, 1.05]], 'wooldk', 8, { capA: 'wooldk', capB: 'wooldk' });
      limb([s * 4.3, 11, 3.6], [s * 4.6, 5.4, 2.4], [[0, 1.1], [0.5, 1.2], [1, 0.9]], rank ? 'iron' : 'leatherdk', 8, { capA: 'leatherdk', capB: 'leatherdk' });
      box([s * 4.6, 4.8, 3], [0.9, 0.7, 1.6], 'leatherdk');
    }
    body();
    const upper = rank ? 'irondk' : 'mail', fore = rank ? 'iron' : 'leather';
    arm(-1, [-5.6, 17.2, 0.8], [-6.2, 17.6, 3.4], upper, fore);
    arm(1, [4.8, 16.6, 1], [1.4, 14.4, 4.4], upper, fore);
    // the light spear, upright in his fist
    limb([-6.2, 6, 3.4], [-6.2, 33, 3.4], [[0, 0.3], [1, 0.27]], 'wood', 8, { capA: 'irondk' });
    plate([[-0.3, 0], [-0.9, 1.4], [0, 4], [0.9, 1.4], [0.3, 0]], (u, v, t) => [-6.2 + u, 33 + v, 3.4 + t], 0.18, 'edge', 'iron');
    // a hunting horn on its baldric
    tube([[-3.2, 21.6, 1.8], [-0.5, 18, 3.4], [2.8, 14.6, 2.6]], [0.22, 0.22, 0.22], 'leatherdk', 5);
    tube([[2.6, 15, 2.8], [3.8, 13.6, 3], [5, 14, 2.6], [5.6, 15.6, 2]], [0.25, 0.55, 0.85, 1.15], 'bone', 8, { capA: 'irondk', capB: 'black' });
  };

  // ---------- the Slayers: both hands on a great weapon, and what they have killed ----------
  const twoHands = () => { for (const s of [-1, 1]) arm(s, [s * 5.1, 16.8, 1], [s * 0.95, 17.9, 4.3], 'irondk', 'iron'); };
  const longAxe = () => {
    const z = 4.6;
    limb([0, 0, z], [0, 21, z], [[0, 0.42], [1, 0.4]], 'wood', 8, { capA: 'irondk', capB: 'irondk' });
    for (const y of [1.2, 6.4]) loft([ring(y, 0.55, 0.55, 8, 0, z), ring(y + 0.7, 0.55, 0.55, 8, 0, z)], 'irondk', { capA: 'irondk', capB: 'irondk' });
    // the head stands on the ground end, bit and back spike
    plate([[0.2, 1.6], [3.4, 0.2], [4.2, 3], [3.2, 6.2], [0.2, 4.6]], (u, v, t) => [u, v, z + t], 0.3, 'edge', 'iron');
    horn([[-0.2, 3.2, z], [-2.8, 3.2, z]], 0.55, 'iron');
  };
  const greatSword = () => {
    const z = 4.6, on = (u, v, t = 0) => [u, v, z + t];
    plate([[0, 0], [0.65, 1.5], [0.8, 15], [-0.8, 15], [-0.65, 1.5]], (u, v, t) => on(u, v, t), 0.22, 'edge', 'iron');
    for (const t of [0.26, -0.26]) plate([[-0.18, 3], [0.18, 3], [0.18, 14.4], [-0.18, 14.4]], (u, v, w) => on(u, v, t + w), 0.05, 'iron');
    tube([on(-3, 14.6), on(-1.8, 15.3), on(0, 15.4), on(1.8, 15.3), on(3, 14.6)], [0.22, 0.36, 0.45, 0.36, 0.22], 'irondk', 7);
    limb(on(0, 15.2), on(0, 19), [[0, 0.4], [1, 0.38]], 'leatherdk', 8);
    loft([ring(18.9, 0.4, 0.4, 8, 0, z), ring(19.5, 0.8, 0.55, 8, 0, z), ring(20.1, 0.3, 0.28, 8, 0, z)], 'irondk', { capB: 'irondk' });
  };
  /// III's one trophy: a wolf's tail off the belt, and its fangs on a cord.
  const wolfTail = () => {
    tube([[-3.4, 14.4, 1.5], [-4.3, 12.4, 2], [-4.6, 9.6, 1.8], [-4.3, 7.4, 1.4]], [0.35, 0.95, 0.8, 0.15], 'fur', 7);
    tube([[-2.4, 21.4, 2.9], [-1.4, 20.2, 3.5], [1.4, 20.2, 3.5], [2.4, 21.4, 2.9]], Array(4).fill(0.14), 'leatherdk', 4);
    for (const x of [-1.6, -0.7, 0.7, 1.6]) horn([[x, 20.3, 3.75], [x * 1.05, 19.1, 3.85]], 0.24, 'bone');
  };
  /// IV's second: a wolf's head over the left shoulder, on top of the pelt collar.
  const wolfHead = () => {
    const x = 4.5;
    loft([[22.6, 1.3, 1.5], [23.5, 1.4, 1.6], [24.3, 0.9, 1.0], [24.7, 0.3, 0.3]].map(([y, a, b]) => ring(y, a, b, 10, x, 0.2)), 'fur', { capA: 'fur', capB: 'fur' });
    loft([ring(22.9, 0.8, 0.65, 8, x, 1.5), ring(23.2, 0.62, 0.52, 8, x, 2.5), ring(23.1, 0.35, 0.3, 8, x, 3.3)], 'fur', { capB: 'black' });
    for (const s of [-1, 1]) { horn([[x + s * 0.8, 24.2, 0], [x + s * 1.15, 25.6, -0.1]], 0.45, 'fur'); box([x + s * 0.55, 23.8, 1.6], [0.2, 0.2, 0.18], 'black'); horn([[x + s * 0.4, 22.8, 2.8], [x + s * 0.45, 22, 2.9]], 0.16, 'bone'); }
  };
  const shortCloak = () => {
    const rows = [[22, 3.3, -2.3], [18, 4.1, -3.9], [13.5, 4.5, -4.3], [9.5, 4.8, -4.5]];
    cloth(rows.map(([y, w, z], i) => Array.from({ length: 9 }, (_, j) => { const k = j / 4 - 1; return [k * w, y - (i === 3 ? [1, 0, 1.2, 0.3, 0.8, 0, 1.3, 0.3, 0.9][j] : 0), z + k * k * 1.4]; })), (i, j) => j % 3 ? 'wool' : 'wooldk', [0, 0, -1], 0.25, 'wooldk');
  };
  const openHelm = () => {
    face('wool', 3); curtain(); skull(false);
    for (const s of [-1, 1]) plate(lancet(1, 1.5, 1.2), (u, v, t) => [s * (2.45 + t), 24.4 + v, u + 0.7], 0.22, 'iron', 'edge');
  };

  // ---------- the Chaplains: grey habit, iron over the face, bell and censer ----------
  const habit = () => {
    const hem = [0.4, 1.1, 0, 0.8, 0.2, 1.2, 0.3, 0.9, 0, 1, 0.5, 0.7];
    loft([[14.2, 3.15, 2.45], [10, 3.9, 3.05], [6, 4.4, 3.5], [3, 4.8, 3.8]].map(([y, a, b], i) => Array.from({ length: 13 }, (_, k) => { const t = (24 + k * 26) * Math.PI / 180; return [a * Math.sin(t), y + (i === 3 ? hem[k % 12] : 0), b * Math.cos(t)]; })), (i, j) => j % 3 ? 'wooldk' : 'wool', { closed: false });
  };
  /// The stole in the company's colours, edged pale, the arch at each foot.
  const stole = (len) => {
    for (const s of [-1, 1]) {
      const path = [[22.4, 1.2, 2.4], [20, 1.5, 3.3], [15, 1.45, 3.1], [10, 1.65, 3.45], [len, 1.85, 3.95]];
      cloth(path.map(([y, x, z]) => [[s * (x - 0.7), y, z + 0.08], [s * (x + 0.7), y, z]]), 'field', [0, 0, 1], 0.2, 'field');
      for (const d of [-0.7, 0.7]) tube(path.map(([y, x, z]) => [s * (x + d), y, z + 0.14]), Array(5).fill(0.12), 'arms', 4);
      tube(archPts(0.45, 0.9).map(([u, v]) => [s * 1.8 + u, len + 1.1 + v, 4.05]), Array(17).fill(0.13), 'arms', 4);
      box([s * 1.85, len, 3.97], [1.6, 0.35, 0.3], 'arms');
    }
    loft([ring(13.8, 3.35, 3.2, 16), ring(14.9, 3.35, 3.2, 16)], 'leatherdk');
    box([0, 14.35, 3.3], [0.75, 0.65, 0.2], 'edge');
  };
  const book = () => {
    tube([[2.9, 14.2, 2.6], [3.6, 13, 2.8], [3.8, 12.2, 2.8]], [0.17, 0.17, 0.17], 'edge', 5);
    box([3.9, 10.8, 2.8], [1.2, 1.6, 0.6], 'leatherdk'); box([3.9, 10.8, 2.82], [1.05, 1.45, 0.66], 'bone'); box([3.9, 10.8, 2.85], [1.25, 0.25, 0.68], 'irondk');
  };
  /// The iron face: the brow and nose only, or the whole of it.
  const ironFace = (whole) => {
    const Y = 25.4, mask = (y, r) => Array.from({ length: 11 }, (_, k) => { const t = (-70 + k * 14) * Math.PI / 180; return [r * Math.sin(t), y, r * Math.cos(t) + 0.45 * Math.max(0, Math.cos(t)) ** 3]; });
    loft(whole ? [mask(Y - 2.5, 1.5), mask(Y - 1.2, 2.45), mask(Y + 0.6, 2.6), mask(Y + 1.9, 2.5)] : [mask(Y - 0.2, 2.45), mask(Y + 0.6, 2.55), mask(Y + 1.9, 2.5)], 'edge', { closed: false });
    for (const s of [-1, 1]) plate(lancet(0.4, 0.5, 0.25), (u, v, t) => [s * 0.95 + u, Y + 0.25 + v, 2.9 - Math.abs(s * 0.95 + u) * 0.12 + t], 0.1, 'black', 'black');
    tube([[0, Y + 1.9, 3.05], [0, Y - 0.2, 3.1], [0, Y - (whole ? 2.4 : 0.9), whole ? 2 : 3]], [0.14, 0.18, 0.11], 'irondk', 5);
    for (const s of [-1, 1]) rivet(s * 2.3, Y + 1.5, 1.6, 0.35);
  };
  /// The hood, an iron band over it, and for a Gravespeaker a single arch standing on the brow.
  const cowl = (crowned) => {
    const Y = 25.4;
    loft([ring(22.2, 3.2, 2.6, 14), ring(23.4, 2.5, 2.45, 14)], 'wool');
    loft([arc(Y - 2.6, 2.6, 62, 298, 10), arc(Y, 2.8, 55, 305, 10), arc(Y + 2.2, 2.65, 55, 305, 10)], 'wooldk', { closed: false });
    loft([ring(Y + 2.2, 2.65, 2.65, 14), ring(Y + 3.1, 1.8, 1.9, 14), ring(Y + 3.5, 0.3, 0.3, 14, 0, -0.4)], 'wooldk', { capB: 'wooldk' });
    loft([ring(Y + 1.8, 2.82, 2.86, 14), ring(Y + 2.6, 2.76, 2.8, 14)], 'irondk');
    if (crowned) {
      plate(archPts(1.9, 3.6), (u, v, t) => [u, Y + 2.5 + v, 2.7 - v * 0.2 + t], 0.25, 'irondk', 'edge');
      tube(archPts(1.9, 3.6).map(([u, v]) => [u, Y + 2.5 + v, 2.98 - v * 0.2]), Array(17).fill(0.2), 'edge', 5);
      box([0, Y + 4, 2.7], [0.55, 0.85, 0.2], 'ember');
    }
  };
  /// A handbell in his raised right hand, to wake the watch and send the dead back.
  const bell = () => {
    const x = -6.4, z = 3.4;
    limb([x, 17.2, z], [x, 19.8, z], [[0, 0.3], [1, 0.3]], 'wood', 6);
    loft([[17.2, 0.5], [16.4, 1.05], [15, 1.3], [14, 1.95], [13.7, 2.05]].map(([y, r]) => ring(y, r, r, 12, x, z)), 'edge', { capA: 'edge' });
    for (const y of [14.4, 16]) loft([ring(y, y < 15 ? 1.8 : 1.2, y < 15 ? 1.8 : 1.2, 12, x, z), ring(y + 0.35, y < 15 ? 1.68 : 1.15, y < 15 ? 1.68 : 1.15, 12, x, z)], 'irondk');
    loft([ring(13.1, 0.45, 0.45, 8, x, z), ring(14, 0.45, 0.45, 8, x, z)], 'irondk', { capA: 'irondk' });
  };
  const censer = () => {
    const x = 6.6, z = 3.4;
    for (const [dx, dz] of [[-1, 0.3], [1, 0.3], [0, -1]]) tube([[x, 14, z], [x + dx, 9.6, z + dz]], [0.13, 0.13, 0.13], 'edge', 4);
    loft([[6.8, 0.45], [7.4, 1.1], [8.4, 1.4], [8.9, 1.3]].map(([y, r]) => ring(y, r, r, 10, x, z)), 'irondk', { capA: 'irondk' });
    loft([ring(8.9, 1.1, 1.1, 10, x, z), ring(9.5, 1.1, 1.1, 10, x, z)], 'ember');
    loft([[9.5, 1.35], [10.4, 1], [11.1, 0.35]].map(([y, r]) => ring(y, r, r, 10, x, z)), 'irondk', { capA: 'irondk', capB: 'irondk' });
  };
  const lampStaff = () => {
    lampPole(29, 2)();
    tube([[PX - 2.2, 26.6, PZ], [PX + 2.2, 26.6, PZ]], [0.3, 0.3], 'irondk', 6);
    for (const u of [-1.9, 1.9]) { prayer(PX + u, 26.5, PZ + 0.1, 5, u < 0 ? -0.4 : 0.4); box([PX + u, 26.6, PZ], [0.5, 0.45, 0.5], 'leatherdk'); }
  };
  const chaplain = (rank) => () => {
    legs(rank); trunk('mail'); breast(14.8); gorgetMail(); habit(); stole(rank > 1 ? 4.6 : 6.6); salt(); tags(rank); book(); trim();
    if (rank > 1) { shortCloak(); collar(); pauldron(-1, 2); pauldron(1, 2); haute(-1); haute(1); arm(-1, [-5.4, 16.8, 0.6], [-6.2, 16.6, 3.4], 'irondk', 'iron'); arm(1, [5.6, 16.8, 1], [6.6, 14.6, 3.4], 'irondk', 'iron'); lampStaff(); censer(); }
    else { bedroll(); pauldron(-1, 1); pauldron(1, 1); arm(-1, [-5.6, 17.4, 0.8], [-6.4, 18.4, 3.4], 'mail', 'leather'); arm(1, [5, 16.6, 0.3], [5, 13.2, 1.8], 'mail', 'leather'); bell(); mace(); }
  };

  // ---------- the Pass-Wardens: hereditary gate-keepers, fur and riveted leather ----------
  const wLegs = (rank) => {
    legs(0);
    for (const s of [-1, 1]) {
      loft([ring(1.9, 1.15, 1.2, 10, s * 2.25), ring(3.4, 1.5, 1.55, 10, s * 2.22), ring(4.6, 1.35, 1.35, 10, s * 2.2)], 'fur', { capA: 'fur', capB: 'fur' });
      if (rank > 1) { loft([ring(6.3, 1.2, 1.2, 10, s * 2.1, 0.15), ring(7, 1.45, 1.6, 10, s * 2.1, 0.25), ring(7.7, 1.2, 1.2, 10, s * 2.1, 0.15)], 'iron', { capA: 'iron', capB: 'iron' }); rivet(s * 2.1, 7, 1.85, 0.3); }
    }
  };
  /// A long leather coat set with rivets; from II an iron-strip brigandine shows over the breast.
  const brigandine = (rank) => {
    trunk('leatherdk'); coat(14.4, rank > 2 ? 6.6 : 8, 'leather'); belt();
    loft([[14.8, 3.05, 2.35], [17.4, 3.35, 2.65], [20.2, 3.9, 2.8], [21.6, 3.7, 2.4]].map(([y, a, b]) => ring(y, a, b, 14)), rank > 1 ? 'leather' : 'wool', { capB: 'leatherdk' });
    if (rank > 1) for (const y of [15.8, 17.3, 18.8, 20.3]) for (let k = -3; k <= 3; k++) { const t = k * 0.36, a = 3.25 + (y - 15.8) * 0.15, b = 2.55 + (y - 15.8) * 0.06; rivet(a * Math.sin(t), y, b * Math.cos(t) + 0.12, 0.24); }
  };
  /// The gate company's colour, worn as a short shoulder cape with the arch on the breast.
  const capelet = () => {
    loft([[23.2, 2.3, 2.1], [21.6, 4.5, 3.3], [19.6, 4.85, 3.55]].map(([y, a, b], i) => Array.from({ length: 17 }, (_, k) => { const t = k * Math.PI / 8, f = i && k % 2 && k % 8 ? 0.93 : 1; return [a * f * Math.sin(t), y - (i === 2 && k % 2 ? 0.8 : 0), b * f * Math.cos(t)]; })), 'field', { closed: false });
    loft([[23.9, 2.2, 2.0], [22.9, 3.6, 2.9], [22.1, 3.9, 3.15]].map(([y, a, b], i) => Array.from({ length: 17 }, (_, k) => { const t = k * Math.PI / 8; return [a * Math.sin(t), y - (i === 2 && k % 2 ? 0.75 : 0), b * Math.cos(t)]; })), 'linen', { closed: false });
    for (const s of [-1, 1]) loft([ring(21, 0.25, 0.25, 8, s * 2.6, 3.1), ring(21.55, 0.7, 0.55, 8, s * 2.6, 3.15), ring(22.1, 0.25, 0.25, 8, s * 2.6, 3.1)], 'edge', { capA: 'edge', capB: 'edge' });
    tube(Array.from({ length: 17 }, (_, k) => { const t = k * Math.PI / 8; return [4.85 * Math.sin(t), 19.7 - (k % 2 ? 0.8 : 0), 3.6 * Math.cos(t)]; }), Array(17).fill(0.16), 'arms', 4);
    tube([[-0.95, 19.6, 3.85], [-0.95, 20.7, 3.75], [0, 21.9, 3.35], [0.95, 20.7, 3.75], [0.95, 19.6, 3.85]], Array(5).fill(0.17), 'arms', 4);
    box([0, 20.3, 3.8], [0.5, 0.7, 0.14], 'ember');
    tube([[-1.1, 19.6, 3.82], [1.1, 19.6, 3.82]], [0.15, 0.15], 'arms', 4);
  };
  const sheepskin = (long) => {
    const rows = [[22, 3.3, -2.5], [18, 4.4, -3.6], [13, 5, -4.2], [long, 5.4, -4.6]];
    cloth(rows.map(([y, w, z], i) => Array.from({ length: 9 }, (_, j) => { const k = j / 4 - 1; return [k * w, y - (i === 3 ? [1, 0, 1.2, 0.3, 0.8, 0, 1.3, 0.3, 0.9][j] : 0), z + k * k * 1.5]; })), (i, j) => 'fur', [0, 0, -1], 0.3, 'linen');
  };
  /// What breaks up the leather: hanging strips at the hem, a baldric, sheepskin cuffs, a pack above the shoulders.
  const wGear = (rank) => {
    const hemY = rank > 2 ? 6.6 : 8;
    for (let k = -4; k <= 4; k++) {
      const t = k * 0.34, mat = k % 2 ? 'leatherdk' : 'leather', top = [3.55 * Math.sin(t), 13.9, 3.05 * Math.cos(t) + 0.1], low = [4.25 * Math.sin(t), hemY + 1.4 + (k % 2 ? 0.7 : 0), 3.6 * Math.cos(t) + 0.15];
      limb(top, low, [[0, 0.5], [1, 0.62]], mat, 4, { capB: 'edge' });
      rivet(low[0], low[1] + 0.5, low[2] + 0.55, 0.3);
    }
    tube([[-3.2, 20.4, 2.9], [-1, 17.6, 3.35], [1.6, 15.6, 3.2], [3.3, 14.6, 2.4]], [0.38, 0.38, 0.38, 0.38], 'linen', 5);
    box([-0.9, 17.5, 3.65], [0.5, 0.5, 0.2], 'edge'); box([-0.9, 17.5, 3.75], [0.22, 0.22, 0.18], 'leatherdk');
    for (const s of [-1, 1]) loft([ring(4.4, 1.55, 1.6, 10, s * 2.2), ring(5.1, 1.7, 1.75, 10, s * 2.2), ring(5.6, 1.35, 1.35, 10, s * 2.2)], 'linen', { capA: 'linen', capB: 'linen' });
    // the pack: two ash staves, a blanket roll over the top, a small lamp
    for (const x of [-2.6, 2.6]) limb([x, 15, -4], [x, 25 + rank, -4.3], [[0, 0.3], [1, 0.26]], 'wood', 6, { capB: 'edge' });
    limb([-4.2, 23.4, -4.5], [4.2, 23.4, -4.5], [[0, 1.2], [1, 1.2]], rank > 2 ? 'field' : 'linen', 10, { capA: 'leatherdk', capB: 'leatherdk' });
    for (const x of [-2.6, 2.6]) limb([x - 0.3, 23.4, -4.5], [x + 0.3, 23.4, -4.5], [[0, 1.32], [1, 1.32]], 'leatherdk', 10);
    box([0, 18.5, -4.1], [2.6, 2.6, 0.85], 'leather'); box([0, 20.7, -4.15], [2.75, 0.55, 1], 'leatherdk');
  };
  /// Bindings on a pole arm, below and above the hand.
  const binds = () => { for (const y of [10, 20.5, 24]) loft([ring(y, 0.55, 0.55, 8, PX, PZ), ring(y + 0.9, 0.55, 0.55, 8, PX, PZ)], y > 20 ? 'linen' : 'leatherdk', { capA: 'leatherdk', capB: 'leatherdk' }); };
  /// The key of the gate his family keeps, on a chain from the belt.
  const gateKey = () => {
    const x = -2.3, z = 3.45;
    tube([[x, 14.6, 3], [x, 12.8, z]], [0.14, 0.14], 'edge', 4);
    tube(Array.from({ length: 11 }, (_, k) => { const a = k * Math.PI / 5; return [x + 0.8 * Math.sin(a), 12 + 0.8 * Math.cos(a), z]; }), Array(11).fill(0.24), 'iron', 5);
    limb([x, 11.2, z], [x, 7.6, z], [[0, 0.28], [1, 0.28]], 'iron', 6, { capB: 'irondk' });
    for (const y of [7.9, 8.8]) box([x + 0.55, y, z], [0.8, 0.35, 0.35], 'iron');
  };
  /// The watch horn slung at his back hip.
  const watchHorn = () => {
    tube([[3.2, 21.6, 1.6], [3.9, 17, 1.2], [4.2, 13.6, 0.6]], [0.22, 0.22, 0.22], 'leatherdk', 5);
    tube([[3.8, 14.2, -0.6], [4.3, 12.8, 0.4], [4.8, 12.8, 1.8], [5.4, 13.8, 3]], [0.25, 0.55, 0.85, 1.2], 'bone', 8, { capA: 'irondk', capB: 'black' });
  };
  const wardenHead = (rank, beard) => () => {
    face(beard, rank * 1.1);
    loft([arc(22.3, 3, 58, 302, 12), arc(24.4, 2.45, 60, 300, 12), arc(26.6, 2.5, 60, 300, 12)], rank > 2 ? 'mail' : 'fur', { closed: false });
    // a fur cap or an iron one, both with the flaps down and a fur ruff
    if (rank === 1) loft([ring(26.6, 2.5, 2.55, 14), ring(28.3, 2.0, 2.1, 14), ring(29.6, 0.6, 0.6, 14), ring(30.4, 0.1, 0.1, 14, 0, -0.5)], 'fur', { capB: 'fur' });
    else {
      skull(false);
      plate(archPts(1.2, 1.7), (u, v, t) => [u, 26.5 + v, 2.66 - v * 0.3 + t], 0.2, 'edge', 'irondk');
      for (let k = 0; k < 8; k++) { const a = (k + 0.5) * Math.PI / 4; rivet(2.55 * Math.sin(a), 26.6, 2.6 * Math.cos(a), 0.24); }
    }
    loft([ring(26.1, 2.6, 2.65, 14), ring(26.7, 2.95, 3, 14), ring(27.2, 2.55, 2.6, 14)], 'fur');
    if (rank > 1) for (const s of [-1, 1]) cloth([[[s * 2.55, 26.3, -0.9], [s * 2.55, 26.3, 1.2]], [[s * 2.9, 23.4, -0.5], [s * 2.8, 23.4, 1.4]]], 'fur', [s, 0, 0], 0.35);
    // the Halberd's crest: a wolf's tail from the point
    if (rank > 2) tube([[0, 29.7, -0.2], [0, 31.2, -1], [0, 30.6, -2.8], [0, 27.8, -3.8], [0, 25, -3.9]], [0.35, 0.75, 0.9, 0.65, 0.1], 'fur', 7);
  };
  /// A buckler-high gate shield with a pointed head, strapped to his left fist.
  const gateShield = () => {
    const x = 5.6, z = 3, pts = [[-2.5, -5], ...archPts(2.5, 3), [2.5, -5]];
    const to = (u, v, t) => [x + u, 13.6 + v, z + t - u * u * 0.08];
    plate(pts, (u, v, t) => to(u, v, t), 0.35, 'field', 'wooldk');
    tube([...pts, pts[0]].map(([u, v]) => to(u, v, 0.35)), Array(pts.length + 1).fill(0.3), 'irondk', 5);
    tube(archPts(1.3, 2).map(([u, v]) => to(u, v - 1, 0.5)), Array(17).fill(0.2), 'arms', 4);
    loft([ring(12.4, 0.3, 0.3, 8, x, z + 0.55), ring(13.1, 0.95, 0.6, 8, x, z + 0.55), ring(13.8, 0.3, 0.3, 8, x, z + 0.55)], 'edge', { capA: 'edge', capB: 'edge' });
  };
  const billHook = () => {
    shaft(30, 0.4); socket(30);
    plate([[-0.35, 0], [-0.7, 3], [-0.2, 5.8], [0.5, 4.2], [2.2, 4.4], [2.5, 2.9], [1.2, 2.3], [0.6, 3], [0.35, 0]], (u, v, t) => [PX + u, 30 + v, PZ + t], 0.22, 'edge', 'iron');
    horn([[PX - 0.5, 31.6, PZ], [PX - 2.1, 32.2, PZ]], 0.3, 'iron');
  };
  const halberd = () => {
    shaft(33, 0.45); socket(33);
    plate([[0.3, -2.8], [3, -3.8], [3.7, 0], [3, 2.8], [0.3, 1.2]], (u, v, t) => [PX + u, 33 + v, PZ + t], 0.25, 'edge', 'iron');
    horn([[PX, 33.6, PZ], [PX, 38, PZ]], 0.45, 'edge');
    horn([[PX - 0.3, 32.6, PZ], [PX - 2.8, 32, PZ]], 0.5, 'iron');
    for (const d of [-0.5, 0.5]) cloth([[[PX + d, 29.6, PZ + 0.45], [PX + d + 0.4, 29.6, PZ + 0.45]], [[PX + d * 3, 26.4, PZ + 0.6], [PX + d * 3 + 0.5, 26.8, PZ + 0.6]]], 'field', [0, 0, 1], 0.15, 'field');
    loft([ring(29.3, 0.65, 0.65, 8, PX, PZ), ring(29.9, 0.65, 0.65, 8, PX, PZ)], 'leatherdk', { capA: 'leatherdk', capB: 'leatherdk' });
  };
  /// A short recurved bow upright in his left fist, the quiver over his shoulder.
  const passBow = () => {
    const x = 6, z = 3.6;
    const limbs = [[x, 25.6, z - 0.2], [x, 24.2, z - 1], [x, 20, z + 0.7], [x, 17, z + 0.2], [x, 14, z + 0.7], [x, 9.8, z - 1], [x, 8.4, z - 0.2]];
    tube(limbs, [0.2, 0.32, 0.5, 0.62, 0.5, 0.32, 0.2], 'wood', 6);
    tube([limbs[0], [x, 17, z - 1.4], limbs[6]], [0.11, 0.11, 0.11], 'linen', 4);
    loft([ring(16.2, 0.7, 0.7, 8, x, z + 0.2), ring(17.8, 0.7, 0.7, 8, x, z + 0.2)], 'leatherdk');
    limb([-2, 13.6, -3.9], [2.6, 22.6, -3.7], [[0, 0.8], [1, 1.15]], 'leather', 8, { capA: 'leatherdk', capB: 'leatherdk' });
    for (const [dx, dz] of [[-0.45, 0], [0.45, 0], [0, -0.45]]) { limb([2.5 + dx, 22.4, -3.7 + dz], [3.7 + dx, 24.8, -3.7 + dz], [[0, 0.14], [1, 0.14]], 'wood', 4); box([3.55 + dx, 24.5, -3.7 + dz], [0.4, 0.55, 0.08], 'linen'); }
    tube([[2.2, 22, -3.6], [2.6, 23.2, 0], [2.2, 21.6, 2.8], [-1, 17, 3.2]], Array(4).fill(0.22), 'leatherdk', 5);
  };
  const warden = (rank, gear, shoulders) => () => {
    wLegs(rank); brigandine(rank); salt(); kit(); gateKey(); capelet(); wGear(rank);
    if (rank > 1) { sheepskin(rank > 2 ? 4.6 : 9); watchHorn(); }
    for (let n = 0; n < shoulders; n++) pauldron(n ? 1 : -1, 2);
    gear();
  };

  // ---------- the men: [body and gear, head, mount] ----------
  // gen_tarn_kit.js takes every piece and builds no study
  if (line === 'kit') return { K, faceless: build => { const was = faces; faces = false; build(); faces = was; }, face, legs, belt, coat, trunk, breast, gorgetMail, novice, half, full, mantle, salt, tags, arm, pauldron, haute, surcoat, kit, bedroll, collar, trim, hood, skull, curtain, visored, H, PX, PZ, shaft, socket, boar, staff, lampPole, mace, quiver, coil, door, longAxe, greatSword, wolfTail, wolfHead, shortCloak, openHelm, habit, stole, book, ironFace, cowl, bell, censer, brigandine, capelet, sheepskin, gateKey, watchHorn, wardenHead, gateShield, billHook, halberd, passBow, wGear, binds, wLegs };

  const LINES = {
    warden: [
      [warden(1, () => { arm(-1, [-5.4, 16.8, 0.6], [-6.2, 16.6, 3.4], 'wool', 'leather'); arm(1, [5.4, 16.6, 0.8], [5.6, 13.8, 2.4], 'wool', 'leather'); shaft(29); socket(29); binds(); plate([[-0.3, 0], [-0.9, 1.4], [0, 4.2], [0.9, 1.4], [0.3, 0]], (u, v, t) => [PX + u, 29 + v, PZ + t], 0.2, 'edge', 'iron'); gateShield(); watchHorn(); }, 0), wardenHead(1, 'leather')],
      [warden(2, () => { holding('leatherdk', 'leather'); billHook(); binds(); }, 2), wardenHead(2, 'leatherdk')],
      [warden(3, () => { holding('irondk', 'iron'); halberd(); binds(); }, 2), wardenHead(3, 'wool')],
      [warden(2, () => { arm(-1, [-5, 16.6, 0.3], [-5, 13.2, 1.8], 'leatherdk', 'leather'); arm(1, [5.6, 16.8, 0.8], [6, 17, 3.6], 'leatherdk', 'leather'); passBow(); }, 0), wardenHead(2, 'leather')],
      [warden(3, () => { crossbow(6.6, true)(); coil(); }, 2), wardenHead(3, 'wool')],
    ],
    slayer: [
      [() => { legs(1); half(); salt(); pauldron(-1, 2); pauldron(1, 2); twoHands(); longAxe(); surcoat(8.6); trim(); kit(); bedroll(); wolfTail(); }, openHelm],
      [() => { shortCloak(); legs(2); full(); salt(); tags(2); pauldron(-1, 3); pauldron(1, 3); twoHands(); greatSword(); surcoat(7.6); trim(); kit(); collar(); haute(-1); wolfHead(); }, H.warden],
    ],
    chaplain: [
      [chaplain(1), () => { face('wool', 2.6); cowl(false); ironFace(false); }],
      [chaplain(2), () => { cowl(true); ironFace(true); }],
    ],
    pike: [
      [() => { legs(0); novice(); salt(); holding('wool', 'leather'); staff(); dress(0); }, H.novice],
      [() => { legs(1); half(); salt(); pauldron(-1, 2); pauldron(1, 2); holding('mail', 'leather'); boar(34, 1.3)(); dress(1); }, H.pike2],
      [() => { legs(2); full(); salt(); tags(1); pauldron(-1, 3); pauldron(1, 3); holding('irondk', 'iron'); boar(36, 1.6)(); dress(2); }, H.pike3],
      [() => { mantle(); legs(2); full(); salt(); tags(2); pauldron(-1, 3); pauldron(1, 3); arm(-1, [-5.4, 16.8, 0.6], [-6.2, 16.6, 3.4], 'irondk', 'iron'); arm(1, [5.8, 17, 0.8], [6.6, 18.4, 2.4], 'irondk', 'iron'); boar(38, 1.9)(); door(); dress(2); }, H.warden],
    ],
    lamp: [
      [() => { legs(1); half(); salt(); pauldron(-1, 2); pauldron(1, 1); holding('mail', 'leather'); lampPole(28, 0)(); mace(); dress(1); }, H.lamp2],
      [() => { legs(2); full(); salt(); tags(2); pauldron(-1, 3); pauldron(1, 3); holding('irondk', 'iron'); lampPole(32, 2)(); mace(); dress(2); }, H.lamp3],
    ],
    bow: [
      [() => { legs(1); half(); salt(); quiver(); pauldron(-1, 1); pauldron(1, 1); crossbow(5, false)(); dress(1); }, H.bow2],
      [() => { legs(2); full(); quiver(); coil(); pauldron(-1, 2); pauldron(1, 2); crossbow(6.4, true)(); dress(2); }, H.bow3],
    ],
    horse: [
      [rider(0, () => { half(); salt(); pauldron(-1, 1); pauldron(1, 1); surcoat(12); trim(); bedroll(); }), H.track2, ['leather', false]],
      [rider(1, () => { full(); tags(1); pauldron(-1, 3); pauldron(1, 3); surcoat(12); trim(); collar(); haute(-1); haute(1); }), H.track3, ['leatherdk', true]],
    ],
  };
  const men = LINES[line], gap = line === 'horse' ? 30 : line === 'pike' || line === 'warden' ? 21 : 26, turn = line === 'horse' ? -0.75 : -0.35;
  const c = Math.cos(turn), n = Math.sin(turn);
  const each = (m, fn) => { for (const k in m.vertices) m.vertices[k] = fn(...m.vertices[k]); return m; };
  Undo.initEdit({ elements: [], outliner: true, textures: [] });
  const made = men.flatMap(([body, head, mount], i) => {
    const x = (i - (men.length - 1) / 2) * gap, name = line + i;
    const out = [part(name, [0, 0, 0], () => { body(); head(); })];
    if (mount) { each(out[0], (vx, vy, vz) => [vx, vy + UP, vz - 1]); out.push(part(name + '_horse', [0, 0, 0], () => horse(...mount))); }
    return out.map(m => each(m, (vx, vy, vz) => [x + vx * c - vz * n, vy, vx * n + vz * c]));
  });
  Undo.finishEdit('Tarn ' + line + ' studies', { elements: made, outliner: true, textures: Texture.all });
  Canvas.updateAll();
  return made.map(m => Object.keys(m.faces).length);
}
