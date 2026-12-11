// The Stonewall Blade (docs/pre-demo/TROOP_DESIGN.md): three of every part, any mix of them. A common man: mail and
// cloth, no gold, no full plate.
// Run in Blockbench through its MCP server (risky_eval) with a "free" project open:
//   eval(requireNativeModule('fs').readFileSync('<repo>/tools/gltf/blockbench/gen_brevon_stonewall.js','utf8'))('<repo>')
// Saves production/brevon_stonewall.bbmodel (the three sets side by side, a mesh a part, named <slot>_<a|b|c>) and renders
// the line-up, mixed men and every part into .shots/brevon_blockbench/stonewall/.
// 16 units = 1 m, +Y up, +Z forward, his right hand at -X. The bells on shield and breast stand in for the company's arms.
async (repo, sink = null, shared = null) => {
  const fs = requireNativeModule('fs');
  const dir = repo + '/tools/gltf/blockbench/';
  const lib = shared ?? eval(fs.readFileSync(dir + 'bb_brevon_lib.js', 'utf8'))(sink);
  const { into, sub, add, mul, dot, cross, norm, mix, part, face, loft, ring, arc, limb, tube, box, plate, cloth } = lib;
  if (!sink && !shared) await new Promise(done => setTimeout(done, 800)); // the textures load on their own time

  // ---------- the pose ----------
  const R = { shoulder: [-3.7, 21.3, 0], elbow: [-5.3, 17.1, -0.5], wrist: [-5.7, 14.3, 2.0], hip: [-1.8, 13.2, 0], knee: [-2.45, 7.1, -0.2], ankle: [-3.0, 1.7, -1.1], side: -1 };
  const L = { shoulder: [3.7, 21.3, 0], elbow: [5.3, 17.2, 0.2], wrist: [4.0, 16.3, 3.3], hip: [1.8, 13.2, 0], knee: [2.35, 7.2, 0.7], ankle: [2.8, 1.7, 1.0], side: 1 };
  const HY = 25.4; // the middle of his head

  const bellShape = (to, w, h, mat, half = 0.12) => {
    plate([[-w, -h * 0.5], [w, -h * 0.5], [w * 0.66, -h * 0.2], [w * 0.52, h * 0.22], [w * 0.24, h * 0.42], [-w * 0.24, h * 0.42], [-w * 0.52, h * 0.22], [-w * 0.66, -h * 0.2]], to, half, mat);
    box(to(0, -h * 0.66, 0), [w * 0.22, h * 0.09, half], mat);
    box(to(0, h * 0.52, 0), [w * 0.22, h * 0.07, half], mat);
  };

  // ================= helms (with what covers the neck) =================
  const loop = y => {
    for (const x of [-0.46, 0.46]) box([x, HY + y, 0], [0.18, 0.32, 0.22], 'steeldk');
    box([0, HY + y + 0.4, 0], [0.64, 0.17, 0.22], 'steeldk');
  };
  const drape = (top, mat = 'mail') => {
    const was = into('collar');
    loft([ring(top, 2.32, 2.34), ring(22.0, 3.35, 2.65), ring(20.9, 4.35, 2.85)], mat);
    loft([ring(20.9, 4.38, 2.88), ring(20.55, 4.30, 2.82)], 'leather');
    into(was);
  };
  /// A stand-in face for the Blockbench preview; in the game the man's own head shows here.
  const standIn = () => {
    if (sink) return;
    loft([arc(HY - 1.75, 1.95, -70, 70, 6), arc(HY - 0.2, 2.12, -70, 70, 6), arc(HY + 0.9, 2.05, -70, 70, 6)], 'skin', { closed: false });
    for (const x of [-0.75, 0.75]) {
      box([x, HY + 0.05, 2.06], [0.3, 0.17, 0.12], 'black');
      box([x, HY + 0.42, 2.12], [0.55, 0.13, 0.12], 'leatherdk');
    }
    box([0, HY - 0.95, 2.02], [0.85, 0.17, 0.14], 'leatherdk');
  };
  const helms = {
    // the bell helm with a face plate
    a: () => {
      const bell = [[-0.15, 3.75], [0.30, 3.05], [0.95, 2.62], [2.15, 2.42], [3.05, 2.00], [3.65, 1.25], [3.90, 0.45]];
      loft(bell.map(([y, r]) => ring(HY + y, r, r)), i => i === 2 ? 'blue' : 'steel', { capB: 'steel' });
      loft([[-0.15, 3.75], [-0.45, 3.62], [-0.15, 2.35]].map(([y, r]) => ring(HY + y, r, r)), 'steeldk');
      loop(4.12);
      loft([ring(HY - 0.85, 2.06, 2.06), ring(HY - 0.1, 2.10, 2.10)], 'black');
      loft([ring(HY - 2.2, 2.12, 2.20), ring(HY - 0.85, 2.24, 2.34)], 'steeldk');
      loft([ring(HY - 0.95, 2.30, 2.40), ring(HY - 0.72, 2.30, 2.40)], 'steel');
      box([0, HY - 0.9, 2.34], [0.24, 0.95, 0.12], 'steel');
      for (const x of [-1.0, 1.0]) for (const y of [-1.4, -1.85]) box([x, HY + y, 2.0], [0.12, 0.12, 0.16], 'black');
      drape(HY - 1.9);
    },
    // a mail coif and a small bell cap, his face bare
    b: () => {
      standIn();
      // coif: round the back and sides, closed under the chin
      loft([arc(HY - 1.5, 2.34, 48, 312, 10), arc(HY - 0.2, 2.40, 48, 312, 10), arc(HY + 1.1, 2.36, 48, 312, 10)], 'mail', { closed: false });
      loft([ring(HY - 3.0, 2.30, 2.34), ring(HY - 1.4, 2.34, 2.40)], 'mail'); // down into the drape: no gap at the neck
      drape(HY - 2.5);
      const cap = [[0.75, 2.95], [1.15, 2.52], [2.3, 2.32], [3.15, 1.75], [3.75, 0.65]];
      loft(cap.map(([y, r]) => ring(HY + y, r, r)), i => i === 1 ? 'blue' : 'steel', { capB: 'steel' });
      loft([ring(HY + 0.75, 2.95, 2.95), ring(HY + 0.55, 2.80, 2.80), ring(HY + 0.85, 2.15, 2.15)], 'steeldk');
      box([0, HY + 0.2, 2.62], [0.28, 0.95, 0.13], 'steel');
      loop(3.95);
    },
    // a great bell pulled down over the whole head
    c: () => {
      const bell = [[-2.55, 3.45], [-1.85, 2.88], [-0.5, 2.62], [1.7, 2.48], [2.85, 1.98], [3.5, 0.95]];
      loft(bell.map(([y, r]) => ring(HY + y, r, r)), 'steel', { capB: 'steel' });
      loft([ring(HY - 2.6, 3.52, 3.52), ring(HY - 2.25, 3.24, 3.24)], 'steeldk');
      loft([ring(HY + 0.75, 2.66, 2.66), ring(HY + 1.65, 2.60, 2.60)], 'blue');
      loft([arc(HY - 0.15, 2.72, -70, 70, 6), arc(HY + 0.3, 2.70, -70, 70, 6)], 'black', { closed: false });
      box([0, HY - 0.3, 2.74], [0.24, 1.05, 0.1], 'steeldk');
      for (const x of [-1.2, -0.65, 0.65, 1.2]) box([x, HY - 1.15, x * x > 1 ? 2.45 : 2.68], [0.1, 0.5, 0.16], 'black');
      loop(3.75);
      drape(HY - 2.5);
    },
  };

  // ================= torsos (coat, belt, skirts, scabbard) =================
  const CHEST = [[14.3, 2.85, 2.00], [16.0, 2.90, 2.10], [17.5, 3.12, 2.28], [19.1, 3.40, 2.38], [20.9, 3.50, 2.10], [22.3, 2.30, 1.55]];
  const belt = () => {
    const was = into('belt');
    loft([ring(14.0, 3.02, 2.17), ring(14.15, 3.15, 2.30), ring(15.0, 3.15, 2.30), ring(15.15, 3.02, 2.17)], 'leather');
    box([0, 14.58, 2.30], [0.72, 0.66, 0.16], 'steel');
    box([0, 14.58, 2.42], [0.32, 0.30, 0.10], 'leatherdk');
    box([-2.75, 13.35, 1.35], [0.62, 0.85, 0.72], 'leather');
    box([-2.75, 13.95, 1.38], [0.70, 0.32, 0.80], 'leatherdk');
    into(was);
  };
  const scabbard = () => {
    const was = into('belt');
    const top = [3.15, 14.1, -0.3], end = [4.3, 4.9, -3.9];
    const d = norm(sub(end, top));
    const side = norm(cross(d, [1, 0, 0])), thin = norm(cross(side, d));
    const cut = (p, w, t) => [add(p, mul(side, w)), add(p, mul(thin, t)), add(p, mul(side, -w)), add(p, mul(thin, -t))];
    loft([cut(top, 0.95, 0.40), cut(mix(top, end, 0.7), 1.05, 0.36), cut(end, 0.40, 0.24)], 'leatherdk', { capA: 'black', capB: 'steeldk' });
    loft([cut(mix(top, end, -0.01), 1.08, 0.52), cut(mix(top, end, 0.12), 1.12, 0.52)], 'steeldk');
    loft([cut(mix(top, end, 0.86), 0.82, 0.38), cut(mix(top, end, 1.02), 0.46, 0.30)], 'steeldk', { capB: 'steeldk' });
    into(was);
  };
  const mailSkirt = low => loft([[14.4, 2.80, 1.95], [12.2, 3.35, 2.35], [low, 3.70, 2.60]].map(([y, x, z]) => ring(y, x, z)), 'mail');
  const torsos = {
    // surcoat with a white band, tails front and back
    a: () => {
      loft(CHEST.map(([y, x, z]) => ring(y, x, z)), (i, j) => (j === 2 || j === 8) ? 'mail' : i === 2 ? 'white' : 'blue', { capB: 'mail' });
      belt();
      box([-0.55, 13.0, 2.50], [0.26, 1.05, 0.12], 'leather');
      mailSkirt(9.7);
      for (const s of [1, -1]) {
        const rows = [[14.4, 2.05, 2.14], [11.8, 2.30, 2.68], [9.4, 2.45, 3.00], [8.85, 2.50, 3.07], [8.45, 2.52, 3.12]];
        cloth(rows.map(([y, w, z]) => [-1, -0.34, 0.34, 1].map(u => [u * w, y, s * (z - u * u * 0.42)])), i => i === 2 ? 'white' : i === 3 ? 'navy' : 'blue', [0, 0, s], 0.1, 'navy');
      }
      scabbard();
    },
    // halved blue and white coat, two straps crossed over it
    b: () => {
      const halved = (i, j) => j <= 4 ? 'white' : 'blue';
      loft(CHEST.map(([y, x, z]) => ring(y, x, z)), halved, { capB: 'mail' });
      for (const s of [-1, 1]) {
        const strap = (dy, g) => ring(0, 3.2 + g, 2.42 + g).map(p => [p[0], 18.0 + s * p[0] * 0.68 + dy + s * 0.05, p[2]]);
        loft([strap(-0.38, 0), strap(0.38, 0)], 'leather');
      }
      box([0, 18.0, 2.62], [0.6, 0.6, 0.16], 'steel');
      mailSkirt(10.4);
      loft([[14.4, 2.98, 2.14], [11.8, 3.55, 2.55], [9.0, 4.0, 2.95]].map(([y, x, z]) => ring(y, x, z)), halved);
      loft([ring(9.35, 4.02, 2.98), ring(8.9, 4.08, 3.03)], 'navy');
      belt();
      scabbard();
    },
    // a riveted coat of plates in blue cloth, hanging flaps over the mail
    c: () => {
      loft(CHEST.map(([y, x, z]) => ring(y, x + 0.12, z + 0.12)), i => i === 4 ? 'leather' : 'blue', { capB: 'mail' });
      for (const [y, x, z] of [[16.0, 3.04, 2.24], [17.5, 3.26, 2.42], [19.1, 3.54, 2.52], [20.4, 3.6, 2.34]])
        ring(y, x, z).forEach(p => box(p, [0.17, 0.17, 0.17], 'steel'));
      tube([[0, 15.0, 2.25], [0, 17.5, 2.45], [0, 19.1, 2.55], [0, 21.0, 2.25]], [0.16, 0.16, 0.16, 0.16], 'leatherdk', 4);
      loft([ring(21.6, 3.35, 2.25), ring(22.5, 2.45, 1.75)], 'white');
      mailSkirt(9.5);
      for (const [a, w] of [[0.5, 1.5], [-0.5, 1.5], [1.75, 1.2], [-1.75, 1.2], [Math.PI, 1.9]]) {
        const out = [Math.sin(a), 0, Math.cos(a)], across = [Math.cos(a), 0, -Math.sin(a)];
        const at = (u, v, t) => add([out[0] * (3.25 + (14.2 - v) * 0.19 + t), v, out[2] * (2.45 + (14.2 - v) * 0.19 + t)], mul(across, u));
        plate([[-w, 14.2], [w, 14.2], [w, 11.0], [0, 10.2], [-w, 11.0]], at, 0.14, 'blue', 'leather');
        for (const [u, v] of [[-w * 0.55, 13.0], [w * 0.55, 13.0], [0, 11.5]]) box(at(u, v, 0.2), [0.16, 0.16, 0.16], 'steel');
      }
      belt();
      loft([ring(14.35, 3.26, 2.42), ring(14.8, 3.26, 2.42)], 'leatherdk');
      scabbard();
    },
  };

  // ================= arms =================
  /// The sides an ornament on the outside of a limb goes: both in the game, where one part serves both limbs.
  const outer = J => sink ? [-1, 1] : [J.side];
  const gauntlet = (J, cuff = 'leather', trim = 'leatherdk') => {
    into('farm');
    const d = norm(sub(J.wrist, J.elbow));
    limb(J.elbow, J.wrist, [[0.55, 1.22], [0.66, 1.18], [0.98, 0.74]], cuff, 8, { capA: 'leatherdk' });
    limb(J.elbow, J.wrist, [[0.55, 1.30], [0.63, 1.30]], trim);
    const h = add(J.wrist, mul(d, 0.72));
    const x = norm(cross([0, 1, 0], d)), y = norm(cross(d, x));
    box(h, [0.72, 0.80, 0.86], 'leather', x, y, d);
    box(add(h, mul(d, 0.62)), [0.76, 0.42, 0.32], 'leatherdk', x, y, d);
    box(add(h, add(mul(x, -J.side * 0.78), mul(y, 0.34))), [0.26, 0.34, 0.60], 'leather', x, y, d);
  };
  const arms = {
    // mail sleeves, a strap above the elbow
    a: J => {
      limb(J.shoulder, J.elbow, [[-0.08, 0.55], [0.06, 1.38], [0.35, 1.34], [0.75, 1.10], [1.05, 0.98]], 'mail', 8, { capA: 'mail', capB: 'mail' });
      limb(J.shoulder, J.elbow, [[0.50, 1.38], [0.64, 1.32]], 'leather');
      into('farm');
      limb(J.elbow, J.wrist, [[-0.06, 0.95], [0.25, 1.12], [0.62, 0.92]], 'mail', 8, { capA: 'mail' });
      gauntlet(J);
    },
    // steel shoulder caps and elbow cups
    b: J => {
      limb(J.shoulder, J.elbow, [[0.0, 1.1], [0.35, 1.28], [0.75, 1.08], [1.05, 0.98]], 'mail', 8, { capB: 'mail' });
      into('pad');
      limb(J.shoulder, J.elbow, [[-0.28, 0.3], [-0.18, 1.35], [0.02, 1.78], [0.22, 1.82]], 'steel', 10, { capA: 'steel' });
      limb(J.shoulder, J.elbow, [[0.20, 1.72], [0.38, 1.68]], 'steel', 10);
      limb(J.shoulder, J.elbow, [[0.38, 1.78], [0.46, 1.76]], 'blue', 10);
      box(add(J.shoulder, [J.side * 1.65, 0.35, 0]), [0.2, 0.2, 0.2], 'steeldk');
      into('uarm');
      limb(J.shoulder, J.elbow, [[0.86, 0.95], [0.96, 1.34], [1.10, 1.26], [1.17, 0.85]], 'steel');
      for (const s of outer(J)) box(add(J.elbow, [s * 1.32, 0, 0]), [0.14, 0.62, 0.62], 'steeldk');
      into('farm');
      limb(J.elbow, J.wrist, [[-0.06, 0.95], [0.25, 1.12], [0.62, 0.92]], 'mail', 8, { capA: 'mail' });
      gauntlet(J);
    },
    // quilted blue sleeves and steel forearm guards
    c: J => {
      const quilt = i => i % 2 ? 'navy' : 'blue';
      limb(J.shoulder, J.elbow, [[-0.12, 0.55], [0.06, 1.55], [0.22, 1.40], [0.40, 1.60], [0.56, 1.30], [0.74, 1.45], [0.92, 1.10], [1.06, 0.98]], quilt, 8, { capA: 'blue', capB: 'navy' });
      into('farm');
      limb(J.elbow, J.wrist, [[-0.06, 0.95], [0.12, 1.18], [0.22, 0.98]], 'blue', 8, { capA: 'blue' });
      limb(J.elbow, J.wrist, [[0.18, 1.18], [0.40, 1.22], [0.62, 0.98]], 'steel', 8);
      for (const t of [0.24, 0.50]) limb(J.elbow, J.wrist, [[t, 1.29 - t * 0.2], [t + 0.07, 1.27 - t * 0.2]], 'leather');
      gauntlet(J);
    },
  };

  // ================= legs =================
  const foot = J => {
    const [x, , z] = J.ankle;
    const shoe = [[-1.15, 0.75, 1.45], [-0.55, 1.05, 2.15], [0.45, 1.12, 1.75], [1.55, 1.02, 1.20], [2.45, 0.55, 0.75]];
    const section = ([dz, w, h]) => [[x - w, 0.35, z + dz], [x + w, 0.35, z + dz], [x + w * 0.92, h * 0.7, z + dz], [x + w * 0.5, h, z + dz], [x - w * 0.5, h, z + dz], [x - w * 0.92, h * 0.7, z + dz]];
    loft(shoe.map(section), 'leather', { capA: 'leather', capB: 'leather' });
    const sole = ([dz, w]) => [[x - w - 0.1, 0, z + dz], [x + w + 0.1, 0, z + dz], [x + w + 0.1, 0.36, z + dz], [x - w - 0.1, 0.36, z + dz]];
    loft([[-1.22, 0.75], [-0.55, 1.05], [0.45, 1.12], [1.55, 1.02], [2.55, 0.55]].map(sole), 'leatherdk', { capA: 'leatherdk', capB: 'leatherdk' });
  };
  const thigh = (J, mat) => limb(J.hip, J.knee, [[-0.05, 1.45], [0.20, 1.68], [0.65, 1.38], [1.04, 1.10]], mat, 8, { capA: 'mail', capB: 'mail' });
  const legs = {
    // mail, knee straps, turned-down boots
    a: J => {
      thigh(J, 'mail');
      into('shin');
      limb(J.knee, J.ankle, [[-0.04, 1.12], [0.22, 1.22], [0.50, 1.02]], 'mail', 8, { capA: 'mail' });
      limb(J.knee, J.ankle, [[-0.06, 1.30], [0.10, 1.34]], 'leather');
      limb(J.knee, J.ankle, [[0.36, 1.42], [0.50, 1.38]], 'leatherdk', 8, { capA: 'leatherdk' });
      limb(J.knee, J.ankle, [[0.46, 1.17], [0.75, 1.05], [1.02, 0.98], [1.16, 0.95]], 'leather');
      foot(J);
    },
    // steel knee caps and shin plates over the mail
    b: J => {
      thigh(J, 'mail');
      limb(add(J.knee, [0, 0, 0.1]), add(J.knee, [0, 0, 1.7]), [[0, 1.25], [0.55, 1.05], [0.85, 0.6], [1, 0.12]], 'steel', 8, { capB: 'steel' });
      into('shin');
      limb(J.knee, J.ankle, [[-0.04, 1.12], [0.22, 1.20], [0.80, 0.90]], 'mail', 8, { capA: 'mail' });
      limb(J.knee, J.ankle, [[0.14, 1.30], [0.32, 1.42], [0.70, 1.10], [0.96, 1.02]], 'steel');
      for (const t of [0.30, 0.74]) limb(J.knee, J.ankle, [[t, 1.50 - t * 0.38], [t + 0.07, 1.47 - t * 0.38]], 'leather');
      limb(J.knee, J.ankle, [[0.90, 1.16], [1.0, 1.12]], 'leatherdk');
      limb(J.knee, J.ankle, [[0.94, 1.02], [1.16, 0.95]], 'leather');
      foot(J);
    },
    // padded thighs, boots to over the knee
    c: J => {
      limb(J.hip, J.knee, [[-0.05, 1.50], [0.20, 1.80], [0.65, 1.45], [1.0, 1.12]], (i, j) => j % 2 ? 'navy' : 'blue', 10, { capA: 'navy' });
      limb(J.hip, J.knee, [[0.70, 1.78], [0.80, 1.70]], 'leatherdk', 10);
      limb(J.hip, J.knee, [[0.76, 1.55], [1.04, 1.28]], 'leather', 10);
      into('shin');
      limb(J.knee, J.ankle, [[-0.06, 1.28], [0.22, 1.32], [0.62, 1.08], [1.02, 0.98], [1.16, 0.95]], 'leather', 10);
      for (const t of [0.08, 0.40, 0.80]) {
        limb(J.knee, J.ankle, [[t, 1.45 - t * 0.38], [t + 0.07, 1.43 - t * 0.38]], 'leatherdk', 10);
        box(add(mix(J.knee, J.ankle, t + 0.035), [0, 0, 1.45 - t * 0.38]), [0.3, 0.26, 0.12], 'steel');
      }
      foot(J);
    },
  };

  // ================= shields =================
  const yaw = sink ? 0 : 0.30, centre = sink ? [0, 0, 0.64] : [4.3, 14.6, 5.0]; // exported square on, about the grip
  const sx = [Math.cos(yaw), 0, -Math.sin(yaw)], sz = [Math.sin(yaw), 0, Math.cos(yaw)];
  const onShield = (u, v, lift = 0) => add(centre, add(mul(sx, u), add([0, v, 0], mul(sz, lift - u * u * 0.075))));
  const COLS = [-1, -0.62, -0.2, 0.2, 0.62, 1];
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
  const shieldBody = (rows, field, bare = false) => {
    cloth(rows.map(([v, w]) => COLS.map(c => onShield(c * w, v, 0.28))), field, sz, 0.56, 'wood');
    if (sink && !bare) armsOnShield(rows); // bare: the shield keeps its own paint
    const edge = [];
    COLS.forEach(c => edge.push([c * rows[0][1], rows[0][0]]));
    for (let i = 1; i < rows.length; i++) edge.push([rows[i][1], rows[i][0]]);
    const top = rows[rows.length - 1];
    [...COLS].reverse().slice(1).forEach(c => edge.push([c * top[1], top[0]]));
    for (let i = rows.length - 2; i > 0; i--) edge.push([-rows[i][1], rows[i][0]]);
    const bar = edge.map(([u, v], i) => {
      const [pu, pv] = edge[(i + edge.length - 1) % edge.length], [nu, nv] = edge[(i + 1) % edge.length];
      let ou = nv - pv, ov = -(nu - pu); const l = Math.hypot(ou, ov) || 1; ou /= l; ov /= l;
      return [onShield(u + ou * 0.28, v + ov * 0.28, 0.44), onShield(u - ou * 0.46, v - ov * 0.46, 0.50), onShield(u - ou * 0.46, v - ov * 0.46, -0.44), onShield(u + ou * 0.28, v + ov * 0.28, -0.44)];
    });
    loft([...bar, bar[0]], 'steel');
    for (const v of [1.6, -1.2]) box(onShield(0, v, -0.75), [1.7, 0.28, 0.22], 'leatherdk', sx, [0, 1, 0], sz);
  };
  const emblem = (v, w, h) => sink || bellShape((u, y, t) => onShield(u, v + y, 0.52 + t), w, h, 'white'); // the game lays the real arms
  const shields = {
    // the wall: tall, square
    a: () => {
      shieldBody([[-8.4, 3.7], [-6.9, 4.3], [-2.6, 4.4], [2.4, 4.4], [5.6, 4.35], [6.6, 3.8]], () => 'blue');
      emblem(0.2, 2.2, 5.2);
    },
    // arched head, a white course across it
    b: () => {
      shieldBody([[-8.6, 3.9], [-7.4, 4.25], [-3.8, 4.3], [-1.2, 4.3], [2.2, 4.2], [4.4, 3.55], [6.2, 2.25], [7.2, 0.5]], i => i === 2 ? 'white' : 'blue');
      emblem(1.9, 1.9, 4.2);
      for (const u of [-2.6, 0, 2.6]) box(onShield(u, -5.6, 0.52), [0.5, 0.5, 0.16], 'steel', sx, [0, 1, 0], sz);
    },
    // quartered, an iron boss and a pointed foot to ground it on
    c: () => {
      shieldBody([[-9.6, 0.5], [-7.4, 3.5], [-3.4, 4.3], [-0.6, 4.4], [3.2, 4.45], [6.2, 4.45]], (i, j) => (i < 3) === (j < 2 || (j === 2 && i < 3)) ? 'white' : 'blue');
      limb(onShield(0, -0.6, 0.4), onShield(0, -0.6, 2.1), [[0, 1.75], [0.25, 1.35], [0.7, 0.9], [1, 0.12]], 'steel', 10, { capB: 'steel' });
      for (let k = 0; k < 8; k++) box(onShield(Math.cos(k * Math.PI / 4) * 2.15, -0.6 + Math.sin(k * Math.PI / 4) * 2.15, 0.5), [0.2, 0.2, 0.18], 'steeldk', sx, [0, 1, 0], sz);
      limb(onShield(0, -9.6, 0), onShield(0, -11.6, 0), [[0, 0.5], [1, 0.05]], 'steeldk', 6);
    },
  };

  // ================= weapons =================
  const hand = add(R.wrist, mul(norm(sub(R.wrist, R.elbow)), 0.72));
  const up = norm([-0.52, 0.72, 0.46]); // along the weapon, held out clear of him
  const belly = [-0.75, -0.55, 0.35];
  const edge = norm(sub(belly, mul(up, dot(belly, up))));
  const flat = norm(cross(up, edge));
  const at = (s, e = 0, t = 0) => add(hand, add(mul(up, s), add(mul(edge, e), mul(flat, t))));
  const grip = () => limb(at(-1.7), at(1.2), [[0, 0.34], [1, 0.34]], 'leatherdk', 6);
  /// A blade from [along, back edge, cutting edge] stations.
  const blade = stations => loft(stations.map(([s, a, b]) => { const m = a + (b - a) * (a < -0.9 || b > 1.0 ? 0.34 : 0.5); return [at(s, a), at(s, m, 0.17), at(s, b), at(s, m, -0.17)]; }),
    (i, j) => (j === 1 || j === 2) ? 'steel' : 'steeldk', { capA: 'steeldk', capB: 'steel' });
  const weapons = {
    // falchion
    a: () => {
      grip();
      box(at(-2.05), [0.50, 0.42, 0.50], 'steeldk', edge, up, flat);
      box(at(1.42, 0.12), [1.45, 0.24, 0.40], 'steeldk', edge, up, flat);
      loft([[1.6, -0.50, 0.62], [4.6, -0.54, 0.82], [7.8, -0.60, 1.32], [10.2, -0.58, 1.78], [11.4, -0.70, 1.15], [12.3, -0.82, -0.70]]
        .map(([s, a, b]) => [at(s, a), at(s, a + (b - a) * 0.34, 0.17), at(s, b), at(s, a + (b - a) * 0.34, -0.17)]),
        (i, j) => (j === 1 || j === 2) ? 'steel' : 'steeldk', { capA: 'steeldk', capB: 'steel' });
    },
    // straight arming sword
    b: () => {
      grip();
      limb(at(-2.1, 0, -0.28), at(-2.1, 0, 0.28), [[0, 0.78], [1, 0.78]], 'steeldk', 8, { capA: 'steel', capB: 'steel' });
      box(at(1.4), [2.1, 0.22, 0.34], 'steeldk', edge, up, flat);
      for (const s of [-1, 1]) box(at(1.4, s * 2.2), [0.36, 0.36, 0.36], 'steel', edge, up, flat);
      blade([[1.6, -0.72, 0.72], [6.0, -0.64, 0.64], [10.8, -0.52, 0.52], [13.6, -0.03, 0.03]]);
    },
    // a bell-headed mace
    c: () => {
      limb(at(-2.0), at(8.0), [[0, 0.36], [1, 0.40]], 'wood', 6, { capA: 'steeldk' });
      limb(at(-2.4), at(-1.7), [[0, 0.3], [0.5, 0.62], [1, 0.4]], 'steeldk', 6, { capA: 'steeldk' });
      limb(at(-1.4), at(1.2), [[0, 0.46], [1, 0.46]], 'leatherdk', 6);
      limb(at(7.0), at(7.8), [[0, 0.62], [1, 0.62]], 'steeldk', 8);
      limb(at(7.7), at(12.0), [[0, 2.15], [0.12, 1.65], [0.38, 1.35], [0.72, 1.22], [0.9, 0.85], [1, 0.25]], 'steel', 10, { capA: 'steeldk', capB: 'steel' });
      limb(at(7.65), at(8.05), [[0, 2.25], [1, 2.15]], 'steeldk', 10);
      for (let k = 0; k < 6; k++) {
        const a = k * Math.PI / 3, out = add(mul(edge, Math.cos(a)), mul(flat, Math.sin(a)));
        box(add(at(10.0), mul(out, 1.5)), [0.42, 0.42, 0.42], 'steeldk', out, up, norm(cross(out, up)));
      }
      box(at(12.4), [0.3, 0.5, 0.3], 'steeldk', edge, up, flat);
    },
  };

  // ---------- assemble ----------
  const SLOTS = { helm: helms, torso: torsos, arms, legs, shield: shields, weapon: weapons };
  // the weapon's own axes: x flat of the blade, y along it, z the cutting edge, from the middle of the hand
  if (sink || shared) return {
    lib, SLOTS, head: HY, R, L, grip: { at: hand, x: mul(flat, -1), y: up, z: edge, lift: 0 },
    tools: { bellShape, loop, drape, standIn, belt, scabbard, mailSkirt, outer, gauntlet, foot, thigh, onShield, shieldBody, sx, sz, hand, at, grip, blade, up, edge, flat, CHEST },
  };
  const man = (choice, x, tag) => Object.entries(SLOTS).map(([slot, variants]) => {
    const v = choice[slot];
    return part(tag ? `${tag}_${slot}_${v}` : `${slot}_${v}`, [x, 0, 0], () => {
      if (slot === 'arms' || slot === 'legs') { variants[v](R); variants[v](L); }
      else variants[v]();
      if (slot === 'torso' && v !== 'a') bellShape((u, y, t) => [-1.4 + u, (v === 'b' ? 20.4 : 19.2) + y, 2.75 + t], 0.7, 1.4, 'white');
    });
  });
  const tris = ms => ms.reduce((s, m) => s + Object.values(m.faces).reduce((t, f) => t + f.vertices.length - 2, 0), 0);
  const all = v => Object.fromEntries(Object.keys(SLOTS).map(k => [k, v]));

  const shots = repo + '/.shots/brevon_blockbench/stonewall/';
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

  // mixed men, rendered then thrown away
  const MIXES = [
    { helm: 'a', torso: 'b', arms: 'c', legs: 'b', shield: 'c', weapon: 'b' },
    { helm: 'b', torso: 'c', arms: 'a', legs: 'c', shield: 'b', weapon: 'c' },
    { helm: 'c', torso: 'a', arms: 'b', legs: 'a', shield: 'a', weapon: 'b' },
    { helm: 'b', torso: 'a', arms: 'c', legs: 'a', shield: 'c', weapon: 'a' },
    { helm: 'a', torso: 'c', arms: 'b', legs: 'b', shield: 'b', weapon: 'a' },
  ];
  const mixed = MIXES.flatMap((m, i) => man(m, (i - 2) * 18, 'mix' + i));
  shot('mixes', 1800, 800, [-1, 15, 0], [-0.25, 0.18, 1], 135);
  mixed.forEach(m => m.remove());

  const sets = ['a', 'b', 'c'].map((v, i) => man(all(v), (i - 1) * 20, ''));
  shot('sets', 1600, 1000, [-1, 15, 0], [-0.25, 0.18, 1], 108);
  shot('sets_back', 1600, 1000, [-1, 15, 0], [0.35, 0.18, -1], 108);

  //            what to look at, from where, how far
  const VIEW = {
    helm: [[0, 25.6, 0], [-0.5, 0.12, 0.85], 28],
    torso: [[0, 15.0, 0], [-0.45, 0.14, 0.9], 40],
    arms: [[0, 17.8, 0.8], [-0.2, 0.18, 1], 31],
    legs: [[0, 6.8, 0], [-0.6, 0.18, 0.8], 33],
    shield: [[4.3, 13.8, 5.0], [0.22, 0.08, 1], 44],
    weapon: [[-8.8, 18.5, 5.5], [-0.15, 0.05, 1], 36],
  };
  const every = sets.flat();
  Object.keys(SLOTS).forEach(slot => ['a', 'b', 'c'].forEach((v, i) => {
    every.forEach(m => m.visibility = m.name === `${slot}_${v}`);
    const [t, way, dist] = VIEW[slot];
    shot(`${slot}_${v}`, 460, 460, add(t, [(i - 1) * 20, 0, 0]), way, dist);
  }));
  every.forEach(m => m.visibility = true);
  Canvas.updateAll();
  renderer.dispose();
  renderer.forceContextLoss();

  const out = dir + 'production/brevon_stonewall.bbmodel';
  fs.writeFileSync(out, Codecs.project.compile());
  return { triangles: sets.map(tris), saved: out };
}
