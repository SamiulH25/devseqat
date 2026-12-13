// Skar's axe and shield line (docs/pre-demo/TROOP_DESIGN.md): Sleet Runner (`sleet`) and Hailbreaker. Shared pieces
// come from gen_skar.js. Called with a kit's name by preview_skar.js; returns its three of every part.
// The tusks on the shields stand in for the company's arms.
async (repo, sink, shared, name) => {
  const fs = requireNativeModule('fs');
  const dir = repo + '/tools/gltf/blockbench/';
  const load = f => eval(fs.readFileSync(dir + f, 'utf8'));
  const lib = shared ?? load('bb_brevon_lib.js')(sink);
  const S = await load('gen_skar.js')(repo, sink, lib, 'gatesplitter');
  const { into, add, sub, mul, norm, mix, mean, face, loft, ring, arc, limb, tube, box, cloth } = lib;
  const {
    held, mirrored, tusk, pelt, standIn, dome, cheeks, back, chest, belt, skirt, flap, strap, shoulderPelt, mantle,
    fist, bare, bracer, ringOn, boot, thigh, shin, wraps, furTop,
  } = S.tools;
  const HY = S.head, W = S.SLOTS;

  // ---------- the pose: shield forward, axe low at his side ----------
  const R = { ...S.R, elbow: [-6.3, 17.2, -0.4], wrist: [-6.7, 14.4, 2.2] };
  const L = { ...S.L, elbow: [6.1, 17.3, 0.4], wrist: [4.8, 16.2, 3.6] };
  const up = norm([-0.34, 0.74, 0.58]);
  const axe = held([-6.9, 13.9, 2.8], up, [-1, -0.4, 0.35]);

  // ================= heads =================
  /// A cloth hood with its short cape.
  const hood = (mat, trim, { fur = false, scarf = false } = {}) => {
    standIn();
    loft([arc(HY - 1.6, 2.5, 55, 305, 10), arc(HY - 0.2, 2.6, 55, 305, 10), arc(HY + 1.2, 2.56, 55, 305, 10)], mat, { closed: false });
    loft([ring(HY + 1.15, 2.6, 2.65), ring(HY + 2.3, 2.3, 2.35), ring(HY + 3.0, 1.45, 1.5), ring(HY + 3.3, 0.35, 0.4)], mat, { capB: mat });
    tube([[0, HY + 2.8, -0.8], [0, HY + 2.6, -2.6], [0, HY + 1.0, -3.9]], [1.0, 0.65, 0.12], mat, 6);
    if (fur) pelt([ring(HY + 1.0, 2.8, 2.85), ring(HY + 1.75, 2.75, 2.8)].reverse(), 'fur', 0.3);
    // the hem round the face, drawn up to a peak
    else mirrored(s => tube([[s * 2.1, HY - 1.7, 1.55], [s * 2.35, HY + 0.1, 1.7], [s * 1.75, HY + 1.6, 2.35], [0, HY + 2.25, 2.9]], [0.28, 0.32, 0.34, 0.3], trim, 5));
    if (scarf) loft([arc(HY - 2.6, 2.35, -80, 80, 6), arc(HY - 0.75, 2.5, -80, 80, 6)], trim, { closed: false });
    const was = into('collar');
    loft([ring(HY - 2.4, 2.5, 2.55), ring(22.0, 4.0, 3.0), ring(20.7, 4.7, 3.25)], mat);
    loft([ring(20.7, 4.73, 3.28), ring(20.25, 4.66, 3.22)], trim);
    into(was);
  };
  /// The short cloak that goes with the hood, ragged at the hips.
  const shortCloak = (mat, edge) => {
    const was = into('collar');
    const rows = [[22.0, 3.6, -2.9], [18.5, 4.2, -3.5], [15.0, 4.4, -3.9], [12.4, 4.5, -4.1]];
    cloth(rows.map(([y, w, z], i) => [-1, -0.6, -0.2, 0.2, 0.6, 1].map((u, j) => [u * w, y - (i === 3 && j % 2 ? 1.4 : 0), z + u * u * 0.9])), i => i === 2 ? edge : mat, [0, 0, -1], 0.3, edge);
    into(was);
  };

  // ================= round shields =================
  const yaw = sink ? 0 : 0.28, centre = sink ? [0, 0, 0.64] : [5.4, 15.6, 5.6];
  const sx = [Math.cos(yaw), 0, -Math.sin(yaw)], sz = [Math.sin(yaw), 0, Math.cos(yaw)];
  const onShield = (u, v, lift = 0) => add(centre, add(mul(sx, u), add([0, v, 0], mul(sz, lift - (u * u + v * v) * 0.028))));
  /// A domed disc of radius r. paintAt(band, sector) names each of its 16 sectors; band 0 is the middle.
  const disc = (r, paintAt, rim, thick = 0.5) => {
    const radii = [0.02, 0.34, 0.68, 0.9, 1].map(k => k * r);
    const p = (i, j, lift) => onShield(Math.cos(j * Math.PI / 8) * radii[i], Math.sin(j * Math.PI / 8) * radii[i], lift);
    for (let i = 0; i + 1 < radii.length; i++)
      for (let j = 0; j < 16; j++) {
        const front = [p(i, j, 0.35), p(i, j + 1, 0.35), p(i + 1, j + 1, 0.35), p(i + 1, j, 0.35)];
        face(front, paintAt(i, j), sub(mean(front), sz));
        const rear = [p(i, j, 0.35 - thick), p(i, j + 1, 0.35 - thick), p(i + 1, j + 1, 0.35 - thick), p(i + 1, j, 0.35 - thick)];
        face(rear, 'wood', add(mean(rear), sz));
      }
    const bar = Array.from({ length: 16 }, (_, j) => {
      const c = Math.cos(j * Math.PI / 8), s = Math.sin(j * Math.PI / 8);
      const q = (k, lift) => add(onShield(c * r, s * r, lift), add(mul(sx, c * k), [0, s * k, 0]));
      return [q(rim.width, 0.55), q(-rim.width, 0.65), q(-rim.width, -0.35), q(rim.width, -0.35)];
    });
    loft([...bar, bar[0]], rim.mat);
    for (const v of [1.4, -1.2]) box(onShield(0, v, -0.65), [1.7, 0.28, 0.22], 'leatherdk', sx, [0, 1, 0], sz);
    if (!sink) return;
    // where the game lays the company's arms
    const was = into('shieldarms');
    const a = r - 1.0, cols = [-1, -0.6, -0.2, 0.2, 0.6, 1];
    const q = (i, j) => { const v = cols[i] * a * 0.8, w = Math.sqrt(a * a - v * v); return onShield(cols[j] * w, v, 0.72); };
    for (let i = 0; i < 5; i++)
      for (let j = 0; j < 5; j++) {
        const quad = [q(i, j), q(i, j + 1), q(i + 1, j + 1), q(i + 1, j)];
        face(quad, 'white', sub(quad[0], sz));
      }
    into(was);
  };
  const boss = (r, mat = 'iron') => limb(onShield(0, 0, 0.3), onShield(0, 0, 0.3 + r * 1.05), [[0, r], [0.4, r * 0.82], [0.8, r * 0.5], [1, 0.08]], mat, 10, { capB: mat });
  const studs = (n, r, mat = 'iron') => { for (let k = 0; k < n; k++) box(onShield(Math.cos(k * 2 * Math.PI / n) * r, Math.sin(k * 2 * Math.PI / n) * r, 0.5), [0.26, 0.26, 0.2], mat, sx, [0, 1, 0], sz); };
  /// A pair of tusks curling up round the boss: the preview's stand-in for the arms.
  const sign = (r, lift = 0.75) => sink || mirrored(s => tube([onShield(s * 0.4, -r * 0.62, lift), onShield(s * r * 0.5, -r * 0.5, lift), onShield(s * r * 0.64, -r * 0.05, lift), onShield(s * r * 0.45, r * 0.52, lift)], [0.55, 0.5, 0.36, 0.06], 'bone', 6));

  // ================= hand axes =================
  const haft = (o = {}) => axe.haft(8.8, { from: -2.6, grips: [-1.1], r: 0.44, band: null, ...o });
  const bearded = (k = 1) => {
    axe.head([[0.2, 8.6], [2.8 * k, 9.2], [3.9 * k, 6.4], [3.4 * k, 3.0], [2.0 * k, 5.4], [0.2, 6.0]]);
    axe.bright([[2.8 * k, 9.2], [3.9 * k, 6.4], [3.4 * k, 3.0]]);
  };
  const hooked = (k = 1) => {
    axe.head([[0.2, 8.4], [2.0 * k, 8.8], [3.0 * k, 11.4], [4.2 * k, 7.8], [3.6 * k, 4.6], [1.8 * k, 5.8], [0.2, 5.8]]);
    axe.bright([[3.0 * k, 11.4], [4.2 * k, 7.8], [3.6 * k, 4.6]]);
  };

  // ===================================================== Sleet Runner: short hooded cloak, light round shield, hand axe
  const runnerCoat = (mat, hem) => { chest(mat, -0.05); skirt(mat, 10.4, 0.96); loft([ring(10.85, 3.9, 2.86), ring(10.35, 3.98, 2.92)], hem); };
  const light = { mat: 'leather', width: 0.3 };
  const sleet = {
    helm: {
      a: () => hood('blue', 'navy'),
      b: () => hood('blue', 'navy', { fur: true }),
      c: () => hood('navy', 'blue', { scarf: true }),
    },
    torso: {
      a: () => { runnerCoat('leather', 'blue'); strap(1, 'leatherdk', 0.15, 0.35); belt(); shortCloak('blue', 'navy'); },
      b: () => { runnerCoat('hide', 'leatherdk'); strap(-1, 'blue', 0.18, 0.7); belt('leather'); shortCloak('blue', 'navy'); },
      c: () => { runnerCoat('linen', 'blue'); chest('leather', 0.14, 0, 4); belt('hide'); shortCloak('navy', 'blue'); },
    },
    arms: {
      a: J => { bare(J); bracer(J, 'leather', 'leatherdk', 0.46); fist(J); },
      b: J => { bare(J); ringOn(J, 0.46, 'blue'); bracer(J, 'hide', 'leatherdk', 0.50); fist(J); },
      c: J => { bare(J); into('farm'); for (const t of [0.40, 0.57, 0.74]) limb(J.elbow, J.wrist, [[t, 1.50 - t * 0.6], [t + 0.12, 1.43 - t * 0.6]], 'linen'); fist(J); },
    },
    legs: {
      a: J => { thigh(J, 'navy', 0.9); shin(J, 'navy'); wraps(J, 'leather'); boot(J, 'leather'); },
      b: J => { thigh(J, 'hide', 0.9); shin(J, 'leather'); furTop(J, 'fur'); boot(J, 'leather'); },
      c: J => { thigh(J, 'russet', 0.9); shin(J, 'russet'); wraps(J, 'linen'); boot(J, 'leatherdk'); },
    },
    shield: {
      a: () => { disc(4.9, (i, j) => (j >> 2) % 2 ? 'navy' : 'blue', light); boss(1.1); sign(4.9); },
      b: () => { disc(4.9, i => i === 2 ? 'navy' : 'blue', light); boss(1.0); studs(8, 4.1); sign(4.4); },
      c: () => { disc(4.9, (i, j) => j < 8 ? 'blue' : 'wood', light); boss(1.0); sign(4.9); },
    },
    weapon: {
      a: () => { haft(); bearded(0.9); },
      b: () => { haft({ wrap: 'hide' }); hooked(0.85); },
      c: () => { haft(); axe.head([[0.2, 8.6], [2.9, 9.4], [3.2, 6.8], [2.5, 4.8], [0.2, 6.2]]); axe.bright([[2.9, 9.4], [3.2, 6.8], [2.5, 4.8]]); tusk(axe.at(7.4, -0.3), mul(axe.edge, -1.3), mul(up, 1.5), 0.32, 'iron'); },
    },
  };

  // ===================================================== Hailbreaker: big iron-rimmed round shield, thick fur over mail
  const iron = { mat: 'iron', width: 0.55 };
  const mailed = (low = 9.2) => { chest('mail'); skirt('mail', low); loft([ring(low + 0.45, 4.12, 3.02), ring(low - 0.1, 4.2, 3.08)], 'leather'); };
  const hailbreaker = {
    helm: {
      a: () => { standIn(); dome('iron', 'blue'); back('mail', -3.2); cheeks(0.8, 2.0); box([0, HY + 0.1, 2.65], [0.26, 0.9, 0.14], 'iron'); },
      b: () => {
        standIn(); dome('iron', 'iron'); back('mail', -3.2);
        pelt([ring(HY + 1.1, 2.85, 2.85), ring(HY + 2.0, 3.0, 3.0), ring(HY + 2.35, 2.45, 2.45)].reverse(), 'fur', 0.35);
        for (const x of [-0.8, 0.8]) loft([ring(HY - 0.25, 0.75, 0.2, 8, x, 2.5), ring(HY + 0.05, 0.75, 0.2, 8, x, 2.5)], 'iron');
        cheeks(0.5, 1.3, 'iron', 'iron');
      },
      c: () => { standIn(); dome('iron', 'leather'); back('hide', -3.0); cheeks(1.2, 2.6); tube([[0, HY + 0.8, 2.65], [0, HY + 2.9, 1.9], [0, HY + 3.85, 0], [0, HY + 2.9, -1.9], [0, HY + 0.8, -2.65]], [0.3, 0.3, 0.36, 0.3, 0.3], 'iron', 6); },
    },
    torso: {
      a: () => { mailed(); flap(1, 'blue', 'leather', 7.6); belt(); mantle('fur', 0.98); },
      b: () => { mailed(8.6); strap(1, 'blue', 0.34, 0.75); belt('hide'); mantle('fur', 1.06); },
      c: () => { mailed(); flap(1, 'blue', 'leather', 8.0, 1.6); flap(-1, 'blue', 'leather', 8.0); belt(); mantle('hide', 0.94); shoulderPelt(1, 'fur'); shoulderPelt(-1, 'fur'); },
    },
    arms: {
      a: J => { bare(J); into('uarm'); limb(J.shoulder, J.elbow, [[-0.14, 0.7], [0.06, 1.85], [0.62, 1.68]], 'mail', 8, { capA: 'mail' }); ringOn(J, 0.58, 'leather', 1.76); bracer(J, 'iron', 'leather'); fist(J, 'leather'); },
      b: J => { bare(J); into('pad'); pelt([lib.around(mix(J.shoulder, J.elbow, -0.28), sub(J.shoulder, J.elbow), 0.6, 10), lib.around(mix(J.shoulder, J.elbow, 0.0), sub(J.shoulder, J.elbow), 2.0, 10), lib.around(mix(J.shoulder, J.elbow, 0.34), sub(J.shoulder, J.elbow), 2.05, 10)], 'fur', 0.9); bracer(J, 'leather', 'leatherdk', 0.30); fist(J, 'leather'); },
      c: W.arms.a,
    },
    legs: {
      a: J => { thigh(J, 'mail'); shin(J, 'leather'); furTop(J, 'fur'); boot(J, 'leather'); },
      b: W.legs.c,
      c: J => { thigh(J, 'navy'); shin(J, 'mail'); wraps(J, 'leather'); furTop(J, 'fur'); boot(J, 'leatherdk'); },
    },
    shield: {
      a: () => { disc(6.8, (i, j) => (j >> 2) % 2 ? 'navy' : 'blue', iron); boss(1.7); studs(12, 5.6); sign(6.0); },
      // two iron bands crossed
      b: () => {
        disc(6.8, () => 'blue', iron); boss(1.6);
        for (const [du, dv] of [[1, 0], [0, 1]]) for (let k = -5; k < 5; k++) tube([onShield(du * k * 1.25, dv * k * 1.25, 0.5), onShield(du * (k + 1) * 1.25, dv * (k + 1) * 1.25, 0.5)], [0.42, 0.42], 'iron', 4);
        sign(5.4, 0.95);
      },
      // tusks standing out of the rim
      c: () => {
        disc(6.6, i => i === 2 ? 'navy' : 'blue', iron); boss(1.9, 'bone');
        for (const a of [0.6, 2.54, 3.74, 5.68]) tusk(onShield(Math.cos(a) * 6.4, Math.sin(a) * 6.4, 0.4), add(mul(sx, Math.cos(a) * 1.8), [0, Math.sin(a) * 1.8, 0]), mul(sz, 2.0), 0.55);
        sign(5.6);
      },
    },
    weapon: {
      a: () => { haft(); bearded(1.15); },
      b: () => { haft(); hooked(1.1); limb(axe.at(8.6), axe.at(10.4), [[0, 0.4], [1, 0.04]], 'iron', 4); },
      c: () => { haft({ wrap: 'hide' }); bearded(1.05); tusk(axe.at(7.2, -0.4), mul(axe.edge, -1.9), mul(up, 2.2), 0.45); },
    },
  };

  const KITS = { sleet, hailbreaker };
  return { lib, SLOTS: KITS[name], head: HY, R, L, grip: axe.grip };
}
