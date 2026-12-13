// The Eyries' bow line (docs/pre-demo/TROOP_DESIGN.md): `kestrel` (leather hood, short feather cape, short bow),
// `goshawk` (beaked leather helm, striped feather cloak, longer bow, short blade) and `peregrine` (steel beaked helm
// with dark cheek stripes, slate cloak, great bow). All carry a thin curved sword for when the arrows are gone.
// Called with a kit's name by preview_eyrie.js. Shared pieces come from gen_eyrie.js.
async (repo, sink, shared, name) => {
  const fs = requireNativeModule('fs');
  const dir = repo + '/tools/gltf/blockbench/';
  const load = f => eval(fs.readFileSync(dir + f, 'utf8'));
  const lib = shared ?? load('bb_brevon_lib.js')(sink);
  const S = await load('gen_eyrie.js')(repo, sink, lib, 'eyas');
  const { into, add, mul, norm, loft, ring, arc, limb, tube, box, plate } = lib;
  const T = S.tools;
  const { mirrored, feather, standIn, cap, nape, band, beak, earWings, chest, skirt, belt, strap, flap, lure, quiver, scales,
    upper, fore, bracer, fist, gauntlet, thigh, shin, boot, tall, kneeCop, held, palm, chevron, mantle, crest } = T;
  const HY = S.head;

  // ---------- shared by the line ----------
  /// A hood drawn up over the head, open at the face.
  const hood = (mat, trim, peak = true) => {
    standIn();
    cap(mat, 0.9, 1.06);
    loft([arc(HY - 3.2, 3.05, 55, 305, 12), arc(HY - 1.0, 2.75, 48, 312, 12), arc(HY + 1.0, 2.7, 40, 320, 12)], mat, { closed: false });
    loft([arc(HY + 0.75, 2.8, 40, 320, 12), arc(HY + 1.25, 2.8, 40, 320, 12)], trim, { closed: false });
    loft([arc(HY - 3.25, 3.12, 55, 305, 12), arc(HY - 2.75, 3.06, 55, 305, 12)], trim, { closed: false });
    if (peak) tube([[0, HY + 2.6, -1.6], [0, HY + 2.0, -3.3], [0, HY + 0.4, -4.2]], [1.2, 0.7, 0.1], mat, 7);
  };
  /// A cape of feathers round the shoulders, in as many courses as asked.
  const cape = (courses, n = 16) => {
    const was = into('collar');
    loft([ring(23.2, 2.1, 1.75), ring(22.2, 3.2, 2.4)], 'leather');
    courses.forEach(([y, r, l, mat, tip], i) => {
      for (let k = 0; k < n; k++) {
        const a = (k + (i % 2) * 0.5) * 2 * Math.PI / n, o = [Math.sin(a), 0, Math.cos(a)];
        feather([o[0] * r * 1.18, y, o[2] * r * 0.9], [o[0] * 0.62, -1, o[2] * 0.42], l, 0.85, mat, tip, add(o, [0, 0.55, 0]), 0.12);
      }
    });
    into(was);
  };
  /// A long cloak of feathers down his back.
  const cloak = (mat, alt, tip, rows = 4, long = 5.2) => {
    const was = into('collar');
    loft([ring(23.2, 2.2, 1.8), ring(21.9, 3.75, 2.6)], 'leather');
    for (let r = 0; r < rows; r++) {
      const n = 5 + (r % 2) + (r > 1 ? 1 : 0), y = 22.0 - r * 3.1, w = 3.2 + r * 0.55;
      for (let k = 0; k < n; k++) {
        const u = -1 + 2 * k / (n - 1);
        feather([u * w, y - u * u * 0.7, -2.75 - r * 0.45 + u * u * 0.8], [u * 0.16, -1, -0.13], long + (r === rows - 1 ? 1.2 : 0), 1.05, (k + r) % 3 ? mat : alt, tip, [-u * 0.4, 0, -1], 0.14);
      }
    }
    mirrored(s => { for (let k = 0; k < 3; k++) feather([s * (2.6 + k * 0.5), 22.7 - k * 0.35, 0.3 - k * 0.6], [s * 0.75, -1, 0], 3.6, 0.85, mat, tip, [s, 0.9, 0], 0.14); });
    into(was);
  };
  /// The thin curved sword at his right hip, in its sheath.
  const sidearm = (sheath = 'leather', metal = 'steel') => {
    const was = into('belt');
    const run = [[-3.75, 14.5, 0.9], [-4.35, 11.6, -0.7], [-4.85, 9.0, -2.7], [-5.15, 7.2, -5.0]];
    tube(run, [0.46, 0.4, 0.32, 0.14], sheath, 6, { capA: sheath, capB: metal });
    tube([run[2], run[3]], [0.38, 0.2], metal, 6, { capB: metal });
    tube([run[0], [-3.4, 16.0, 1.7], [-3.2, 17.1, 2.0]], [0.28, 0.27, 0.24], 'leatherdk', 6);
    box(run[0], [0.62, 0.16, 0.46], metal);
    box([-3.18, 17.3, 2.05], [0.34, 0.28, 0.34], metal);
    into(was);
  };

  // ---------- the bow, upright in his right hand: s up it from the grip, e towards the mark ----------
  const bow = held(palm, norm([-0.3, 1, 0.22]), [-1, 0.1, 0.45]);
  const stave = (half, r, { mat = 'wood', horn = 'bone', wrap = 'leather', back = 1.35 } = {}) => {
    mirrored(s => {
      const pts = [[0, 0.1], [0.25, 0], [0.55, -1.2], [0.8, -2.7], [0.92, -3.2], [1.0, -2.3]].map(([t, e]) => bow.at(s * t * half, e * back));
      tube(pts, [r * 1.5, r * 1.45, r * 1.3, r, r * 0.75, r * 0.3], mat, 6, { capB: mat });
      tube([pts[4], pts[5]], [r * 0.7, r * 0.25], horn, 6, { capB: horn });
    });
    if (!sink) tube([bow.at(-0.92 * half, -3.35 * back), bow.at(0.92 * half, -3.35 * back)], [0.14, 0.14], 'linen', 4); // the game draws its own string
    limb(bow.at(-1.1), bow.at(1.1), [[0, r * 1.7], [1, r * 1.7]], wrap, 8);
  };
  /// Feathers tied at the tips of a stave.
  const nocks = (half, mat, tip, l = 3.0) => mirrored(s => {
    feather(bow.at(s * half * 0.88, -3.3), add(mul(bow.along, -0.8), mul(bow.edge, -0.6)), l, 0.55, mat, tip, bow.flat);
  });

  const arms = (sleeve, forearm, glove, pad) => J => {
    upper(J, sleeve);
    if (pad) pad(J);
    fore(J, forearm);
    if (J.side > 0) gauntlet(J, glove, 'leatherdk'); else { bracer(J, glove, 'leatherdk', 0.35); fist(J, 'leather'); }
  };

  // ===================================================== Kestrel Bows
  const kestrel = {
    helm: {
      a: () => { hood('leather', 'plume'); crest(['barred', 'plume'], 'slate', 8.4); },
      b: () => { hood('leather', 'blue', false); crest(['plume', 'barred'], 'slate', 8.8); },
      c: () => { hood('leatherdk', 'plume'); crest(['barred', 'barred'], 'plume', 8.0); mirrored(s => feather([s * 2.75, HY + 0.9, 0.2], [s * 0.35, 0.35, -1], 3.8, 0.7, 'barred', 'slate', [s, 0, 0.2])); },
    },
    torso: {
      a: () => { chest('blue'); skirt('blue', 10.2); loft([ring(10.65, 3.9, 2.82), ring(10.15, 3.94, 2.86)], 'plume'); belt('leather'); quiver('leather', 'leatherdk', 'barred'); sidearm(); cape([[22.4, 2.7, 3.6, 'plume', 'slate']]); },
      b: () => { chest('blue'); skirt('blue', 10.2); strap(1, 'leather', 0.3, 0.5); flap(1, 'navy', 'plume', 8.4); belt(); quiver('leatherdk', 'leather', 'barred'); sidearm('leatherdk'); cape([[22.5, 2.6, 3.2, 'barred', 'slate'], [22.9, 2.3, 2.2, 'plume', 'barred']]); },
      c: () => { chest('blue'); skirt('navy', 10.2); strap(1, 'plume', 0.3, 0.45); belt(); quiver('leather', 'blue', 'plume'); sidearm(); lure(1.9); cape([[22.4, 2.7, 3.8, 'plume', 'barred']], 12); },
    },
    arms: { a: arms('linen', 'linen', 'leather'), b: arms('blue', 'linen', 'leatherdk'), c: arms('blue', 'leather', 'leather') },
    legs: {
      a: J => { thigh(J, 'navy'); shin(J, 'leather'); tall(J, 'leather', 'leatherdk'); boot(J, 'leather'); },
      b: J => { thigh(J, 'russet'); shin(J, 'linen'); for (const t of [0.3, 0.5, 0.7, 0.88]) limb(J.knee, J.ankle, [[t, 1.5 - t * 0.55], [t + 0.1, 1.46 - t * 0.55]], 'leather'); boot(J, 'leatherdk'); },
      c: J => { thigh(J, 'leatherdk'); shin(J, 'leatherdk'); tall(J, 'leatherdk', 'blue'); boot(J, 'leatherdk'); },
    },
    weapon: {
      a: () => stave(8.2, 0.34),
      b: () => { stave(8.6, 0.34, { wrap: 'blue' }); nocks(8.6, 'barred', 'slate', 2.4); },
      c: () => { stave(7.8, 0.38, { mat: 'leatherdk' }); limb(bow.at(2.6), bow.at(3.3), [[0, 0.5], [1, 0.5]], 'blue', 8); },
    },
  };

  // ===================================================== Goshawk Bows
  /// The leather helm with a leather beak over the brow.
  const hawkCap = (mat = 'leather', trim = 'leatherdk') => { standIn(); cap(mat, 0.9, 1.05); beak(0.7, 'bone', trim); band(trim, 0.85, 2.7); nape(mat, -2.7); };
  const cheekFlaps = (mat, rim) => mirrored(s => plate([[1.8, 0.9], [-0.2, 0.9], [-0.4, -1.5], [0.8, -2.5], [2.0, -1.1]], (z, y, t) => [s * 2.6 + t, HY + y, z], 0.16, mat, rim));
  const goshawk = {
    helm: {
      a: () => { hawkCap(); cheekFlaps('leather', 'leatherdk'); crest(['barred', 'plume', 'barred'], 'slate', 9.2); },
      b: () => { hawkCap('leatherdk', 'leather'); cheekFlaps('leatherdk', 'blue'); crest(['barred', 'barred'], 'plume', 9.8); },
      c: () => { hawkCap(); band('blue', 1.5, 2.65); crest(['slate', 'barred', 'slate'], 'plume', 8.4); earWings(2, 4.2, 'plume', 'slate'); },
    },
    torso: {
      a: () => { chest('blue'); skirt('blue', 10.0); loft([ring(10.45, 3.95, 2.86), ring(9.95, 3.99, 2.9)], 'plume'); chevron('plume', 'barred'); belt(); quiver('leather', 'leatherdk', 'plume'); sidearm(); cloak('barred', 'barred', 'slate'); mantle('barred', 'slate', 'plume'); },
      b: () => { chest('blue'); skirt('blue', 10.0); chest('leather', 0.18, 0, 3); chevron('plume', 'plume'); flap(1, 'navy', 'plume', 7.8); belt('leatherdk'); quiver('blue', 'leatherdk', 'plume'); sidearm('leatherdk'); cloak('barred', 'plume', 'slate'); mantle('plume', 'slate', 'barred'); },
      c: () => { chest('blue'); skirt('navy', 10.0); strap(-1, 'leather', 0.32, 0.5); chevron('plume', 'barred'); flap(1, 'blue', 'plume', 8.0); belt('leather'); quiver('leatherdk', 'blue', 'plume'); sidearm(); cloak('barred', 'barred', 'barred', 4, 5.6); mantle('barred', 'plume'); },
    },
    arms: { a: arms('linen', 'leather', 'leather'), b: arms('blue', 'leather', 'leatherdk'), c: arms('linen', 'leather', 'leather') },
    legs: {
      a: J => { thigh(J, 'leatherdk'); shin(J, 'leather'); tall(J, 'leather', 'blue'); boot(J, 'leather'); },
      b: J => { thigh(J, 'navy'); shin(J, 'leatherdk'); tall(J, 'leatherdk', 'leather'); boot(J, 'leatherdk'); },
      c: J => { thigh(J, 'leather'); shin(J, 'leather'); tall(J, 'leather', 'leatherdk'); kneeCop(J, 'leatherdk'); boot(J, 'leatherdk'); },
    },
    weapon: {
      a: () => { stave(10.6, 0.38); nocks(10.6, 'barred', 'slate'); },
      b: () => { stave(11.2, 0.38, { wrap: 'blue' }); for (const s of [-5.0, 4.4]) limb(bow.at(s, -1.1), bow.at(s + 0.7, -1.4), [[0, 0.52], [1, 0.52]], 'leather', 8); },
      c: () => { stave(10.0, 0.44, { mat: 'leatherdk', horn: 'plume' }); nocks(10.0, 'barred', 'barred', 3.6); },
    },
  };

  // ===================================================== Peregrine Bows
  /// A steel beaked helm, the peregrine's two dark stripes running down his cheeks.
  const falcon = (stripe = 'slate') => {
    standIn(); cap('steel', 0.9, 1.05); beak(0.7, 'steel', 'steeldk'); nape('steel', -2.8);
    mirrored(s => {
      plate([[2.1, 0.9], [-0.1, 0.9], [-0.3, -1.5], [1.0, -2.4], [2.2, -1.1]], (z, y, t) => [s * 2.62 + t, HY + y, z], 0.16, 'steel', 'steeldk');
      plate([[-0.55, 0.9], [0.55, 0.9], [0.3, -1.4], [0, -2.7], [-0.35, -1.2]], (u, v, t) => [s * (1.55 + u * 0.8), HY + v - 0.1, 2.28 - u * 0.25 + t], 0.1, stripe);
    });
  };
  const peregrine = {
    helm: {
      a: () => { falcon(); band('steeldk', 0.9, 2.7); earWings(2, 4.6, 'slate', 'plume'); crest(['plume', 'slate', 'plume'], 'slate', 9.4); },
      b: () => { falcon(); band('blue', 0.9, 2.7); crest(['slate', 'plume', 'slate'], 'blue', 10.2); },
      c: () => { falcon(); band('slate', 0.9, 2.7); tube([[0, HY + 1.2, 2.7], [0, HY + 3.4, 1.5], [0, HY + 3.75, -0.4], [0, HY + 2.7, -2.1], [0, HY + 0.6, -2.75]], [0.35, 0.45, 0.45, 0.4, 0.2], 'slate', 6); earWings(1, 3.6, 'slate', 'slate'); crest(['plume', 'plume'], 'slate', 9.0); },
    },
    torso: {
      a: () => { chest('mail'); skirt('mail', 9.8); scales([[19.8, 3.45, 2.35, 2.7, 12], [17.8, 3.15, 2.3, 2.6, 12]], ['steel', 'steeldk']); flap(1, 'blue', 'plume', 7.8, 2.0); chevron('plume', 'slate', 3.05); belt(); quiver('slate', 'steel', 'plume'); sidearm('leatherdk'); cloak('slate', 'slate', 'plume', 4, 5.4); },
      b: () => { chest('mail'); skirt('mail', 9.8); chest('blue', 0.22, 0, 4); chevron('plume', 'slate', 3.05); flap(1, 'blue', 'plume', 8.0); loft([ring(22.9, 2.1, 1.7), ring(21.4, 3.6, 2.5)], 'steel'); belt('leather'); quiver('blue', 'steel', 'plume'); sidearm('leatherdk'); cloak('slate', 'barred', 'plume'); },
      c: () => { chest('mail'); skirt('mail', 9.8); scales([[19.8, 3.45, 2.35, 2.7, 12], [17.8, 3.15, 2.3, 2.6, 12]], ['steeldk']); flap(1, 'blue', 'plume', 7.8, 2.0); flap(-1, 'blue', 'plume', 8.2); chevron('plume', 'plume', 3.05); belt(); quiver('leatherdk', 'steel', 'barred'); sidearm(); cloak('slate', 'slate', 'slate', 4, 5.8); },
    },
    arms: {
      a: arms('mail', 'steel', 'leatherdk'),
      b: arms('mail', 'mail', 'leatherdk', J => { into('pad'); limb(J.shoulder, J.elbow, [[-0.3, 0.4], [-0.14, 1.6], [0.3, 1.65]], 'steel', 10, { capA: 'steel' }); }),
      c: arms('slate', 'steel', 'leather', J => { into('pad'); for (let k = 0; k < 2; k++) feather(add(J.shoulder, [J.side * (1.2 + k * 0.2), 1.2, 0.7 - k * 1.4]), [J.side * 0.45, -1, 0], 4.0, 1.05, 'steel', 'steeldk', [J.side, 0.5, 0], 0.18); }),
    },
    legs: {
      a: J => { thigh(J, 'mail'); shin(J, 'leatherdk'); tall(J, 'leatherdk', 'steel'); kneeCop(J, 'steel'); boot(J, 'leatherdk'); },
      b: J => { thigh(J, 'navy'); shin(J, 'steel'); kneeCop(J, 'steel'); boot(J, 'steeldk'); },
      c: J => { thigh(J, 'slate'); shin(J, 'mail'); tall(J, 'leatherdk', 'blue'); boot(J, 'leatherdk'); },
    },
    weapon: {
      a: () => { stave(13.2, 0.46, { mat: 'leatherdk', horn: 'steel', wrap: 'blue' }); nocks(13.2, 'slate', 'plume', 4.0); },
      b: () => { stave(13.8, 0.44, { horn: 'steel' }); mirrored(s => { for (let k = 0; k < 3; k++) feather(bow.at(s * (3.4 + k * 1.9), -0.5 - k * 0.65), add(mul(bow.along, s * 0.55), mul(bow.edge, 1)), 2.4 - k * 0.35, 0.5, 'slate', 'plume', bow.flat); }); },
      c: () => { stave(12.6, 0.52, { mat: 'slate', horn: 'plume', wrap: 'leather' }); mirrored(s => { for (const t of [0.35, 0.6]) limb(bow.at(s * 12.6 * t - 0.3, -3.2 * t * t - 0.2), bow.at(s * 12.6 * t + 0.3, -3.2 * t * t - 0.4), [[0, 0.65], [1, 0.65]], 'steel', 8); }); },
    },
  };

  const KITS = {
    kestrel: { SLOTS: kestrel, horse: ['plain', 'dun', 'mane', 'barred'] },
    goshawk: { SLOTS: goshawk, horse: ['plain', 'dun', 'mane', 'barred'] },
    peregrine: { SLOTS: peregrine, horse: ['plain', 'grey', 'mane', 'slate'] },
  };
  const kit = KITS[name];
  return { lib, SLOTS: kit.SLOTS, head: HY, R: S.R, L: S.L, SEAT: S.SEAT, grip: bow.grip, mount: () => T.mount(...kit.horse) };
}
