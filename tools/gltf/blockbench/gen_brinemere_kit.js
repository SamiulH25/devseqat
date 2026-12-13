// Brinemere's kits: the pieces of the studies (gen_brinemere_tree.js and the two it loads) cut into the shared exporter's
// slots, standing straight, in three makes. Called by export_brinemere_kits.js with a kit's name.
async (repo, sink, shared, name) => {
  const fs = requireNativeModule('fs');
  const load = f => eval(fs.readFileSync(repo + '/tools/gltf/blockbench/' + f + '.js', 'utf8'));
  const lib = shared ?? load('bb_brevon_lib')(sink);
  const T = load('gen_brinemere_tree')(repo, null, lib);
  const { H, HEAD, CHEST } = T;
  const { into, loft, ring, limb, tube, box, plate, cloth, dye } = lib;
  const { scallop, horn } = H;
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

  // ---------- helms: the studies' heads were bigger than the game's ----------
  const helm = (build, crest) => () => {
    moved(([x, y, z]) => [x * 0.8, HEAD + y * 0.8, z * 0.8], build);
    if (!crest) return;
    const [beast, w, lift, side] = crest;
    moved(([x, y, z]) => side ? [z * w, HEAD + lift + y * w, -x * w] : [x * w, HEAD + lift + y * w, z * w], beast);
  };

  // ---------- limbs ----------
  const legs = (hose, plated) => J => {
    const s = J.side;
    // the studies stand with their feet apart; the game's joints are straight under the hip
    const out = y => y >= 13.2 ? 0 : y >= 6.8 ? (13.2 - y) / 6.4 * 0.35 : y >= 1.7 ? 0.35 + (6.8 - y) / 5.1 * 0.25 : 0.6;
    moved(([x, y, z]) => [x - s * out(y), y, z], () => T.leg(s, hose, plated), y => y > 6.7 ? 'thigh' : 'shin');
  };
  const bare = hose => J => {
    const s = J.side;
    moved(p => p, () => {
      limb(J.hip, J.knee, [[0, 1.6], [0.5, 1.5], [1, 1.1]], hose, 8, { capA: hose });
      loft([ring(7.2, 1.35, 1.35, 10, J.knee[0]), ring(5.9, 1.4, 1.4, 10, J.knee[0])], hose);
      limb(J.knee, J.ankle, [[0, 1.05], [0.3, 1.2], [1, 0.65]], 'skin', 8, { capB: 'skin' });
      limb([s * 1.8, 0.9, -0.8], [s * 1.9, 0.45, 2.3], [[0, 0.65], [0.35, 0.95], [0.75, 0.9], [1, 0.45]], 'skin', 8, { capA: 'skin', capB: 'skin' });
    }, y => y > 6.7 ? 'thigh' : 'shin');
  };
  /// sleeve: right and left (or one for both). pad: what rides on the shoulder, built for side s.
  const arms = (sleeve, plated, pad) => J => {
    const s = J.side, cloth = Array.isArray(sleeve) ? sleeve[s < 0 ? 0 : 1] : sleeve;
    moved(p => p, () => T.arm(s, J.elbow, J.wrist, cloth, plated), y => y > 16.4 ? 'uarm' : 'farm');
    if (pad) { const was = into('pad'); pad(s); into(was); }
  };
  const shells = (s, mats) => T.shoulder(s, 2.6, mats);
  const bigShell = s => { T.shell(s, 2.3, 'steel', 'gold'); };

  // ---------- torsos ----------
  const buckle = mat => box([0, 14.15, 2.62], [0.75, 0.7, 0.18], mat);
  const sash = () => T.strap([[-3.3, 21.2, 1.3], [-1, 18.6, 2.6], [1.4, 16.2, 2.5], [3, 14.4, 2]], 'sea', 0.55);
  const contract = () => { T.torso('linen'); T.skirt(12.4, 2, 3, 1.5, ['linen']); T.belt(13.6, 3.3, 'leatherdk'); sash(); box([1.4, 11, 2.9], [0.8, 0.9, 0.12], 'russet'); T.pouch(-2.4, 12.8, 2.2, 0.7); };
  const quilt = (a, b) => () => { T.torso('linen'); T.jack(a, b); T.skirt(12.6, 2, 3, 1.5, [a, b]); T.belt(13.6, 3.35, 'leatherdk'); buckle('steeldk'); T.boltBag(); T.pouch(2.4, 12.9, 2.5); };
  const pikeHalf = () => { T.torso('leather'); T.skirt(12.4, 2, 3.05, 1.5, ['leather', 'leatherdk']); T.breast('steeldk', 'steel'); T.coil(-3.9, 11.6, 0.4); T.pouch(2.4, 12.9, 2.4, 0.7); };
  const mailPlate = (under, rows) => () => { T.torso('mail'); T.skirt(12.4, 3, 3.05, 1.35, rows); T.breast(under, under === 'steel' ? 'steeldk' : 'steel'); T.pouch(-2.6, 13, 2.4, 0.7); T.coil(3.9, 11.8, 0.3); };
  const gilt = rows => () => {
    T.torso('mail'); T.skirt(12.6, 3, 3.1, 1.4, rows); T.breast('steel', 'gold', 'gold');
    scallop((u, v, t) => [u, 13.6 + v, 3 + t], 0, 1.5, -1.3, 1.3, 5, ['gold', 'golddk'], 0.3);
  };
  /// The neck band; a man with shoulder pieces needs one.
  const collar = mat => { const was = into('collar'); loft([ring(21.9, 2.35, 1.75, 14), ring(22.8, 1.55, 1.45, 14)], mat); into(was); };
  const reed = {
    a: () => { T.torso('mud'); T.skirt(12.4, 2, 2.95, 1.5, ['mud']); T.eelBelt(); T.stoneBag(); T.fringe(22.4, 19.4, 2.2, 4.6, 'reeddk'); },
    b: () => { T.torso('mud'); T.skirt(12.4, 2, 3, 1.5, ['mud', 'leatherdk']); T.eelBelt(); T.pouch(2.4, 12.6, 2.4); T.fringe(21, 15.4, 4, 6, 'reeddk'); T.fringe(22.6, 18, 2.2, 5.4, 'reed'); T.sinkers(); },
    c: () => { T.torso('leather'); T.skirt(12.4, 3, 3, 1.3, ['reeddk', 'mud', 'reeddk']); T.eelBelt(); T.stoneBag(); T.fringe(17.4, 9.4, 4.4, 6.2, 'reeddk'); T.fringe(20, 13.6, 3.8, 6.4, 'reed'); T.fringe(22.8, 17.6, 2.2, 5.8, 'reeddk'); T.sinkers(); },
  };

  // ---------- shields, about their own middle ----------
  const pavise = (w, h, field, rim) => () => moved(([x, y, z]) => [x, y - h / 2, z - 0.6], () => {
    const front = T.tower(0, -0.4, w, h, field, rim);
    T.emblem(0, h * 0.36, front + 0.3, w * 0.95, 0.9, ['linen'], rim);
  });
  const roundel = (r, field) => () => T.round(0, 0, 0, r, field);
  const scallopShield = (r, field, rim) => () => {
    T.emblem(0, -r * 0.55, 0, r, r * 0.3, [field], rim);
    limb([0, 0, r * 0.3], [0, 0, r * 0.5], [[0, 1.2], [0.6, 0.75], [1, 0.08]], rim, 8);
  };
  const houseShield = () => {
    moved(([x, y, z]) => [x, y - 10, z - 0.6], () => {
      const front = T.tower(0, -0.4, 4.4, 20.5, (i, j) => j < 2 || j > 9 ? 'seadk' : 'sea', 'gold');
      T.emblem(0, 7.6, front + 0.3, 4, 1, ['linen'], 'gold');
    });
  };

  // ---------- weapons: along +Y, the hand at the origin ----------
  const pole = (below, above, pennant) => () => moved(([x, y, z]) => [x, y - below, z], () => T.spear(0, 0, below + above, 0, pennant));
  const winged = () => { pole(14, 29, 'sea')(); for (const s of [-1, 1]) horn([[0, 27.6, 0], [s * 1.8, 28, 0], [s * 2.4, 29.8, 0]], 0.45, 'steel'); };
  const halberd = (rim, blade = 1) => () => {
    pole(12, 22)();
    plate([[0.2, 15], [3.4 * blade, 13.6], [4.2 * blade, 16.4], [3.4 * blade, 19], [0.2, 18]], (u, v, t) => [u, v, t], 0.2, 'steel', rim);
    plate([[-0.2, 15.6], [-2.6, 17], [-0.2, 17.6]], (u, v, t) => [u, v, t], 0.18, 'steel', rim);
  };
  const crossbow = (span, bow, stock) => () => {
    limb([0, -4, 0], [0, 9.6, 0], [[0, 0.75], [0.3, 0.45], [1, 0.5]], stock, 6, { capA: 'leatherdk', capB: 'steeldk' });
    tube([[-span, 6.6, 0], [-span * 0.55, 8.6, 0], [0, 9.4, 0], [span * 0.55, 8.6, 0], [span, 6.6, 0]], [0.24, 0.42, 0.58, 0.42, 0.24], bow, 6);
    for (const s of [-1, 1]) tube([[s * span, 6.7, 0.15], [0, 3, 0.55]], [0.11, 0.11], 'linen', 4);
    tube([[-0.8, 9.6, 0], [-1, 11.2, 0], [0, 11.8, 0], [1, 11.2, 0], [0.8, 9.6, 0]], [0.22, 0.22, 0.22, 0.22, 0.22], 'steeldk', 5);
  };
  const cleaver = (long, rim = 'steeldk') => () => {
    limb([0, -1.8, 0], [0, 1.2, 0], [[0, 0.42], [1, 0.42]], 'leatherdk', 6, { capA: rim });
    scallop((u, v, t) => [u, 1.1 + v, t], 0, 1.9, -1.35, 1.35, 5, [rim, 'steel'], 0.55);
    plate([[-0.7, 2.4], [-0.6, 8], [0.2, 10.2], [3.2, 13.4], [2.4, 9.8], [2.9, 7.6], [1.6, 7], [1, 2.4]].map(([u, v]) => [u, v * long]), (u, v, t) => [u, v, t], 0.22, 'steel', 'steeldk');
  };
  const javelin = tip => () => {
    limb([0, -9, 0], [0, 13, 0], [[0, 0.22], [1, 0.22]], 'wood', 6);
    plate([[-tip, 13], [0, 13 + tip * 4.5], [tip, 13]], (u, v, t) => [u, v, t], 0.14, 'steel', 'steeldk');
  };
  const sling = () => moved(([x, y, z]) => [-x, -y, z], () => T.sling(0, 0, 0));
  const punt = hooks => () => {
    limb([0, -14, 0], [0, 24, 0], [[0, 0.38], [1, 0.32]], 'wood', 8, { capB: 'leatherdk' });
    loft([ring(24, 0.6, 0.6, 8), ring(26, 0.75, 0.75, 8)], 'steeldk');
    for (const s of hooks) horn([[0, 25.6, 0], [s * 1.5, 26.4, 0], [s * 1.7, 27.8, 0]], 0.45, 'steeldk');
  };
  const staffSling = long => () => {
    limb([0, -6, 0], [0, long, 0], [[0, 0.3], [1, 0.24]], 'wood', 6);
    moved(([x, y, z]) => [x, y + long, z + 0.2], () => T.sling(0, 0, 0));
  };
  const eelSpear = tines => () => {
    limb([0, -12, 0], [0, 18, 0], [[0, 0.36], [1, 0.32]], 'wood', 8);
    box([0, 18.2, 0], [1.9, 0.35, 0.35], 'steeldk');
    for (const u of tines) {
      limb([u, 18, 0], [u * 1.15, 23.4, 0], [[0, 0.28], [0.7, 0.22], [1, 0.02]], 'steel', 6);
      horn([[u * 1.12, 22.4, 0], [u * 1.12 + 0.7, 21.4, 0]], 0.22, 'steel');
    }
  };

  // ---------- the kits ----------
  /// Three makes: the study as it is, and two with its cloths swapped about. Hired men never quite match.
  const SWAPS = [{}, { sea: 'linen', seadk: 'russet', linen: 'blue', russet: 'linen' }, { linen: 'russet', russet: 'blue', seadk: 'leather' }];
  const three = x => Array.isArray(x) ? x : [x, x, x];
  const kit = ({ matched, ...parts }) => {
    const SLOTS = {};
    for (const [slot, makes] of Object.entries(parts))
      SLOTS[slot] = Object.fromEntries(['a', 'b', 'c'].map((key, v) => [key, J => {
        const build = three(makes)[v];
        const swap = ['torso', 'arms', 'legs'].includes(slot) && !matched ? SWAPS[v] : {};
        // the sea greens take the army's colours; gold is the houses' alone
        const to = m => ({ sea: 'blue', seadk: 'navy', brass: 'steeldk', gold: 'steeldk', golddk: 'steeldk' })[m] ?? m;
        const map = Object.fromEntries(['sea', 'seadk', 'linen', 'russet', 'brass', 'gold', 'golddk'].map(m => [m, to(swap[m] ?? m)]));
        dye(map, () => { build(J); if (slot === 'torso' && !matched) collar('leatherdk'); });
      }]));
    return SLOTS;
  };
  /// The houses match in every make.
  const house = parts => {
    const SLOTS = {};
    for (const [slot, makes] of Object.entries(parts))
      SLOTS[slot] = Object.fromEntries(['a', 'b', 'c'].map((key, v) => [key, J => dye({ sea: 'blue', seadk: 'navy', brass: 'golddk' }, () => { three(makes)[v](J); if (slot === 'torso') collar('gold'); })]));
    return SLOTS;
  };

  const morions = [helm(T.morion), helm(T.morion), helm(T.pot)];
  const beasts = [[H.swordfish, 0.85, 0.4, true], [H.heron, 0.7, 0.4, true], null];
  const KITS = {
    // ---- pikes ----
    recruit: () => kit({ helm: [helm(T.cap), helm(T.cap), helm(T.pot)], torso: contract, arms: arms(['russet', 'linen'], false), legs: legs('linen', false),
      shield: [roundel(3.4, 'wood'), roundel(3, 'sea'), roundel(3.6, 'wood')], weapon: [pole(12, 19), pole(12, 20), pole(13, 18)] }),
    pike: () => kit({ helm: morions, torso: pikeHalf, arms: arms(['sea', 'linen'], false), legs: legs('seadk', false),
      weapon: [pole(16, 34, 'sea'), pole(16, 34), pole(16, 33, 'linen')] }),
    pikevet: () => kit({ helm: [helm(T.morionIII), helm(T.morionIII), helm(T.morion)], torso: mailPlate('steel', ['mail', 'mail', 'steeldk']),
      arms: arms(['mail', 'sea'], false, s => { T.shoulder(s, 2.7, ['steeldk', 'steel']); }), legs: legs('seadk', false), weapon: [winged, winged, pole(16, 34, 'sea')] }),
    // ---- pavise crossbows ----
    xbow: () => kit({ helm: [helm(T.kettleII), helm(T.kettleII), helm(T.cap)], torso: quilt('linen', 'russet'), arms: arms(['linen', 'sea'], false), legs: legs('russet', false),
      shield: [pavise(3.4, 16.5, (i, j) => j % 4 < 2 ? 'wood' : 'sea', 'leatherdk'), pavise(3.4, 16.5, 'wood', 'leatherdk'), pavise(3.6, 16, (i, j) => j < 6 ? 'sea' : 'wood', 'leatherdk')],
      weapon: [crossbow(4.6, 'wood', 'wood'), crossbow(4.4, 'wood', 'leather'), crossbow(4.8, 'steeldk', 'wood')], blade: [cleaver(0.6), pole(2, 9), cleaver(0.55)] }),
    xbowvet: () => kit({ helm: [helm(H.warHat), helm(H.warHat), helm(T.kettleII)], torso: quilt('leather', 'leatherdk'), arms: arms('sea', false, s => { if (s > 0) shells(s, ['steeldk', 'steel']); }),
      legs: legs('sea', false), shield: [pavise(3.9, 19.5, (i, j) => j < 2 || j > 9 ? 'seadk' : 'sea', 'steeldk'), pavise(3.9, 19.5, 'sea', 'steeldk'), pavise(3.7, 19, (i, j) => j % 4 < 2 ? 'sea' : 'linen', 'steeldk')],
      weapon: [crossbow(5.4, 'steeldk', 'wood'), crossbow(5.2, 'steel', 'leather'), crossbow(5.6, 'steeldk', 'wood')], blade: [cleaver(0.65), cleaver(0.6), cleaver(0.7)] }),
    arbalest: () => kit({ helm: [helm(T.kettleIV), helm(T.kettleIV), helm(H.warHat)], torso: mailPlate('steel', ['mail', 'sea', 'mail']), arms: arms('mail', true, s => shells(s, ['steel', 'steeldk'])),
      legs: legs('seadk', false), shield: [pavise(4.4, 22, (i, j) => j < 2 || j > 9 ? 'seadk' : 'sea', 'steel'), pavise(4.4, 22, 'sea', 'steel'), pavise(4.2, 21, (i, j) => j < 6 ? 'sea' : 'seadk', 'steel')],
      weapon: [crossbow(5.6, 'steel', 'wood'), crossbow(5.8, 'steeldk', 'leather'), crossbow(5.4, 'steel', 'leather')], blade: cleaver(0.75) }),
    // ---- guards ----
    guard: () => kit({ helm: [helm(T.pot), helm(T.pot), helm(T.cap)], torso: () => { T.torso('linen'); T.jack('sea', 'seadk'); T.skirt(12.6, 2, 3.05, 1.5, ['sea', 'seadk']); T.belt(13.6, 3.35, 'leather'); buckle('steeldk'); },
      arms: arms(['linen', 'sea'], false, s => { if (s > 0) shells(s, ['steeldk', 'steel']); }), legs: legs('russet', false),
      shield: [roundel(4.2, 'wood'), roundel(4, 'sea'), roundel(4.4, 'wood')], weapon: [cleaver(0.8), cleaver(0.72), cleaver(0.88)] }),
    guardvet: () => kit({ helm: [helm(H.barbute), helm(H.barbute), helm(T.pot)], torso: mailPlate('steeldk', ['mail', 'mail', 'steeldk']),
      arms: arms(['mail', 'sea'], false, s => { shells(s, ['steeldk', 'steel']); }), legs: legs('seadk', false),
      shield: [scallopShield(7, 'sea', 'steeldk'), scallopShield(6.6, 'seadk', 'steel'), scallopShield(7, 'sea', 'steel')], weapon: [cleaver(1), cleaver(0.92), cleaver(1.06)] }),
    // ---- light horse ----
    rider: () => kit({ helm: [helm(T.sallet(false)), helm(T.sallet(false)), helm(T.pot)], torso: () => { T.torso('linen'); T.jack('russet', 'leather'); T.skirt(12.6, 2, 3, 1.4, ['russet', 'leather']); T.belt(13.6, 3.3, 'leatherdk'); sash(); },
      arms: arms(['linen', 'sea'], false), legs: legs('russet', false), weapon: [javelin(0.55), javelin(0.65), javelin(0.45)], blade: cleaver(0.6) }),
    ridervet: () => kit({ helm: [helm(T.sallet(true)), helm(T.sallet(true)), helm(T.sallet(false))], torso: mailPlate('steeldk', ['mail', 'sea', 'mail']),
      arms: arms('mail', true, s => shells(s, ['steel', 'steeldk'])), legs: legs('seadk', false),
      shield: [scallopShield(4.6, 'sea', 'steel'), scallopShield(4.4, 'seadk', 'steel'), scallopShield(4.8, 'sea', 'steeldk')], weapon: [javelin(0.7), javelin(0.8), javelin(0.6)], blade: cleaver(0.7) }),
    // ---- the noble houses ----
    heir: () => house({ helm: beasts.map(b => helm(T.heirHelm, b)), torso: gilt(['sea', 'sea', 'seadk']), arms: arms(['mail', 'sea'], true, s => shells(s, ['steel', 'gold'])),
      legs: legs('seadk', true), shield: scallopShield(6.4, 'sea', 'gold'), weapon: [halberd('gold'), halberd('gold', 0.85), halberd('gold', 1.12)] }),
    warden: () => house({ helm: [helm(H.armet), helm(H.armet, [H.heron, 0.6, 1.6, true]), helm(H.armet, [H.swordfish, 0.65, 1.6, true])], torso: gilt(['steel', 'sea', 'seadk']),
      arms: arms('mail', true, bigShell), legs: legs('steel', true), shield: houseShield, weapon: [halberd('gold', 1.1), halberd('gold'), halberd('gold', 1.2)] }),
    harbour: () => house({ helm: [helm(H.warden, [H.kraken, 0.85, -0.3]), helm(H.warden, [H.heron, 0.8, 1.2, true]), helm(H.warden, [H.swordfish, 0.85, 1.2, true])], torso: gilt(['steel', 'steel', 'seadk']),
      arms: arms('mail', true, s => { bigShell(s); scallop((u, v, t) => [s * (4 + t), 22 + v, u], 0.4, 3.4, -1.2, 1.2, 7, ['sea', 'seadk'], 0.36, 'gold'); }),
      legs: legs('steel', true), shield: houseShield, weapon: [halberd('gold', 1.25), halberd('gold', 1.15), halberd('gold', 1.35)] }),
    // ---- the Fenmen ----
    sling: () => kit({ matched: true, helm: helm(T.hood), torso: reed.a, arms: arms('mud', false), legs: bare('mud'), weapon: sling }),
    punt: () => kit({ matched: true, helm: helm(T.hood), torso: reed.b, arms: arms('mud', false), legs: bare('reeddk'), weapon: sling, blade: [punt([-1, 1]), punt([1]), punt([-1])] }),
    reedwarden: () => kit({ matched: true, helm: [helm(T.marshHat), helm(T.marshHat), helm(T.hood)], torso: reed.c, arms: arms('mud', false), legs: bare('leatherdk'),
      weapon: [staffSling(17), staffSling(18), staffSling(16)], blade: [eelSpear([-1.7, 0, 1.7]), eelSpear([-1.2, 1.2]), eelSpear([-1.7, 0, 1.7])] }),
  };

  const SLOTS = KITS[name]();
  return { lib, SLOTS, grip, head: HEAD };
}
