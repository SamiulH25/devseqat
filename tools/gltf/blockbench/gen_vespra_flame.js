// Vespra's noble line, corrupted by the Black Flame (docs/pre-demo/TROOP_DESIGN.md): the Signorial Cadets (`cadet`: red velvet
// over lacquered half-plate, a thorn circlet on a bare head), the Hollow Squires (`squire`: blackened plate, thorn-petal
// pauldrons, ember-lined slashes, a visored greathelm) and the Hollow Knights (`knight`: black iron seamed with ember, a closed
// helm crowned with thorns, a tabard torn at the hem like flame). Soot-black iron needs linen undersleeves, bone-pale tabard
// edges and silver rims or it does not read. The fire itself is drawn by the game (UNIT_MODELS rule 16): only seams, slits and
// the thorns are modelled. Called with a kit's name by preview_vespra.js and export_vespra_kits.js; returns its three of
// every part. Shared pieces come from gen_vespra_base.js.
async (repo, sink, shared, name) => {
  const fs = requireNativeModule('fs');
  const dir = repo + '/tools/gltf/blockbench/';
  const load = f => eval(fs.readFileSync(dir + f, 'utf8'));
  const lib = shared ?? load('bb_brevon_lib.js')(sink);
  const B = await load('gen_vespra_base.js')(repo, sink, lib);
  const { S, C, T, tools: V, HY, CHEST } = B;
  const { into, add, sub, mul, norm, mix, face, loft, ring, arc, limb, tube, box, plate, cloth } = lib;
  const { standIn, belt } = T;
  const LV = sink?.level ?? 0;

  // ---------- the two-hander ----------
  // The game puts the main hand under the guard and the off hand 3.84 units below it (OffHandOffset), so the model is
  // measured from the off hand and its grip frame is the main hand's, 3.84 up.
  const TWO = V.POSES.two, lower = V.gripOf(TWO.L), upper = V.gripOf(TWO.R);
  const two = V.held(lower, norm(sub(upper, lower)), [-1, -0.25, 0.35]);
  const twoGrip = { ...two.grip, at: two.at(3.84) };
  const hilt = (wrap = 'leatherdk', pom = 0.6, pomMat = 'steeldk') => {
    limb(two.at(-2.0), two.at(5.1), [[0, 0.36], [1, 0.36]], wrap, 8, { capA: 'steeldk' });
    limb(two.at(-3.0), two.at(-1.9), [[0, pom * 0.5], [0.45, pom], [1, pom * 0.7]], pomMat, 8, { capA: pomMat });
  };
  const crossbar = (w, mat = 'steeldk', y = 5.5, r = 0.32) => limb(two.at(y, -w), two.at(y, w), [[0, r * 0.8], [0.5, r], [1, r * 0.8]], mat, 8, { capA: mat, capB: mat });
  /// A flamberge's blade: straight at the root, then the whole blade snaking, narrowing to a point.
  const wavy = (from, to, w, amp, waves, tip = 3.4) => {
    const N = [24, 14, 9][LV], st = [[5.7, -0.85, 0.85], [from, -0.85, 0.85]];
    for (let i = 1; i <= N; i++) {
      const t = i / N, s = from + (to - from) * t, left = to - s, k = left < tip ? Math.max(0.05, left / tip) : 1;
      const wave = Math.sin(t * waves * 2 * Math.PI) * amp * Math.min(1, t * 4) * (1 - 0.35 * t);
      st.push([s, -w * k + wave, w * k + wave]);
    }
    return st;
  };
  /// A kriegsmesser's blade: a straight back and a cutting edge that ripples.
  const rippled = (from, to, amp, tip = 2.2) => {
    const N = [20, 12, 8][LV], st = [[5.7, -0.7, 0.9], [from, -0.75, 1.3]];
    for (let i = 1; i <= N; i++) {
      const t = i / N, s = from + (to - from) * t, k = Math.min(1, Math.max(0.15, (to - s) / tip + 0.1));
      st.push([s, -0.75 * (0.4 + 0.6 * k), (1.55 + Math.sin(s * 1.75) * amp) * k]);
    }
    return st;
  };
  const flame = (st, o) => V.blade(two, st, o);
  /// A guard whose quillons are thorns.
  const thornGuard = (n = 2, mat = 'steel', y = 5.5) => {
    crossbar(1.4, mat, y, 0.34);
    for (const s of [-1, 1]) {
      tube([two.at(y, s * 1.2), two.at(y - 0.2, s * 2.6), two.at(y + 0.7, s * 3.5), two.at(y + 2.0, s * 3.7)], [0.4, 0.34, 0.26, 0.04], mat, 5, { capA: mat });
      for (let k = 0; k < n; k++) V.thorn(two.at(y + 0.2, s * (1.4 + k * 0.9)), add(mul(two.edge, s * 0.4), mul(two.along, -1)), 1.2, 0.2, mat);
    }
  };

  // ---------- heads ----------
  /// A band of black iron or silver with thorns standing from it: all of him you see on a bare head.
  const circlet = ({ mat = 'steel', thorns = 'char', n = 9, tall = 1.7, swept = 0, gem = null } = {}) => {
    standIn();
    loft([ring(HY + 0.85, 2.5, 2.54), ring(HY + 1.5, 2.46, 2.5)], mat);
    const m = V.few(n);
    V.circle([0, HY + 1.4, 0], [0, 1, 0], 2.5, m).forEach((f, k) => {
      const l = tall * (k % 2 ? 0.7 : 1) * (f.base[2] > 1.4 ? 1.25 : 1);
      V.thorn(f.base, add(mul(f.rad, 0.55), [0, 1, -swept]), l, 0.3, thorns);
    });
    if (gem) box([0, HY + 1.2, 2.62], [0.3, 0.38, 0.14], gem);
  };
  /// A slit across the helm: black in a common helm, ember in a Hollow one.
  const slit = (y, r, mat = 'ember', a = 62) => loft([arc(HY + y, r, -a, a, 6), arc(HY + y + 0.36, r, -a, a, 6)], mat, { closed: false });
  /// A great helm: a drum, a cross of silver bands, the slit, breaths, and a ring of thorns on its top.
  const greatHelm = ({ mat = 'char', rim = 'steel', seam = 'ember', thorns = 6, tall = 2.0, sugar = false, ridge = false } = {}) => {
    standIn();
    const rows = sugar ? [[-2.7, 2.95], [-2.15, 2.58], [-0.2, 2.55], [1.4, 2.1], [2.6, 1.4], [3.7, 0.8], [4.3, 0.1]] : [[-2.75, 2.95], [-2.2, 2.58], [-0.2, 2.62], [1.5, 2.62], [2.6, 2.2], [3.2, 1.4], [3.3, 0.2]];
    loft(rows.map(([y, r]) => ring(HY + y, r, r)), mat, { capB: mat });
    loft([ring(HY - 2.8, 2.98, 2.98), ring(HY - 2.4, 2.78, 2.78)], rim);
    loft([ring(HY + 0.7, 2.7, 2.7), ring(HY + 1.0, 2.7, 2.7)], rim);
    slit(0.05, 2.66, seam);
    box([0, HY - 0.9, 2.62], [0.2, 1.5, 0.16], rim);
    for (const x of [-1.35, -0.8, 0.8, 1.35]) for (const y of [-1.0, -1.6, -2.1]) box([x, HY + y, x * x > 1 ? 2.1 : 2.44], [0.12, 0.12, 0.18], 'black');
    if (ridge) tube([[0, HY + 3.4, 1.6], [0, HY + 4.1, 0.4], [0, HY + 3.9, -1.4], [0, HY + 2.4, -2.5]], [0.3, 0.42, 0.4, 0.2], rim, 5);
    const top = sugar ? [HY + 3.6, 0.9] : [HY + 3.25, 1.5];
    V.circle([0, top[0], 0], [0, 1, 0], top[1], V.few(thorns)).forEach((f, k) => V.thorn(f.base, add(mul(f.rad, 0.7), [0, 1, 0]), tall * (k % 2 ? 0.75 : 1), 0.34, mat));
  };
  /// A closed helm crowned with thorns: a rounded skull, a visor with an ember slit, a ring of tall thorns about the crown.
  const crowned = ({ mat = 'char', rim = 'steel', seam = 'ember', thorns = 8, tall = 2.8, fin = false } = {}) => {
    standIn();
    loft([[-2.7, 2.1], [-1.7, 2.5], [0.3, 2.68], [1.8, 2.34], [2.9, 1.45], [3.4, 0.55]].map(([y, r]) => ring(HY + y, r, r * 1.02)), mat, { capB: mat });
    loft([ring(HY - 2.75, 2.2, 2.2), ring(HY - 2.3, 2.45, 2.45)], rim);
    const cut = (z, w, lo, hi) => [[-w, HY + lo + 0.4, z], [-w * 0.8, HY + hi, z], [w * 0.8, HY + hi, z], [w, HY + lo + 0.4, z], [0, HY + lo, z]];
    loft([cut(1.9, 2.15, -2.1, 0.8), cut(2.95, 1.6, -1.8, 0.55), cut(4.2, 0.2, -1.0, -0.4)], mat, { capB: mat });  // a beaked visor
    slit(0.62, 2.7, seam, 52);
    for (const s of [-1, 1]) for (let i = 0; i < 3; i++) box([s * (1.55 - i * 0.38), HY - 0.8, 2.75 + i * 0.4], [0.09, 0.42, 0.09], 'black');
    loft([ring(HY + 1.7, 2.4, 2.4), ring(HY + 2.0, 2.4, 2.4)], seam);
    const m = V.few(thorns);
    V.circle([0, HY + 2.05, 0], [0, 1, 0], 2.15, m).forEach((f, k) => V.thorn(f.base, add(mul(f.rad, 0.5), [0, 1, 0]), tall * (k % 2 ? 0.62 : 1) * (f.base[2] > 1.5 ? 0.8 : 1), 0.36, mat));
    if (fin) tube([[0, HY + 3.4, 1.4], [0, HY + 4.2, 0], [0, HY + 3.8, -1.6], [0, HY + 2.2, -2.7]], [0.2, 0.5, 0.45, 0.2], rim, 5);
  };
  /// A great helm with its visor lifted off the face and a flame of thorns above it.
  const visorUp = ({ mat = 'char', rim = 'steel' } = {}) => {
    standIn();
    loft([[0.2, 2.5], [1.2, 2.78], [2.5, 2.62], [3.4, 2.0], [3.9, 0.8]].map(([y, r]) => ring(HY + y, r, r * 1.04, 12, 0, -0.15)), mat, { capB: mat });
    loft([ring(HY + 0.2, 2.64, 2.72), ring(HY + 0.62, 2.82, 2.9)], rim);
    loft([arc(HY + 1.4, 3.1, -64, 64, 8), arc(HY + 2.8, 2.72, -64, 64, 8)], mat, { closed: false });
    loft([arc(HY + 1.36, 3.14, -64, 64, 8), arc(HY + 1.7, 3.1, -64, 64, 8)], rim, { closed: false });
    slit(1.9, 3.0, 'ember', 50);
    plate([[-1.0, 0.9], [-2.8, 0.8], [-5.0, -1.5], [-3.2, -1.0], [-1.0, -0.8]], (z, y, t) => [t, HY + y, z], 1.25, mat, rim);
    for (let k = 0; k < V.few(5); k++) { const a = (-50 + k * 25) * Math.PI / 180; V.thorn([Math.sin(a) * 2.3, HY + 3.3, Math.cos(a) * 1.2], [Math.sin(a) * 0.5, 1, 0.1], k % 2 ? 1.8 : 2.4, 0.32, mat); }
  };

  // ---------- torsos ----------
  /// A tabard torn at the hem into tongues of flame: soot-black cloth edged in bone.
  const flameTabard = (mat = 'soot', edge = 'bone', { low = 8.4, tongue = 'soot', alt = 'bone', drop = 3.0 } = {}) => {
    for (const s of [1, -1]) {
      const rows = [[21.3, 1.5, 2.38], [19.1, 1.85, 2.68], [17.0, 1.85, 2.6], [14.8, 1.9, 2.6], [12.0, 2.15, 2.95], [low + drop, 2.45, 3.25]];
      cloth(rows.map(([y, w, z]) => [-1, -0.34, 0.34, 1].map(u => [u * w, y, s * (z - u * u * 0.3)])), (i, j) => j === 0 || j === 2 ? edge : mat, [0, 0, s], 0.1, 'soot');
      const n = V.few(7);
      V.petals(Array.from({ length: n }, (_, k) => { const u = -1 + (k + 0.5) * 2 / n; return V.frameAt([u * 2.45, low + drop, s * (3.25 - u * u * 0.3)], [0, 0, s], [1, 0, 0]); }),
        [0, -1, 0], 2.45 / n * 1.05, k => [drop * 1.1, drop * 0.7, drop * 0.95][k % 3], 0.1, tongue, [0, low, 0], alt);
    }
  };
  /// A cloak torn into flames down the back.
  const flameCloak = (mat = 'soot', edge = 'bone') => {
    const was = into('collar');
    loft([ring(23.0, 2.2, 1.8), ring(21.9, 3.75, 2.6)], 'soot');
    into(was);
    const rows = [[22.2, 2.7, -2.15], [20.0, 3.9, -3.0], [15.0, 4.5, -3.5], [10.0, 5.0, -4.2], [5.8, 5.4, -4.8]];
    cloth(rows.map(([y, w, z], i) => [-1, -0.6, -0.2, 0.2, 0.6, 1].map((u, j) => [u * w, y, z + u * u * 1.0 + (j % 2) * 0.3 * Math.min(1, i / 2)])), (i, j) => j === 0 || j === 4 ? edge : mat, [0, 0, -1], 0.14, 'soot');
    const n = V.few(6);
    V.petals(Array.from({ length: n }, (_, k) => { const u = -1 + (k + 0.5) * 2 / n; return V.frameAt([u * 5.4, 5.8, -4.8 + u * u * 1.0], [0, 0, -1], [1, 0, 0]); }),
      [0, -1, 0], 5.4 / n * 1.1, k => [3.4, 2.2, 3.0][k % 3], 0.08, mat, [0, 12, 0], edge);
  };
  /// Lacquered or blackened half-plate, ember in its seams.
  const darkPlate = ({ mat = 'char', alt = 'steeldk', rim = 'steel', tassets = 2, ridge = true } = {}) => V.halfPlate({ mat, alt, rim, tassets, ridge });
  /// A band of ember laid round the waist over the plate.
  const emberBelt = () => { const was = into('belt'); loft([ring(14.0, 3.07, 2.24), ring(14.35, 3.1, 2.27)], 'ember'); into(was); };

  // ---------- one-handed arms for the cadets: plate over a puffed velvet sleeve ----------
  const KITS = {
    // ===================================================== Signorial Cadets: red velvet over lacquered half-plate, a thorn circlet
    cadet: {
      R: TWO.R, L: TWO.L,
      SLOTS: {
        helm: {
          a: () => circlet({ mat: 'steel', thorns: 'char', n: 9 }),
          b: () => circlet({ mat: 'char', thorns: 'char', n: 7, tall: 2.5, gem: 'ember' }),
          c: () => circlet({ mat: 'bone', thorns: 'steel', n: 11, tall: 1.5, swept: 0.9 }),
        },
        torso: {
          a: () => { darkPlate({ mat: 'reddk', alt: 'char', rim: 'steel' }); V.tabard('red', { petal: 'red', alt: 'bone', edge: 'bone', low: 8.8 }); emberBelt(); },
          b: () => { V.brigandine('red', { stud: 'steel', rows: [16.3, 18.0, 19.7], low: 11.4, hemMat: 'red', alt: 'char' }); V.hem(13.2, 3.1, 2.25, 2.0, { n: 12, mat: 'reddk', alt: 'char', lean: 0.12 }); emberBelt(); },
          c: () => { darkPlate({ mat: 'char', alt: 'reddk', rim: 'bone', tassets: 3 }); C.strap(1, 'red', 0.3); emberBelt(); },
        },
        arms: {
          a: J => V.plateArm(J, { mat: 'reddk', alt: 'char', rim: 'steel', under: 'red', courses: 3, padAlt: 'char', glove: 'char' }),
          b: J => { V.puffSleeve(J, { a: 'red', b: 'bone', fore: 'char', band: 'steel', bracer: 'char', glove: true }); V.pauldron(J, { mat: 'char', rim: 'ember', courses: 3, sharp: 1.25 }); },
          c: J => V.plateArm(J, { mat: 'char', alt: 'reddk', rim: 'bone', under: 'red', courses: 3, sharp: 1.25, glove: 'char' }),
        },
        legs: {
          a: J => V.plateLeg(J, { mat: 'reddk', alt: 'char', rim: 'steel', under: 'red', shoe: 'steel' }),
          b: J => V.plateLeg(J, { mat: 'char', alt: 'reddk', rim: 'ember', under: 'red', shoe: 'leather' }),
          c: J => V.plateLeg(J, { mat: 'char', alt: 'steeldk', rim: 'bone', under: 'mail', shoe: 'steel' }),
        },
        weapon: {
          // a long single edge, rippled; a guard like a hook
          a: () => {
            hilt('red', 0.6, 'steel'); crossbar(1.6, 'steel');
            tube([two.at(5.5, 1.5), two.at(6.2, 2.5), two.at(7.6, 2.6), two.at(8.4, 1.4)], [0.28, 0.26, 0.24, 0.2], 'steel', 5);
            flame(rippled(8.2, 24, 0.3));
          },
          b: () => { hilt('leatherdk', 0.65, 'char'); crossbar(2.2, 'char'); two.head([[1.4, 5.6], [2.9, 6.0], [2.7, 7.0], [1.4, 6.6]], 'steel'); flame(rippled(8.2, 25, 0.34)); },
          c: () => { hilt('bone', 0.6, 'steel'); crossbar(1.9, 'steel'); for (const s of [-1, 1]) V.thorn(two.at(5.6, s * 1.9), add(mul(two.edge, s), mul(two.along, 0.6)), 1.6, 0.26, 'steel'); flame(rippled(8.2, 23.5, 0.27)); },
        },
      },
      grip: twoGrip,
    },

    // ===================================================== Hollow Squires: blackened plate, thorn-petal pauldrons, a visored greathelm
    squire: {
      R: TWO.R, L: TWO.L,
      SLOTS: {
        helm: {
          a: () => greatHelm({ thorns: 6, tall: 2.0 }),
          b: () => greatHelm({ sugar: true, thorns: 5, tall: 1.8, ridge: true }),
          c: () => visorUp(),
        },
        torso: {
          a: () => { darkPlate({ rim: 'steel' }); V.tabard('soot', { petal: 'soot', alt: 'bone', edge: 'bone', low: 9.2 }); emberBelt(); },
          b: () => { darkPlate({ rim: 'ember', tassets: 3 }); C.strap(1, 'bone', 0.3); emberBelt(); },
          c: () => { V.brigandine('soot', { stud: 'steel', rows: [16.3, 18.0, 19.7], low: 11.4, hemMat: 'soot', alt: 'ember' }); V.hem(13.0, 3.1, 2.25, 2.0, { n: 12, mat: 'char', alt: 'steeldk', lean: 0.12 }); emberBelt(); },
        },
        arms: {
          a: J => V.plateArm(J, { mat: 'char', alt: 'steeldk', rim: 'steel', under: 'shirt', courses: 3, sharp: 1.5, glove: 'char' }),
          b: J => V.plateArm(J, { mat: 'char', alt: 'steeldk', rim: 'ember', under: 'shirt', courses: 4, sharp: 1.45, big: 1.08, glove: 'steeldk' }),
          c: J => { V.puffSleeve(J, { a: 'soot', b: 'ember', fore: 'shirt', band: 'steel', bracer: 'char', glove: true }); V.pauldron(J, { mat: 'char', rim: 'steel', courses: 3, sharp: 1.5 }); },
        },
        legs: {
          a: J => V.plateLeg(J, { mat: 'char', alt: 'steeldk', rim: 'steel', under: 'shirt', shoe: 'steel' }),
          b: J => V.plateLeg(J, { mat: 'char', alt: 'steeldk', rim: 'ember', under: 'char', shoe: 'steel' }),
          c: J => V.plateLeg(J, { mat: 'char', alt: 'steeldk', rim: 'steel', under: 'mail', shoe: 'steel', fan: false }),
        },
        weapon: {
          a: () => { hilt('leatherdk', 0.62, 'steel'); crossbar(2.4, 'steeldk'); flame(wavy(8.4, 25.5, 1.2, 0.38, 3.5)); },
          b: () => { hilt('bone', 0.6, 'char'); thornGuard(1, 'char'); flame(wavy(8.4, 26, 1.25, 0.4, 3.5)); },
          c: () => { hilt('leather', 0.6, 'steel'); crossbar(2.8, 'steel', 5.5, 0.38); for (const s of [-1, 1]) two.head([[s * 0.5, 5.2], [s * 2.0, 4.8], [s * 3.0, 5.4], [s * 2.2, 6.4], [s * 0.5, 6.0]], 'char', 'steel'); flame(wavy(8.4, 25, 1.15, 0.36, 3)); },
        },
      },
      grip: twoGrip,
    },

    // ===================================================== Hollow Knights: black iron seamed with ember, a crowned helm, a tabard torn like flame
    knight: {
      R: TWO.R, L: TWO.L,
      SLOTS: {
        helm: {
          a: () => crowned({ thorns: 8, tall: 2.8 }),
          b: () => greatHelm({ thorns: 8, tall: 3.0, ridge: true }),
          c: () => crowned({ thorns: 6, tall: 2.2, fin: true, rim: 'bone' }),
        },
        torso: {
          a: () => { darkPlate({ rim: 'ember', tassets: 3 }); flameTabard('soot', 'bone'); emberBelt(); },
          b: () => { darkPlate({ rim: 'ember', tassets: 2 }); flameTabard('soot', 'bone', { tongue: 'bone', alt: 'soot' }); flameCloak(); emberBelt(); },
          c: () => { darkPlate({ rim: 'steel', tassets: 3 }); flameCloak('soot', 'ember'); emberBelt(); },
        },
        arms: {
          a: J => V.plateArm(J, { mat: 'char', alt: 'steeldk', rim: 'ember', under: 'shirt', courses: 4, sharp: 1.7, big: 1.12, glove: 'char' }),
          b: J => V.plateArm(J, { mat: 'char', alt: 'steeldk', rim: 'steel', under: 'char', courses: 4, sharp: 1.7, big: 1.1, glove: 'steeldk' }),
          c: J => V.plateArm(J, { mat: 'char', alt: 'steeldk', rim: 'ember', under: 'shirt', courses: 3, sharp: 1.9, big: 1.18, glove: 'char', padAlt: 'steeldk' }),
        },
        legs: {
          a: J => V.plateLeg(J, { mat: 'char', alt: 'steeldk', rim: 'ember', under: 'char', shoe: 'steel' }),
          b: J => V.plateLeg(J, { mat: 'char', alt: 'steeldk', rim: 'steel', under: 'shirt', shoe: 'steel' }),
          c: J => V.plateLeg(J, { mat: 'char', alt: 'steeldk', rim: 'ember', under: 'mail', shoe: 'steel' }),
        },
        weapon: {
          a: () => { hilt('leatherdk', 0.7, 'char'); thornGuard(2, 'steel'); flame(wavy(8.4, 26.5, 1.3, 0.44, 4)); },
          b: () => { hilt('bone', 0.7, 'steel'); thornGuard(1, 'char'); flame(wavy(8.4, 27, 1.35, 0.46, 4)); },
          c: () => { hilt('leatherdk', 0.75, 'steel'); thornGuard(3, 'char', 5.5); V.rosette(two.at(-3.0, 0, 0), mul(two.along, -1), 0.8, 'ember', 'bone'); flame(wavy(8.4, 26.2, 1.3, 0.4, 3.5)); },
        },
      },
      grip: twoGrip,
    },
  };

  const kit = KITS[name];
  return { lib, head: HY, ...kit };
}
