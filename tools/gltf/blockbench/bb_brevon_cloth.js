// The pieces Brevon's other troops are cut from: the bell hat, hoods, smocks, quilted jacks, sleeves and hose.
// Evaluates to a function of the shared lib and the Stonewall Blade's module (for its neck drape, belt, boots...).
(lib, S) => {
  const { into, add, mul, cross, norm, mix, face, loft, ring, arc, limb, tube, box, plate, cloth } = lib;
  const { drape, loop, standIn, belt, scabbard, gauntlet, foot, CHEST } = S.tools;
  const HY = S.head;

  /// The bell hat over a coif or hood, the face bare. Brim, band and fittings are what tell the ranks apart.
  const bellHat = ({ coif = 'mail', shell = 'steel', band = 'blue', brim = 2.95, brimY = 0.75, under = 'steeldk', nasal = false,
    cheeks = null, tuft = null, rivets = false, knob = true, segments = null, slits = false } = {}) => {
    standIn();
    loft([arc(HY - 2.2, 2.34, 48, 312, 10), arc(HY - 0.2, 2.40, 48, 312, 10), arc(HY + 1.1, 2.36, 48, 312, 10)], coif, { closed: false });
    // the front dips under the chin, or the game's face loses its mouth
    loft([ring(HY - 3.0, 2.30, 2.34), ring(HY - 1.4, 2.34, 2.40).map(([x, y, z]) => [x, y - Math.max(0, z / 2.4) ** 2, z])], coif);
    drape(HY - 2.5, coif);
    const crown = [[brimY, brim], [brimY + 0.4, 2.52], [2.3, 2.32], [3.15, 1.75], [3.75, 0.65]];
    loft(crown.map(([y, r]) => ring(HY + y, r, r)), (i, j) => i === 1 ? band : segments && j % 2 ? segments : shell, { capB: shell });
    loft([ring(HY + brimY, brim, brim), ring(HY + brimY - 0.2, brim - 0.15, brim - 0.15), ring(HY + brimY + 0.12, 2.15, 2.15)], under);
    if (nasal) box([0, HY + 0.2, 2.62], [0.28, 0.95, 0.13], shell);
    if (cheeks) for (const s of [-1, 1]) plate([[2.1, 0.8], [0.1, 0.8], [-0.1, -1.4], [0.9, -2.1], [1.9, -1.0]], (z, y, t) => [s * 2.52 + t, HY + y, z], 0.14, cheeks, under);
    if (rivets) ring(HY + brimY + 0.14, brim - 0.3, brim - 0.3).forEach(p => box(p, [0.17, 0.17, 0.17], under));
    if (slits) for (const x of [-0.9, 0.9]) box([x, HY + brimY + 0.2, brim - 0.55], [0.62, 0.13, 0.3], 'black');
    if (tuft) tube([[0, HY + 3.9, 0], [0, HY + 5.4, -0.2], [0, HY + 5.7, -1.6], [0, HY + 4.3, -2.9]], [0.4, 0.75, 0.6, 0.1], tuft, 6, { capA: tuft });
    else if (knob) loop(3.95);
  };

  /// The levy's blue hood with its shoulder cape.
  const hood = ({ point = false, tail = false, dags = false, hat = false } = {}) => {
    standIn();
    loft([arc(HY - 1.5, 2.36, 48, 312, 10), arc(HY - 0.2, 2.44, 48, 312, 10), arc(HY + 1.2, 2.42, 48, 312, 10)], 'blue', { closed: false });
    loft([ring(HY + 1.15, 2.45, 2.5), ring(HY + 2.15, 2.15, 2.2), ring(HY + 2.8, 1.35, 1.4), ring(HY + 3.05, 0.35, 0.4)], 'blue', { capB: 'blue' });
    loft([arc(HY + 1.1, 2.56, -62, 62, 6), arc(HY + 1.5, 2.58, -62, 62, 6)], 'navy', { closed: false });
    loft([ring(HY - 3.0, 2.30, 2.34), ring(HY - 1.4, 2.36, 2.42)], 'blue');
    const was = into('collar');
    loft([ring(HY - 2.5, 2.34, 2.38), ring(22.0, 3.45, 2.75), ring(20.4, 4.50, 3.00)], 'blue');
    loft([ring(20.4, 4.53, 3.03), ring(20.05, 4.46, 2.97)], 'navy');
    if (dags) {
      const hem = ring(20.1, 4.46, 2.97);
      hem.forEach((p, j) => {
        const q = hem[(j + 1) % hem.length], m = mix(p, q, 0.5);
        face([p, q, [m[0] * 1.06, 18.7, m[2] * 1.06]], 'blue', [0, 19.5, 0]);
      });
    }
    into(was);
    if (point) tube([[0, HY + 2.7, -0.6], [0, HY + 3.0, -2.1], [0, HY + 1.7, -3.4]], [0.95, 0.55, 0.12], 'blue', 6);
    if (tail) tube([[0, HY + 2.4, -1.4], [0, HY + 0.5, -3.4], [0.3, HY - 2.8, -3.7], [0.5, HY - 6.0, -3.5]], [0.75, 0.6, 0.45, 0.2], 'blue', 6);
    if (hat) {
      loft([[1.2, 4.3], [1.55, 2.75], [2.8, 2.45], [3.65, 1.7], [4.05, 0.6]].map(([y, r]) => ring(HY + y, r, r)), i => i === 1 ? 'russet' : 'linen', { capB: 'linen' });
      loft([ring(HY + 1.2, 4.3, 4.3), ring(HY + 1.35, 2.3, 2.3)], 'russet');
    }
  };

  /// A ring tilted across the chest, for a strap or sash.
  const strap = (s, mat, g = 0.22) => {
    const at = dy => ring(0, 3.2 + g, 2.42 + g).map(p => [p[0], 18.0 + s * p[0] * 0.66 + dy, p[2]]);
    loft([at(-0.38), at(0.38)], mat);
  };

  /// The levy's undyed smock, a cord for a belt.
  const smock = ({ vest = false, sash = null, bag = false, patch = false } = {}) => {
    loft(CHEST.map(([y, x, z]) => ring(y, x * 0.97, z * 0.97)), 'linen', { capB: 'linen' });
    loft([[14.4, 2.85, 2.05], [11.6, 3.50, 2.60], [8.8, 3.92, 2.92]].map(([y, x, z]) => ring(y, x, z)), 'linen');
    loft([ring(8.9, 3.94, 2.94), ring(8.45, 4.02, 3.0)], 'russet');
    box([0, 21.3, 2.1], [0.2, 0.9, 0.14], 'russet');
    if (vest) {
      loft(CHEST.slice(0, 5).map(([y, x, z]) => ring(y, x + 0.12, z + 0.12)), (i, j) => j === 11 ? 'linen' : 'leather');
      loft([[14.4, 3.0, 2.2], [12.0, 3.6, 2.7]].map(([y, x, z]) => ring(y, x, z)), (i, j) => j === 11 ? 'linen' : 'leather');
      for (const y of [16.4, 18.0, 19.6]) box([0, y, 2.5], [0.75, 0.14, 0.14], 'leatherdk');
    }
    if (sash) strap(1, sash, 0.16);
    if (patch) {
      box([1.7, 11.2, 2.75], [0.75, 0.85, 0.14], 'russet');
      box([-1.5, 17.2, 2.3], [0.6, 0.55, 0.14], 'russet');
    }
    const was = into('belt');
    loft([ring(14.05, 3.0, 2.18), ring(14.6, 3.0, 2.18)], vest ? 'leatherdk' : 'russet');
    tube([[0.7, 14.2, 2.3], [0.9, 12.4, 2.75], [1.0, 11.2, 2.9]], [0.22, 0.18, 0.28], 'russet', 5);
    if (bag) {
      box([3.1, 12.5, 0.9], [0.75, 1.25, 1.15], 'russet');
      box([3.15, 13.4, 0.9], [0.84, 0.45, 1.24], 'leatherdk');
    }
    into(was);
  };

  /// A quilted jack: stripes of two cloths, with a tabard or crossed straps over it.
  const gambeson = ({ a = 'blue', b = 'navy', hem = 'white', tabard = null, straps = false, sword = false } = {}) => {
    const quilt = (i, j) => j % 2 ? b : a;
    loft(CHEST.map(([y, x, z]) => ring(y, x, z)), quilt, { capB: a });
    loft([[14.4, 2.95, 2.10], [12.2, 3.45, 2.50], [10.2, 3.78, 2.75]].map(([y, x, z]) => ring(y, x, z)), quilt);
    if (hem) loft([ring(10.55, 3.82, 2.79), ring(10.05, 3.90, 2.86)], hem);
    loft([ring(21.5, 3.25, 2.25), ring(22.6, 2.4, 1.75)], b);
    if (tabard) for (const s of [1, -1]) {
      const rows = [[21.0, 1.55, 2.36], [19.1, 1.85, 2.66], [17.0, 1.80, 2.58], [15.0, 1.85, 2.55], [12.0, 2.10, 2.90], [9.4, 2.30, 3.10]];
      cloth(rows.map(([y, w, z]) => [-1, -0.34, 0.34, 1].map(u => [u * w, y, s * (z - u * u * 0.3)])), i => i === 4 ? 'white' : tabard, [0, 0, s], 0.1, 'navy');
    }
    if (straps) for (const s of [-1, 1]) strap(s, 'leather');
    belt();
    if (sword) scabbard();
  };

  /// A hand without a glove.
  const bareHand = J => {
    into('farm');
    const d = norm(lib.sub(J.wrist, J.elbow)), h = add(J.wrist, mul(d, 0.72));
    const x = norm(cross([0, 1, 0], d)), y = norm(cross(d, x));
    box(h, [0.60, 0.68, 0.80], 'skin', x, y, d);
    box(add(h, add(mul(x, -J.side * 0.68), mul(y, 0.3))), [0.22, 0.28, 0.52], 'skin', x, y, d);
  };

  /// A cloth sleeve: a and b the quilting, fore the forearm's own stuff.
  const sleeve = (J, { a = 'blue', b = 'navy', fore = a, bracer = null, glove = true, patch = null, puff = 1, roll = false } = {}) => {
    limb(J.shoulder, J.elbow, [[-0.10, 0.55], [0.06, 1.40 * puff], [0.40, 1.36 * puff], [0.75, 1.12], [1.05, 0.98]], (i, j) => j % 2 ? b : a, 8, { capA: a, capB: a });
    if (patch) limb(J.shoulder, J.elbow, [[0.55, 1.34], [0.74, 1.28]], patch);
    into('farm');
    limb(J.elbow, J.wrist, [[-0.06, 0.95], [0.25, 1.08], [0.62, 0.88], [0.98, 0.66]], fore, 8, { capA: fore });
    if (roll) limb(J.elbow, J.wrist, [[-0.08, 1.16], [0.16, 1.28]], a, 8, { capA: a });
    if (bracer) {
      limb(J.elbow, J.wrist, [[0.34, 1.16], [0.96, 0.90]], bracer, 8, { capA: bracer });
      for (const t of [0.46, 0.70]) limb(J.elbow, J.wrist, [[t, 1.26 - t * 0.3], [t + 0.07, 1.24 - t * 0.3]], 'leatherdk');
    }
    if (glove) gauntlet(J); else bareHand(J);
  };

  /// Hose and shoes: wrapped, patched or booted.
  const hose = (J, { leg = 'russet', shin = leg, wraps = null, boot = false, knee = null } = {}) => {
    limb(J.hip, J.knee, [[-0.05, 1.40], [0.20, 1.55], [0.65, 1.25], [1.04, 1.02]], leg, 8, { capA: leg, capB: leg });
    if (knee) box(add(J.knee, [0, 0.1, 1.05]), [0.72, 0.68, 0.2], knee);
    into('shin');
    limb(J.knee, J.ankle, [[-0.04, 1.04], [0.25, 1.10], [0.80, 0.80], [1.16, 0.80]], shin, 8, { capA: shin });
    if (wraps) for (const t of [0.34, 0.52, 0.70, 0.88]) limb(J.knee, J.ankle, [[t, 1.26 - t * 0.36], [t + 0.09, 1.23 - t * 0.36]], wraps);
    if (boot) {
      limb(J.knee, J.ankle, [[0.50, 1.28], [0.76, 1.04], [1.16, 0.95]], 'leather');
      limb(J.knee, J.ankle, [[0.46, 1.42], [0.58, 1.38]], 'leatherdk', 8, { capA: 'leatherdk' });
    }
    foot(J);
  };

  return { bellHat, hood, strap, smock, gambeson, sleeve, bareHand, hose };
}
