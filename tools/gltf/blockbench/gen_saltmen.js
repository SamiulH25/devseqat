// The Saltmen studies, not in the game: Naryn's coast raiders, a lookout on foot and three riders. Run through
// Blockbench MCP in a "free" project, eval(fs.readFileSync(repo + '/tools/gltf/blockbench/gen_saltmen.js', 'utf8'))(repo).
// Sealskin, salt-white linen, rope, shell and bone; harpoons with their lines coiled and weighted nets. Light: no barding,
// little iron. Every piece touches another. 16 units = 1 m, +Y up, +Z forward, his right is -X.
(repo, turn = -0.4, given = null) => {
  const fs = requireNativeModule('fs');
  const T = eval(fs.readFileSync(repo + '/tools/gltf/blockbench/gen_tarn_common.js', 'utf8'))(repo, 'kit', given);
  const { lib, archPts, rivet, horn } = T.K;
  const { paint, speckle, part, loft, ring, arc, limb, tube, box, plate, cloth } = lib;
  const weave = px => speckle(px, 420, [0.82, 0.92, 1.08]);
  paint('field', 'm1_field', '#1f7a74', weave);
  paint('arms', 'm1_arms', '#e9e2cc', weave);
  paint('salt', 'm0_salt', '#d6d0bd', weave);
  paint('seal', 'm0_seal', '#575c60', px => { speckle(px, 500, [0.7, 0.85, 1.2]); for (let i = 0; i < 40; i++) px((i * 29) % 62, (i * 43) % 62, i % 2 ? 0.55 : 1.45, 2, 2); });
  paint('sealdk', 'm0_seal_dark', '#34383d', weave);
  paint('rope', 'm0_rope', '#b59c6a', px => { for (let x = 0; x < 64; x += 3) px(x, 0, 0.75, 1, 64); });
  paint('dun', 'm0_dun', '#b39a74', weave);
  paint('grey', 'm0_grey', '#8f918c', px => speckle(px, 260, [0.8, 1.2]));
  paint('dark', 'm0_horse_dark', '#3b322c', weave);

  const sway = (n, f) => Array.from({ length: n }, (_, i) => f(i / (n - 1), i));

  // ---------- small things from the shore ----------
  /// A scallop shell, ribbed, facing +Z.
  const shell = (x, y, z, r = 0.75) => {
    plate(sway(7, t => [-r * Math.cos(t * Math.PI), r * Math.sin(t * Math.PI)]).concat([[r * 0.3, -r * 0.45], [-r * 0.3, -r * 0.45]]), (u, v, t) => [x + u, y + v, z + t], 0.14, 'bone', 'bonedk');
    for (const k of [-0.6, 0, 0.6]) tube([[x, y - r * 0.3, z + 0.18], [x + k * r, y + r * 0.75, z + 0.18]], [0.08, 0.08], 'bonedk', 4);
  };
  const tooth = (p, q, r = 0.24) => horn([p, q], r, 'bone');
  /// A glass net float in its knotting.
  const float = (x, y, z, r = 0.75) => { loft([ring(y - r, r * 0.3, r * 0.3, 8, x, z), ring(y - r * 0.4, r, r, 8, x, z), ring(y + r * 0.4, r, r, 8, x, z), ring(y + r, r * 0.3, r * 0.3, 8, x, z)], 'field', { capA: 'field', capB: 'field' }); loft([ring(y - 0.1, r * 1.08, r * 1.08, 8, x, z), ring(y + 0.1, r * 1.08, r * 1.08, 8, x, z)], 'rope'); };
  /// A coil of line, lying in the plane facing `axis` x.
  const coil = (x, y, z, r = 1.5) => { for (const [k, d] of [[1, 0], [0.82, 0.3], [0.94, 0.55]]) tube(sway(13, t => [x + d * Math.sign(x), y + r * k * Math.cos(t * 2 * Math.PI), z + r * k * Math.sin(t * 2 * Math.PI)]), Array(13).fill(0.22), 'rope', 5); tube([[x, y + r + 0.4, z], [x, y + r - 0.5, z]], [0.35, 0.35], 'leatherdk', 5); };
  /// A weighted net hung over a surface: at(u, v) with u, v from 0 to 1.
  const net = (at, nu, nv) => {
    for (let i = 0; i <= nu; i++) tube(sway(5, t => at(i / nu, t)), Array(5).fill(0.11), 'rope', 4);
    for (let j = 1; j <= nv; j++) tube(sway(5, t => at(t, j / nv)), Array(5).fill(0.11), 'rope', 4);
    for (let i = 0; i <= nu; i += 2) { const p = at(i / nu, 1); box([p[0], p[1] - 0.35, p[2]], [0.3, 0.42, 0.3], 'irondk'); }
  };

  // ---------- the man ----------
  const boot = (x, y, z) => loft([[-1.15, 0.95, 2], [0, 1.15, 2.3], [1.3, 1.2, 1.7], [2.7, 0.85, 1]].map(([d, w, h]) => [[x - w, y, z + d], [x + w, y, z + d], [x + w * 0.85, y + h * 0.75, z + d], [x, y + h, z + d], [x - w * 0.85, y + h * 0.75, z + d]]), 'seal', { capA: 'seal', capB: 'seal' });
  const standing = () => {
    for (const s of [-1, 1]) {
      const knee = [s * 2.15, 7, 0], ankle = [s * 2.3, 1.8, 0];
      limb([s * 1.8, 13.4, 0], knee, [[-0.05, 1.5], [0.45, 1.8], [1.02, 1.1]], 'salt', 8, { capA: 'salt', capB: 'salt' });
      limb(knee, ankle, [[-0.02, 1.1], [0.3, 1.2], [1.05, 0.9]], 'linen', 8, { capA: 'salt', capB: 'leather' });
      for (const y of [3.2, 4.6, 6]) loft([ring(y, 1.25, 1.25, 8, s * 2.22), ring(y + 0.45, 1.27, 1.27, 8, s * 2.22)], 'rope');
      boot(s * 2.3, 0, 0);
    }
  };
  /// A wrapped coat crossed over the breast, a broad sash in the company's colour with its ends hanging.
  const coatOn = (mat, low) => {
    T.trunk(mat);
    const hem = [0, 0.8, 0.2, 1, 0.4, 0.8, 0, 1.1, 0.3, 0.7, 0.1, 0.9, 0.4, 0.8, 0.2, 1];
    loft([ring(14.4, 3.3, 2.55, 16), ring(low, 4.2, 3.3, 16).map(([x, y, z], j) => [x, y + hem[j], z])], mat);
    tube([[-2.7, 22, 2], [0, 18.6, 3.05], [2.9, 15, 2.6]], [0.3, 0.3, 0.3], 'field', 5);
    tube([[2.7, 22, 2], [1.1, 20.4, 2.75]], [0.3, 0.3], 'field', 5);
    loft([ring(13.3, 3.45, 2.75, 16), ring(14.4, 3.5, 2.8, 16), ring(15.5, 3.3, 2.65, 16)], 'field');
    for (const [x, l] of [[1.2, 7.4], [2.3, 8.8]]) cloth([[[x - 0.55, 13.6, 2.95], [x + 0.55, 13.6, 2.8]], [[x - 0.5, 10.6, 3.55], [x + 0.6, 10.6, 3.4]], [[x - 0.3, l, 3.7], [x + 0.8, l - 0.5, 3.55]]], 'field', [0, 0, 1], 0.2, 'field');
    box([1.6, 14.4, 2.95], [0.8, 0.75, 0.4], 'field');
  };
  /// Sealskin over the shoulders; `long` > 0 lets it hang down the back.
  const cape = (long) => {
    loft([[23.3, 2.4, 2.1], [22, 4.7, 3.2], [20.4, 4.7, 3.4]].map(([y, a, b], i) => Array.from({ length: 17 }, (_, k) => { const t = k * Math.PI / 8; return [a * Math.sin(t), y - (i === 2 && k % 2 ? 0.9 : 0), b * Math.cos(t) - 0.3]; })), 'seal', { closed: false });
    if (long) cloth([[22, 3.6, -3], [17, 4.6, -4], [12, 5.2, -4.6], [long, 5.6, -5]].map(([y, w, z], i) => Array.from({ length: 9 }, (_, j) => { const k = j / 4 - 1; return [k * w, y - (i === 3 ? [1.5, 0, 2, 0.4, 2.4, 0.4, 2, 0, 1.5][j] : 0), z + k * k * 1.6]; })), (i, j) => 'seal', [0, 0, -1], 0.3, 'sealdk');
    for (const s of [-1, 1]) tooth([s * 1.6, 21.6, 2.95], [s * 0.3, 20.6, 3.15], 0.35);
  };
  const toothCord = () => { tube([[-2.6, 21.6, 2.5], [-1.4, 19.8, 3.25], [0, 19.3, 3.4], [1.4, 19.8, 3.25], [2.6, 21.6, 2.5]], Array(5).fill(0.14), 'leatherdk', 4); for (const x of [-1.5, -0.75, 0.75, 1.5]) tooth([x, 19.7, 3.5], [x * 1.08, 18.4, 3.6]); shell(0, 18.4, 3.55); };
  const gutKnife = () => { limb([-3.6, 14.4, 1.2], [-4.6, 9.6, 0.4], [[0, 0.55], [1, 0.22]], 'leatherdk', 6, { capB: 'edge' }); limb([-3.45, 15.6, 1.35], [-3.6, 14.4, 1.2], [[0, 0.28], [1, 0.3]], 'bone', 6, { capA: 'edge' }); };
  /// A boiled-hide breast laced over the coat, shells sewn in rows.
  const hideBreast = (rank) => {
    loft([[15.6, 3.1, 2.4], [17.6, 3.45, 2.75], [20.2, 4.0, 2.9], [21.3, 3.8, 2.5]].map(([y, a, b]) => ring(y, a, b, 14)), 'leatherdk', { capB: 'leatherdk' });
    for (const y of rank > 2 ? [16.6, 18.3, 20] : [17.4, 19.4]) for (let k = -2; k <= 2; k++) { const t = k * 0.34; shell((3.4 + (y - 16.6) * 0.17) * Math.sin(t), y, (2.75 + (y - 16.6) * 0.06) * Math.cos(t) + 0.15, 0.6); }
    if (rank > 2) for (const s of [-1, 1]) for (let i = 0; i < 3; i++) {
      // overlapping plates of bone on the shoulders
      const c = s * (4 + i * 0.45), top = 23 - i * 0.95, w = 1.95 - i * 0.12;
      const rows = [[0, 0.35], [-0.35, 0.75], [-1, 1], [-1.55, 1.02]].map(([dy, k]) => ring(top + dy, w * k, w * k * 1.05, 12, c, 0));
      loft(rows, i % 2 ? 'bonedk' : 'bone', { capA: 'bone' });
      tube([...rows[3], rows[3][0]], Array(13).fill(0.13), 'irondk', 4);
      if (!i) for (const z of [-0.9, 0.9]) tooth([s * 4.4, 23, z], [s * 6.2, 24.6, z * 1.5], 0.45);
    }
  };
  const arm = (s, elbow, hand, rank) => {
    const sh = [s * 3.8, 21, 0];
    limb(sh, elbow, [[-0.05, 1.3], [0.5, 1.4], [1.05, 1.05]], rank ? 'salt' : 'linen', 8, { capA: 'salt', capB: 'salt' });
    limb(elbow, hand, [[-0.05, 1.05], [0.3, 1.1], [1, 0.75]], 'linen', 8, { capA: 'salt', capB: 'salt' });
    limb(elbow, hand, [[0.35, 1.18], [0.9, 0.95]], 'seal', 8, { capA: 'sealdk', capB: 'sealdk' });
    for (const t of [0.45, 0.65, 0.82]) limb(elbow, hand, [[t, 1.24 - t * 0.25], [t + 0.06, 1.22 - t * 0.25]], 'rope', 8, { capA: 'rope', capB: 'rope' });
    limb(sh, elbow, [[0.55, 1.45], [0.68, 1.35]], 'field', 8, { capA: 'field', capB: 'field' });
    box(hand, [0.85, 0.9, 0.9], 'leather');
  };

  // ---------- heads: every one its own helmet ----------
  const scarf = (mat) => loft([arc(22.4, 2.5, -180, 180, 14), arc(23.9, 2.2, -180, 180, 14), arc(25.15, 2.3, -180, 180, 14)], mat, { closed: false });
  const spread = () => loft([ring(21.6, 3.1, 2.5, 14), ring(23, 2.3, 2.25, 14)], 'field');
  /// I: a felt cone with flaps, a salt cloth wound round it.
  const watchCap = () => {
    T.face('leather', 1.2);
    loft([ring(26.5, 2.35, 2.4, 14), ring(28.6, 1.7, 1.8, 14), ring(30.6, 0.6, 0.6, 14, 0, -0.5), ring(31.4, 0.1, 0.1, 14, 0, -1.2)], 'seal', { capA: 'seal', capB: 'seal' });
    loft([ring(26.4, 2.55, 2.6, 14), ring(27.1, 2.75, 2.8, 14), ring(27.8, 2.4, 2.45, 14)], 'salt');
    for (const s of [-1, 1]) cloth([[[s * 2.45, 26.6, -0.9], [s * 2.45, 26.6, 1]], [[s * 2.8, 23.4, -0.6], [s * 2.7, 23.4, 1]]], 'seal', [s, 0, 0], 0.3);
    shell(0, 27.3, 2.85, 0.65); spread();
  };
  /// II: a sealskin cap with the animal's own face on the brow, a scarf across the mouth.
  const sealCap = () => {
    T.face(null); scarf('field'); spread();
    loft([ring(26.3, 2.5, 2.55, 14), ring(27.8, 2.45, 2.55, 14), ring(29, 1.7, 1.9, 14), ring(29.6, 0.3, 0.3, 14)], 'seal', { capA: 'seal', capB: 'seal' });
    loft([ring(27.6, 1.15, 0.9, 10, 0, 2.2), ring(28.1, 0.95, 0.75, 10, 0, 3.0), ring(28, 0.45, 0.4, 10, 0, 3.6)], 'seal', { capA: 'seal', capB: 'sealdk' });
    for (const s of [-1, 1]) { box([s * 0.75, 28.9, 2.35], [0.28, 0.28, 0.25], 'black'); for (const dy of [0, 0.3]) tube([[s * 0.5, 27.8 - dy, 3.4], [s * 2.3, 27.4 - dy * 2, 3.5]], [0.07, 0.07], 'bone', 4); }
    cloth([[[-2.4, 27, -1.6], [0, 27, -2.6], [2.4, 27, -1.6]], [[-3, 23, -2.4], [0, 22, -3.6], [3, 23, -2.4]]], 'seal', [0, 0, -1], 0.3, 'sealdk');
  };
  /// III: an iron skull ribbed with whalebone, a veil to the eyes, a tail of dyed horsehair from the point.
  const ribHelm = () => {
    T.face(null); scarf('salt'); spread();
    loft([ring(26.4, 2.4, 2.45, 14), ring(28.2, 2.15, 2.25, 14), ring(29.6, 1.1, 1.25, 14), ring(30.6, 0.2, 0.25, 14)], 'irondk', { capA: 'irondk', capB: 'irondk' });
    loft([ring(26.3, 2.55, 2.6, 14), ring(27, 2.5, 2.55, 14)], 'bonedk');
    for (let k = 0; k < 6; k++) { const a = k * Math.PI / 3; tube([[2.6 * Math.sin(a), 26.8, 2.65 * Math.cos(a)], [2.3 * Math.sin(a), 28.5, 2.4 * Math.cos(a)], [0, 30.7, 0]], [0.34, 0.28, 0.16], 'bone', 5); }
    // two sweeping whalebone blades from the temples
    for (const s of [-1, 1]) horn([[s * 2.5, 26.9, 0.3], [s * 3.9, 28.4, -0.2], [s * 4.3, 30.6, -1.2], [s * 3.6, 32.4, -2.6]], 0.75, 'bone');
    loft([ring(30.4, 0.45, 0.45, 8), ring(31.2, 0.4, 0.4, 8)], 'bonedk', { capA: 'bonedk', capB: 'bonedk' });
    tube([[0, 31, 0], [0, 32.6, -1.2], [0, 31.6, -3.2], [0, 28.4, -4.4], [0, 25, -4.6]], [0.35, 0.85, 1.05, 0.75, 0.1], 'field', 7);
  };
  /// IV: the great shark's jaws round the face, its fin standing over the crown, and a long mane behind.
  const sharkHelm = () => {
    T.face(null); scarf('sealdk'); spread();
    loft([ring(26.4, 2.55, 2.6, 14), ring(28.4, 2.4, 2.5, 14), ring(29.8, 1.4, 1.6, 14), ring(30.4, 0.3, 0.3, 14)], 'seal', { capA: 'seal', capB: 'seal' });
    // the upper jaw over the brow and the lower under the chin, hinged at the temples
    const upper = sway(9, t => [-2.65 * Math.cos(t * Math.PI), 26.4 + 1.9 * Math.sin(t * Math.PI), 0.9 + 2.1 * Math.sin(t * Math.PI)]);
    const lower = sway(9, t => [-2.65 * Math.cos(t * Math.PI), 26.4 - 3.9 * Math.sin(t * Math.PI), 0.9 + 1.9 * Math.sin(t * Math.PI)]);
    for (const [jaw, dir] of [[upper, -1], [lower, 1]]) {
      tube(jaw, Array(9).fill(0.55), 'bonedk', 6);
      for (let i = 1; i < 8; i++) { const [x, y, z] = jaw[i]; tooth([x, y, z + 0.25], [x * 0.88, y + dir * 0.95, z + 0.3], 0.32); }
    }
    for (const s of [-1, 1]) { box([s * 2.45, 28, 0.9], [0.4, 0.4, 0.4], 'black'); rivet(s * 2.8, 26.4, 0.9, 0.75); }
    plate([[2.2, 29.3], [0.6, 32], [-1.6, 34.6], [-3.4, 35.2], [-2.6, 33], [-2.8, 30.4], [-2.2, 29], [0, 30]], (u, v, t) => [t, v, u], 0.35, 'seal', 'bonedk');
    for (const x of [-1.6, 0, 1.6]) tube([[x, 28.6, -2], [x * 1.6, 27, -4.4], [x * 2, 22.6, -5], [x * 2.2, 18, -4.8]], [0.45, 0.85, 0.75, 0.1], x ? 'arms' : 'field', 6);
  };

  // ---------- weapons ----------
  /// A barbed harpoon at (x, z) from `low` to `top`; its line runs from the neck to the coil at the hip or saddle.
  const harpoon = (x, z, low, top, barbs, to) => {
    limb([x, low, z], [x, top, z], [[0, 0.3], [1, 0.3]], 'wood', 8, { capA: 'irondk' });
    loft([ring(top - 0.6, 0.45, 0.45, 8, x, z), ring(top + 0.8, 0.35, 0.35, 8, x, z)], 'irondk', { capA: 'irondk', capB: 'irondk' });
    limb([x, top + 0.6, z], [x, top + 3.6, z], [[0, 0.22], [1, 0.22]], 'edge', 6);
    plate([[-0.3, 0], [-1, 0.2], [0, 3.2], [1, 0.2], [0.3, 0]], (u, v, t) => [x + u, top + 3 + v, z + t], 0.18, 'edge', 'iron');
    for (let i = 0; i < barbs; i++) { const y = top + 3.2 - i * 1.2; for (const s of [-1, 1]) horn([[x, y + 0.4, z], [x + s * (1.3 - i * 0.2), y - 0.8, z]], 0.25, 'iron'); }
    loft([ring(top - 1.8, 0.45, 0.45, 8, x, z), ring(top - 1.1, 0.45, 0.45, 8, x, z)], 'rope', { capA: 'rope', capB: 'rope' });
    if (to) tube([[x, top - 1.4, z + 0.3], [(x + to[0]) / 2 - 1, (top + to[1]) / 2 - 3, (z + to[2]) / 2 + 0.6], to], [0.18, 0.18, 0.18], 'rope', 5);
    cloth([[[x, top - 2, z + 0.3], [x - 0.3, top - 3.2, z + 0.3]], [[x - 4, top - 2.6, z - 0.4], [x - 3.6, top - 3.2, z - 0.4]]], 'field', [0, 0, 1], 0.15, 'field');
  };
  const trident = (x, z) => {
    limb([x, 0, z], [x, 27, z], [[0, 0.32], [1, 0.32]], 'wood', 8, { capA: 'irondk' });
    tube([[x - 1.7, 29.6, z], [x - 1.4, 27.6, z], [x, 27, z], [x + 1.4, 27.6, z], [x + 1.7, 29.6, z]], Array(5).fill(0.26), 'irondk', 6);
    for (const u of [-1.7, 0, 1.7]) horn([[x + u, u ? 29.4 : 27, z], [x + u, u ? 32 : 33, z]], 0.32, 'edge');
    float(x + 0.9, 24.4, z, 0.8); tube([[x, 26, z], [x + 0.9, 25.2, z]], [0.1, 0.1], 'rope', 4);
  };
  /// A round hide shield on his left arm: the company's colour with a pale wave across it.
  const targe = (x, y, z, r) => {
    const face = (rr, out) => sway(17, t => [rr * Math.cos(t * 2 * Math.PI), rr * Math.sin(t * 2 * Math.PI)]).slice(0, 16).map(([u, v]) => [u, v]);
    plate(face(r), (u, v, t) => [x + t, y + v, z + u], 0.35, 'field', 'leatherdk');
    tube(sway(17, t => [x + 0.4, y + r * Math.sin(t * 2 * Math.PI), z + r * Math.cos(t * 2 * Math.PI)]), Array(17).fill(0.3), 'rope', 5);
    tube(sway(13, t => [x + 0.55, y + Math.sin(t * Math.PI * 3) * r * 0.22, z + (t - 0.5) * r * 1.6]), Array(13).fill(0.22), 'arms', 4);
    loft([ring(y - 0.9, 0.3, 0.3, 8, x + 0.7, z), ring(y, 0.9, 0.9, 8, x + 0.7, z), ring(y + 0.9, 0.3, 0.3, 8, x + 0.7, z)], 'bonedk', { capA: 'bonedk', capB: 'bonedk' });
  };

  // ---------- the horse: a bare coast pony, roped and netted ----------
  const UP = 4.6;
  const pony = (coatM) => {
    loft([[-9, 1.5, 1.8, 13], [-7, 3.4, 3.8, 12.8], [-2, 3.3, 3.6, 12.2], [4, 3.6, 4.1, 12.6], [7.6, 2.3, 2.9, 13.4]].map(([z, a, b, y]) => Array.from({ length: 10 }, (_, k) => [a * Math.sin(k * Math.PI / 5), y + b * Math.cos(k * Math.PI / 5), z])), coatM, { capA: coatM, capB: coatM });
    tube([[0, 14, 6], [0, 18.6, 9.6], [0, 22.4, 11]], [2.6, 1.7, 1.25], coatM, 8);
    tube([[0, 22.6, 10.6], [0, 21.4, 13], [0, 18.8, 15]], [1.55, 1.25, 0.8], coatM, 8, { capB: 'dark' });
    for (const s of [-1, 1]) { horn([[s * 0.8, 23.6, 10.4], [s * 1.1, 25.4, 10]], 0.5, coatM); box([s * 1.45, 22, 11.6], [0.15, 0.3, 0.35], 'black'); }
    tube([[0, 24, 10.2], [0, 22, 8.2], [0, 18, 5.8]], [0.5, 1, 0.6], 'dark', 5);
    tube([[0, 14.6, -8.6], [0, 12, -11], [0, 5, -11.4]], [1, 1.4, 0.4], 'dark', 6);
    for (const s of [-1, 1]) for (const [z, knee] of [[5.4, 0.8], [-7, -0.8]]) {
      limb([s * 2.2, 11, z], [s * 2.1, 5.8, z + knee], [[0, 1.55], [1, 0.8]], coatM, 8);
      limb([s * 2.1, 5.8, z + knee], [s * 2.1, 1.2, z], [[0, 0.75], [1, 0.7]], 'dark', 8);
      loft([ring(0, 1.15, 1.3, 8, s * 2.1, z + 0.2), ring(1.4, 0.8, 0.85, 8, s * 2.1, z)], 'sealdk', { capA: 'sealdk' });
    }
  };
  /// What is hung on the pony. Without `own`, only what rides on its body (the game's head and neck move on their own).
  const tack = (rank, own = true) => {
    // sealskin for a saddle, a cloth in the company's colour under it
    for (const x of [-1, 1]) {
      cloth([[[x * 3.55, 15, -5.4], [x * 3.85, 15, 0], [x * 3.65, 15, 2]], [[x * 3.75, 9.6, -5.8], [x * 4.05, 9, -2], [x * 3.85, 9.6, 2.2]]], 'field', [x, 0, 0], 0.2, 'field');
      tube([[x * 3.95, 10.1, -5.6], [x * 4.25, 9.5, -2], [x * 4.05, 10.1, 2]], [0.22, 0.22, 0.22], 'arms', 4);
      // tassels and rope reins
      for (const z of [-5.6, -2, 2]) tube([[x * 4.05, 9.6, z], [x * 4.15, 7.8, z]], [0.3, 0.18], 'arms', 5);
      if (own) tube([[x * 1.1, 19.6, 14.4], [x * 3, 18, 9], [x * 1.6, 17.8, 3.6]], [0.18, 0.18, 0.18], 'rope', 4);
      tube([[x * 3.55, 13.4, 4], [x * 2.6, 13, 8.2], [0, 12.4, 9.4]], [0.3, 0.3, 0.3], 'rope', 4);
    }
    loft([[-5, 3.55], [1.6, 3.7]].map(([z, a]) => Array.from({ length: 9 }, (_, k) => { const t = (k - 4) * Math.PI / 6.4; return [a * Math.sin(t), 12.4 + (a + 0.45) * Math.cos(t), z]; })), 'seal', { closed: false });
    box([0, 16.9, -1.6], [1.9, 0.5, 2.4], 'leather');
    shell(0, 13.6, 9.9, 0.8);
    // the harpoon line coiled at the saddle
    coil(-4.3, 14, 2.6, 1.5);
    if (rank > 1) {
      // the net over the quarters, floats along its edge
      net((u, v) => { const t = (u - 0.5) * 2.5; const r = 3.75 + v * 0.5; return [r * Math.sin(t), 12.8 + (r + 0.35) * Math.cos(t) - v * 1.2, -4.8 - v * 3.6]; }, 6, 4);
      for (const s of [-1, 1]) float(s * 3.9, 11.6, -7.6, 0.9);
    }
    if (rank > 2) {
      if (own) {
      // a bone face-plate with its own teeth, floats and shells on the breast strap
      plate([[-0.7, 1.8], [0.7, 1.8], [1, 0], [0.4, -2.6], [-0.4, -2.6], [-1, 0]], (u, v, t) => [u, 21.6 + v * 0.75, 12.55 - v * 0.62 + t], 0.3, 'bone', 'bonedk');
      for (const s of [-1, 1]) horn([[s * 0.9, 22.8, 11.8], [s * 2.4, 24.4, 10.8], [s * 2.8, 26.4, 9.4]], 0.5, 'bone');
      }
      for (const s of [-1, 1]) { shell(s * 1.7, 13.2, 9.3, 0.75); tube([[s * 2.2, 13, 8.8], [s * 2.3, 11, 9]], [0.22, 0.14], 'field', 5); }
      for (const s of [-1, 1]) for (const z of [-4, 0]) tooth([s * 4.15, 9.3, z], [s * 4.3, 7.4, z], 0.4);
    }
  };
  const horse = (coatM, rank) => { pony(coatM); tack(rank); };
  const riding = () => {
    for (const s of [-1, 1]) {
      limb([s * 1.8, 13.2, 0], [s * 4.4, 11, 3.6], [[0, 1.5], [0.5, 1.7], [1, 1.1]], 'salt', 8, { capA: 'salt', capB: 'salt' });
      limb([s * 4.4, 11, 3.6], [s * 4.7, 5.4, 2.4], [[0, 1.1], [0.4, 1.2], [1, 0.9]], 'seal', 8, { capA: 'sealdk', capB: 'sealdk' });
      for (const t of [0.35, 0.65]) limb([s * 4.4, 11, 3.6], [s * 4.7, 5.4, 2.4], [[t, 1.3 - t * 0.2], [t + 0.07, 1.28 - t * 0.2]], 'rope', 8, { capA: 'rope', capB: 'rope' });
      box([s * 4.7, 4.8, 3], [0.9, 0.7, 1.6], 'sealdk');
    }
  };
  /// The standard of a raiding crew: an oar lashed up his back, a torn sail in the company's colours from its yard.
  const oarStandard = () => {
    const z = -5.3;
    box([0, 18.5, -3.4], [1.3, 2.2, 0.6], 'leatherdk'); for (const y of [17, 20]) box([0, y, -4.5], [0.65, 0.35, 0.9], 'rope');
    limb([0, 12, z], [0, 44, z], [[0, 0.42], [1, 0.4]], 'wood', 8, { capA: 'irondk' });
    plate([[-0.4, 0], [0.4, 0], [1.3, 2], [1.3, 5.6], [0, 7], [-1.3, 5.6], [-1.3, 2]], (u, v, t) => [u, 43.6 + v, z + t], 0.22, 'wood', 'leatherdk');
    limb([-0.6, 42, z], [-9, 42, z], [[0, 0.3], [1, 0.25]], 'wood', 6, { capB: 'bone' });
    limb([-0.8, 42, z], [0.8, 42, z], [[0, 0.45], [1, 0.45]], 'rope', 6);
    const rows = [[42, 0], [38, 0.7], [34, 0.3], [30, 0.9]].map(([y, w], i) => Array.from({ length: 9 }, (_, j) => [-0.6 - j * 1.02, y - (i === 3 ? [0, 1.6, 3.2, 0.6, 2.4, 0, 3.6, 1.2, 4][j] : 0), z - w * (j % 2 ? 1 : 0.3)]));
    cloth(rows, (i, j) => i === 1 ? 'arms' : 'field', [0, 0, -1], 0.22, 'field');
    tube([[-9, 42, z], [-4, 30, z - 0.4], [0, 26, z]], [0.14, 0.14, 0.14], 'rope', 4);
    for (const x of [-8.6, -6.8]) { tube([[x, 42, z], [x, 39.6, z]], [0.1, 0.1], 'rope', 4); tooth([x, 39.8, z], [x, 37.6, z], 0.45); }
  };

  // gen_folk_kit.js takes every piece and builds no study
  if (turn === 'kit') return { T, standing, coatOn, cape, toothCord, gutKnife, hideBreast, arm, coil, net, float, watchCap, sealCap, ribHelm, sharkHelm, harpoon, trident, targe, oarStandard, tack };

  // ---------- the men ----------
  const men = [
    { body: () => {
      standing(); coatOn('linen', 9.6); gutKnife(); coil(4.2, 11.8, 0.4, 1.4); net((u, v) => [-4 + u * 8, 22.4 - v * 7 - Math.sin(u * Math.PI) * v, -3 - v * 0.7], 5, 4); float(-3.4, 14.6, -4, 0.9);
      arm(-1, [-5.4, 16.8, 0.6], [-6.2, 16.6, 3.4], 0); arm(1, [5.2, 16.6, 0.3], [5.4, 13.2, 1.8], 0); trident(-6.2, 3.4); watchCap();
    } },
    { coat: 'dun', body: () => {
      riding(); coatOn('salt', 11.6); cape(0); toothCord(); gutKnife();
      arm(-1, [-5.6, 17.2, 0.8], [-6.4, 17.6, 3.4], 1); arm(1, [5.4, 16.8, 0.8], [4.6, 15, 3.6], 1); harpoon(-6.4, 3.4, 7, 30, 1, [-4.4, 11, 3]); targe(5.8, 16.4, 2.6, 3.1); sealCap();
    } },
    { coat: 'grey', body: () => {
      riding(); coatOn('seal', 11.6); hideBreast(2); cape(13); gutKnife();
      // the casting net gathered in his left fist, hanging by his knee
      arm(-1, [-5.6, 17.2, 0.8], [-6.4, 17.6, 3.4], 2); arm(1, [6, 17.4, 1.4], [7.4, 17, 4.2], 2);
      net((u, v) => [7.4 + (u - 0.5) * v * 4.2, 16.6 - v * 9, 4.2 + Math.sin(u * Math.PI * 2) * v * 0.9], 5, 4);
      harpoon(-6.4, 3.4, 6, 32, 2, [-4.4, 11, 3]); ribHelm();
    } },
    { coat: 'dark', body: () => {
      riding(); coatOn('sealdk', 11.6); hideBreast(3); cape(10); gutKnife(); oarStandard();
      arm(-1, [-6.8, 17.2, 0.8], [-8.6, 17.8, 3.4], 3); arm(1, [5.4, 16.8, 0.8], [4.6, 15, 3.6], 3); harpoon(-8.6, 3.4, 5, 34, 3, [-4.4, 11, 3]); targe(5.8, 16.4, 2.6, 3.7); sharkHelm();
    } },
  ];
  const gap = 26, c = Math.cos(turn), n = Math.sin(turn);
  const each = (m, fn) => { for (const k in m.vertices) m.vertices[k] = fn(...m.vertices[k]); return m; };
  Undo.initEdit({ elements: [], outliner: true, textures: [] });
  const made = men.flatMap(({ body, coat }, i) => {
    const x = (i - (men.length - 1) / 2) * gap - 4, out = [part('salt' + (i + 1), [0, 0, 0], body)];
    if (coat) { each(out[0], (vx, vy, vz) => [vx, vy + UP, vz - 1]); out.push(part('salt' + (i + 1) + '_horse', [0, 0, 0], () => horse(coat, i))); }
    return out.map(m => each(m, (vx, vy, vz) => [x + vx * c - vz * n, vy - 4, vx * n + vz * c]));
  });
  Undo.finishEdit('Saltmen studies', { elements: made, outliner: true, textures: Texture.all });
  Canvas.updateAll();
  return made.map(m => Object.keys(m.faces).length);
}
