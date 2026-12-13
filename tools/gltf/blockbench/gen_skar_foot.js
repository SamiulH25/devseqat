// Skar's foot without shields (docs/pre-demo/TROOP_DESIGN.md): Horncall Kinsman (`kinsman`), Treefeller, Avalanche
// Reaver (`reaver`), Hamstringer and Horsereaper. Shared pieces come from gen_skar.js.
// Called with a kit's name by preview_skar.js; returns its three of every part.
async (repo, sink, shared, name) => {
  const fs = requireNativeModule('fs');
  const dir = repo + '/tools/gltf/blockbench/';
  const load = f => eval(fs.readFileSync(dir + f, 'utf8'));
  const lib = shared ?? load('bb_brevon_lib.js')(sink);
  const S = await load('gen_skar.js')(repo, sink, lib, 'gatesplitter');
  const { into, add, sub, mul, norm, mix, face, loft, ring, arc, limb, tube, box, plate } = lib;
  const {
    held, twoHand, mirrored, tusk, pelt, standIn, dome, cheeks, back, chest, belt, skirt, flap, strap, shoulderPelt, mantle, cloak,
    fist, bare, bracer, ringOn, tuskPad, boot, thigh, shin, wraps, furTop, lamellar,
  } = S.tools;
  const HY = S.head, W = S.SLOTS;

  // ================= heads =================
  /// His own hair and beard show; the hair here is only for the preview.
  const bareHead = () => {
    standIn();
    if (sink) return;
    loft([ring(HY + 0.8, 2.2, 2.2), ring(HY + 1.9, 1.95, 1.95), ring(HY + 2.55, 0.8, 0.8)], 'fur', { capB: 'fur' });
    back('fur', -2.2);
  };
  const headband = mat => loft([ring(HY + 0.75, 2.4, 2.4), ring(HY + 1.35, 2.35, 2.35)], mat);
  /// A close cap of leather, hide or fur.
  const cap = (mat, trim) => {
    standIn(); back(mat, -2.0);
    loft([[0.75, 2.62], [1.7, 2.45], [2.65, 1.85], [3.25, 0.6]].map(([y, r]) => ring(HY + y, r, r)), mat, { capB: mat });
    loft([ring(HY + 0.6, 2.72, 2.72), ring(HY + 1.15, 2.70, 2.70)], trim);
  };
  /// A pelt drawn up over the head, falling to the shoulders.
  const peltHood = (mat, ears = true) => {
    standIn();
    loft([arc(HY - 1.8, 2.75, 55, 305, 10), arc(HY - 0.2, 2.9, 55, 305, 10), arc(HY + 1.3, 2.85, 55, 305, 10)], mat, { closed: false });
    loft([ring(HY + 1.25, 2.9, 2.95), ring(HY + 2.5, 2.6, 2.7), ring(HY + 3.35, 1.7, 1.8), ring(HY + 3.75, 0.45, 0.5)], mat, { capB: mat });
    // the brow of the beast, hanging forward in tufts
    for (let k = -2; k <= 2; k++) {
      const a = k * 0.34, p = [Math.sin(a - 0.2) * 2.95, HY + 1.65, Math.cos(a - 0.2) * 2.95], q = [Math.sin(a + 0.2) * 2.95, HY + 1.65, Math.cos(a + 0.2) * 2.95];
      face([p, q, [Math.sin(a) * 3.35, HY + (k % 2 ? 0.8 : 0.45), Math.cos(a) * 3.35]], mat, [0, HY, 0]);
    }
    if (ears) mirrored(s => tube([[s * 1.8, HY + 2.9, 0.3], [s * 2.55, HY + 4.3, 0.1], [s * 2.65, HY + 5.2, 0]], [0.9, 0.55, 0.08], mat, 6));
    const was = into('collar');
    pelt([ring(HY - 2.0, 2.8, 2.8, 14), ring(21.7, 4.2, 3.2, 14)], mat, 1.0);
    into(was);
  };

  // ================= bodies =================
  const tunic = (mat, hem, low = 9.0) => {
    chest(mat, -0.04); skirt(mat, low);
    loft([ring(low + 0.5, 4.1, 3.0), ring(low - 0.05, 4.2, 3.08)], hem);
  };
  /// A vest open down the front over whatever is under it.
  const vest = (mat, under, g = 0.18, wide = true) => chest((i, j) => j === 11 || wide && (j === 10 || j === 0) ? under : mat, g, 0, 5);
  const lacing = () => { for (const y of [15.9, 17.4, 18.9, 20.4]) box([0, y, y > 18 ? 2.82 : 2.55], [0.85, 0.14, 0.14], 'leatherdk'); };
  /// The war horn he answers to, slung at his left hip.
  const warHorn = () => {
    const was = into('belt');
    tube([[3.9, 13.9, -0.6], [5.0, 11.9, 0.7], [4.9, 11.0, 2.6], [3.9, 11.7, 4.2]], [1.15, 0.9, 0.56, 0.2], 'bone', 8, { capA: 'black', capB: 'bone' });
    limb([3.8, 14.1, -0.75], [4.25, 13.2, -0.15], [[0, 1.3], [1, 1.2]], 'iron', 8);
    limb([5.0, 11.4, 1.5], [4.95, 11.1, 2.2], [[0, 0.9], [1, 0.84]], 'leather', 8);
    tube([[4.3, 12.8, 0.2], [3.4, 14.6, 1.7]], [0.22, 0.22], 'leatherdk', 4);
    into(was);
  };

  // ================= limbs =================
  /// Strips wound round the forearm.
  const wound = (J, mat, from = 0.28) => {
    into('farm');
    for (let t = from; t < 0.92; t += 0.17) limb(J.elbow, J.wrist, [[t, 1.50 - t * 0.6], [t + 0.12, 1.43 - t * 0.6]], mat);
  };
  const trousers = (mat, bind, shoe = 'leather') => J => { thigh(J, mat, 0.92); shin(J, mat); if (bind) wraps(J, bind); boot(J, shoe); };

  // ===================================================== Horncall Kinsman: rough tunic, one fur shoulder, hand axe, war horn
  const ONE = {
    R: { ...S.R, elbow: [-6.3, 17.2, -0.4], wrist: [-6.7, 14.4, 2.2] },
    L: { ...S.L, elbow: [6.1, 17.2, -0.2], wrist: [6.5, 14.2, 1.4] },
  };
  const small = held([-6.9, 13.9, 2.8], norm([-0.3, 0.72, 0.62]), [-1, -0.4, 0.35]);
  const shortHaft = (o = {}) => small.haft(7.6, { from: -2.6, grips: [-1.1], r: 0.42, band: null, ...o });
  const kinsman = {
    helm: {
      a: () => { bareHead(); headband('blue'); },
      b: () => cap('hide', 'leatherdk'),
      c: () => { cap('fur', 'blue'); },
    },
    torso: {
      a: () => { tunic('linen', 'blue'); shoulderPelt(1, 'fur'); strap(-1, 'leather', 0.2, 0.3); belt('leather'); warHorn(); },
      b: () => { tunic('blue', 'navy', 9.6); shoulderPelt(-1, 'fur'); strap(1, 'hide', 0.2, 0.35); belt(); warHorn(); },
      c: () => { tunic('russet', 'linen', 8.6); strap(-1, 'blue', 0.22, 0.75); shoulderPelt(1, 'hide'); belt('leather'); warHorn(); },
    },
    arms: {
      a: J => { bare(J); wound(J, 'linen', 0.62); fist(J); },
      b: J => { bare(J); into('uarm'); limb(J.shoulder, J.elbow, [[-0.12, 0.7], [0.08, 1.75], [0.42, 1.66]], 'linen', 8, { capA: 'linen' }); fist(J); },
      c: J => { bare(J); ringOn(J, 0.48, 'blue'); bracer(J, 'hide', 'leatherdk', 0.55); fist(J); },
    },
    legs: {
      a: trousers('russet', 'linen'),
      b: trousers('navy', null),
      c: trousers('hide', 'leatherdk', 'hide'),
    },
    weapon: {
      // a hatchet
      a: () => { shortHaft(); small.head([[0.2, 7.2], [1.6, 7.5], [3.2, 8.4], [3.4, 6.0], [2.8, 3.8], [1.4, 5.1], [0.2, 5.2]]); small.bright([[3.2, 8.4], [3.4, 6.0], [2.8, 3.8]]); },
      // a bearded hand axe
      b: () => { shortHaft({ wrap: 'hide' }); small.head([[0.2, 7.4], [2.8, 7.8], [3.5, 5.2], [2.9, 2.6], [1.9, 4.8], [0.2, 5.4]]); small.bright([[2.8, 7.8], [3.5, 5.2], [2.9, 2.6]]); tusk(small.at(6.4, -0.3), mul(small.edge, -1.1), mul(norm([-0.3, 0.72, 0.62]), 1.4), 0.3, 'iron'); },
      // a hatchet with a bone spur behind
      c: () => { shortHaft(); small.head([[0.2, 7.6], [2.3, 8.2], [3.0, 6.4], [2.3, 4.6], [0.2, 5.4]], 'iron', 'steel'); tusk(small.at(6.2, -0.4), mul(small.edge, -1.5), mul(norm([-0.3, 0.72, 0.62]), 1.8), 0.4); },
    },
  };

  // ===================================================== Treefeller: leather jerkin, wrapped forearms, long felling axe
  const big = held(twoHand.hand, twoHand.up);
  const treefeller = {
    helm: {
      a: () => cap('leather', 'leatherdk'),
      b: () => { bareHead(); headband('leather'); box([0, HY + 1.05, 2.42], [0.55, 0.42, 0.14], 'bone'); },
      c: () => { cap('leather', 'iron'); mirrored(s => tusk([s * 2.5, HY + 0.9, 0.9], [s * 0.9, 0, 0.7], [0, 1.7, 0], 0.4)); },
    },
    torso: {
      // laced shut, the colour below
      a: () => { tunic('navy', 'blue'); chest('leather', 0.16, 0, 5); skirt('leather', 11.4, 1.04); lacing(); belt(); },
      // open over a coloured shirt
      b: () => { tunic('blue', 'navy'); vest('leather', 'blue', 0.18, false); loft([ring(21.3, 4.2, 2.5), ring(22.5, 2.7, 1.9)], 'leatherdk'); belt('hide'); },
      // fur at the neck, a broad sash
      c: () => { tunic('linen', 'russet'); chest('leather', 0.16, 0, 5); skirt('leather', 11.0, 1.04); strap(1, 'blue', 0.34, 0.65); mantle('fur', 0.72); belt(); },
    },
    arms: {
      a: J => { bare(J); wound(J, 'leather'); fist(J); },
      b: J => { bare(J); ringOn(J, 0.46, 'blue'); wound(J, 'linen'); fist(J); },
      c: J => { bare(J); ringOn(J, 0.40, 'leatherdk', 1.70); wound(J, 'hide', 0.22); into('farm'); limb(J.elbow, J.wrist, [[0.54, 1.30], [0.66, 1.22]], 'iron'); fist(J); },
    },
    legs: {
      a: trousers('navy', 'leather'),
      b: J => { thigh(J, 'hide', 0.92); shin(J, 'leather'); furTop(J, 'fur'); boot(J, 'leather'); },
      c: trousers('russet', 'leatherdk', 'leatherdk'),
    },
    weapon: {
      // the broad felling blade
      a: () => { big.haft(18.0, { from: -6.0, band: null }); big.head([[0.2, 17.6], [2.6, 18.3], [4.6, 19.2], [5.2, 16.4], [4.8, 13.4], [2.6, 14.0], [0.2, 14.2]]); big.bright([[4.6, 19.2], [5.2, 16.4], [4.8, 13.4]]); box(big.at(15.9, -0.9), [0.9, 1.6, 0.6], 'iron', big.edge, twoHand.up, big.flat); },
      // a long narrow bit
      b: () => { big.haft(18.2, { from: -6.0, band: null, wrap: 'hide' }); big.head([[0.2, 17.6], [4.2, 18.9], [5.8, 17.6], [5.9, 15.6], [4.4, 15.0], [0.2, 15.0]]); big.bright([[4.2, 18.9], [5.8, 17.6], [5.9, 15.6]]); tusk(big.at(16.4, -0.4), mul(big.edge, -1.7), mul(twoHand.up, 2.2), 0.45, 'iron'); },
      // a heavy wedge, bound on with hide
      c: () => { big.haft(18.0, { from: -6.0, band: null }); big.head([[-1.8, 17.8], [1.6, 17.8], [4.4, 19.6], [4.9, 15.9], [3.9, 12.4], [1.6, 14.4], [-1.8, 14.4]], 'steeldk', 'iron', 0.55); big.bright([[4.4, 19.6], [4.9, 15.9], [3.9, 12.4]]); for (const v of [13.4, 18.6]) limb(big.at(v), big.at(v + 0.6), [[0, 0.82], [1, 0.82]], 'hide'); },
    },
  };

  // ===================================================== Avalanche Reaver: white pelt hood, heavy mantle, double-hooked axe
  /// One bit of the great axe, `s` the side: it ends above in a long hook.
  const hooked = (s, reach = 1, low = 0) => {
    big.head([[s * 0.2, 19.4], [s * 2.6 * reach, 19.6], [s * 4.8 * reach, 21.6], [s * 4.6 * reach, 25.6], [s * 7.0 * reach, 21.0], [s * 7.2 * reach, 17.0], [s * 5.2 * reach, 12.4 - low], [s * 3.0 * reach, 16.0], [s * 0.2, 16.4]], 'steeldk', 'iron', 0.36);
    big.bright([[s * 4.6 * reach, 25.6], [s * 7.0 * reach, 21.0], [s * 7.2 * reach, 17.0], [s * 5.2 * reach, 12.4 - low]]);
  };
  const longHaft = o => big.haft(21.4, { from: -9.4, grips: [-1.3, 6.2, -7.4], r: 0.56, ...o });
  const iced = () => { lamellarPlain(); skirt('mail', 9.2); };
  /// Rows of iron plates, no gilding: that is the Jarl's.
  const lamellarPlain = () => lib.dye({ gold: 'leather', golddk: 'leatherdk' }, () => lamellar());
  const reaver = {
    helm: {
      a: () => { peltHood('frost'); box([0, HY + 0.1, 2.62], [0.26, 0.85, 0.14], 'iron'); loft([arc(HY + 0.75, 2.45, -55, 55, 6), arc(HY + 1.3, 2.45, -55, 55, 6)], 'iron', { closed: false }); },
      b: () => { peltHood('frost', false); loft([arc(HY + 0.7, 2.5, -55, 55, 6), arc(HY + 1.35, 2.5, -55, 55, 6)], 'iron', { closed: false }); cheeks(1.3, 2.8); },
      c: () => { peltHood('frost'); mirrored(s => tusk([s * 1.4, HY + 2.6, 2.2], [s * 2.4, 0.4, 1.0], [0, 3.2, 0], 0.62)); },
    },
    torso: {
      a: () => { iced(); flap(1, 'blue', 'frost', 7.0); belt(); mantle('frost', 1.04); cloak('frost', 'frost'); },
      b: () => { chest('mail'); skirt('mail', 8.4); loft([ring(8.9, 4.2, 3.08), ring(8.35, 4.28, 3.14)], 'frost'); strap(1, 'blue', 0.3, 0.8); strap(-1, 'leather', 0.36); belt(); mantle('frost', 1.1); cloak('blue', 'frost'); },
      c: () => { iced(); flap(1, 'blue', 'frost', 7.6, 1.6); flap(-1, 'blue', 'frost', 7.6); belt('hide'); mantle('frost', 0.96); shoulderPelt(1, 'frost'); shoulderPelt(-1, 'frost'); cloak('frost', 'frost'); },
    },
    arms: {
      a: J => { bare(J); tuskPad(J, 'iron', 'leather', 1.0); bracer(J, 'iron', 'leatherdk', 0.22); fist(J, 'leather'); },
      b: J => { bare(J); ringOn(J, 0.44, 'iron', 1.70); bracer(J, 'iron', 'leather', 0.30); into('farm'); pelt([lib.around(mix(J.elbow, J.wrist, 0.18), sub(J.elbow, J.wrist), 1.4, 10), lib.around(mix(J.elbow, J.wrist, 0.44), sub(J.elbow, J.wrist), 1.8, 10)], 'frost', 0.6); fist(J, 'leather'); },
      c: J => { bare(J); into('uarm'); limb(J.shoulder, J.elbow, [[-0.14, 0.7], [0.06, 1.85], [0.55, 1.72]], 'mail', 8, { capA: 'mail' }); ringOn(J, 0.52, 'leather', 1.80); wound(J, 'leatherdk'); fist(J, 'leather'); },
    },
    legs: {
      a: W.legs.c,
      b: J => { thigh(J, 'mail'); shin(J, 'frost'); wraps(J, 'leather'); furTop(J, 'frost'); boot(J, 'leather'); },
      c: J => { thigh(J, 'navy'); shin(J, 'leather'); limb(J.knee, J.ankle, [[0.50, 1.40], [0.98, 1.14]], 'iron'); furTop(J, 'frost'); boot(J, 'iron'); },
    },
    weapon: {
      // two hooked bits
      a: () => { longHaft(); hooked(1); hooked(-1); limb(big.at(21.0), big.at(24.0), [[0, 0.5], [1, 0.04]], 'iron', 4); },
      // the great bit before, a small one behind
      b: () => { longHaft({ wrap: 'hide' }); hooked(1, 1.15, 1.2); hooked(-1, 0.65, -1.6); },
      // two bits and a bone hook at the crown
      c: () => { longHaft(); hooked(1, 0.95); hooked(-1, 0.95); mirrored(s => tusk(big.at(20.6, s * 0.4), mul(big.edge, s * 2.0), mul(twoHand.up, 4.4), 0.66)); },
    },
  };

  // ===================================================== Hamstringer: light leathers, long hooked axe
  /// A long axe with its beard drawn down into a hook for a leg.
  const hookAxe = (deep, { wrap = 'leatherdk', tip = 'steel' } = {}) => {
    big.haft(19.0, { from: -7.4, band: null, wrap, r: 0.44 });
    big.head([[0.2, 18.6], [2.4, 18.9], [3.3, 17.0], [3.0, 14.6], [4.6 + deep, 12.2], [4.2 + deep, 9.6], [2.0 + deep, 10.8], [2.7 + deep, 12.0], [1.5, 14.4], [0.2, 15.6]]);
    big.bright([[2.4, 18.9], [3.3, 17.0], [3.0, 14.6], [4.6 + deep, 12.2], [4.2 + deep, 9.6]]);
    limb(big.at(19.0), big.at(21.8), [[0, 0.4], [1, 0.04]], tip, 4);
  };
  const lightChest = mat => { chest('skin', -0.1); vest(mat, 'skin', 0.14, false); };
  const hamstringer = {
    helm: {
      a: () => { bareHead(); headband('blue'); tube([[1.9, HY + 1.0, -1.4], [2.6, HY - 0.4, -2.6], [2.4, HY - 2.2, -3.0]], [0.35, 0.3, 0.08], 'blue', 5); },
      b: () => cap('leather', 'leatherdk'),
      c: () => { cap('hide', 'blue'); mirrored(s => tusk([s * 2.55, HY + 0.8, 0.7], [s * 0.7, 0, 0.6], [0, 1.3, 0], 0.3)); },
    },
    torso: {
      a: () => { lightChest('leather'); skirt('leather', 11.0, 0.96); flap(1, 'blue', 'navy', 8.6, 1.5); belt(); },
      b: () => { lightChest('hide'); skirt('blue', 10.4, 0.96); strap(1, 'leatherdk', 0.1, 0.3); strap(-1, 'leatherdk', 0.1, 0.3); belt('leather'); },
      c: () => { chest('leather'); skirt('leatherdk', 10.8, 0.98); strap(-1, 'blue', 0.2, 0.7); flap(-1, 'blue', 'navy', 9.0, 1.5); belt('hide'); },
    },
    arms: {
      a: J => { bare(J); wound(J, 'leather', 0.58); fist(J); },
      b: J => { bare(J); ringOn(J, 0.46, 'blue'); bracer(J, 'leather', 'leatherdk', 0.50); fist(J); },
      c: J => { bare(J); ringOn(J, 0.36, 'leatherdk', 1.70); wound(J, 'linen', 0.45); fist(J); },
    },
    legs: {
      a: trousers('navy', 'hide'),
      b: trousers('leather', 'leatherdk', 'leatherdk'),
      c: trousers('russet', 'linen', 'hide'),
    },
    weapon: {
      a: () => hookAxe(0),
      b: () => hookAxe(1.2, { wrap: 'hide' }),
      c: () => { hookAxe(0.5, { tip: 'bone' }); tusk(big.at(16.8, -0.4), mul(big.edge, -1.8), mul(twoHand.up, 2.0), 0.42); },
    },
  };

  // ===================================================== Horsereaper: iron arm guards, long crescent blade
  /// A crescent on the end of a long haft, horns forward and back along it.
  const crescent = (size, { wrap = 'leatherdk', rear = null } = {}) => {
    big.haft(17.6, { from: -8.2, wrap, r: 0.48 });
    // a moon on a short neck, its horns reaching up and down past the haft's end
    const pts = [[-0.4, 17.8], [4.2, 17.8], [3.6, 21.2], [1.2, 26.4], [5.0, 23.8], [6.9, 20.2], [7.5, 16.6], [6.8, 12.6], [4.8, 9.0], [1.0, 6.4], [3.4, 11.6], [4.2, 15.4], [-0.4, 15.4]]
      .map(([u, v]) => [u * size, v]);
    big.head(pts, 'steeldk', 'iron', 0.32);
    big.bright(pts.slice(3, 10));
    limb(big.at(17.4), big.at(19.0), [[0, 0.6], [1, 0.25]], 'iron', 8, { capB: 'iron' });
    if (rear) tusk(big.at(15.6, -0.4), mul(big.edge, -2.4), mul(twoHand.up, 2.8), 0.55, rear);
  };
  /// The reaper's guard: iron from above the elbow to the knuckles.
  const guard = (J, rim) => {
    bare(J);
    into('uarm'); limb(J.shoulder, J.elbow, [[0.62, 1.55], [0.92, 1.45], [1.08, 1.2]], 'iron', 8, { capB: 'iron' });
    into('farm');
    limb(J.elbow, J.wrist, [[-0.04, 1.35], [0.22, 1.66], [0.66, 1.34], [1.0, 1.0]], 'iron', 8, { capA: 'iron' });
    for (const t of [0.08, 0.50, 0.92]) limb(J.elbow, J.wrist, [[t, 1.86 - t * 0.75], [t + 0.07, 1.83 - t * 0.75]], rim);
  };
  const horsereaper = {
    helm: {
      a: () => { standIn(); dome('iron', 'blue'); back('mail'); cheeks(0.7, 1.7); },
      b: () => { standIn(); dome('iron', 'leather'); back('hide'); box([0, HY + 0.1, 2.65], [0.26, 0.9, 0.14], 'iron'); mirrored(s => tusk([s * 2.4, HY + 1.5, 0.5], [s * 1.7, 0.3, 0.3], [0, 2.2, 0], 0.5)); },
      c: () => { standIn(); dome('iron', 'iron'); back('mail', -3.2); loft([arc(HY + 0.5, 3.4, -180, 180, 14), arc(HY + 1.0, 2.6, -180, 180, 14)], 'iron', { closed: false }); },
    },
    torso: {
      a: () => { chest('mail'); skirt('mail', 10.2); vest('leather', 'mail'); flap(1, 'blue', 'leather', 7.8); belt(); },
      b: () => { chest('mail'); skirt('mail', 9.6); chest('hide', 0.16, 0, 3); skirt('hide', 11.2, 1.04); strap(1, 'blue', 0.34, 0.65); shoulderPelt(-1, 'fur'); belt(); },
      c: () => { chest('mail'); skirt('mail', 9.2); loft([ring(9.7, 4.12, 3.02), ring(9.1, 4.2, 3.08)], 'blue'); strap(1, 'leather', 0.25); strap(-1, 'leather', 0.25); shoulderPelt(1, 'hide'); belt('hide'); },
    },
    arms: {
      a: J => { guard(J, 'leather'); fist(J, 'leather'); },
      b: J => { guard(J, 'blue'); into('uarm'); limb(J.shoulder, J.elbow, [[-0.14, 0.7], [0.06, 1.8], [0.40, 1.7]], 'mail', 8, { capA: 'mail' }); fist(J, 'leather'); },
      c: J => { guard(J, 'leatherdk'); for (const s of S.tools.outer(J)) { into('farm'); tusk(add(mix(J.elbow, J.wrist, 0.15), [s * 1.35, 0, 0]), [s * 0.9, 0, 0], [0, 1.9, 0], 0.36); } fist(J, 'leather'); },
    },
    legs: {
      a: W.legs.a,
      b: W.legs.b,
      c: J => { thigh(J, 'leather'); shin(J, 'mail'); limb(J.knee, J.ankle, [[0.40, 1.48], [0.98, 1.14]], 'iron'); boot(J, 'leatherdk'); },
    },
    weapon: {
      a: () => crescent(1),
      b: () => crescent(0.85, { wrap: 'hide', rear: 'iron' }),
      c: () => crescent(1.12, { rear: 'bone' }),
    },
  };

  const KITS = { kinsman, treefeller, reaver, hamstringer, horsereaper };
  const one = name === 'kinsman';
  return { lib, SLOTS: KITS[name], head: HY, R: one ? ONE.R : S.R, L: one ? ONE.L : S.L, grip: (one ? small : big).grip };
}
