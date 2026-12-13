// Tarn demo studies, not in the game: the Grand Slayer, or with who = 'saint' the Saint Militant. Run through Blockbench MCP in a "free" project,
// eval(fs.readFileSync(repo + '/tools/gltf/blockbench/gen_tarn_demo.js', 'utf8'))(repo).
// Grizzled heavy plate; the signature shape is the pointed arch; no gold; trophies are armour, not ornament.
// The same man three times: front, side and back. Keep it historical, and every piece touching another. 16 units = 1 m, the game's joints.
(repo, who = 'slayer', given = null) => {
  const fs = requireNativeModule('fs');
  const lib = given ?? eval(fs.readFileSync(repo + '/tools/gltf/blockbench/bb_brevon_lib.js', 'utf8'))();
  const { paint, speckle, part, loft, ring, arc, limb, tube, box, plate, cloth } = lib;
  const worn = px => { speckle(px, 320, [0.8, 0.9, 1.12]); for (let i = 0; i < 16; i++) px((i * 23) % 60, (i * 41) % 63, i % 3 ? 1.35 : 0.65, 2 + i % 4, 1); };
  const weave = px => speckle(px, 420, [0.82, 0.92, 1.08]);
  paint('iron', 'm4_iron', '#5d626b', worn);
  paint('irondk', 'm4_iron_dark', '#3a3d45', worn);
  paint('edge', 'm4_edge', '#a9aeb6', worn);
  paint('wool', 'm1_wool', '#8b8980', weave);
  paint('wooldk', 'm1_wool_dark', '#55534e', weave);
  paint('bone', 'm0_bone', '#d8ccaa', weave);
  paint('bonedk', 'm0_bone_dark', '#9d9070', weave);
  paint('fur', 'm0_fur', '#5b4938', px => { for (let x = 0; x < 64; x += 2) for (let y = (x * 7) % 9 - 9; y < 64; y += 9) px(x, y, (x + y) % 4 ? 0.72 : 1.28, 1, 6); });
  paint('white', 'm1_white', '#d9d4c6', weave);
  paint('field', 'm1_field', '#8e2f2a', weave);
  paint('arms', 'm1_arms', '#e3d7a8', weave);
  paint('ember', 'm0_ember', '#ffb24a', weave);

  /// A pointed arch, springing at y = 0, `w` half wide and `h` tall: [u, v] from the left foot over the point to the right.
  const archPts = (w, h, n = 8) => {
    const side = Array.from({ length: n + 1 }, (_, i) => { const t = i / n; return [-w * Math.cos(t * Math.PI / 2) ** 0.75, h * Math.sin(t * Math.PI / 2)]; });
    return [...side, ...side.slice(0, -1).reverse().map(([u, v]) => [-u, v])];
  };
  /// An arch-headed plate: straight sides `drop` deep under the springing.
  const lancet = (w, h, drop) => [[-w, -drop], ...archPts(w, h, 5), [w, -drop]];
  const rivet = (x, y, z, s = 0.2) => box([x, y, z], [s, s, s], 'edge');
  const horn = (pts, r, mat) => tube(pts, pts.map((_, i) => r * (1 - i / (pts.length - 1)) + 0.05), mat, 7);
  /// A strip of prayer cloth, weighted with an iron tag.
  const prayer = (x, y, z, len, sway = 0.6) => {
    cloth([[[x - 0.45, y, z], [x + 0.45, y, z]], [[x - 0.45 + sway * 0.4, y - len * 0.55, z + 0.25], [x + 0.45 + sway * 0.4, y - len * 0.55, z + 0.25]], [[x - 0.45 + sway, y - len, z + 0.1], [x + 0.45 + sway, y - len - 0.5, z + 0.1]]], 'bone', [0, 0, 1], 0.12);
    box([x + sway, y - len - 0.9, z + 0.1], [0.3, 0.4, 0.15], 'irondk');
  };

  // ---------- legs ----------
  const leg = (s) => {
    const x = s * 2.3, knee = [s * 2.1, 7, 0], ankle = [x, 1.8, 0];
    limb([s * 1.8, 13.4, 0], knee, [[-0.05, 1.5], [0.3, 1.65], [1.02, 1.15]], 'irondk', 8, { capA: 'irondk', capB: 'irondk' });
    limb(knee, ankle, [[-0.02, 1.15], [0.28, 1.4], [0.75, 1.0], [1.05, 0.95]], 'iron', 8, { capA: 'iron', capB: 'iron' });
    // knee cop, seated on the joint
    loft([ring(6.2, 1.25, 1.25, 10, knee[0], 0.15), ring(7, 1.5, 1.65, 10, knee[0], 0.25), ring(7.8, 1.25, 1.25, 10, knee[0], 0.15)], 'iron', { capA: 'iron', capB: 'iron' });
    rivet(knee[0], 7, 1.9, 0.22);
    loft([[-1.2, 1.0, 2.0], [0, 1.2, 2.4], [1.3, 1.25, 1.8], [2.6, 1.0, 1.1], [3.3, 0.35, 0.7]].map(([d, w, h]) => [[x - w, 0, d], [x + w, 0, d], [x + w * 0.85, h * 0.75, d], [x, h, d], [x - w * 0.85, h * 0.75, d]]), (i) => i % 2 ? 'irondk' : 'iron', { capA: 'iron', capB: 'iron' });
  };

  // ---------- body ----------
  const body = () => {
    leg(-1); leg(1);
    loft([[11.8, 3.2, 2.35], [14.4, 2.9, 2.15], [17.4, 3.3, 2.6], [20.2, 3.95, 2.8], [21.8, 3.8, 2.35], [23, 2.0, 1.6]].map(([y, a, b]) => ring(y, a, b, 14)), 'mail', { capA: 'mail', capB: 'mail' });
    // a plain keeled breastplate and backplate
    loft([[14.8, 3.05, 2.3], [17.4, 3.45, 2.75], [20.2, 4.05, 2.95], [21.6, 3.85, 2.45]].map(([y, a, b]) => [...ring(y, a, b, 14)].map(([x, h, z]) => [x, h, z > 0 ? z + 0.45 * Math.max(0, 1 - Math.abs(x) / 2.5) : z])), 'iron', { capB: 'iron' });
    // the arch, cut shallow into the breast
    tube(archPts(1.7, 2.6).map(([u, v]) => [u, 17.6 + v, 2.75 + 0.45 * Math.max(0, 1 - Math.abs(u) / 2.5) - Math.abs(u) * 0.14]), Array(17).fill(0.13), 'irondk', 5);
    // a riveted patch over an old wound
    plate([[-0.9, -0.7], [0.8, -0.9], [1, 0.6], [-0.7, 0.85]], (u, v, t) => [-1.8 + u, 16 + v, 2.82 - u * 0.2 + t], 0.14, 'irondk', 'irondk');
    for (const [dx, dy] of [[-0.6, -0.45], [0.55, -0.6], [0.65, 0.35], [-0.45, 0.55]]) rivet(-1.8 + dx, 16 + dy, 3 - dx * 0.2, 0.15);
    // waist lames, one over the next, then the skirt of the grey coat hanging under them
    for (let i = 0; i < 3; i++) loft([ring(12 + i * 0.85, 3.65 - i * 0.2, 2.8 - i * 0.16, 14), ring(13.1 + i * 0.85, 3.4 - i * 0.2, 2.6 - i * 0.16, 14)], i % 2 ? 'irondk' : 'iron');
    const hem = [0, 0.9, 0.2, 1.3, 0.5, 1.0, 0, 1.4, 0.3, 0.8, 0.1, 1.2, 0.4, 0.9, 0.2, 1.1];
    loft([ring(12.6, 3.6, 2.75, 16), ring(9.8, 3.95, 3.05, 16), ring(7.2, 4.25, 3.3, 16).map(([x, y, z], j) => [x, y + hem[j], z])], (i, j) => j % 4 < 2 ? 'wool' : 'wooldk');
    loft([ring(14.2, 3.2, 2.45, 16), ring(15.1, 3.2, 2.45, 16)], 'leatherdk');
    box([0, 14.65, 2.55], [0.7, 0.6, 0.18], 'edge');
    // grave salt and a small lantern, both hung from the belt
    loft([ring(11.6, 0.4, 0.35, 8, -3.3, 1.9), ring(12.4, 0.9, 0.75, 8, -3.35, 1.95), ring(13.6, 0.6, 0.5, 8, -3.2, 1.85), ring(14.5, 0.25, 0.25, 8, -2.9, 1.6)], 'linen', { capA: 'linen', capB: 'leatherdk' });
    tube([[2.8, 14.6, 1.6], [3.5, 13.6, 2.2]], [0.18, 0.18], 'leatherdk', 5);
    loft([ring(11.2, 0.75, 0.75, 6, 3.6, 2.3), ring(13, 0.75, 0.75, 6, 3.6, 2.3)], 'ember');
    for (let k = 0; k < 6; k++) { const a = (k + 0.5) * Math.PI / 3, dx = 0.82 * Math.sin(a), dz = 0.82 * Math.cos(a); tube([[3.6 + dx, 11.1, 2.3 + dz], [3.6 + dx, 13.1, 2.3 + dz]], [0.14, 0.14], 'irondk', 4); }
    loft([ring(10.7, 0.4, 0.4, 6, 3.6, 2.3), ring(11.2, 1, 1, 6, 3.6, 2.3)], 'irondk', { capA: 'irondk', capB: 'irondk' });
    loft([ring(13, 1.05, 1.05, 6, 3.6, 2.3), ring(13.8, 0.25, 0.25, 6, 3.55, 2.25)], 'irondk', { capA: 'irondk', capB: 'irondk' });
  };

  // ---------- cloak and pelt, lying on the back ----------
  const cloak = () => {
    const rows = [[22.2, 3.2, -2.2], [18, 4.1, -3.2], [12, 4.6, -3.7], [6.5, 5, -4], [3, 5.2, -4.2]];
    cloth(rows.map(([y, w, z], i) => Array.from({ length: 9 }, (_, j) => { const k = j / 4 - 1; return [k * w, y - (i === 4 ? [1, 0, 1.4, 0.3, 0.9, 0, 1.5, 0.4, 0.8][j] : 0), z + k * k * 1.3]; })), (i, j) => j % 3 ? 'wool' : 'wooldk', [0, 0, -1], 0.25, 'wooldk');
    // a wolf's pelt over the shoulders
    loft([[22.9, 2.3, 1.85], [22.1, 4.1, 2.9], [20.6, 4.3, 3.45]].map(([y, a, b], i) => Array.from({ length: 13 }, (_, k) => { const t = Math.PI / 2 + k * Math.PI / 12; return [a * Math.sin(t), y - (i === 2 && k % 2 ? 0.8 : 0), b * Math.cos(t) - 0.3]; })), 'fur', { closed: false });
  };

  // ---------- a bascinet with a pointed visor, mail hanging to the shoulders ----------
  const helm = () => {
    const Y = 25.4;
    loft([ring(22.2, 3.3, 2.7, 14), ring(23.2, 2.6, 2.5, 14), ring(24.6, 2.4, 2.45, 14)], 'mail');
    loft([ring(Y - 1, 2.45, 2.55, 14), ring(Y + 1.6, 2.55, 2.65, 14), ring(Y + 3, 2.0, 2.2, 14), ring(Y + 4.2, 1.0, 1.2, 14, 0, -0.35), ring(Y + 5, 0.1, 0.15, 14, 0, -0.55)], 'iron', { capA: 'iron' });
    // the visor: two cheeks meeting in a blunt beak, a dark sight above
    const vis = (y, r, out) => Array.from({ length: 11 }, (_, k) => { const t = (-80 + k * 16) * Math.PI / 180; return [r * Math.sin(t), y, r * Math.cos(t) + out * Math.max(0, Math.cos(t)) ** 3]; });
    loft([vis(Y - 2, 2.6, 0.2), vis(Y - 0.7, 2.75, 1.1), vis(Y + 0.3, 2.8, 0.55)], 'iron', { closed: false });
    loft([vis(Y + 0.3, 2.68, 0.45), vis(Y + 0.85, 2.68, 0.4)], 'black', { closed: false });
    loft([vis(Y + 0.85, 2.82, 0.5), vis(Y + 1.5, 2.75, 0.25)], 'edge', { closed: false });
    for (const s of [-1, 1]) box([s * 2.75, Y + 0.6, 0.6], [0.18, 0.4, 0.4], 'edge');
    for (let i = 0; i < 3; i++) box([1.05 + i * 0.4, Y - 1.1, 3.05 - i * 0.35], [0.1, 0.35, 0.1], 'black', [0.8, 0, -0.6], [0, 1, 0], [0.6, 0, 0.8]);
    tube([[0, Y + 1.5, 2.95], [0, Y + 3, 2.2], [0, Y + 4.2, 0.85], [0, Y + 5, -0.45]], [0.16, 0.18, 0.15, 0.1], 'edge', 5);
    // a grey beard under the visor, on the mail
    loft([ring(Y - 1.9, 1.2, 0.45, 8, 0, 2.55), ring(Y - 3, 1.05, 0.5, 8, 0, 2.85), ring(Y - 4.4, 0.15, 0.15, 8, 0, 3.05)], 'wool', { capA: 'wool' });
  };

  // ---------- arms: both hands on the sword ----------
  const arm = (s) => {
    const sh = [s * 3.9, 21, 0], elbow = [s * 5.1, 16.8, 1], hand = [s * 0.95, 17.9, 4.3];
    limb(sh, elbow, [[-0.05, 1.35], [0.5, 1.25], [1.05, 1.05]], 'irondk', 8, { capA: 'irondk', capB: 'irondk' });
    limb(elbow, hand, [[-0.05, 1.05], [0.3, 1.25], [0.8, 0.95], [1, 0.85]], 'iron', 8, { capA: 'iron', capB: 'irondk' });
    // elbow cop, round the joint
    loft([ring(16, 0.9, 0.9, 10, elbow[0], 1), ring(16.8, 1.5, 1.5, 10, elbow[0], 1), ring(17.6, 0.9, 0.9, 10, elbow[0], 1)], 'iron', { capA: 'iron', capB: 'iron' });
    rivet(elbow[0] + s * 1.45, 16.8, 1, 0.25);
    box([s * 0.75, 17.9, 4.5], [0.7, 0.75, 0.85], 'irondk');
    // pauldron: three lames lying over the shoulder
    for (let i = 0; i < 3; i++) {
      const c = s * (3.75 + i * 0.4), top = 22.9 - i * 1.0, w = 2.0 - i * 0.12;
      const rows = [[0, 0.35], [-0.35, 0.75], [-1, 1], [-1.6, 1.02]].map(([dy, k]) => ring(top + dy, w * k, w * k * 1.05, 12, c, 0));
      loft(rows, i % 2 ? 'irondk' : 'iron', { capA: 'iron' });
      tube([...rows[3], rows[3][0]], Array(13).fill(0.14), s < 0 ? 'edge' : 'irondk', 4);
    }
  };
  /// His one trophy: a boar's two tusks, wired to the left shoulder plate.
  const trophy = () => {
    for (const z of [0.9, -0.9]) {
      horn([[4.6, 22.7, z], [5.7, 23.7, z * 1.15], [5.9, 25, z * 1.1]], 0.42, 'bone');
      tube([[4.2, 22.6, z], [5, 23.2, z]], [0.5, 0.45], 'leatherdk', 6);
    }
  };

  // ---------- a knight's two-hander, point on the ground ----------
  const sword = () => {
    const z = 4.6, on = (u, v, t = 0) => [u, v, z + t];
    plate([[0, 0], [0.75, 1.6], [0.9, 15], [-0.9, 15], [-0.75, 1.6]], (u, v, t) => on(u, v, t), 0.22, 'edge', 'iron');
    for (const s of [-1, 1]) plate([[-0.2, 3], [0.2, 3], [0.2, 14.6], [-0.2, 14.6]], (u, v, t) => on(u, v, s * 0.26 + t), 0.05, 'iron');
    tube([on(-3.8, 14.4), on(-2.4, 15.3), on(0, 15.4), on(2.4, 15.3), on(3.8, 14.4)], [0.25, 0.4, 0.5, 0.4, 0.25], 'irondk', 7);
    for (const s of [-1, 1]) horn([on(s * 0.8, 11.6), on(s * 2.1, 12.2), on(s * 2.4, 13.2)], 0.4, 'edge');
    limb(on(0, 15.2), on(0, 19.2), [[0, 0.42], [1, 0.4]], 'leatherdk', 8);
    loft([ring(19, 0.4, 0.4, 8, 0, z), ring(19.6, 0.85, 0.6, 8, 0, z), ring(20.3, 0.35, 0.3, 8, 0, z)], 'irondk', { capB: 'irondk' });
  };

  // ---------- prayer tags, riveted flat to the breast ----------
  const prayers = () => {
    for (const [x, len] of [[1.7, 3.6], [2.5, 2.8]]) {
      cloth([[[x - 0.32, 20.2, 3.25 - x * 0.12], [x + 0.32, 20.2, 3.18 - x * 0.12]], [[x - 0.32, 20.2 - len, 3.3 - x * 0.12], [x + 0.32, 19.9 - len, 3.23 - x * 0.12]]], 'bone', [0, 0, 1], 0.14);
      rivet(x, 20.2, 3.35 - x * 0.12, 0.3);
    }
  };

  // ---------- what only the Grand Slayer may wear ----------
  /// A white horsehair crest out of a socket on the point of the helm.
  const crest = () => {
    loft([ring(30, 0.5, 0.5, 8, 0, -0.55), ring(31.3, 0.65, 0.65, 8, 0, -0.6)], 'irondk', { capB: 'irondk' });
    tube([[0, 31, -0.6], [0, 33.6, -1.2], [0, 33.8, -3], [0, 31.4, -4.4], [0, 27.4, -5], [0, 23.8, -5.1]], [0.5, 1.25, 1.55, 1.3, 0.85, 0.1], 'white', 9);
  };
  /// The hunt's standard: the pole stands in a cup on his belt, is clamped to his backplate over the cloak and
  /// strapped over both shoulders. The cloth is the company's own banner (in game: its colours and arms).
  const standard = () => {
    const z = -4.4;
    // the cup it stands in, on a broad belt plate
    box([0, 13.6, -3.25], [1.6, 0.9, 0.55], 'irondk'); 
    loft([ring(12.4, 0.75, 0.75, 8, 0, z + 0.2), ring(14.4, 0.95, 0.95, 8, 0, z + 0.15)], 'irondk', { capA: 'irondk', capB: 'irondk' });
    box([0, 13.6, -3.8], [1.1, 0.6, 0.5], 'irondk');
    // a spine plate over the cloak, with a collar round the pole at two heights
    plate([[-1.7, 15], [1.7, 15], [1.2, 21.4], [-1.2, 21.4]], (u, v, t) => [u, v, -3.75 + (v - 15) * 0.07 + t], 0.3, 'iron', 'edge');
    for (const y of [16, 20.4]) {
      box([0, y, -3.95 + (y - 15) * 0.07], [1.15, 0.55, 0.65], 'irondk');
      for (const u of [-1.35, 1.35]) rivet(u, y, -4.05 + (y - 15) * 0.07, 0.35);
    }
    for (const u of [-1.5, 1.5]) tube([[u * 0.7, 21, -3.4], [u, 22.9, -2.6], [u * 1.2, 23.3, 0], [u * 1.3, 22.2, 2.3], [u * 1.2, 20.2, 3.15]], Array(5).fill(0.32), 'leatherdk', 6);
    limb([0, 12.6, z + 0.2], [0, 43, z], [[0, 0.55], [1, 0.45]], 'wood', 8, { capA: 'irondk' });
    limb([-6, 41.5, z], [6, 41.5, z], [[0, 0.32], [1, 0.32]], 'irondk', 6, { capA: 'edge', capB: 'edge' });
    for (const u of [-4.5, -1.5, 1.5, 4.5]) box([u, 41.5, z], [0.3, 0.45, 0.45], 'leatherdk');
    const xs = [-5.4, -3.6, -1.8, 0, 1.8, 3.6, 5.4], hem = [0, 1.8, 0.5, 3.6, 0.9, 2.4, 0.2];
    const back = z - 0.5;
    cloth([41.4, 36, 31].map((y, i) => xs.map((x, j) => [x, y - (i === 2 ? hem[j] : 0), back])), (i, j) => j === 0 || j === 5 ? 'arms' : 'field', [0, 0, 1], 0.2, 'field');
    // a stand-in device, shown on both faces
    for (const t of [0.08, -0.3]) plate([[-3.6, 33.4], [0, 39.4], [3.6, 33.4], [2, 33.4], [0, 36.8], [-2, 33.4]], (u, v, w) => [u, v, back + t + w], 0.05, 'arms');
    loft([ring(43.6, 1, 1, 6, 0, z), ring(45.8, 1, 1, 6, 0, z)], 'ember');
    for (let k = 0; k < 6; k++) { const a = (k + 0.5) * Math.PI / 3; tube([[1.1 * Math.sin(a), 43.4, z + 1.1 * Math.cos(a)], [1.1 * Math.sin(a), 46, z + 1.1 * Math.cos(a)]], [0.17, 0.17], 'irondk', 4); }
    loft([ring(42.8, 0.45, 0.45, 6, 0, z), ring(43.5, 1.35, 1.35, 6, 0, z)], 'irondk', { capA: 'irondk', capB: 'irondk' });
    loft([ring(45.9, 1.4, 1.4, 6, 0, z), ring(47.2, 0.5, 0.5, 6, 0, z), ring(48.4, 0.1, 0.1, 6, 0, z)], 'irondk', { capA: 'irondk' });
  };
  /// The bear he took: its head on his right shoulder, its hide down that side.
  const bear = () => {
    const x = -4.5;
    loft([[22.3, 1.9, 2.2], [23.4, 2.1, 2.3], [24.4, 1.5, 1.7], [24.9, 0.5, 0.6]].map(([y, a, b]) => ring(y, a, b, 10, x, 0.2)), 'fur', { capA: 'fur', capB: 'fur' });
    loft([ring(22.5, 1.2, 0.9, 8, x, 2.1), ring(23, 0.95, 0.8, 8, x, 3.3), ring(22.9, 0.55, 0.5, 8, x, 4.2)], 'fur', { capB: 'black' });
    for (const s of [-1, 1]) {
      horn([[x + s * 1.2, 24.3, 0], [x + s * 1.7, 25.6, -0.1]], 0.6, 'fur');
      box([x + s * 0.8, 23.7, 2.3], [0.22, 0.22, 0.2], 'black');
      horn([[x + s * 0.6, 22.5, 3.6], [x + s * 0.65, 21.4, 3.7]], 0.22, 'bone');
    }
    cloth([[[x - 1.6, 23, -1.4], [x + 1.8, 23, -1.6]], [[x - 2.6, 18.5, -1.8], [x + 0.8, 19, -3]], [[x - 2.4, 13.5, -1.6], [x + 0.6, 12, -3.6]]], 'fur', [-1, 0, -0.4], 0.4);
  };

  const man = () => { cloak(); body(); helm(); arm(-1); arm(1); trophy(); sword(); prayers(); crest(); standard(); bear(); };
  // ---------- the Saint Militant: vestments over plate, a lamp-staff and a censer ----------
  const robe = () => {
    leg(-1); leg(1);
    loft([[11.8, 3.2, 2.35], [14.4, 2.9, 2.15], [17.4, 3.3, 2.6], [20.2, 3.95, 2.8], [21.8, 3.8, 2.35], [23, 2.0, 1.6]].map(([y, a, b]) => ring(y, a, b, 14)), 'mail', { capA: 'mail', capB: 'mail' });
    loft([[14.8, 3.05, 2.3], [17.4, 3.45, 2.75], [20.2, 4.05, 2.95], [21.6, 3.85, 2.45]].map(([y, a, b]) => ring(y, a, b, 14)), 'iron', { capB: 'iron' });
    // the long grey habit, open in front over the greaves
    const hem = [0.4, 1.1, 0, 0.8, 0.2, 1.2, 0.3, 0.9, 0, 1, 0.5, 0.7];
    loft([[14.2, 3.2, 2.5], [10, 4.1, 3.2], [5.5, 4.8, 3.8], [1.8, 5.3, 4.2]].map(([y, a, b], i) => Array.from({ length: 13 }, (_, k) => { const t = (24 + k * 26) * Math.PI / 180; return [a * Math.sin(t), y + (i === 3 ? hem[k % 12] : 0), b * Math.cos(t)]; })), (i, j) => j % 3 ? 'wooldk' : 'wool', { closed: false });
    loft([ring(13.8, 3.35, 2.65, 16), ring(15.1, 3.3, 2.6, 16)], 'leatherdk');
    box([0, 14.45, 2.75], [0.8, 0.75, 0.2], 'edge');
    // the white stole: two bands from the neck to the shins, each marked with the arch
    for (const s of [-1, 1]) {
      cloth([[22.6, 1.25, 2.35], [20, 1.55, 3.15], [15, 1.5, 2.95], [10, 1.75, 3.55], [4.6, 2, 4.15]].map(([y, x, z]) => [[s * (x - 0.75), y, z + 0.1], [s * (x + 0.75), y, z]]), 'white', [0, 0, 1], 0.2);
      tube(archPts(0.5, 1).map(([u, v]) => [s * 2 + u, 5.6 + v, 4.25]), Array(17).fill(0.12), 'irondk', 4);
      box([s * 2, 4.5, 4.25], [0.8, 0.22, 0.15], 'irondk');
    }
    // grave salt, and the book of the dead on its chain
    loft([ring(11, 0.4, 0.35, 8, -3.6, 1.8), ring(11.8, 0.95, 0.8, 8, -3.7, 1.9), ring(13.1, 0.6, 0.5, 8, -3.5, 1.8), ring(14.2, 0.25, 0.25, 8, -3.1, 1.6)], 'linen', { capA: 'linen', capB: 'leatherdk' });
    tube([[2.9, 14.2, 1.8], [3.7, 13, 2.4], [3.8, 12, 2.6]], [0.17, 0.17, 0.17], 'edge', 5);
    box([3.9, 10.4, 2.7], [1.2, 1.6, 0.6], 'leatherdk'); box([3.9, 10.4, 2.72], [1.05, 1.45, 0.66], 'bone');
    box([3.9, 10.4, 2.75], [1.25, 0.25, 0.68], 'irondk');
  };
  /// The cope: a heavy dark cloak edged in white, clasped on the breast, with a tall pointed collar standing from it.
  const cope = () => {
    const rows = [[22.4, 3.9, -2.2], [18, 5, -3.3], [12, 5.8, -4], [6, 6.5, -4.6], [1.2, 7, -5.2]];
    cloth(rows.map(([y, w, z]) => Array.from({ length: 11 }, (_, j) => { const k = j / 5 - 1; return [k * w, y, z + k * k * 2.6]; })), (i, j) => j === 0 || j === 9 ? 'white' : j % 2 ? 'wooldk' : 'irondk', [0, 0, -1], 0.3, 'wooldk');
    for (const s of [-1, 1]) cloth([[[s * 3.9, 22.4, 0.4], [s * 3.2, 22, 2.6]], [[s * 5, 18, -0.7], [s * 4.3, 18.4, 2]]], 'white', [s, 0, 0.4], 0.25);
    tube([[-3.2, 21.4, 2.9], [0, 20.8, 3.5], [3.2, 21.4, 2.9]], [0.22, 0.22, 0.22], 'edge', 5);
    for (const s of [-1, 1]) loft([ring(20.9, 0.3, 0.3, 8, s * 3.1, 2.9), ring(21.6, 0.75, 0.75, 8, s * 3.1, 3), ring(22.3, 0.3, 0.3, 8, s * 3.1, 2.9)], 'edge', { capA: 'edge', capB: 'edge' });
    // the collar, standing behind his head
    const collar = archPts(5.4, 10.5);
    plate([[-5.4, -1.5], ...collar, [5.4, -1.5]], (u, v, t) => [u, 22 + v, -2.6 - Math.max(0, v) * 0.08 + t], 0.3, 'irondk', 'white');
    tube(collar.map(([u, v]) => [u * 0.86, 22 + v * 0.88, -2.2 - v * 0.07]), Array(17).fill(0.22), 'white', 5);
  };
  /// An iron mask under a grey hood, and over it the tall arched crown of his office.
  const mitre = () => {
    const Y = 25.4;
    loft([ring(22.2, 3.2, 2.6, 14), ring(23.4, 2.5, 2.45, 14)], 'wool');
    loft([arc(Y - 2.6, 2.6, 62, 298, 10), arc(Y, 2.8, 55, 305, 10), arc(Y + 2.2, 2.65, 55, 305, 10)], 'wooldk', { closed: false });
    loft([ring(Y + 2.2, 2.65, 2.65, 14), ring(Y + 3, 1.8, 1.9, 14)], 'wooldk', { capB: 'wooldk' });
    // the mask: smooth, with two arched eyes and no mouth
    const mask = (y, r) => Array.from({ length: 11 }, (_, k) => { const t = (-70 + k * 14) * Math.PI / 180; return [r * Math.sin(t), y, r * Math.cos(t) + 0.45 * Math.max(0, Math.cos(t)) ** 3]; });
    loft([mask(Y - 2.5, 1.5), mask(Y - 1.2, 2.45), mask(Y + 0.6, 2.6), mask(Y + 1.9, 2.5)], 'edge', { closed: false });
    for (const s of [-1, 1]) plate(lancet(0.42, 0.55, 0.25), (u, v, t) => [s * 0.95 + u, Y + 0.25 + v, 2.93 - Math.abs(s * 0.95 + u) * 0.12 + t], 0.1, 'black', 'black');
    tube([[0, Y + 1.8, 3.05], [0, Y - 0.6, 3.1], [0, Y - 2.4, 2]], [0.14, 0.18, 0.1], 'irondk', 5);
    // the crown: two pointed plates, front and back, on an iron band
    loft([ring(Y + 1.8, 2.85, 2.9, 14), ring(Y + 3, 2.8, 2.85, 14)], 'irondk');
    for (const [z, lean] of [[2.55, -0.16], [-2.4, 0.16]]) {
      const pts = archPts(2.75, 6.4);
      plate(pts, (u, v, t) => [u, Y + 2.8 + v, z + v * lean + t], 0.25, 'white', 'edge');
      tube(pts.map(([u, v]) => [u, Y + 2.8 + v, z + v * lean + (z > 0 ? 0.3 : -0.3)]), Array(17).fill(0.2), 'irondk', 5);
      box([0, Y + 5.4, z + 2.6 * lean + (z > 0 ? 0.34 : -0.34)], [0.28, 2.3, 0.12], 'irondk');
    }
  };
  /// Arm from shoulder to fist, the wide sleeve of the habit over it.
  const robed = (s, elbow, hand) => {
    limb([s * 3.9, 21, 0], elbow, [[-0.05, 1.45], [0.5, 1.35], [1.05, 1.25]], 'wool', 8, { capA: 'wool' });
    limb(elbow, hand, [[-0.1, 1.35], [0.55, 1.9]], 'wool', 8, { capA: 'wool', capB: 'wooldk' });
    limb(elbow, hand, [[0.3, 0.9], [1, 0.75]], 'iron', 8, { capB: 'irondk' });
    box(hand, [0.85, 0.9, 0.9], 'irondk');
    for (let i = 0; i < 2; i++) {
      const rows = [[0, 0.35], [-0.35, 0.75], [-1, 1], [-1.6, 1.02]].map(([dy, k]) => ring(22.9 - i + dy, (2 - i * 0.1) * k, (2 - i * 0.1) * k, 12, s * (3.75 + i * 0.4), 0));
      loft(rows, i ? 'irondk' : 'iron', { capA: 'iron' });
    }
  };
  const staff = () => {
    const x = -7.6, z = 3.6;
    limb([x, 0, z], [x, 37, z], [[0, 0.42], [1, 0.42]], 'wood', 8, { capA: 'irondk' });
    loft([ring(0, 0.6, 0.6, 8, x, z), ring(1.8, 0.65, 0.65, 8, x, z)], 'irondk', { capA: 'irondk' });
    loft([ring(36, 0.75, 0.75, 8, x, z), ring(37.6, 0.75, 0.75, 8, x, z)], 'irondk', { capA: 'irondk', capB: 'irondk' });
    const head = [[-3.4, -0.4], ...archPts(3.4, 8), [3.4, -0.4]].map(([u, v]) => [x + u, 37.4 + v, z]);
    tube(head, head.map(() => 0.42), 'irondk', 6);
    tube([[x - 4.6, 37.2, z], [x + 4.6, 37.2, z]], [0.38, 0.38], 'irondk', 6);
    horn([[x, 45.4, z], [x, 48.4, z]], 0.55, 'edge');
    // the lamp, hung from the point of the arch
    tube([[x, 45.2, z], [x, 43.2, z]], [0.16, 0.16], 'edge', 4);
    loft([ring(39.8, 1.05, 1.05, 6, x, z), ring(42.2, 1.05, 1.05, 6, x, z)], 'ember');
    for (let k = 0; k < 6; k++) { const a = (k + 0.5) * Math.PI / 3, dx = 1.15 * Math.sin(a), dz = 1.15 * Math.cos(a); tube([[x + dx, 39.6, z + dz], [x + dx, 42.4, z + dz]], [0.17, 0.17], 'irondk', 4); }
    loft([ring(39, 0.4, 0.4, 6, x, z), ring(39.8, 1.4, 1.4, 6, x, z)], 'irondk', { capA: 'irondk', capB: 'irondk' });
    loft([ring(42.3, 1.45, 1.45, 6, x, z), ring(43.4, 0.3, 0.3, 6, x, z)], 'irondk', { capA: 'irondk', capB: 'irondk' });
    for (const [u, len] of [[-4.2, 8], [-2.8, 6], [2.8, 6.5], [4.2, 8.5]]) { prayer(x + u, 37.2, z + 0.1, len, u < 0 ? -0.5 : 0.5); box([x + u, 37.2, z], [0.55, 0.5, 0.5], 'leatherdk'); }
  };
  /// A censer on three chains from his fist.
  const censer = () => {
    const x = 7, z = 3.8;
    for (const [dx, dz] of [[-1.2, 0.3], [1.2, 0.3], [0, -1.2]]) tube([[x, 14.8, z], [x + dx, 9.6, z + dz]], [0.13, 0.13], 'edge', 4);
    loft([[6.4, 0.5], [7, 1.3], [8.2, 1.65], [8.8, 1.55]].map(([y, r]) => ring(y, r, r, 10, x, z)), 'irondk', { capA: 'irondk' });
    loft([ring(8.8, 1.3, 1.3, 10, x, z), ring(9.4, 1.3, 1.3, 10, x, z)], 'ember');
    loft([[9.4, 1.6], [10.4, 1.2], [11.2, 0.45], [11.8, 0.15]].map(([y, r]) => ring(y, r, r, 10, x, z)), 'irondk', { capA: 'irondk', capB: 'irondk' });
    tube([[x, 11.6, z], [x, 14.8, z]], [0.12, 0.12], 'edge', 4);
  };
  const saint = () => { cope(); robe(); mitre(); robed(-1, [-6.2, 17.2, 1], [-7.6, 19, 3.6]); robed(1, [5.8, 16.8, 1], [7, 15.4, 3.8]); staff(); censer(); };

  // gen_tarn_common.js takes the pieces and builds nothing
  if (who === 'kit') return { lib, archPts, lancet, rivet, horn, prayer, leg, body, cloak, helm, trophy, sword, prayers, crest, standard, bear, robe, cope, mitre, staff, censer };

  const turned = (m, x, a, k) => {
    const c = Math.cos(a), n = Math.sin(a);
    for (const key in m.vertices) { const [vx, vy, vz] = m.vertices[key]; m.vertices[key] = [x + k * (vx * c - vz * n), k * vy - 7, k * (vx * n + vz * c)]; }
    return m;
  };
  Undo.initEdit({ elements: [], outliner: true, textures: [] });
  const made = [['', -18, -0.3], ['_side', 0, -1.35], ['_back', 18, Math.PI - 0.5]].map(([view, x, a]) => turned(part(who + view, [0, 0, 0], who === 'saint' ? saint : man), x, a, 1.1));
  Undo.finishEdit('Tarn ' + who + ' study', { elements: made, outliner: true, textures: Texture.all });
  Canvas.updateAll();
  return made.map(m => Object.keys(m.faces).length);
}
