// Skar's riders (docs/pre-demo/TROOP_DESIGN.md), the men without their boars: Tusksworn and Ironbristle Thane
// (`ironbristle`). The Winterbear Jarl is in gen_skar.js. Shared pieces come from there.
// Called with a kit's name by preview_skar.js; returns its three of every part.
async (repo, sink, shared, name) => {
  const fs = requireNativeModule('fs');
  const dir = repo + '/tools/gltf/blockbench/';
  const load = f => eval(fs.readFileSync(dir + f, 'utf8'));
  const lib = shared ?? load('bb_brevon_lib.js')(sink);
  const S = await load('gen_skar.js')(repo, sink, lib, 'gatesplitter');
  const { paint, speckle, into, add, sub, mul, norm, mix, face, loft, ring, arc, limb, tube, box, plate } = lib;
  const {
    held, mirrored, outer, tusk, pelt, standIn, dome, cheeks, back, chest, belt, skirt, flap, strap, shoulderPelt, mantle, cloak,
    fist, bare, bracer, ringOn, tuskPad, boot, thigh, shin, wraps, furTop, lamellar,
  } = S.tools;
  const HY = S.head;

  // the boar's own hide: dark, stiff bristles
  if (!lib.boarPainted) {
    lib.boarPainted = true;
    let s = 23;
    const r = n => (s = (s * 16807) % 2147483647) % n;
    paint('boar', 'm0_boar', '#4b3a31', px => {
      for (let i = 0; i < 520; i++) px(r(64), r(64), [0.6, 0.75, 1.3, 1.7][r(4)], 1, 2 + r(3));
      speckle(px, 80, [0.7, 1.2]);
    });
    if (!sink) await new Promise(done => setTimeout(done, 800)); // the textures load on their own time
  }

  // ---------- the pose: spear upright in his right hand ----------
  const R = { ...S.R, elbow: [-6.4, 17.4, -0.2], wrist: [-7.2, 16.0, 2.8] };
  const L = { ...S.L, elbow: [6.1, 17.2, -0.2], wrist: [6.3, 14.2, 1.4] };
  const up = norm([-0.1, 1, 0.1]);
  const spear = held([-7.5, 15.8, 3.5], up, [-1, -0.1, 0.1]);

  // ================= pieces =================
  /// A row of stiff bristles along the crown from brow to nape.
  const crest = (mat, tall = 1, r = 2.9) => {
    for (let k = 0; k < 9; k++) {
      const a = (28 + k * 17) * Math.PI / 180, w = 0.17;
      const at = (t, d) => [Math.cos(t) * (r + d), HY + 0.9 + Math.sin(t) * (r + d)];
      const h = (2.4 - Math.abs(k - 3) * 0.17) * tall;
      plate([at(a - w, -0.3), at(a + 0.26, h), at(a + w, -0.3)], (z, y, t) => [t, y, z], 0.32, mat);
    }
  };
  /// The iron face of a boar: a long snout, small eyes, tusks curling up from the jaw, pricked ears.
  const boarFace = (lift = 0, mat = 'iron', trim = 'steeldk') => {
    const sect = ([z, w, h, y]) => [[-w * 0.6, y - h, z], [w * 0.6, y - h, z], [w, y, z], [w * 0.65, y + h, z], [-w * 0.65, y + h, z], [-w, y, z]].map(p => [p[0], p[1] + HY + lift, p[2]]);
    loft([[1.5, 2.55, 2.1, -0.15], [2.9, 2.1, 1.7, -0.45], [3.9, 1.25, 1.05, -0.9], [5.3, 1.0, 0.85, -1.15]].map(sect), mat, { capA: mat, capB: mat });
    loft([[5.25, 1.2, 1.05, -1.15], [5.75, 1.2, 1.05, -1.15]].map(sect), trim, { capA: trim, capB: trim });
    tube([[0, HY + lift + 1.75, 2.0], [0, HY + lift + 1.35, 2.95], [0, HY + lift + 0.2, 3.9], [0, HY + lift - 0.3, 5.3]], [0.34, 0.34, 0.3, 0.26], trim, 4);
    mirrored(s => {
      box([s * 0.42, HY + lift - 1.15, 5.8], [0.24, 0.3, 0.08], 'black');
      box([s * 1.3, HY + lift + 0.55, 3.05], [0.55, 0.22, 0.2], 'black', norm([1, s * 0.35, -s * 0.5]));
      box([s * 1.35, HY + lift + 0.98, 2.95], [0.75, 0.18, 0.26], trim, norm([1, s * 0.3, -s * 0.45]));
      tusk([s * 1.15, HY + lift - 1.75, 3.8], [s * 1.9, -0.3, 0.7], [0, 3.3, 0], 0.66);
      tube([[s * 2.0, HY + lift + 1.5, 0.8], [s * 3.1, HY + lift + 2.9, 0.4], [s * 3.3, HY + lift + 4.0, 0.2]], [0.9, 0.6, 0.08], mat, 5);
    });
  };
  /// A coat of boar hide to the thigh, bristles standing along the shoulders.
  const boarCoat = (open, low = 8.2) => {
    chest('boar', 0.12);
    skirt('boar', low, 1.05);
    loft([ring(low + 0.45, 4.3, 3.15), ring(low - 0.1, 4.38, 3.22)], 'hide');
    if (open) chest((i, j) => j === 11 ? open : 'boar', 0.2, 0, 4);
    const was = into('collar');
    pelt([ring(23.4, 2.6, 2.4, 14), ring(22.0, 4.7, 3.25, 14), ring(20.9, 4.95, 3.4, 14)], 'boar', 1.0);
    mirrored(s => { for (let k = 0; k < 4; k++) limb([s * (2.4 + k * 0.75), 22.9 - k * 0.45, -0.6], [s * (2.9 + k * 0.9), 25.0 - k * 0.6, -1.4], [[0, 0.42], [1, 0.03]], 'boar', 4); });
    into(was);
  };
  const toggles = () => { for (const y of [16.3, 18.0, 19.7]) tube([[-0.9, y, 2.9], [0, y + 0.1, 3.05], [0.9, y, 2.9]], [0.1, 0.28, 0.1], 'bone', 5); };
  /// Iron plates hung from the belt.
  const tassets = trim => {
    for (const a of [0.6, -0.6, 1.8, -1.8]) {
      const out = [Math.sin(a), 0, Math.cos(a)], across = [Math.cos(a), 0, -Math.sin(a)];
      const to = (u, v, t) => add([out[0] * (3.6 + (14.2 - v) * 0.22 + t), v, out[2] * (2.75 + (14.2 - v) * 0.22 + t)], mul(across, u));
      plate([[-1.4, 14.2], [1.4, 14.2], [1.5, 10.6], [0, 9.3], [-1.5, 10.6]], to, 0.18, 'iron', trim);
      box(to(0, 11.4, 0.28), [0.3, 0.3, 0.2], 'bone');
    }
  };
  /// A spear shaft long enough to couch from a boar's back.
  const shaft = (o = {}) => spear.haft(16.4, { from: -13.2, grips: [-1.1], r: 0.44, ...o });
  const point = (len, w, mat = 'steel') => {
    limb(spear.at(16.2), spear.at(17.8), [[0, 0.7], [1, 0.55]], 'iron', 8);
    spear.head([[-0.6, 17.6], [-w, 17.6 + len * 0.35], [0, 17.6 + len], [w, 17.6 + len * 0.35], [0.6, 17.6]], mat, 'iron', 0.34);
  };
  const wings = (reach, rise, v = 17.0, mat = 'bone', r = 0.55) => mirrored(s => tusk(spear.at(v, s * 0.5), mul(spear.edge, s * reach), mul(up, rise), r, mat));

  // ===================================================== Tusksworn: boar-hide coat, tusked helm
  const tusksworn = {
    helm: {
      a: () => { standIn(); dome('iron', 'blue'); back('hide', -3.0); cheeks(1.2, 2.6); mirrored(s => tusk([s * 2.2, HY + 1.7, 0.6], [s * 1.9, 0.4, 0.2], [0, 2.6, 0], 0.58)); },
      b: () => { standIn(); dome('hide', 'iron'); back('boar', -3.0); crest('boar', 0.7); cheeks(1.5, 3.0); },
      c: () => { standIn(); dome('iron', 'iron'); back('boar', -3.2); mirrored(s => { tusk([s * 1.5, HY + 1.35, 2.1], [s * 2.5, 0.2, 0.8], [0, 3.0, 0], 0.62); tusk([s * 2.55, HY - 1.2, 1.2], [s * 0.9, -0.3, 1.1], [0, 1.7, 0], 0.45); }); box([0, HY + 0.1, 2.65], [0.28, 0.9, 0.14], 'iron'); },
    },
    torso: {
      a: () => { boarCoat(null); toggles(); strap(1, 'blue', 0.36, 0.65); belt(); },
      b: () => { boarCoat('mail'); flap(1, 'blue', 'bone', 7.0, 1.6); belt('leather'); },
      c: () => { boarCoat('blue'); strap(-1, 'leather', 0.36, 0.4); belt('hide'); lib.dye({ gold: 'leather' }, () => S.tools.claws(21.0, 2.7)); },
    },
    arms: {
      a: J => { bare(J); bracer(J, 'leather', 'leatherdk', 0.28); fist(J, 'leather'); },
      b: J => { bare(J); into('uarm'); limb(J.shoulder, J.elbow, [[-0.14, 0.7], [0.06, 1.85], [0.50, 1.72]], 'boar', 8, { capA: 'boar' }); ringOn(J, 0.46, 'leather', 1.80); bracer(J, 'hide', 'leatherdk', 0.35); fist(J, 'leather'); },
      c: J => { bare(J); ringOn(J, 0.44, 'blue'); bracer(J, 'iron', 'leather', 0.30); for (const s of outer(J)) { into('farm'); tusk(add(mix(J.elbow, J.wrist, 0.3), [s * 1.3, 0, 0]), [s * 0.8, 0, 0], [0, 1.6, 0], 0.32); } fist(J, 'leather'); },
    },
    legs: {
      a: J => { thigh(J, 'hide'); shin(J, 'leather'); furTop(J, 'boar'); boot(J, 'leather'); },
      b: J => { thigh(J, 'navy'); shin(J, 'boar'); wraps(J, 'leather'); boot(J, 'leather'); },
      c: J => { thigh(J, 'leather'); shin(J, 'mail'); limb(add(J.knee, [0, 0, 0.2]), add(J.knee, [0, 0, 1.9]), [[0, 1.35], [0.55, 1.1], [1, 0.15]], 'iron', 8, { capB: 'iron' }); furTop(J, 'boar'); boot(J, 'leatherdk'); },
    },
    weapon: {
      // the boar spear: a broad point, two tusks for wings
      a: () => { shaft(); point(8.0, 1.9); wings(2.5, 2.4); },
      // a long leaf with a pennant of hide
      b: () => { shaft({ wrap: 'hide' }); point(9.6, 1.4); wings(1.6, -1.2, 16.2, 'iron', 0.4); for (const [v, mat] of [[12.4, 'blue'], [10.8, 'navy']]) lib.cloth([[spear.at(v + 1.6, 0.4), spear.at(v + 1.4, 3.0), spear.at(v + 0.6, 5.2)], [spear.at(v, 0.4), spear.at(v, 2.6), spear.at(v + 0.1, 4.4)]], mat, spear.flat, 0.12); },
      // a tusk-headed spear
      c: () => { shaft(); limb(spear.at(16.0), spear.at(18.0), [[0, 0.75], [1, 0.6]], 'hide', 8); tusk(spear.at(17.6, -0.2), mul(spear.edge, 1.4), mul(up, 8.4), 0.9); wings(2.2, 2.6, 16.4, 'bone', 0.45); },
    },
  };

  // ===================================================== Ironbristle Thane: iron boar-face helm with a bristle crest
  /// Iron rows over mail, no gold: that is the Jarl's.
  const plates = () => lib.dye({ gold: 'leather', golddk: 'leatherdk' }, () => lamellar());
  const hideCape = (mat = 'boar') => cloak(mat, 'hide');
  const ironbristle = {
    helm: {
      // the whole boar's face drawn down
      a: () => { dome('iron', 'iron'); back('mail', -3.4); loft([ring(HY - 2.4, 2.3, 2.3), ring(HY + 0.7, 2.55, 2.55)], 'iron'); boarFace(0); crest('boar', 1.15); },
      // the face pushed up on his brow, his own below
      b: () => { standIn(); dome('iron', 'blue'); back('mail', -3.4); boarFace(2.5); crest('blue', 1.0, 3.6); cheeks(1.1, 2.4); },
      // a black iron face and a tall crest in the colour
      c: () => { dome('iron', 'leather'); back('mail', -3.4); loft([ring(HY - 2.4, 2.3, 2.3), ring(HY + 0.7, 2.55, 2.55)], 'steeldk'); boarFace(0, 'steeldk', 'iron'); crest('blue', 1.45); },
    },
    torso: {
      a: () => { plates(); skirt('mail', 9.2); tassets('leather'); flap(1, 'blue', 'bone', 7.0, 1.5); belt(); shoulderPelt(1, 'boar'); shoulderPelt(-1, 'boar'); hideCape(); },
      b: () => { boarCoat(null, 8.4); chest('iron', 0.34, 1, 4); for (const y of [16.0, 17.5, 19.1]) mirrored(s => tube([[s * 0.4, y, 3.1], [s * 2.0, y + 0.35, 2.95], [s * 3.1, y + 1.2, 2.2]], [0.36, 0.3, 0.06], 'bone', 5, { capA: 'bone' })); flap(1, 'blue', 'bone', 7.2, 1.6); belt('leather'); hideCape(); },
      c: () => { plates(); skirt('mail', 9.4); tassets('steeldk'); strap(-1, 'blue', 0.55, 0.8); plate(Array.from({ length: 10 }, (_, k) => [Math.sin(k * Math.PI / 5) * 1.7, 18.1 + Math.cos(k * Math.PI / 5) * 1.7]), (u, v, t) => [u, v, 3.3 + t], 0.24, 'iron', 'steeldk'); mirrored(s => tusk([s * 0.4, 17.5, 3.7], [s * 0.9, 0, 0.1], [0, 1.6, 0], 0.32)); belt(); mantle('boar', 0.95); hideCape('blue'); },
    },
    arms: {
      a: J => { bare(J); tuskPad(J, 'iron', 'leather', 1.05); bracer(J, 'iron', 'leather', 0.20); fist(J, 'leather'); },
      b: J => { bare(J); into('pad'); pelt([lib.around(mix(J.shoulder, J.elbow, -0.28), sub(J.shoulder, J.elbow), 0.6, 10), lib.around(mix(J.shoulder, J.elbow, 0.0), sub(J.shoulder, J.elbow), 2.0, 10), lib.around(mix(J.shoulder, J.elbow, 0.34), sub(J.shoulder, J.elbow), 2.05, 10)], 'boar', 0.9); ringOn(J, 0.56, 'iron', 1.68); bracer(J, 'iron', 'leatherdk', 0.24); fist(J, 'leather'); },
      c: J => { bare(J); into('uarm'); limb(J.shoulder, J.elbow, [[-0.14, 0.7], [0.06, 1.85], [0.55, 1.72]], 'mail', 8, { capA: 'mail' }); tuskPad(J, 'steeldk', 'iron', 0.9); bracer(J, 'steeldk', 'iron', 0.18); fist(J, 'leather'); },
    },
    legs: {
      a: S.SLOTS.legs.c,
      b: J => { thigh(J, 'mail'); shin(J, 'mail'); limb(J.knee, J.ankle, [[-0.08, 1.2], [0.12, 1.75], [0.40, 1.68], [0.98, 1.15]], 'iron', 8, { capA: 'iron' }); furTop(J, 'boar'); boot(J, 'iron'); },
      c: J => { thigh(J, 'leatherdk'); shin(J, 'iron'); wraps(J, 'leather'); tusk(add(J.knee, [0, 0.1, 1.2]), [0, 0.1, 1.0], [0, 1.9, 0], 0.4); boot(J, 'iron'); },
    },
    weapon: {
      // a heavy winged spear
      a: () => { shaft({ r: 0.52 }); point(10.0, 2.4); wings(3.2, 3.0, 17.0, 'iron', 0.6); },
      // tusks on both sides of a long point
      b: () => { shaft({ r: 0.52, wrap: 'hide' }); point(9.0, 1.6); wings(3.0, 4.2, 17.2, 'bone', 0.68); wings(2.0, 2.2, 14.6, 'bone', 0.4); },
      // a boar spear with an axe blade under the point
      c: () => { shaft({ r: 0.52 }); point(8.6, 1.5); spear.head([[0.3, 16.6], [2.8, 17.2], [4.2, 19.4], [4.6, 15.2], [3.4, 11.8], [2.2, 13.8], [0.3, 13.8]]); spear.bright([[4.2, 19.4], [4.6, 15.2], [3.4, 11.8]]); tusk(spear.at(15.0, -0.4), mul(spear.edge, -2.4), mul(up, 2.6), 0.55); },
    },
  };

  const KITS = { tusksworn, ironbristle };
  return { lib, SLOTS: KITS[name], head: HY, R, L, grip: spear.grip };
}
