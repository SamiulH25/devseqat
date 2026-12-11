// The Oriflamme Knight (docs/pre-demo/TROOP_DESIGN.md), the man without his horse: three of every part, any mix of them.
// Run in Blockbench through its MCP server (risky_eval) with a "free" project open:
//   eval(requireNativeModule('fs').readFileSync('<repo>/tools/gltf/blockbench/gen_brevon_oriflamme.js','utf8'))('<repo>')
// Saves production/brevon_oriflamme.bbmodel (the three sets side by side, a mesh a part, named <slot>_<a|b|c>) and renders
// the line-up, mixed knights and every part into .shots/brevon_blockbench/oriflamme/.
// 16 units = 1 m, +Y up, +Z forward, his right hand at -X.
async (repo, sink = null, shared = null) => {
  const fs = requireNativeModule('fs');
  const dir = repo + '/tools/gltf/blockbench/';
  const lib = shared ?? eval(fs.readFileSync(dir + 'bb_brevon_lib.js', 'utf8'))(sink);
  const { into, sub, add, mul, dot, cross, len, norm, mean, mix, part, face, loft, ring, arc, around, limb, tube, box, plate, cloth } = lib;
  if (!sink && !shared) await new Promise(done => setTimeout(done, 800)); // the textures load on their own time

  // ---------- the pose ----------
  const R = { shoulder: [-3.8, 21.3, 0], elbow: [-5.8, 17.2, -0.3], wrist: [-6.3, 15.7, 2.5], hip: [-1.8, 13.2, 0], knee: [-2.45, 7.1, -0.2], ankle: [-3.0, 1.7, -1.1], side: -1 };
  const L = { shoulder: [3.8, 21.3, 0], elbow: [5.4, 17.2, 0.2], wrist: [4.1, 16.3, 3.3], hip: [1.8, 13.2, 0], knee: [2.35, 7.2, 0.7], ankle: [2.8, 1.7, 1.0], side: 1 };
  const HY = 25.4; // the middle of his head

  const bellShape = (to, w, h, mat, half = 0.12) => {
    plate([[-w, -h * 0.5], [w, -h * 0.5], [w * 0.66, -h * 0.2], [w * 0.52, h * 0.22], [w * 0.24, h * 0.42], [-w * 0.24, h * 0.42], [-w * 0.52, h * 0.22], [-w * 0.66, -h * 0.2]], to, half, mat);
    box(to(0, -h * 0.66, 0), [w * 0.22, h * 0.09, half], mat);
    box(to(0, h * 0.52, 0), [w * 0.22, h * 0.07, half], mat);
  };

  // ================= helms =================
  const slit = (y, r, a = 70) => loft([arc(y, r, -a, a, 6), arc(y + 0.42, r, -a, a, 6)], 'black', { closed: false });
  const helms = {
    // great helm with a tall red comb
    a: () => {
      loft([[-2.75, 2.85], [-2.2, 2.50], [-0.2, 2.55], [1.5, 2.55], [2.6, 2.10], [3.15, 1.05]].map(([y, r]) => ring(HY + y, r, r)), 'gold', { capB: 'gold' });
      loft([ring(HY - 2.8, 2.92, 2.92), ring(HY - 2.45, 2.74, 2.74)], 'golddk');
      loft([ring(HY + 0.62, 2.70, 2.70), ring(HY + 1.05, 2.70, 2.70)], 'steel');
      slit(HY + 0.05, 2.63);
      box([0, HY - 0.95, 2.55], [0.24, 1.55, 0.16], 'steel');
      for (const x of [-1.35, -0.8, 0.8, 1.35]) for (const y of [-0.9, -1.5]) box([x, HY + y, x * x > 1 ? 2.12 : 2.40], [0.13, 0.13, 0.2], 'black');
      box([0, HY + 3.25, -0.3], [0.55, 0.28, 2.1], 'golddk');
      const side = (z, y, t) => [t, HY + y, z];
      plate([[1.7, 3.3], [2.9, 4.9], [1.9, 6.5], [-0.1, 7.3], [-2.4, 6.7], [-3.8, 4.9], [-3.9, 2.3], [-2.6, 3.4], [-1.9, 3.4]], side, 0.5, 'red', 'reddk');
    },
    // beaked armet with falling plumes
    b: () => {
      loft([[-2.7, 1.85], [-1.7, 2.40], [0.4, 2.58], [1.8, 2.25], [2.8, 1.40], [3.2, 0.45]].map(([y, r]) => ring(HY + y, r, r)), 'gold', { capB: 'gold' });
      loft([ring(HY - 2.75, 2.05, 2.05), ring(HY - 2.3, 2.25, 2.25)], 'golddk');
      const cut = (z, w, lo, hi) => [[-w, HY + lo + 0.4, z], [-w * 0.8, HY + hi, z], [w * 0.8, HY + hi, z], [w, HY + lo + 0.4, z], [0, HY + lo, z]];
      loft([cut(1.7, 2.15, -2.0, 0.75), cut(2.9, 1.55, -1.65, 0.45), cut(4.35, 0.16, -0.8, -0.35)], 'steel', { capB: 'steel' });
      slit(HY + 0.72, 2.64, 55);
      for (const s of [-1, 1]) {
        box([s * 2.5, HY - 0.2, 0.7], [0.24, 0.5, 0.5], 'golddk');
        for (let i = 0; i < 3; i++) box([s * (1.55 - i * 0.38), HY - 0.75, 2.75 + i * 0.4], [0.09, 0.42, 0.09], 'black');
      }
      tube([[0, HY + 2.7, 0.2], [0, HY + 4.2, 0.1]], [0.42, 0.34], 'golddk');
      const plume = (x, k, mat) => tube([[x * 0.3, HY + 3.9, 0], [x, HY + 3.9 + 2.2 * k, -0.9], [x * 1.4, HY + 3.9 + 2.5 * k, -3.0 * k], [x * 1.7, HY + 3.9 + 1.0 * k, -4.9 * k], [x * 1.8, HY + 3.9 - 1.7 * k, -5.5 * k]],
        [0.25, 0.95 * k, 1.05 * k, 0.75 * k, 0.08], mat, 6, { capA: mat });
      plume(0, 1.1, 'red'); plume(-1.1, 0.78, 'white'); plume(1.1, 0.78, 'white');
    },
    // winged bell helm with a crown
    c: () => {
      loft([[-0.2, 3.35], [0.35, 2.85], [1.2, 2.58], [2.3, 2.30], [3.2, 1.55], [3.6, 0.55]].map(([y, r]) => ring(HY + y, r, r)), 'gold', { capB: 'gold' });
      loft([ring(HY - 2.5, 2.15, 2.3), ring(HY - 0.9, 2.50, 2.58), ring(HY - 0.35, 2.45, 2.50)], 'gold', { capA: 'golddk' });
      loft([ring(HY - 0.62, 2.60, 2.68), ring(HY - 0.22, 2.58, 2.66)], 'black');
      box([0, HY - 1.25, 2.58], [0.2, 1.15, 0.14], 'steel');
      for (const x of [-1.1, 1.1]) for (const y of [-1.25, -1.75]) box([x, HY + y, 2.2], [0.13, 0.13, 0.2], 'black');
      loft([ring(HY + 1.15, 2.78, 2.78), ring(HY + 1.75, 2.66, 2.66)], 'white');
      for (let k = 0; k < 8; k++) {
        const a = k * Math.PI / 4, c = [Math.sin(a), 0, Math.cos(a)], t = [Math.cos(a), 0, -Math.sin(a)];
        const at = (u, v, d) => add(mul(c, 2.62 - (v - 1.7) * 0.2 + d), add(mul(t, u), [0, HY + v, 0]));
        plate([[-0.5, 1.7], [0.5, 1.7], [0, 3.0]], at, 0.12, 'golddk');
      }
      bellShape((u, v, t) => [u, HY + 4.6 + v, t], 0.95, 1.5, 'gold', 0.55);
      for (const s of [-1, 1]) {
        const wing = (z, y, t) => [s * (2.75 + Math.max(0, y) * 0.28) + t, HY + y, z];
        plate([[0.9, 0.5], [0.5, 3.6], [-1.2, 6.4], [-3.6, 8.2], [-3.1, 6.0], [-4.9, 5.9], [-3.3, 4.2], [-4.7, 3.5], [-2.6, 2.4], [-3.4, 1.2], [-0.8, 0.1]], wing, 0.2, 'white', 'golddk');
        tube([wing(0.9, 0.5, s * 0.25), wing(0.5, 3.6, s * 0.25), wing(-1.2, 6.4, s * 0.25), wing(-3.6, 8.2, s * 0.15)], [0.36, 0.32, 0.26, 0.1], 'gold', 5);
      }
    },
  };

  // ================= torsos (breast, collar, belt and what hangs from it) =================
  const BREAST = [[14.3, 2.75, 1.95], [16.0, 2.80, 2.10], [17.5, 3.15, 2.35], [19.4, 3.55, 2.50], [21.0, 3.50, 2.15], [22.3, 2.30, 1.55]];
  const gorget = () => {
    const was = into('collar');
    loft([ring(21.5, 3.45, 2.45), ring(22.4, 2.85, 2.40), ring(23.2, 2.30, 2.25)], 'steel');
    loft([ring(21.35, 3.55, 2.52), ring(21.65, 3.48, 2.48)], 'gold');
    into(was);
  };
  const fauld = (i, y0, y1, rx, rz) => {
    loft([ring(y0, rx, rz), ring(y1, rx + 0.28, rz + 0.22)], 'steel');
    loft([ring(y1, rx + 0.34, rz + 0.27), ring(y1 - 0.24, rx + 0.34, rz + 0.27)], 'gold');
  };
  const belt = (mat, trim) => {
    const was = into('belt');
    loft([ring(14.05, 3.05, 2.22), ring(14.2, 3.18, 2.36), ring(15.0, 3.18, 2.36), ring(15.15, 3.05, 2.22)], mat);
    box([0, 14.6, 2.42], [0.68, 0.62, 0.16], trim);
    into(was);
  };
  const torsos = {
    // breastplate under a narrow blue tabard edged in gold
    a: () => {
      loft(BREAST.map(([y, x, z]) => ring(y, x, z)), 'steel', { capB: 'steel' });
      gorget();
      fauld(0, 14.3, 13.15, 2.85, 2.05); fauld(1, 13.2, 12.1, 3.05, 2.2); fauld(2, 12.15, 11.1, 3.25, 2.38);
      belt('gold', 'steel');
      const W = [-1, -0.76, 0, 0.76, 1];
      for (const s of [1, -1]) {
        const rows = [[21.4, 1.45, 2.40], [19.4, 1.75, 2.72], [17.5, 1.75, 2.70], [15.0, 1.80, 2.85], [11.6, 2.10, 3.12], [8.9, 2.30, 3.30], [8.45, 2.33, 3.33]];
        cloth(rows.map(([y, w, z]) => W.map(u => [u * w, y, s * (z - u * u * 0.2)])), (i, j) => (i === 5 || j === 0 || j === 3) ? 'gold' : 'blue', [0, 0, s], 0.12, 'navy');
      }
      if (!sink) bellShape((u, v, t) => [u, 18.2 + v, 2.82 + t], 0.9, 1.7, 'white'); // the game lays the real arms
    },
    // bare gilded-edge plate with tassets, a sash and a blue cloak
    b: () => {
      loft(BREAST.map(([y, x, z]) => ring(y, x, z)), i => 'steel', { capB: 'steel' });
      gorget();
      tube([[0, 14.6, 2.2], [0, 17.5, 2.55], [0, 19.5, 2.70], [0, 21.2, 2.35]], [0.14, 0.2, 0.22, 0.14], 'gold', 5);
      bellShape((u, v, t) => [u, 19.0 + v, 2.75 + t], 1.25, 2.2, 'gold', 0.18);
      fauld(0, 14.3, 13.1, 2.85, 2.05); fauld(1, 13.15, 12.2, 3.05, 2.2);
      belt('leather', 'gold');
      for (const s of [-1, 1]) {
        const at = (u, v, t) => [s * 1.85 + u, v, 2.75 - (u * s) * (u * s) * 0.12 + (12.4 - v) * 0.16 + t];
        plate([[-1.35, 12.6], [1.35, 12.6], [1.45, 10.2], [0, 9.1], [-1.45, 10.2]], at, 0.16, 'steel', 'gold');
        box(at(0, 11.0, 0.22), [0.24, 0.24, 0.1], 'gold');
      }
      const sash = (dy, g) => ring(0, 3.25 + g, 2.5 + g).map(p => [p[0], 17.7 + p[0] * 0.62 + dy, p[2]]);
      loft([sash(-0.65, 0), sash(0.65, 0)], 'blue');
      const rows = [[22.2, 2.7, -2.15], [20.0, 3.9, -3.0], [15.0, 4.5, -3.5], [10.0, 5.2, -4.4], [5.4, 5.8, -5.1], [4.9, 5.9, -5.2]];
      cloth(rows.map(([y, w, z], i) => [-1, -0.6, -0.2, 0.2, 0.6, 1].map((u, j) => [u * w, y, z + u * u * 1.0 + (j % 2) * 0.35 * Math.min(1, i / 2)])), i => i === 4 ? 'gold' : 'blue', [0, 0, -1], 0.14, 'navy');
      for (const s of [-1, 1]) box([s * 2.45, 22.1, -1.7], [0.45, 0.45, 0.35], 'gold');
    },
    // long surcoat halved blue and white, dagged at the hem
    c: () => {
      const halved = (i, j) => j <= 4 ? 'white' : 'blue';
      loft(BREAST.map(([y, x, z]) => ring(y, x + 0.05, z + 0.05)), halved, { capB: 'mail' });
      gorget();
      const skirt = [[14.4, 3.0, 2.2], [11.8, 3.65, 2.8], [8.2, 4.25, 3.35]];
      loft(skirt.map(([y, x, z]) => ring(y, x, z)), halved);
      loft([ring(8.55, 4.28, 3.38), ring(8.15, 4.35, 3.45)], 'gold');
      const hem = ring(8.15, 4.35, 3.45);
      hem.forEach((p, j) => {
        const q = hem[(j + 1) % 12], m = mix(p, q, 0.5), tip = [m[0] * 1.04, 6.7, m[2] * 1.04];
        face([p, q, tip], halved(0, j), [0, 7.5, 0]);
        face([p, q, tip].map(v => [v[0] * 0.97, v[1], v[2] * 0.97]), 'navy', [m[0] * 2, 7.5, m[2] * 2]);
      });
      belt('leather', 'gold');
      for (const p of ring(14.6, 3.25, 2.45).filter((_, k) => k % 2 === 0)) box(p, [0.26, 0.3, 0.26], 'gold');
      if (!sink) bellShape((u, v, t) => [-1.4 + u, 18.4 + v, 2.62 + t], 0.75, 1.5, 'gold');
    },
  };

  // ================= arms =================
  /// The sides an ornament on the outside of a limb goes: both in the game, where one part serves both limbs.
  const outer = J => sink ? [-1, 1] : [J.side];
  const gauntlet = (J, cuff, hand) => {
    into('farm');
    const d = norm(sub(J.wrist, J.elbow));
    limb(J.elbow, J.wrist, [[0.60, 1.35], [0.70, 1.28], [1.0, 0.76]], cuff, 8, { capA: 'leatherdk' });
    const h = add(J.wrist, mul(d, 0.72));
    const x = norm(cross([0, 1, 0], d)), y = norm(cross(d, x));
    box(h, [0.74, 0.82, 0.86], hand, x, y, d);
    box(add(h, mul(d, 0.64)), [0.80, 0.40, 0.34], 'gold', x, y, d);
    box(add(h, add(mul(x, -J.side * 0.8), mul(y, 0.34))), [0.27, 0.34, 0.62], hand, x, y, d);
  };
  const arms = {
    // three lames to the shoulder, a gold couter
    a: J => {
      limb(J.shoulder, J.elbow, [[0.1, 1.15], [0.55, 1.12], [1.02, 0.94]], 'steel');
      into('pad');
      limb(J.shoulder, J.elbow, [[-0.30, 0.3], [-0.20, 1.30], [-0.02, 1.80], [0.14, 1.90]], 'steel', 10, { capA: 'steel' });
      [[0.10, 0.17, 1.98], [0.24, 0.31, 1.78], [0.38, 0.45, 1.60]].forEach(([t0, t1, r]) => {
        limb(J.shoulder, J.elbow, [[t0, r - 0.12], [t1, r]], 'steel', 10);
        limb(J.shoulder, J.elbow, [[t1, r + 0.07], [t1 + 0.055, r + 0.07]], 'gold', 10);
      });
      into('uarm');
      limb(J.shoulder, J.elbow, [[0.86, 0.95], [0.95, 1.38], [1.08, 1.30], [1.16, 0.9]], 'gold');
      for (const s of outer(J)) box(add(J.elbow, [s * 1.35, 0, 0]), [0.16, 0.85, 0.85], 'gold');
      into('farm');
      limb(J.elbow, J.wrist, [[0.05, 1.02], [0.3, 1.10], [0.66, 0.84]], 'steel', 8, { capA: 'steel' });
      gauntlet(J, 'steel', 'steel');
      limb(J.elbow, J.wrist, [[0.58, 1.43], [0.66, 1.40]], 'gold');
    },
    // great bell pauldrons
    b: J => {
      limb(J.shoulder, J.elbow, [[0.2, 1.12], [0.6, 1.08], [1.02, 0.92]], 'mail');
      into('pad');
      limb(J.shoulder, J.elbow, [[-0.42, 0.45], [-0.32, 1.35], [-0.10, 1.80], [0.24, 2.00], [0.44, 2.35], [0.54, 2.72]], 'gold', 10, { capA: 'gold' });
      limb(J.shoulder, J.elbow, [[0.53, 2.80], [0.61, 2.80]], 'steel', 10);
      limb(J.shoulder, J.elbow, [[0.50, 1.9], [0.54, 2.65]], 'navy', 10);
      box(add(J.shoulder, [J.side * 0.5, 1.95, 0]), [0.28, 0.35, 0.28], 'golddk');
      into('uarm');
      limb(J.shoulder, J.elbow, [[0.88, 0.95], [0.98, 1.25], [1.1, 1.18], [1.16, 0.85]], 'steel');
      into('farm');
      limb(J.elbow, J.wrist, [[0.05, 1.0], [0.3, 1.16], [0.66, 0.86]], 'steel', 8, { capA: 'steel' });
      for (const t of [0.22, 0.46]) limb(J.elbow, J.wrist, [[t, 1.24 - t * 0.4], [t + 0.07, 1.22 - t * 0.4]], 'gold');
      gauntlet(J, 'gold', 'steel');
    },
    // domed shoulders with a high neck guard, puffed blue sleeves, winged elbows
    c: J => {
      limb(J.shoulder, J.elbow, [[0.12, 1.15], [0.38, 1.70], [0.66, 1.55], [0.84, 1.00]], (i, j) => j % 2 ? 'blue' : 'white', 10);
      into('pad');
      limb(J.shoulder, J.elbow, [[-0.30, 0.3], [-0.20, 1.40], [0.00, 1.90], [0.20, 1.80]], 'gold', 10, { capA: 'gold' });
      limb(J.shoulder, J.elbow, [[0.18, 1.90], [0.27, 1.90]], 'steel', 10);
      const guard = (z, y, t) => [J.side * (3.5 + (y - 22) * 0.16) + t, y, z];
      plate([[-1.9, 21.8], [-1.5, 24.1], [0, 25.0], [1.5, 24.1], [1.9, 21.8]], guard, 0.18, 'steel', 'gold');
      into('uarm');
      limb(J.shoulder, J.elbow, [[0.84, 1.0], [0.97, 1.28], [1.1, 1.2], [1.16, 0.88]], 'steel');
      for (const s of outer(J)) {
        const fin = (y, z, t) => add(J.elbow, [s * 1.35 + t + s * Math.abs(y) * 0.1, y, z]);
        plate([[0, 0.9], [1.9, -0.2], [0.5, -0.3], [1.1, -1.7], [-0.4, -0.8], [-1.0, 0.1]], fin, 0.13, 'steel', 'gold');
      }
      into('farm');
      limb(J.elbow, J.wrist, [[0.05, 1.0], [0.3, 1.10], [0.66, 0.82]], 'steel', 8, { capA: 'steel' });
      gauntlet(J, 'gold', 'leather');
    },
  };

  // ================= legs =================
  /// A shoe lofted heel to toe: [forward, half width, height] stations about the ankle.
  const foot = (J, stations, mat) => {
    const [x, , z] = J.ankle;
    const cut = ([dz, w, h]) => [[x - w, 0.3, z + dz], [x + w, 0.3, z + dz], [x + w * 0.92, h * 0.7, z + dz], [x + w * 0.5, h, z + dz], [x - w * 0.5, h, z + dz], [x - w * 0.92, h * 0.7, z + dz]];
    loft(stations.map(cut), mat, { capA: mat, capB: mat });
    const sole = ([dz, w]) => [[x - w - 0.08, 0, z + dz], [x + w + 0.08, 0, z + dz], [x + w + 0.08, 0.32, z + dz], [x - w - 0.08, 0.32, z + dz]];
    loft(stations.map(sole), 'leatherdk', { capA: 'leatherdk', capB: 'leatherdk' });
  };
  const spur = J => {
    const heel = add(J.ankle, [0, -0.5, -1.3]);
    tube([heel, add(heel, [0, 0.1, -1.2])], [0.18, 0.14], 'gold', 5);
    box(add(heel, [0, 0.1, -1.45]), [0.1, 0.45, 0.45], 'gold', [1, 0, 0], norm([0, 1, 1]), norm([0, -1, 1]));
  };
  const knee = (J, mat, r) => limb(add(J.knee, [0, 0, 0.1]), add(J.knee, [0, 0, 1.75]), [[0, r], [0.55, r * 0.86], [0.85, r * 0.5], [1, 0.12]], mat, 8, { capB: mat });
  const legs = {
    // plain plate, pointed shoes
    a: J => {
      limb(J.hip, J.knee, [[-0.05, 1.45], [0.20, 1.68], [0.68, 1.36], [1.0, 1.14]], 'steel', 8, { capA: 'steel' });
      limb(J.hip, J.knee, [[0.74, 1.40], [0.80, 1.36]], 'gold');
      knee(J, 'gold', 1.28);
      into('shin');
      limb(J.knee, J.ankle, [[0.0, 1.10], [0.26, 1.28], [0.70, 0.94], [1.14, 0.82]], 'steel', 8, { capA: 'steel' });
      limb(J.knee, J.ankle, [[1.04, 0.98], [1.12, 0.96]], 'gold');
      foot(J, [[-1.1, 0.70, 1.45], [-0.5, 1.00, 2.05], [0.5, 1.05, 1.65], [1.8, 0.80, 1.05], [3.5, 0.10, 0.55]], 'steel');
      spur(J);
    },
    // fluted plate, fan knees, broad toes
    b: J => {
      const flute = (i, j) => j % 2 ? 'steeldk' : 'steel';
      limb(J.hip, J.knee, [[-0.05, 1.50], [0.20, 1.78], [0.65, 1.45], [1.0, 1.15]], flute, 12, { capA: 'steel' });
      knee(J, 'steel', 1.35);
      limb(J.knee, J.ankle, [[-0.08, 1.30], [0.06, 1.34]], 'gold');
      for (const s of outer(J)) {
        const fan = (z, y, t) => add(J.knee, [s * 1.5 + t, y, z]);
        plate([[0.9, 0.2], [0.3, 1.6], [-0.4, 0.9], [-1.5, 1.4], [-1.3, 0.1], [-1.9, -0.8], [-0.4, -0.9], [0.2, -1.5]], fan, 0.14, 'gold', 'golddk');
      }
      into('shin');
      limb(J.knee, J.ankle, [[0.10, 1.16], [0.30, 1.36], [0.72, 0.98], [1.14, 0.88]], flute, 12);
      foot(J, [[-1.15, 0.75, 1.50], [-0.5, 1.05, 2.15], [0.6, 1.20, 1.70], [1.8, 1.50, 1.20], [2.5, 1.35, 0.80]], 'steel');
      const [x, , z] = J.ankle;
      box([x, 0.75, z + 2.5], [1.4, 0.2, 0.14], 'gold');
      spur(J);
    },
    // mail thighs, gilded knees, tall riding boots flared like a bell
    c: J => {
      limb(J.hip, J.knee, [[-0.05, 1.45], [0.20, 1.65], [0.70, 1.32], [1.04, 1.10]], 'mail', 8, { capA: 'mail' });
      limb(J.hip, J.knee, [[0.45, 1.56], [0.55, 1.52]], 'leather');
      limb(J.knee, J.ankle, [[-0.20, 1.20], [0.0, 1.35], [0.2, 1.2]], 'gold', 8, { capA: 'gold' });
      knee(J, 'gold', 1.15);
      into('shin');
      limb(J.knee, J.ankle, [[0.10, 1.85], [0.18, 1.55], [0.34, 1.25], [0.72, 1.05], [1.16, 0.98]], 'leather', 10, { capA: 'leatherdk' });
      limb(J.knee, J.ankle, [[0.07, 1.95], [0.13, 1.92]], 'gold', 10);
      limb(J.knee, J.ankle, [[0.80, 1.10], [0.86, 1.08]], 'gold', 10);
      foot(J, [[-1.15, 0.75, 1.45], [-0.55, 1.05, 2.15], [0.45, 1.12, 1.75], [1.55, 1.00, 1.20], [2.55, 0.45, 0.75]], 'leather');
      const [x, , z] = J.ankle;
      box([x, 0.62, z + 2.5], [0.55, 0.32, 0.25], 'gold');
      spur(J);
    },
  };

  // ================= shields =================
  const yaw = sink ? 0 : 0.30, centre = sink ? [0, 1.0, 0.64] : [4.5, 15.0, 5.1]; // exported square on, about the grip
  const sx = [Math.cos(yaw), 0, -Math.sin(yaw)], sz = [Math.sin(yaw), 0, Math.cos(yaw)];
  const onShield = (u, v, lift = 0) => add(centre, add(mul(sx, u), add([0, v, 0], mul(sz, lift - u * u * 0.07))));
  const COLS = [-1, -0.55, 0, 0.55, 1];
  /// Where the game lays the company's arms: the shield's face just inside its rim.
  const armsOnShield = rows => {
    const was = into('shieldarms');
    const low = rows[0][0] + 0.5, high = rows[rows.length - 1][0] - 0.5;
    const inner = rows.map(([v, w]) => [Math.min(high, Math.max(low, v)), Math.max(0.05, w - 0.5)]);
    for (let i = 0; i + 1 < inner.length; i++)
      for (let j = 0; j + 1 < COLS.length; j++) {
        const q = [[i, j], [i, j + 1], [i + 1, j + 1], [i + 1, j]].map(([r, c]) => onShield(COLS[c] * inner[r][1], inner[r][0], 0.66));
        face(q, 'white', sub(q[0], sz));
      }
    into(was);
  };
  /// rows: [height, half width] bottom to top.
  const shieldBody = (rows, field, rimMat) => {
    const grid = lift => rows.map(([v, w]) => COLS.map(c => onShield(c * w, v, lift)));
    cloth(grid(0.28), field, sz, 0.56, 'wood');
    if (sink) armsOnShield(rows);
    const edge = [];
    COLS.forEach(c => edge.push([c * rows[0][1], rows[0][0]]));
    for (let i = 1; i < rows.length; i++) edge.push([rows[i][1], rows[i][0]]);
    const top = rows[rows.length - 1];
    [...COLS].reverse().slice(1).forEach(c => edge.push([c * top[1], top[0]]));
    for (let i = rows.length - 2; i > 0; i--) edge.push([-rows[i][1], rows[i][0]]);
    const bar = edge.map(([u, v], i) => {
      const [pu, pv] = edge[(i + edge.length - 1) % edge.length], [nu, nv] = edge[(i + 1) % edge.length];
      let ou = nv - pv, ov = -(nu - pu); const l = Math.hypot(ou, ov) || 1; ou /= l; ov /= l;
      return [onShield(u + ou * 0.26, v + ov * 0.26, 0.44), onShield(u - ou * 0.42, v - ov * 0.42, 0.50), onShield(u - ou * 0.42, v - ov * 0.42, -0.42), onShield(u + ou * 0.26, v + ov * 0.26, -0.42)];
    });
    loft([...bar, bar[0]], rimMat);
    for (const v of [1.0, -1.4]) box(onShield(0, v, -0.75), [1.5, 0.28, 0.22], 'leatherdk', sx, [0, 1, 0], sz);
  };
  const emblem = (v, w, h, mat) => sink || bellShape((u, y, t) => onShield(u, v + y, 0.52 + t), w, h, mat);
  const shields = {
    // heater
    a: () => {
      shieldBody([[-6.4, 0.25], [-4.7, 1.9], [-2.2, 3.25], [0.8, 3.75], [3.9, 3.75]], () => 'blue', 'gold');
      emblem(0.2, 1.9, 4.0, 'white');
    },
    // long kite, halved
    b: () => {
      shieldBody([[-10.0, 0.2], [-7.0, 1.3], [-3.2, 2.6], [0.8, 3.45], [3.4, 3.4], [4.9, 2.5], [5.6, 1.1]], (i, j) => j < 2 ? 'white' : 'blue', 'steel');
      emblem(0.8, 1.55, 3.2, 'gold');
      for (const v of [-4.2, -6.0]) box(onShield(0, v, 0.62), [0.45, 0.45, 0.16], 'gold', norm(add(sx, [0, 1, 0])), norm(sub([0, 1, 0], sx)), sz);
    },
    // the bell itself
    c: () => {
      shieldBody([[-5.6, 4.7], [-4.4, 3.95], [-2.4, 3.30], [1.2, 3.00], [3.1, 2.50], [4.3, 1.60], [4.9, 0.60]], i => i === 0 ? 'white' : 'blue', 'gold');
      box(onShield(0, 5.7, 0), [1.0, 0.45, 0.35], 'gold', sx, [0, 1, 0], sz);
      limb(onShield(0, -6.0, 0), onShield(0, -7.5, 0), [[0, 0.45], [0.45, 1.0], [0.8, 0.85], [1, 0.2]], 'gold', 8, { capB: 'gold' });
      emblem(-0.4, 1.55, 3.2, 'gold');
    },
  };

  // ================= war lances =================
  const hand = add(R.wrist, mul(norm(sub(R.wrist, R.elbow)), 0.72));
  const up = norm([-0.10, 1, 0.05]);
  const fly = norm(sub([-1, 0, 0.12], mul(up, dot([-1, 0, 0.12], up))));
  const flat = norm(cross(fly, up));
  const front = flat[2] < 0 ? mul(flat, -1) : flat;
  const onLance = s => add(hand, mul(up, s));
  /// A point of the banner: u out from the shaft, s up it.
  const flag = (u, s, t = 0) => add(onLance(s), add(mul(fly, u + 0.35), mul(front, t + Math.sin(u * 0.75) * 0.45 * Math.min(1, u / 4))));
  /// The lance in its two paints. The flags below are for the Blockbench preview only: in the game each company's own
  /// banner flies here (Puppet3D.Kits.cs).
  const shaft = (one, two) => {
    limb(onLance(-11.5), onLance(1.4), [[0, 0.30], [0.55, 0.50], [1, 0.44]], one, 8, { capA: 'gold' });
    limb(onLance(-12.1), onLance(-11.2), [[0, 0.2], [0.5, 0.55], [1, 0.35]], 'gold', 8, { capA: 'gold' });
    limb(onLance(-1.0), onLance(1.0), [[0, 0.58], [1, 0.58]], 'leatherdk');
    limb(onLance(1.2), onLance(4.4), [[0, 2.0], [0.12, 1.85], [0.55, 1.05], [1, 0.52]], 'gold', 10, { capA: 'golddk' });
    for (let s = 4.4, i = 0; s < 31; s += 3.8, i++) limb(onLance(s), onLance(Math.min(31, s + 3.8)), [[0, 0.46 - i * 0.025], [1, 0.46 - (i + 1) * 0.025]], i % 2 ? two : one, 8);
    limb(onLance(30.6), onLance(31.6), [[0, 0.55], [1, 0.45]], 'gold', 8);
    limb(onLance(31.5), onLance(36.5), [[0, 0.3], [0.25, 1.0], [0.6, 0.65], [1, 0.03]], 'steel', 4);
  };
  const weapons = {
    // the oriflamme: red, bordered gold, three tongues
    a: () => {
      shaft('white', 'gold');
      if (sink) return;
      const hoist = u => 20.5 - u * 0.14, fall = 9.6;
      const us = [0, 1.4, 2.8, 4.2, 5.6, 7.0, 8.4], vs = [0, 0.1, 0.34, 0.66, 0.9, 1];
      cloth(vs.map(v => us.map(u => flag(u, hoist(u) + v * fall))), (i, j) => (i === 0 || i === 4 || j === 0) ? 'gold' : 'red', front, 0.12);
      for (const [v0, v1] of [[0, 0.27], [0.365, 0.635], [0.73, 1]]) {
        const at = (u, v) => flag(u, hoist(u) + v * fall), mid = (v0 + v1) / 2;
        for (const ps of [[at(8.4, v0), at(8.4, v1), at(10.6, mid + (v1 - v0) * 0.28)], [at(8.4, v0), at(10.6, mid + (v1 - v0) * 0.28), at(12.8, mid)], [at(8.4, v0), at(10.6, mid - (v1 - v0) * 0.28), at(10.6, mid + (v1 - v0) * 0.28)]]) {
          face(ps, 'red', sub(ps[0], front));
          face(ps.map(p => sub(p, mul(front, 0.12))), 'red', add(ps[0], front));
        }
      }
      for (const t of [0.7, -0.8]) bellShape((u, v, d) => flag(4.0 + u, 24.9 + v, t + d), 1.4, 3.0, 'gold', 0.08);
    },
    // a long forked pennon
    b: () => {
      shaft('blue', 'white');
      if (sink) return;
      const cols = Array.from({ length: 11 }, (_, i) => i / 10);
      const edge = (u, v) => flag(u * 17, 26.9 + (v - 0.5) * 6.6 * (1 - u * 0.72) - u * u * 3.0);
      const band = (v0, v1, mat) => cloth([cols.slice(0, 8).map(u => edge(u, v0)), cols.slice(0, 8).map(u => edge(u, v1))], mat, front, 0.12);
      band(0, 0.14, 'gold'); band(0.14, 0.40, 'red'); band(0.40, 0.60, 'white'); band(0.60, 0.86, 'red'); band(0.86, 1, 'gold');
      for (const [v0, v1] of [[0, 0.4], [0.6, 1]]) {
        const tip = edge(1, v0 < 0.5 ? 0 : 1);
        face([edge(0.7, v0), edge(0.7, v1), tip], 'red', sub(tip, front));
        face([edge(0.7, v0), edge(0.7, v1), tip].map(p => sub(p, mul(front, 0.12))), 'red', add(tip, front));
      }
    },
    // a hanging gonfalon on a crossbar
    c: () => {
      shaft('blue', 'gold');
      if (sink) return;
      tube([flag(-0.9, 30.2), flag(9.6, 30.2)], [0.34, 0.34], 'gold', 6, { capA: 'gold', capB: 'gold' });
      box(flag(9.9, 30.2), [0.55, 0.55, 0.55], 'gold');
      const us = [0.5, 1.2, 3.0, 4.5, 6.0, 7.8, 8.5], ss = [18.8, 19.6, 22.5, 25.5, 28.8, 29.8];
      const at = (u, s) => add(onLance(s), add(mul(fly, u + 0.35), mul(front, Math.sin(s * 0.55) * 0.25)));
      cloth(ss.map(s => us.map(u => at(u, s))), (i, j) => (i === 0 || i === 4 || j === 0 || j === 5) ? 'gold' : 'red', front, 0.12);
      for (const [u0, u1] of [[0.5, 3.0], [3.0, 6.0], [6.0, 8.5]]) {
        const ps = [at(u0, 18.8), at(u1, 18.8), at((u0 + u1) / 2, 15.8)];
        face(ps, 'red', sub(ps[2], front));
        face(ps.map(p => sub(p, mul(front, 0.12))), 'red', add(ps[2], front));
        box(at((u0 + u1) / 2, 15.5), [0.3, 0.45, 0.3], 'gold');
      }
      for (const t of [0.45, -0.55]) bellShape((u, v, d) => add(at(4.5 + u, 24.2 + v), mul(front, t + d)), 2.0, 4.2, 'gold', 0.08);
    },
  };

  // ---------- assemble ----------
  const SLOTS = { helm: helms, torso: torsos, arms, legs, shield: shields, lance: weapons };
  // the lance's own axes (x out of the banner's far side, y up the shaft), its butt 0.48 m behind the hand
  if (sink || shared) return {
    lib, SLOTS, head: HY, R, L, grip: { at: hand, x: mul(fly, -1), y: up, z: cross(fly, up), lift: 0.48 },
    tools: { bellShape, slit, gorget, fauld, belt, outer, gauntlet, foot, spur, knee, onShield, shieldBody, sx, sz, onLance, flag, front, BREAST },
  };
  const knight = (choice, x, tag) => Object.entries(SLOTS).map(([slot, variants]) => {
    const v = choice[slot];
    return part(tag ? `${tag}_${slot}_${v}` : `${slot}_${v}`, [x, 0, 0], () => {
      if (slot === 'arms' || slot === 'legs') { variants[v](R); variants[v](L); }
      else variants[v]();
    });
  });
  const tris = ms => ms.reduce((s, m) => s + Object.values(m.faces).reduce((t, f) => t + f.vertices.length - 2, 0), 0);
  const all = v => Object.fromEntries(Object.keys(SLOTS).map(k => [k, v]));

  const shots = repo + '/.shots/brevon_blockbench/oriflamme/';
  fs.mkdirSync(shots, { recursive: true });
  const renderer = new THREE.WebGLRenderer({ antialias: true, preserveDrawingBuffer: true });
  renderer.setClearColor(0x565b66);
  /// A picture of what is visible: looking at `target` from `way`, `dist` off.
  const shot = (name, w, h, target, way, dist) => {
    Canvas.updateAll();
    renderer.setSize(w, h);
    const cam = new THREE.PerspectiveCamera(30, w / h, 1, 2000);
    cam.position.set(...add(target, mul(norm(way), dist)));
    cam.lookAt(new THREE.Vector3(...target));
    Project.model_3d.updateMatrixWorld(true);
    renderer.render(Project.model_3d, cam);
    fs.writeFileSync(shots + name + '.png', renderer.domElement.toDataURL().split(',')[1], 'base64');
  };

  // mixed knights, rendered then thrown away
  const MIXES = [
    { helm: 'a', torso: 'c', arms: 'b', legs: 'c', shield: 'c', lance: 'b' },
    { helm: 'b', torso: 'a', arms: 'c', legs: 'a', shield: 'b', lance: 'c' },
    { helm: 'c', torso: 'b', arms: 'a', legs: 'b', shield: 'a', lance: 'a' },
    { helm: 'b', torso: 'c', arms: 'a', legs: 'b', shield: 'a', lance: 'b' },
  ];
  const mixed = MIXES.flatMap((m, i) => knight(m, (i - 1.5) * 25, 'mix' + i));
  shot('mixes', 1800, 1100, [-8, 23, 0], [-0.25, 0.16, 1], 162);
  mixed.forEach(m => m.remove());

  const sets = ['a', 'b', 'c'].map((v, i) => knight(all(v), (i - 1) * 26, ''));
  shot('sets', 1600, 1100, [-2, 22, 0], [-0.25, 0.16, 1], 140);
  shot('sets_back', 1600, 1100, [-2, 22, 0], [0.35, 0.16, -1], 140);

  //            what to look at, from where, how far
  const VIEW = {
    helm: [[0, 27.6, -0.5], [-0.55, 0.12, 0.85], 30],
    torso: [[0, 15.0, 0], [-0.45, 0.14, 0.9], 40],
    arms: [[0, 19.0, 0.6], [-0.2, 0.18, 1], 33],
    legs: [[0, 6.8, 0], [-0.6, 0.18, 0.8], 33],
    shield: [[4.5, 14.2, 5.1], [0.22, 0.08, 1], 36],
    lance: [[-8.5, 38, 0], [0.05, 0.02, 1], 66],
  };
  const every = sets.flat();
  Object.keys(SLOTS).forEach(slot => ['a', 'b', 'c'].forEach((v, i) => {
    every.forEach(m => m.visibility = m.name === `${slot}_${v}`);
    const [t, way, dist] = VIEW[slot];
    shot(`${slot}_${v}`, 460, 460, add(t, [(i - 1) * 26, 0, 0]), way, dist);
  }));
  every.forEach(m => m.visibility = true);
  Canvas.updateAll();
  renderer.dispose();
  renderer.forceContextLoss();

  const out = dir + 'production/brevon_oriflamme.bbmodel';
  fs.writeFileSync(out, Codecs.project.compile());
  return { triangles: sets.map(tris), saved: out };
}
