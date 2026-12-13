// Tarn's kits: the pieces of the studies (gen_tarn_demo.js, gen_tarn_common.js) cut into the shared exporter's slots,
// standing straight, in three makes. Called by export_tarn_kits.js with a kit's name.
async (repo, sink, shared, name) => {
  const fs = requireNativeModule('fs');
  const load = f => eval(fs.readFileSync(repo + '/tools/gltf/blockbench/' + f + '.js', 'utf8'));
  const lib = shared ?? load('bb_brevon_lib')(sink);
  const T = load('gen_tarn_common')(repo, 'kit', lib);
  const K = T.K;
  const { into, loft, ring, limb, tube, box, plate, cloth, dye } = lib;
  const { archPts, horn } = K;
  const HEAD = 25.4;
  const grip = { at: [0, 0, 0], x: [-1, 0, 0], y: [0, 1, 0], z: [0, 0, 1], lift: 0 };

  /// Build, then move every new point (and retag, if asked).
  const moved = (fn, build, tag) => {
    const from = sink.faces.length;
    build();
    for (const f of sink.faces.slice(from)) {
      f.ps = f.ps.map(fn);
      if (tag) f.tag = tag(f.ps.reduce((s, p) => s + p[1], 0) / f.ps.length, f.tag);
    }
  };

  // ---------- limbs ----------
  /// The studies stand with their feet apart; the game's joints are straight under the hip.
  const straight = (build) => J => {
    const s = J.side;
    const out = y => y >= 13.2 ? 0 : y >= 6.8 ? (13.2 - y) / 6.4 * 0.3 : y >= 1.7 ? 0.3 + (6.8 - y) / 5.1 * 0.2 : 0.5;
    const from = sink.faces.length;
    build(s);
    // the studies' legs are built two at a time: keep this side's
    const mine = sink.faces.slice(from).filter(f => f.ps.reduce((a, p) => a + p[0], 0) * s > 0);
    sink.faces.length = from;
    for (const f of mine) {
      f.ps = f.ps.map(([x, y, z]) => [x - s * out(y), y, z]);
      f.tag = f.ps.reduce((a, p) => a + p[1], 0) / f.ps.length > 6.7 ? 'thigh' : 'shin';
      sink.faces.push(f);
    }
  };
  const legs = rank => straight(() => T.legs(rank));
  const wLegs = rank => straight(() => T.wLegs(rank));

  /// shoulder: (s) => what rides on it (a part of its own, so it turns with the arm).
  const arms = (upper, fore, shoulder) => J => {
    const s = J.side;
    moved(p => p, () => T.arm(s, J.elbow, J.wrist, upper, fore), y => y > 16.4 ? 'uarm' : 'farm');
    if (shoulder) { const was = into('pad'); shoulder(s); into(was); }
  };
  const plates = (n, arched) => s => { T.pauldron(s, n); if (arched) T.haute(s); };

  // ---------- helms (no faces: the game's own man looks out of the open ones) ----------
  const helm = build => () => T.faceless(build);

  // ---------- torsos ----------
  const collar = mat => { const was = into('collar'); loft([ring(21.9, 2.35, 1.75, 14), ring(22.8, 1.55, 1.45, 14)], mat); into(was); };
  const torso = (build, neck = 'leatherdk') => () => { build(); collar(neck); };
  const sworn = (rank, extra) => torso(() => {
    [T.novice, T.half, T.full][rank]();
    if (rank) { T.surcoat(rank > 1 ? 7.6 : 8.6); T.trim(); T.kit(); T.bedroll(); T.salt(); } else { T.surcoat(9.6); T.kit(); T.salt(); }
    if (rank > 1) { T.collar(); T.tags(rank - 1); }
    extra?.();
  }, rank ? 'mail' : 'leatherdk');
  const chaplain = rank => torso(() => {
    T.trunk('mail'); T.breast(14.8); T.gorgetMail(); T.habit(); T.stole(rank > 1 ? 4.6 : 6.6); T.salt(); T.tags(rank); T.book(); T.trim();
    if (rank > 1) { T.shortCloak(); T.collar(); hungCenser(); } else { T.bedroll(); T.mace(); }
  }, 'mail');
  const hungCenser = () => moved(([x, y, z]) => [x * 0.62, y * 0.8 + 2.6, z - 0.4], () => T.censer());
  const warden = rank => torso(() => {
    T.brigandine(rank); T.salt(); T.kit(); T.gateKey(); T.capelet(); T.wGear(rank);
    if (rank > 1) { T.sheepskin(rank > 2 ? 4.6 : 9); T.watchHorn(); }
  });
  const grand = torso(() => {
    // the slayer's body without its legs
    const from = sink.faces.length;
    K.body();
    sink.faces = sink.faces.filter((f, i) => i < from || !(f.ps.every(p => p[1] < 8.4) && f.ps.some(p => Math.abs(p[0]) > 0.6)));
    K.cloak(); K.trophy(); K.prayers(); K.bear();
    // the standard's harness and pole; its cloth is the company's own banner, flown by the game (BackStandard)
    const at = sink.faces.length;
    K.standard();
    sink.faces = sink.faces.filter((f, i) => i < at || !(f.mat === 'field' || f.mat === 'arms' || (f.ps.every(p => Math.abs(p[1] - 41.5) < 0.6) && f.ps.some(p => Math.abs(p[0]) > 0.8))));
  }, 'mail');

  // ---------- shields, about their own middle ----------
  const doorShield = () => moved(([x, y, z]) => [x - 7, y - 13, z - 3], () => T.door());
  const gateShield = () => moved(([x, y, z]) => [x - 5.6, y - 13.6, z - 3], () => T.gateShield());

  // ---------- weapons: along +Y, the hand at the origin ----------
  /// A study's pole stands at (PX, PZ) on the ground; the hand takes it at `at`.
  const pole = (build, at = 14) => () => moved(([x, y, z]) => [x - T.PX, y - at, z - T.PZ], build);
  const spear = (top, wide, at) => pole(T.boar(top, wide), at);
  const plain = top => pole(() => { T.shaft(top); T.socket(top); plate([[-0.3, 0], [-0.9, 1.4], [0, 4.2], [0.9, 1.4], [0.3, 0]], (u, v, t) => [T.PX + u, top + v, T.PZ + t], 0.2, 'edge', 'iron'); });
  const staff = pole(() => T.staff());
  const lamp = (top, rags) => pole(T.lampPole(top, rags));
  const lance = () => { limb([0, -6, 0], [0, 26, 0], [[0, 0.3], [1, 0.27]], 'wood', 8, { capA: 'irondk' }); plate([[-0.3, 0], [-0.9, 1.4], [0, 4], [0.9, 1.4], [0.3, 0]], (u, v, t) => [u, 26 + v, t], 0.18, 'edge', 'iron'); };
  /// A study's blade points down from a grip at (0, 17, 4.6): turned about, it stands up out of the fist.
  const hanging = (build, at) => () => moved(([x, y, z]) => [-x, at - y, z - 4.6], build);
  const axe = hanging(() => T.longAxe(), 17);
  const greatSword = hanging(() => T.greatSword(), 17);
  const grandSword = hanging(() => K.sword(), 17);
  /// The lamp is slung on the back: the hand is for the mace.
  const slungLamp = (top, rags) => moved(([x, y, z]) => [x - T.PX + 2.6, y + 4, z - T.PZ - 4], T.lampPole(top, rags));
  const mace = () => moved(([x, y, z]) => [x - 3.6, 12.6 - y + 1, z - 1.7], () => T.mace());
  const bell = () => moved(([x, y, z]) => [x + 6.4, y - 18.6, z - 3.4], () => T.bell());
  const saintStaff = () => moved(([x, y, z]) => [x + 7.6, y - 14, z - 3.6], () => K.staff());
  const crossbow = (span, heavy) => () => {
    limb([0, -4, 0], [0, 9.6, 0], [[0, 0.75], [0.3, 0.45], [1, 0.5]], 'wood', 6, { capA: 'leatherdk', capB: 'irondk' });
    tube([[-span, 6.6, 0], [-span * 0.55, 8.6, 0], [0, 9.4, 0], [span * 0.55, 8.6, 0], [span, 6.6, 0]], [0.24, 0.42, 0.62, 0.42, 0.24], 'irondk', 6);
    for (const s of [-1, 1]) tube([[s * span, 6.7, 0.15], [0, 3, 0.55]], [0.11, 0.11], 'linen', 4);
    limb([0, 3, 0.7], [0, 11.4, 0.7], [[0, 0.2], [1, 0.2]], 'wood', 5);
    horn([[0, 11.2, 0.7], [0, 13.2, 0.7]], 0.45, 'edge');
    if (heavy) for (const s of [-1, 1]) horn([[0, 11.6, 0.7], [s * 1.1, 10.4, 0.7]], 0.22, 'edge');
  };
  const bow = () => moved(([x, y, z]) => [x - 6, y - 17, z - 3.6], () => {
    const from = sink.faces.length;
    T.passBow();
    sink.faces = sink.faces.filter((f, i) => i < from || f.ps.every(p => p[2] > 1.4 && p[0] > 4.5)); // the bow alone, not his quiver
  });
  const passQuiver = () => {
    const from = sink.faces.length;
    T.passBow();
    sink.faces = sink.faces.filter((f, i) => i < from || !f.ps.every(p => p[2] > 1.4 && p[0] > 4.5));
  };

  // ---------- the kits ----------
  /// Three makes: the study as it is, and two with its greys and leathers swapped about.
  const SWAPS = [{}, { wool: 'wooldk', wooldk: 'wool' }, { wool: 'leather', leather: 'leatherdk', leatherdk: 'leather' }];
  const three = x => Array.isArray(x) ? x : [x, x, x];
  const kit = ({ matched, ...parts }) => Object.fromEntries(Object.entries(parts).map(([slot, makes]) =>
    [slot, Object.fromEntries(['a', 'b', 'c'].map((key, v) => [key, J => { const from = sink.faces.length; dye(!matched && ['torso', 'legs'].includes(slot) ? SWAPS[v] : {}, () => three(makes)[v](J)); thin(from); }]))]));
  /// The studies are thick with rivets and trim: faces too small to be seen at a distance are left out of that build.
  const SMALLEST = [0.2, 0.9, 2.2];
  const thin = from => {
    const area = ps => { let a = 0; for (let i = 1; i + 1 < ps.length; i++) { const u = ps[i].map((v, k) => v - ps[0][k]), w = ps[i + 1].map((v, k) => v - ps[0][k]); a += Math.hypot(u[1] * w[2] - u[2] * w[1], u[2] * w[0] - u[0] * w[2], u[0] * w[1] - u[1] * w[0]) / 2; } return a; };
    sink.faces = sink.faces.filter((f, i) => i < from || area(f.ps) >= SMALLEST[sink.level]);
  };

  const hood = () => T.hood();
  const kettle = (mail = true) => () => { if (mail) T.curtain(); T.skull(true); };
  const closed = () => T.visored();
  const cap = () => { T.hood(); T.skull(false); };

  const KITS = {
    // ---- pikes ----
    novice: () => kit({ helm: helm(hood), torso: sworn(0), arms: arms('wool', 'leather'), legs: legs(0), weapon: [plain(29), staff, plain(30)] }),
    pike: () => kit({ helm: [helm(kettle()), helm(kettle()), helm(cap)], torso: sworn(1), arms: arms('mail', 'leather', plates(2)), legs: legs(1), weapon: [spear(34, 1.3), spear(34, 1.2), spear(33, 1.4)] }),
    pikewarden: () => kit({ helm: helm(() => { kettle()(); for (const s of [-1, 1]) plate(K.lancet(0.9, 1.2, 1), (u, v, t) => [s * (2.5 + t), 24.4 + v, u + 0.6], 0.2, 'iron', 'edge'); }),
      torso: sworn(2), arms: arms('irondk', 'iron', plates(3, true)), legs: legs(2), weapon: [spear(44, 1.6, 18), spear(44, 1.5, 18), spear(43, 1.7, 18)] }),
    greatwarden: () => kit({ matched: true, helm: helm(closed), torso: sworn(2, () => T.mantle()), arms: arms('irondk', 'iron', plates(3, true)), legs: legs(2), shield: doorShield, weapon: spear(46, 1.9, 18) }),
    // ---- lamps ----
    lamp: () => kit({ helm: helm(() => { T.hood(); T.skull(false); }), torso: sworn(1, () => slungLamp(23, 0)), arms: arms('mail', 'leather', plates(2)), legs: legs(1), weapon: mace }),
    lamplighter: () => kit({ helm: helm(() => { T.curtain(); T.skull(false); T.hood(); }), torso: sworn(2, () => slungLamp(26, 2)), arms: arms('irondk', 'iron', plates(3, true)), legs: legs(2), weapon: mace }),
    // ---- bows ----
    bowbrother: () => kit({ helm: [helm(() => { T.hood(); T.skull(true); }), helm(cap), helm(kettle(false))], torso: sworn(1, () => T.quiver()), arms: arms('mail', 'leather', plates(1)), legs: legs(1), weapon: crossbow(4.6, false) }),
    harpooner: () => kit({ helm: helm(() => { T.curtain(); T.skull(false); }), torso: sworn(2, () => { T.quiver(); T.coil(); }), arms: arms('irondk', 'iron', plates(2, true)), legs: legs(2), weapon: crossbow(6, true) }),
    // ---- the hunters' horse ----
    outrider: () => kit({ helm: helm(() => { T.hood(); loft([ring(26.6, 2.6, 2.65, 12), ring(28.4, 1.9, 2, 12), ring(29.1, 0.3, 0.3, 12)], 'fur', { capB: 'fur' }); }), torso: sworn(1), arms: arms('mail', 'leather', plates(1)), legs: legs(0), weapon: lance }),
    tracker: () => kit({ helm: helm(() => { T.curtain(); T.skull(false); loft([ring(26.2, 2.75, 2.8, 14), ring(27.3, 2.5, 2.55, 14)], 'fur'); }), torso: sworn(2), arms: arms('irondk', 'iron', plates(3, true)), legs: legs(1), weapon: lance }),
    // ---- the Slayers ----
    slayer3: () => kit({ helm: helm(() => T.openHelm()), torso: sworn(1, () => T.wolfTail()), arms: arms('irondk', 'iron', plates(2)), legs: legs(1), weapon: axe }),
    slayer4: () => kit({ matched: true, helm: helm(closed), torso: sworn(2, () => { T.shortCloak(); T.wolfHead(); }), arms: arms('irondk', 'iron', plates(3, true)), legs: legs(2), weapon: greatSword }),
    grandslayer: () => kit({ matched: true, helm: () => { K.helm(); K.crest(); }, torso: grand, arms: arms('irondk', 'iron', plates(3)), legs: straight(() => { K.leg(-1); K.leg(1); }), weapon: grandSword }),
    // ---- the Chaplains ----
    chaplain: () => kit({ helm: helm(() => { T.cowl(false); T.ironFace(false); }), torso: chaplain(1), arms: arms('mail', 'leather', plates(1)), legs: legs(1), weapon: bell }),
    gravespeaker: () => kit({ matched: true, helm: () => { T.cowl(true); T.ironFace(true); }, torso: chaplain(2), arms: arms('wool', 'iron', plates(2, true)), legs: legs(2), weapon: lamp(29, 2) }),
    saint: () => kit({ matched: true, helm: () => K.mitre(), torso: torso(() => {
      const from = sink.faces.length;
      K.robe();
      sink.faces = sink.faces.filter((f, i) => i < from || !(f.ps.every(p => p[1] < 8.4) && ['iron', 'irondk'].includes(f.mat)));
      K.cope(); hungCenser();
    }, 'mail'), arms: J => {
      const s = J.side;
      moved(p => p, () => { limb(J.shoulder, J.elbow, [[-0.05, 1.45], [1.05, 1.25]], 'wool', 8, { capA: 'wool' }); limb(J.elbow, J.wrist, [[-0.1, 1.35], [0.55, 1.9]], 'wool', 8, { capA: 'wool', capB: 'wooldk' }); limb(J.elbow, J.wrist, [[0.3, 0.9], [1, 0.75]], 'iron', 8, { capB: 'irondk' }); box([J.wrist[0], J.wrist[1] - 0.6, 0], [0.8, 0.85, 0.85], 'irondk'); }, y => y > 16.4 ? 'uarm' : 'farm');
      const was = into('pad'); T.pauldron(s, 2); into(was);
    }, legs: straight(() => { K.leg(-1); K.leg(1); }), weapon: saintStaff }),
    // ---- the Pass-Wardens ----
    gatewatch: () => kit({ helm: helm(T.wardenHead(1, null)), torso: warden(1), arms: arms('wool', 'leather'), legs: wLegs(1), shield: gateShield, weapon: plain(29) }),
    passbill: () => kit({ helm: helm(T.wardenHead(2, null)), torso: warden(2), arms: arms('leatherdk', 'leather', plates(2)), legs: wLegs(2), weapon: pole(() => T.billHook()) }),
    halberd: () => kit({ helm: helm(T.wardenHead(3, null)), torso: warden(3), arms: arms('irondk', 'iron', plates(2)), legs: wLegs(3), weapon: pole(() => T.halberd()) }),
    passbow: () => kit({ helm: helm(T.wardenHead(2, null)), torso: torso(() => { warden(2)(); passQuiver(); }), arms: arms('leatherdk', 'leather'), legs: wLegs(2), weapon: bow }),
    arbalest: () => kit({ helm: helm(T.wardenHead(3, null)), torso: torso(() => { warden(3)(); T.coil(); }), arms: arms('irondk', 'iron', plates(2)), legs: wLegs(3), weapon: crossbow(6.2, true) }),
  };

  return { lib, SLOTS: KITS[name](), grip, head: HEAD };
}
