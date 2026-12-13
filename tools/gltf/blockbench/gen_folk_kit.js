// The Cragfolk's and Saltmen's kits: the pieces of the studies (gen_cragfolk.js, gen_saltmen.js) cut into the shared
// exporter's slots, standing straight, in three makes. Called by export_folk_kits.js with a kit's name.
async (repo, sink, shared, name) => {
  const fs = requireNativeModule('fs');
  const load = f => eval(fs.readFileSync(repo + '/tools/gltf/blockbench/' + f + '.js', 'utf8'));
  const lib = shared ?? load('bb_brevon_lib')(sink);
  const crag = ['herdsman', 'hireling', 'halberdier', 'oldcompany'].includes(name);
  const S = load(crag ? 'gen_cragfolk' : 'gen_saltmen')(repo, 'kit', lib);
  const { into, loft, ring, limb, tube, box, plate, dye } = lib;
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
  /// Drop what `build` made that `test` picks.
  const without = (test, build) => {
    const from = sink.faces.length;
    build();
    sink.faces = sink.faces.filter((f, i) => i < from || !test(f));
  };

  /// The studies stand with their feet apart; the game's joints are straight under the hip.
  const straight = (build) => J => {
    const s = J.side;
    const out = y => y >= 13.2 ? 0 : y >= 6.8 ? (13.2 - y) / 6.4 * 0.3 : y >= 1.7 ? 0.3 + (6.8 - y) / 5.1 * 0.2 : 0.5;
    const from = sink.faces.length;
    build();
    const mine = sink.faces.slice(from).filter(f => f.ps.reduce((a, p) => a + p[0], 0) * s > 0);
    sink.faces.length = from;
    for (const f of mine) {
      f.ps = f.ps.map(([x, y, z]) => [x - s * out(y), y, z]);
      f.tag = f.ps.reduce((a, p) => a + p[1], 0) / f.ps.length > 6.7 ? 'thigh' : 'shin';
      sink.faces.push(f);
    }
  };
  const arms = (rank, shoulder) => J => {
    moved(p => p, () => S.arm(J.side, J.elbow, J.wrist, rank), y => y > 16.4 ? 'uarm' : 'farm');
    if (shoulder) { const was = into('pad'); without(f => f.ps.reduce((a, p) => a + p[0], 0) * J.side <= 0, shoulder); into(was); }
  };
  const helm = build => () => S.T.faceless(build);
  const collar = mat => { const was = into('collar'); loft([ring(21.9, 2.35, 1.75, 14), ring(22.8, 1.55, 1.45, 14)], mat); into(was); };
  const torso = (build, neck = 'leatherdk') => () => { build(); collar(neck); };
  /// A standard without its cloth and yard: the game flies the company's own banner from the pole.
  const bare = build => without(f => f.ps.every(p => p[2] < -4) && (f.mat === 'field' || f.mat === 'arms' || f.ps.every(p => p[1] > 41.3 && p[1] < 43.5 && Math.abs(p[0]) > 0.4)), build);

  // ---------- weapons: along +Y, the hand at the origin ----------
  const pole = (rank, at = 14) => () => moved(([x, y, z]) => [x - S.PX(), y - at, z - S.PZ], S.halberd(rank));
  const handAxe = () => {
    limb([0, -3, 0], [0, 9.5, 0], [[0, 0.36], [1, 0.34]], 'wood', 8, { capA: 'irondk', capB: 'irondk' });
    plate([[0.2, -1.4], [2.7, -2.2], [3.1, 0], [2.5, 1.8], [0.2, 1]], (u, v, t) => [t, 7.8 + v, u], 0.24, 'edge', 'iron');
    loft([ring(6.6, 0.52, 0.52, 8), ring(9, 0.52, 0.52, 8)], 'irondk', { capA: 'irondk', capB: 'irondk' });
  };
  const harpoon = barbs => () => without(f => barbs > 1 && f.mat === 'field', () => S.harpoon(0, 0, -11, 14 + barbs * 2, barbs, null)); // on a lance the game flies the banner
  const trident = () => moved(([x, y, z]) => [x, y - 16.6, z], () => S.trident(0, 0));
  /// The study's shield faces sideways: turned to face ahead, about its own middle.
  const targe = r => () => moved(([x, y, z]) => [-(z - 2.6), y - 16.4, x - 5.8], () => S.targe(5.8, 16.4, 2.6, r));

  // ---------- the kits ----------
  /// Three makes: the study as it is, and two with its cloth and leathers swapped about.
  const SWAPS = crag ? [{}, { leather: 'leatherdk', leatherdk: 'leather' }, { wool: 'linen', leather: 'felt' }] : [{}, { salt: 'linen', linen: 'salt' }, { seal: 'sealdk', sealdk: 'seal' }];
  const three = x => Array.isArray(x) ? x : [x, x, x];
  const kit = ({ matched, ...parts }) => Object.fromEntries(Object.entries(parts).map(([slot, makes]) =>
    [slot, Object.fromEntries(['a', 'b', 'c'].map((key, v) => [key, J => { const from = sink.faces.length; dye(!matched && ['torso', 'legs'].includes(slot) ? SWAPS[v] : {}, () => three(makes)[v](J)); thin(from); }]))]));
  /// The studies are thick with rivets and trim: faces too small to be seen at a distance are left out of that build.
  const SMALLEST = [0.2, 0.9, 2.2];
  const thin = from => {
    const area = ps => { let a = 0; for (let i = 1; i + 1 < ps.length; i++) { const u = ps[i].map((v, k) => v - ps[0][k]), w = ps[i + 1].map((v, k) => v - ps[0][k]); a += Math.hypot(u[1] * w[2] - u[2] * w[1], u[2] * w[0] - u[0] * w[2], u[0] * w[1] - u[1] * w[0]) / 2; } return a; };
    sink.faces = sink.faces.filter((f, i) => i < from || area(f.ps) >= SMALLEST[sink.level]);
  };

  const cragLegs = rank => straight(() => S.legs(rank));
  const saltLegs = straight(() => S.standing());

  const KITS = {
    // ---- the Cragfolk ----
    herdsman: () => kit({ helm: helm(S.head?.[1]), torso: torso(() => S.herdsman()), arms: arms(0), legs: cragLegs(0), weapon: handAxe }),
    hireling: () => kit({ helm: helm(S.head?.[2]), torso: torso(() => S.jerkin()), arms: arms(1), legs: cragLegs(1), weapon: pole(1) }),
    halberdier: () => kit({ matched: true, helm: helm(S.head?.[3]), torso: torso(() => S.cuirass('iron', 2), 'mail'), arms: arms(2), legs: cragLegs(2), weapon: pole(2) }),
    oldcompany: () => kit({ matched: true, helm: helm(S.head?.[4]), torso: torso(() => { S.cuirass('irondk', 3); S.mantle(); S.warHorn(); bare(() => S.standard()); }, 'irondk'), arms: arms(3, () => S.pauldrons()), legs: cragLegs(3), weapon: pole(4) }),
    // ---- the Saltmen ----
    watch: () => kit({ helm: helm(S.watchCap), torso: torso(() => { S.coatOn('linen', 9.6); S.gutKnife(); S.coil(4.2, 11.8, 0.4, 1.4); S.net((u, v) => [-4 + u * 8, 22.4 - v * 7 - Math.sin(u * Math.PI) * v, -3 - v * 0.7], 5, 4); S.float(-3.4, 14.6, -4, 0.9); }), arms: arms(0), legs: saltLegs, weapon: trident }),
    wreck: () => kit({ helm: helm(S.sealCap), torso: torso(() => { S.coatOn('salt', 11.6); S.cape(0); S.toothCord(); S.gutKnife(); }), arms: arms(1), legs: saltLegs, shield: targe(3.1), weapon: harpoon(1) }),
    net: () => kit({ helm: helm(S.ribHelm), torso: torso(() => { S.coatOn('seal', 11.6); S.hideBreast(2); S.cape(13); S.gutKnife(); S.coil(-4.2, 11.8, 0.4, 1.3); }), arms: arms(2), legs: saltLegs, weapon: harpoon(2) }),
    tide: () => kit({ matched: true, helm: helm(S.sharkHelm), torso: torso(() => { S.coatOn('sealdk', 11.6); without(f => f.ps.every(p => Math.abs(p[0]) > 3 && p[1] > 19.5), () => S.hideBreast(3)); S.cape(10); S.gutKnife(); bare(() => S.oarStandard()); }),
      // the bone shoulders turn with the arms
      arms: arms(3, () => without(f => !f.ps.every(p => Math.abs(p[0]) > 3 && p[1] > 19.5), () => S.hideBreast(3))), legs: saltLegs, shield: targe(3.7), weapon: harpoon(3) }),
  };

  return { lib, SLOTS: KITS[name](), grip, head: HEAD };
}
