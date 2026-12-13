// The Holtmen, Skar's forest people (docs/pre-demo/TROOP_DESIGN.md): trap spearmen in antler masks and shaggy
// pine-green cloaks, no metal armour. Snare Setter (`snare`), Deadfall Stalker (`deadfall`) and Widowmaker.
// Shared pieces come from gen_skar.js. Called with a kit's name by preview_skar.js; returns its three of every part.
async (repo, sink, shared, name) => {
  const fs = requireNativeModule('fs');
  const dir = repo + '/tools/gltf/blockbench/';
  const load = f => eval(fs.readFileSync(dir + f, 'utf8'));
  const lib = shared ?? load('bb_brevon_lib.js')(sink);
  const S = await load('gen_skar.js')(repo, sink, lib, 'gatesplitter');
  const { paint, speckle, into, add, sub, mul, norm, mix, face, loft, ring, arc, limb, tube, box, cloth } = lib;
  const {
    held, twoHand, mirrored, outer, tusk, pelt, standIn, back, chest, belt, skirt, strap, shoulderPelt,
    fist, bare, bracer, ringOn, boot, thigh, shin, wraps, furTop,
  } = S.tools;
  const HY = S.head;

  // pine-green shag, the same in every army
  if (!lib.mossPainted) {
    lib.mossPainted = true;
    let s = 37;
    const r = n => (s = (s * 16807) % 2147483647) % n;
    paint('moss', 'm0_moss', '#3c4a2e', px => {
      for (let i = 0; i < 460; i++) { const x = r(64), y = r(64), k = [0.6, 0.78, 1.25, 1.5][r(4)]; px(x, y, k, 1, 3 + r(4)); px((x + 1) % 64, y + 2, k, 1, 2); }
      speckle(px, 60, [0.7, 1.35]);
    });
    if (!sink) await new Promise(done => setTimeout(done, 800)); // the textures load on their own time
  }

  const spear = held(twoHand.hand, twoHand.up);

  // ================= heads =================
  /// One antler, `s` the side; `big` its reach, `tines` how many points it throws.
  const antler = (s, big, tines) => {
    const base = [s * 1.7, HY + 2.2, 0.2];
    const pts = [base, add(base, mul([s * 1.5, 1.7, -0.3], big)), add(base, mul([s * 2.2, 3.6, 0.1], big)), add(base, mul([s * 1.5, 5.2, 0.9], big))];
    tube(pts, [0.5, 0.4, 0.28, 0.05], 'bone', 6, { capA: 'bone' });
    const tine = (from, to) => limb(from, add(from, mul(to, big)), [[0, 0.28], [1, 0.03]], 'bone', 5);
    if (tines > 0) tine(pts[1], [s * 0.2, 1.6, 1.5]);
    if (tines > 1) tine(pts[2], [s * 1.7, 0.9, 0.2]);
    if (tines > 2) { tine(pts[2], [-s * 0.9, 1.7, 0.2]); tine(mix(pts[0], pts[1], 0.55), [s * 1.8, 0.4, 0.6]); }
  };
  /// The shaggy hood every Holtman wears under his horns.
  const shagHood = () => {
    back('moss', -2.8);
    loft([arc(HY - 1.8, 2.7, 58, 302, 10), arc(HY - 0.2, 2.82, 58, 302, 10), arc(HY + 1.2, 2.76, 58, 302, 10)], 'moss', { closed: false });
    loft([ring(HY + 1.15, 2.8, 2.85), ring(HY + 2.4, 2.45, 2.5), ring(HY + 3.15, 1.55, 1.6), ring(HY + 3.45, 0.4, 0.45)], 'moss', { capB: 'moss' });
    const was = into('collar');
    pelt([ring(HY - 2.2, 2.75, 2.75, 14), ring(21.8, 4.3, 3.2, 14), ring(20.8, 4.65, 3.4, 14)], 'moss', 1.1);
    into(was);
  };
  /// A stag's skull over the face: long, with dark sockets.
  const skullMask = () => {
    const sect = ([y, w, z, d]) => [[-w, HY + y, z - 0.5], [-w * 0.5, HY + y, z + d], [w * 0.5, HY + y, z + d], [w, HY + y, z - 0.5]];
    loft([[1.7, 1.7, 2.5, 0.25], [0.7, 2.05, 2.6, 0.4], [-0.5, 1.4, 2.65, 0.5], [-1.9, 0.75, 2.8, 0.5], [-3.0, 0.55, 2.95, 0.35]].map(sect), 'bone', { closed: false });
    mirrored(s => box([s * 0.95, HY + 0.2, 3.02], [0.45, 0.36, 0.14], 'black'));
    for (const x of [-0.22, 0.22]) box([x, HY - 2.55, 3.38], [0.11, 0.34, 0.1], 'black');
  };
  /// A flat carved face with slits to see through.
  const carvedMask = () => {
    loft([arc(HY - 2.1, 2.25, -48, 48, 6), arc(HY - 0.9, 2.5, -62, 62, 6), arc(HY + 0.5, 2.55, -62, 62, 6), arc(HY + 1.4, 2.4, -50, 50, 6)], 'bone', { closed: false });
    mirrored(s => { box([s * 0.85, HY + 0.25, 2.52], [0.55, 0.15, 0.14], 'black'); box([s * 1.5, HY - 0.7, 2.25], [0.12, 0.75, 0.14], 'moss'); });
    box([0, HY - 1.3, 2.5], [0.7, 0.13, 0.14], 'black');
  };
  /// Bone over the eyes only; his own mouth and beard below.
  const halfMask = () => {
    standIn();
    loft([arc(HY - 0.35, 2.45, -66, 66, 8), arc(HY + 0.7, 2.55, -66, 66, 8), arc(HY + 1.3, 2.45, -66, 66, 8)], 'bone', { closed: false });
    mirrored(s => box([s * 0.85, HY + 0.25, 2.52], [0.42, 0.24, 0.14], 'black'));
    box([0, HY - 0.6, 2.5], [0.28, 0.5, 0.14], 'bone');
  };
  const helmsFor = (big, tines) => {
    const horned = face => () => { shagHood(); face(); mirrored(s => antler(s, big, tines)); };
    return { a: horned(skullMask), b: horned(carvedMask), c: horned(halfMask) };
  };

  // ================= trapper's gear =================
  /// A weighted net bundled at the left hip.
  const netAtHip = (wide = 1) => {
    const was = into('belt');
    const at = (u, v) => [3.55 + v * 0.14 + Math.sin(u * 3) * 0.2, 13.8 - v * 5.2, 1.9 - u * 2.6 * wide];
    for (let k = 0; k <= 4; k++) {
      tube([at(k / 4 - 0.5, 0), at(k / 4 - 0.5 + 0.12, 0.5), at(k / 4 - 0.5, 1)], [0.17, 0.17, 0.17], 'linen', 4);
      tube([at(-0.5, k / 4), at(0, k / 4 + 0.1), at(0.5, k / 4)], [0.17, 0.17, 0.17], 'linen', 4);
      box(at(k / 4 - 0.5, 1.07), [0.3, 0.36, 0.3], 'bone');
    }
    into(was);
  };
  /// A coil of snare cord at the right hip.
  const coil = () => {
    const was = into('belt');
    for (const [r, x] of [[1.35, -3.75], [1.05, -4.0]]) {
      const hoop = Array.from({ length: 11 }, (_, k) => [x, 12.4 + Math.cos(k * Math.PI / 5) * r, 0.9 + Math.sin(k * Math.PI / 5) * r]);
      tube(hoop, hoop.map(() => 0.24), 'linen', 4);
    }
    box([-3.55, 13.7, 0.9], [0.28, 0.5, 0.4], 'leatherdk');
    into(was);
  };
  /// A net thrown back over one shoulder.
  const netOverShoulder = () => {
    const was = into('collar');
    const at = (u, v) => [2.2 + u * 2.4, 23.2 - v * 5.6 - u * u * 1.6, 2.2 + Math.sin(v * Math.PI) * 1.9];
    for (let k = 0; k <= 4; k++) {
      tube([0, 0.25, 0.5, 0.75, 1].map(v => at(k / 2 - 1, v)), [0.16, 0.16, 0.16, 0.16, 0.16], 'linen', 4);
      tube([-1, -0.5, 0, 0.5, 1].map(u => at(u, k / 4)), [0.16, 0.16, 0.16, 0.16, 0.16], 'linen', 4);
    }
    for (const u of [-1, -0.5, 0, 0.5, 1]) box(at(u, 1.06), [0.3, 0.36, 0.3], 'bone');
    into(was);
  };
  /// The shaggy cloak, ragged at the hem; `low` where it ends.
  const shagCloak = low => {
    const was = into('collar');
    const rows = [[22.4, 3.6, -2.8], [(22.4 + low) / 2 + 2, 4.5, -3.7], [(22.4 + low) / 2 - 2, 4.9, -4.2], [low, 5.2, -4.6]];
    const grid = rows.map(([y, w, z], i) => [-1, -0.6, -0.2, 0.2, 0.6, 1].map((u, j) => [u * w, y - (i === 3 && j % 2 ? 1.5 : 0), z + u * u * 1.1]));
    cloth(grid, 'moss', [0, 0, -1], 0.35);
    // tatters over it, row on row
    if (sink?.level !== 2) for (const i of [1, 2, 3]) for (let j = 0; j < 5; j++) {
      const p = grid[i][j], q = grid[i][j + 1], m = mix(p, q, 0.5);
      face([add(p, [0, 0, -0.3]), add(q, [0, 0, -0.3]), add(m, [0, -1.8, -0.75])], 'moss', add(m, [0, 0, 3]));
    }
    into(was);
  };
  const shirt = (mat, hem, low) => { chest(mat, -0.05); skirt(mat, low, 0.97); loft([ring(low + 0.45, 3.95, 2.9), ring(low - 0.05, 4.03, 2.96)], hem); };
  const wound = (J, mat, from = 0.3) => { into('farm'); for (let t = from; t < 0.92; t += 0.17) limb(J.elbow, J.wrist, [[t, 1.50 - t * 0.6], [t + 0.12, 1.43 - t * 0.6]], mat); };
  const toothCord = () => {
    const was = into('collar');
    for (let k = -3; k <= 3; k++) {
      const a = k * 0.27, p = [Math.sin(a) * 3.9, 20.2 + k * k * 0.2, Math.cos(a) * 3.35];
      limb(p, add(p, [Math.sin(a) * 0.3, -1.5, 0.35]), [[0, 0.3], [1, 0.03]], 'bone', 5, { capA: 'bone' });
    }
    into(was);
  };

  // ================= spears =================
  const shaft = (o = {}) => spear.haft(18.4, { from: -8.6, band: null, r: 0.42, butt: 'bone', ...o });
  const leaf = (len, w, mat = 'steel') => {
    limb(spear.at(18.2), spear.at(19.4), [[0, 0.6], [1, 0.48]], 'leather', 8);
    spear.head([[-0.5, 19.2], [-w, 19.2 + len * 0.35], [0, 19.2 + len], [w, 19.2 + len * 0.35], [0.5, 19.2]], mat, 'iron', 0.28);
  };
  /// Barbs that hook back down the shaft.
  const barbs = (reach, drop, v = 19.0, mat = 'bone', r = 0.42) => mirrored(s => tusk(spear.at(v, s * 0.4), mul(spear.edge, s * reach), mul(twoHand.up, -drop), r, mat));
  /// A forked head to pin a beast's neck.
  const fork = () => {
    limb(spear.at(18.0), spear.at(19.4), [[0, 0.7], [1, 0.7]], 'leather', 8);
    mirrored(s => tube([spear.at(19.0, s * 0.4), spear.at(20.8, s * 2.0), spear.at(24.4, s * 1.7), spear.at(26.0, s * 1.2)], [0.55, 0.48, 0.34, 0.05], 'bone', 6));
  };

  // ===================================================== Snare Setter: the first of them, cord at his hip
  const snare = {
    helm: helmsFor(0.55, 1),
    torso: {
      a: () => { shirt('hide', 'moss', 9.6); strap(1, 'blue', 0.16, 0.6); belt('leatherdk'); coil(); },
      b: () => { shirt('linen', 'blue', 9.2); strap(-1, 'leather', 0.16, 0.35); belt('leather'); coil(); shoulderPelt(1, 'moss'); },
      c: () => { shirt('russet', 'moss', 9.8); chest('hide', 0.14, 0, 4); strap(-1, 'blue', 0.34, 0.6); belt(); coil(); },
    },
    arms: {
      a: J => { bare(J); wound(J, 'linen', 0.48); fist(J); },
      b: J => { bare(J); ringOn(J, 0.46, 'blue'); wound(J, 'leather', 0.62); fist(J); },
      c: J => { bare(J); bracer(J, 'hide', 'leatherdk', 0.50); fist(J); },
    },
    legs: {
      a: J => { thigh(J, 'russet', 0.9); shin(J, 'russet'); wraps(J, 'linen'); boot(J, 'hide'); },
      b: J => { thigh(J, 'navy', 0.9); shin(J, 'hide'); wraps(J, 'leatherdk'); boot(J, 'leather'); },
      c: J => { thigh(J, 'hide', 0.9); shin(J, 'leather'); furTop(J, 'moss'); boot(J, 'leather'); },
    },
    weapon: {
      a: () => { shaft(); leaf(5.4, 1.2); },
      b: () => { shaft({ wrap: 'hide' }); leaf(4.8, 1.0, 'bone'); barbs(1.3, 1.5); },
      c: () => { shaft(); leaf(6.0, 1.0); limb(spear.at(17.0, -1.6), spear.at(17.0, 1.6), [[0, 0.3], [1, 0.3]], 'wood', 6); },
    },
  };

  // ===================================================== Deadfall Stalker: shaggy half cloak, net at his hip
  const deadfall = {
    helm: helmsFor(0.85, 2),
    torso: {
      a: () => { shirt('leather', 'moss', 9.4); strap(1, 'blue', 0.18, 0.6); belt(); netAtHip(); coil(); shagCloak(12.0); },
      b: () => { shirt('hide', 'leatherdk', 9.0); strap(-1, 'leatherdk', 0.16, 0.35); strap(1, 'blue', 0.24, 0.45); belt('leather'); netAtHip(); toothCord(); shagCloak(11.0); },
      c: () => { shirt('moss', 'leather', 9.6); chest('leather', 0.14, 0, 4); belt('blue'); netAtHip(1.15); shagCloak(12.6); },
    },
    arms: {
      a: J => { bare(J); wound(J, 'leather'); fist(J); },
      b: J => { bare(J); into('pad'); pelt([lib.around(mix(J.shoulder, J.elbow, -0.24), sub(J.shoulder, J.elbow), 0.55, 10), lib.around(mix(J.shoulder, J.elbow, 0.02), sub(J.shoulder, J.elbow), 1.85, 10), lib.around(mix(J.shoulder, J.elbow, 0.30), sub(J.shoulder, J.elbow), 1.9, 10)], 'moss', 0.9); bracer(J, 'hide', 'leatherdk', 0.36); fist(J, 'leather'); },
      c: J => { bare(J); ringOn(J, 0.44, 'blue'); bracer(J, 'leather', 'bone', 0.34); fist(J, 'leather'); },
    },
    legs: {
      a: J => { thigh(J, 'leatherdk', 0.92); shin(J, 'leather'); furTop(J, 'moss'); boot(J, 'leather'); },
      b: J => { thigh(J, 'hide', 0.92); shin(J, 'hide'); wraps(J, 'leatherdk'); boot(J, 'leatherdk'); },
      c: J => { thigh(J, 'navy', 0.92); shin(J, 'moss'); wraps(J, 'leather'); boot(J, 'leather'); },
    },
    weapon: {
      a: () => { shaft(); leaf(6.2, 1.3); barbs(1.7, 2.0); },
      b: () => { shaft({ wrap: 'hide' }); fork(); },
      c: () => { shaft(); leaf(7.0, 1.1, 'bone'); barbs(1.5, 1.7, 19.4); barbs(1.2, 1.4, 16.8); },
    },
  };

  // ===================================================== Widowmaker: great antlers, bone ribs, cloak to the calf
  const ribs = () => {
    for (const [y, w] of [[16.2, 2.3], [17.7, 2.7], [19.2, 3.0]]) mirrored(s => tube([[s * 0.3, y, 2.85], [s * w * 0.7, y + 0.25, 2.75], [s * (w + 0.6), y + 1.1, 1.65]], [0.4, 0.32, 0.07], 'bone', 5, { capA: 'bone' }));
    box([0, 18.1, 2.8], [0.36, 2.3, 0.2], 'bone');
  };
  const widowmaker = {
    helm: helmsFor(1.2, 3),
    torso: {
      a: () => { shirt('leatherdk', 'moss', 8.8); ribs(); strap(1, 'blue', 0.5, 0.4); belt(); netAtHip(1.15); netOverShoulder(); shagCloak(6.4); },
      b: () => { shirt('hide', 'moss', 8.4); chest('leather', 0.14, 0, 4); ribs(); belt('blue'); netAtHip(1.2); coil(); toothCord(); shagCloak(5.8); },
      c: () => { shirt('moss', 'bone', 8.6); strap(1, 'leather', 0.2, 0.55); strap(-1, 'blue', 0.28, 0.55); belt('leather'); netAtHip(); netOverShoulder(); toothCord(); shagCloak(6.0); },
    },
    arms: {
      a: J => { bare(J); into('pad'); pelt([lib.around(mix(J.shoulder, J.elbow, -0.28), sub(J.shoulder, J.elbow), 0.6, 10), lib.around(mix(J.shoulder, J.elbow, 0.02), sub(J.shoulder, J.elbow), 2.1, 10), lib.around(mix(J.shoulder, J.elbow, 0.36), sub(J.shoulder, J.elbow), 2.15, 10)], 'moss', 1.1); bracer(J, 'leather', 'bone', 0.26); for (const s of outer(J)) { into('pad'); tusk(add(J.shoulder, [s * 1.7, 0.6, 0]), [s * 1.5, 0, 0], [0, 2.4, 0], 0.44); } fist(J, 'leather'); },
      b: J => { bare(J); ringOn(J, 0.42, 'bone', 1.72); ringOn(J, 0.60, 'blue', 1.64); bracer(J, 'hide', 'bone', 0.28); fist(J, 'leather'); },
      c: J => { bare(J); into('uarm'); limb(J.shoulder, J.elbow, [[-0.14, 0.7], [0.06, 1.8], [0.55, 1.68]], 'moss', 8, { capA: 'moss' }); wound(J, 'leatherdk', 0.22); for (const s of outer(J)) { into('farm'); tusk(add(mix(J.elbow, J.wrist, 0.3), [s * 1.3, 0, 0]), [s * 0.9, 0, 0], [0, 1.8, 0], 0.34); } fist(J, 'leather'); },
    },
    legs: {
      a: J => { thigh(J, 'leatherdk'); shin(J, 'moss'); wraps(J, 'leather'); furTop(J, 'moss'); boot(J, 'leatherdk'); },
      b: J => { thigh(J, 'hide'); shin(J, 'leather'); tusk(add(J.knee, [0, 0, 1.0]), [0, 0.1, 1.0], [0, 1.7, 0], 0.4); for (const t of [0.3, 0.52, 0.74]) limb(J.knee, J.ankle, [[t, 1.62 - t * 0.55], [t + 0.08, 1.59 - t * 0.55]], 'bone'); boot(J, 'leather'); },
      c: J => { thigh(J, 'moss'); shin(J, 'hide'); wraps(J, 'leatherdk'); furTop(J, 'moss'); boot(J, 'leather'); },
    },
    weapon: {
      // a long barbed spear, antler under the head
      a: () => { shaft({ r: 0.48 }); leaf(8.4, 1.6); barbs(2.4, 2.8); barbs(2.0, -2.2, 16.6); },
      // the great fork
      b: () => { shaft({ r: 0.48, wrap: 'hide' }); fork(); barbs(2.2, 2.4, 17.6); limb(spear.at(19.4), spear.at(23.2), [[0, 0.42], [1, 0.04]], 'iron', 4); },
      // a saw of teeth down one side of the point
      c: () => { shaft({ r: 0.48 }); leaf(9.0, 1.1, 'bone'); for (const v of [20.0, 21.8, 23.6]) tusk(spear.at(v, 0.7), mul(spear.edge, 1.5), mul(twoHand.up, -1.4), 0.36); barbs(2.1, 2.5, 18.4); },
    },
  };

  const KITS = { snare, deadfall, widowmaker };
  return { lib, SLOTS: KITS[name], head: HY, R: S.R, L: S.L, grip: spear.grip };
}
