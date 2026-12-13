// Qadir costume roster. Same standing and seated joints as the hero studies.
(lib, shared) => {
  const { ring, into, limb, tube, loft, box, cloth, add, dye } = lib;
  const { hero, R, L, SEAT, t, shell, band, seal } = shared;
  const tiers = {
    levy: 1, gatefoot: 2, warden: 3, slinger: 2, archer: 3, scout: 2, rider: 3,
    runner: 2, potter: 3, fire: 4, cadet: 3, provost: 4, proofmaster: 5, crew: 5,
    student: 3, reader: 4, astrologer: 5, nomad: 1, skirmisher: 2, raider: 3,
  };
  const loop = (p, r, mat, width = 0.12) => {
    const pts = Array.from({ length: 13 }, (_, i) => add(p, [r * Math.cos(i * Math.PI / 6), r * Math.sin(i * Math.PI / 6), 0]));
    tube(pts, pts.map(() => width), mat, 4);
  };
  const make = (name, variant = 0, seated = false, joint = null) => {
    if (!Number.isInteger(variant) || variant < 0 || variant > 2) throw Error('Expected make 0, 1 or 2');
    const rank = tiers[name];
    if (!rank) throw Error('Unknown Qadir kit: ' + name);
    const is = (...names) => names.includes(name);
    const rimal = is('nomad', 'skirmisher', 'raider'), mage = is('student', 'reader', 'astrologer');
    const apron = is('runner', 'potter'), camel = is('scout', 'rider');
    const poor = rank === 1, armour = is('warden', 'provost'), goggles = apron || is('cadet');
    const base = rimal ? 'soot' : poor ? 'linen' : 'ink';
    const edge = rimal || rank < 3 ? 'leather' : 'brass';
    const sign = variant === 1 ? -1 : 1;
    const trim = variant === 2 ? 'linen' : 'ivory';
    const sides = joint ? [joint] : seated ? [SEAT.R, SEAT.L] : [R, L];
    const tail = (x, y, z, h, mat) => {
      const rows = [[0, 0, 0], [0.19, 0.48, -0.64], [0.88, 0.89, -0.9], [1, 0.67, -1.1]];
      cloth(rows.map(([k, dx, dz]) => [-0.68, 0, 0.68].map(w => [x + dx * sign + w, y - h * k + w * 0.4, z + dz + Math.abs(w) * 0.27])),
        i => i === 2 ? 'linen' : mat, [0, 0, -1], 0.12, mat);
    };
    const head = () => {
      t.standIn();
      const high = is('gatefoot', 'warden', 'archer', 'rider') || mage;
      const hood = mage || is('cadet', 'potter', 'slinger');
      t.nape(trim, hood ? -3.75 : -2.45);
      if (is('provost')) {
        shell('iron', [[26, 2.55], [27.2, 2.48], [30.45, 0.28]]);
        for (const s of [-1, 1]) tube([[2.4 * s, 26, 0], [2.13 * s, 27.8, 0], [0, 30.55, 0]], [0.18, 0.16, 0.1], 'brass', 5);
      } else {
        t.cap(trim, 0.56, high ? 1.07 : 0.96);
        const n = poor ? 1 : high ? 4 : 2;
        for (let k = 0; k < n; k++) {
          const y = 26.02 + k * 0.61, w = 2.63 + (high ? 0.23 : 0) - k * k * 0.041;
          loft([[0, w - 0.15], [0.23, w + 0.09], [0.87, w - 0.1]].map(([dy, r]) => ring(y + dy, r, r).map(([x, h, z]) =>
            [x, h + sign * x * (k % 2 ? -0.105 : 0.1), z])), i => i ? trim : 'linen');
        }
      }
      if (poor || camel || mage || rimal) tail(1.42 * sign, 26.51, -2.05, mage ? 10 : 6 + variant, trim);
      if (camel || rimal || is('slinger', 'potter')) {
        shell('ivory', [[22.14, 2.36], [24.23, 2.4], [24.79, 2.29]]);
        loft([23.28, 23.7].map(y => ring(y, 2.45, 2.45).map(([x, h, z]) => [x, h + sign * x * 0.23, z])), 'linen');
      }
      if (!rimal) for (let k = 0; k < rank - 2; k++) {
        const y = (is('provost') ? 26.26 : 26.94) + k * 1.06, r = (high ? 3.07 : 2.89) - k * 0.27;
        loft([[y, r - 0.35], [y, r], [y + 0.27, r], [y + 0.27, r - 0.35]].map(([h, w]) => ring(h, w, w)), 'brass');
      }
      if (goggles) {
        const y = is('runner') ? 26.84 : 25.46, z = is('runner') ? 2.58 : 2.16;
        band('leatherdk', y - 0.24, 0.48, z + 0.24);
        for (const s of [-1, 1]) {
          seal(s * 0.94, y, z, 0.89, 'lens');
          box([s * 0.94 - 0.19, y + 0.2, z + 0.44], [0.16, 0.1, 0.035], 'glint');
        }
      }
      if (is('raider')) {
        for (let i = 0; i < 2; i++) loft([26.5, 26.99].map(y => ring(y + i * 0.62, 2.85, 2.85).map(([x,h,z]) => [x,h + sign * x * 0.14,z])), 'soot');
      }
      if (mage) seal(0, 26.95, 2.87, 0.51, 'glass');
    };
    const pouch = (x, y, z, mat) => {
      loft([[0, 0.52], [0.38, 1.06], [1.66, 0.94], [2, 0.53]].map(([h, w]) => ring(y + h, w, w * 0.68, 8, x, z)), mat, { capA: mat, capB: mat });
      box([x, y + 1.5, z + 0.65], [0.79, 0.38, 0.12], 'leatherdk');
      box([x, y + 1.21, z + 0.82], [0.16, 0.19, 0.09], edge);
    };
    const chest = () => {
      into('torso');
      t.chest(base);
      const bottom = mage ? 3.7 : camel || seated ? 10.8 : apron || poor || is('slinger') ? 9.72 : is('gatefoot','warden') ? 7.4 : 5.5;
      const hem = bottom + variant * 0.27;
      loft([[14.45, 2.94, 2.09], [12.1, 3.53, 2.61], [hem + 1.2, 4, 2.93], [hem + 1, 4.03, 2.97], [hem + 0.31, 4.12, 3.03], [hem, 4.15, 3.04]].map(([y, w, d], i) =>
        ring(y, w, d, 16).map(([x, h, z], j) => [x, h + (i < 2 ? 0 : z * 0.17), z * (j % 2 || i < 2 ? 1 : 1.09)])),
        (i, j) => [base, !poor && !rimal && j % 4 === variant ? 'fold' : base, 'white', 'blue', 'navy'][i]);
      if (poor && !rimal) t.chest('ink', 0.13, 1);
      if (armour || is('rider')) {
        for (let k = is('rider') ? 2 : 0; k < 3; k++) {
          const w = 3.32 + 0.24 * k, y = 15.44 + 1.82 * k;
          loft([[0, w], [0.23, w], [1.98, w - 0.1]].map(([dy, r]) => ring(y + dy, r, 2.63 - dy * 0.06, 16)),
            (i, j) => !i ? 'brass' : (j + k) % 2 ? 'glass' : 'iron');
        }
      }
      if (apron) {
        cloth([[21.44, 1.69, 2.27], [19, 2.71, 2.68], [14, 2.86, 2.37], [9.23, 3.35, 3.32], [8.82, 3.32, 3.36]].map(([y, w, z]) =>
          [-1, -0.5, 0, 0.5, 1].map(s => [s * w, y, z - s * s * 1.18])), i => i === 3 ? edge : 'leather', [0, 0, 1]);
        if (is('potter')) for (const s of [-1, 1]) for (let k = 0; k < 3; k++) box([s * 2.4, 10 + k * 1.25, 2.59 - k * 0.18], [0.14, 0.14, 0.11], 'brass');
      }
      if (apron || camel || is('provost', 'slinger', 'archer') || rimal) t.strap(sign, 'leatherdk', 0.58, 0.49);
      else for (let k = 0; k < 4; k++) box([0.51 * sign, 16.14 + k * 1.48, armour ? 2.69 : 2.22 + 0.12 * Math.sin(k)], [0.16, 0.16, 0.17], edge);
      if (apron || is('provost')) {
        const count = is('runner') ? 3 : 4;
        for (let j = 0; j < count; j++) {
          const x = (j - (count - 1) / 2) * 1.54, y = 18 + sign * x * 0.6, z = 3.45 - x * x * 0.12;
          const mat = is('runner') ? 'russet' : is('potter') ? 'glass' : 'iron';
          loft([[-1.63, 0.37], [-1.22, 0.72], [-0.58, 0.69], [-0.29, 0.32], [0.06, 0.35]].map(([dy, r]) => ring(y + dy, r, r, 8, x, z)),
            i => i === 3 ? edge : mat, { capA: mat, capB: 'linen' });
        }
      }
      into('belt');
      t.belt('blue', edge);
      band('navy', 13.81, 0.34, 3.31, 2.49);
      band('white', 15, 0.17, 3.28, 2.44);
      if (!poor && !apron && !camel) {
        const h = 13.89 - hem;
        cloth([[0, 1.32, 2.57], [0.42, 1.68, 2.93], [0.81, 2, 3.15], [0.9, 2.11, 3.2], [1, 2.04, 3.26]].map(([k, x, z]) =>
          [-0.66, 0, 0.66].map(w => [sign * (x + w), 14.6 - k * h + w * 0.3, z - w * 0.35])), i => ['blue', 'blue', 'white', 'navy'][i], [0, 0, 1]);
      }
      if (poor || camel || rimal || is('slinger')) pouch(-3.08 * sign, 12.12, 1.31, 'leather');
      if (is('raider')) {
        pouch(3.08 * sign, 12.12, 1.31, 'leatherdk');
        tail(-1.9 * sign, 21.86, -2.2, 13, 'soot');
        t.strap(-sign, 'leather', 0.61, 0.37);
      }
      if (is('levy')) for (let k = 0; k < 3; k++) loop([2.88, 13.15, 2.02 + k * 0.21], 1.06, 'linen');
      if (is('archer')) t.quiver('leatherdk', 'brass', 'ivory');
      if (is('cadet')) for (let j = 0; j < 4; j++) {
        const x = -2.28 + j * 1.43, z = 2.94 - x * x * 0.135;
        limb([x, 12.72, z], [x, 14.64, z], [[0, 0.39], [0.15, 0.39], [0.83, 0.39], [1, 0.39]], i => i === 1 ? 'iron' : 'brass', 6, { capB: 'brass' });
        for (let k = 0; k <= j; k++) box([x, 13.28 + k * 0.21, z + 0.39], [0.2, 0.048, 0.04], 'ivory');
      }
      into('collar');
      shell(base, [[21.69, 2.55], [23.24, 2.29]]);
      band(trim, 23.16, 0.23, 2.37);
      if (mage || camel || rimal) {
        loft([[22.92, 2.51, 2.42], [21.64, 4.27, 2.61], [20.61, 5.06, 2.93], [20.3, 5.15, 3]].map(([y, w, d]) => ring(y, w, d).map(([x,h,z]) => [x, h - Math.abs(z) * 0.41, z])), i => i === 2 ? edge : rimal ? 'soot' : trim);
        if (mage) {
          seal(0, 20, 3, 1.04, 'ink');
          for (let i = 0; i < rank - 2; i++) loop([0, 18.17 - i * 1.09, 2.81], 0.66, 'brass');
        }
      }
    };
    const slots = {
      helm: head, coat: chest,
      arms: () => sides.forEach(j => {
        t.upper(j, base, 1 + variant * 0.03);
        limb(j.shoulder, j.elbow, [[0.48, 1.36], [0.62, 1.33], [0.72, 1.28]], i => i ? edge : trim);
        t.fore(j, poor || is('slinger') ? 'skin' : base);
        if (!poor && !is('slinger')) t.bracer(j, armour ? 'iron' : 'leatherdk', edge, 0.18 + variant * 0.07);
        t.fist(j, apron || armour || camel ? 'leatherdk' : 'skin');
      }),
      legs: () => sides.forEach(j => {
        t.thigh(j, rimal ? 'soot' : 'linen'); t.shin(j, 'leatherdk');
        t.tall(j, variant === 2 ? 'leather' : 'leatherdk', edge); t.boot(j, 'leatherdk');
      }),
    };
    if (is('levy', 'gatefoot', 'warden', 'scout', 'rider', 'nomad', 'raider')) slots.roundel = () => {
      const [x, y, z] = lib.sink ? [0, 0, 0] : [4.42, 15.64, 5.17], w = poor ? 3.37 : 5.19;
      const face = poor || rimal ? 'leather' : 'ink';
      limb([x, y, z], [x, y, z + 0.89], [[0, w], [0.45, w], [0.73, w * 0.94], [1, w * 0.74]],
        i => i === 2 ? face : edge, 16, { capA: 'leatherdk', capB: face });
      loop([x, y, z + 0.92], w * 0.7, poor ? 'ivory' : 'brass', 0.16);
      if (!poor) {
        loop([x, y, z + 0.74], w * 0.88, 'brass', 0.13);
        loop([x, y, z + 0.95], w * 0.42, 'ivory', 0.12);
      }
      // Keep the centre clear for company heraldry.
      if (variant === 1) {
        for (const side of [-1, 1]) {
          const arc = Array.from({ length: 7 }, (_, i) => {
            const a = (i - 3) * Math.PI / 10;
            return [x + side * w * 0.81 * Math.cos(a), y + w * 0.81 * Math.sin(a), z + 0.93];
          });
          tube(arc, [0.08, 0.17, 0.21, 0.24, 0.21, 0.17, 0.08], poor ? 'linen' : 'ivory', 5);
        }
      } else if (variant === 2) {
        for (let i = 0; i < 8; i++) {
          const a = i * Math.PI / 4;
          box([x + w * 0.81 * Math.cos(a), y + w * 0.81 * Math.sin(a), z + 0.91], [0.24, 0.24, 0.13], poor ? 'linen' : 'brass');
        }
      }
      if (is('warden')) {
        for (let i = 0; i < 12; i++) {
          const a = i * Math.PI / 6;
          box([x + 3 * Math.sin(a), y + 3 * Math.cos(a), z + 1], [0.16, 0.16, 0.11], 'brass');
        }
        tube([[x - 1.1, y - 2.2, z + 1.14], [x, y, z + 1.15], [x + 1.55, y + 3.1, z + 1.14]], [0.08, 0.29, 0.04], 'brass', 5);
        seal(x, y, z + 1.11, 0.54, 'glass');
      }
    };
    if (is('fire', 'proofmaster', 'crew')) {
      const original = hero(is('proofmaster'), sides);
      for (const [slot, build] of Object.entries(original)) slots[slot] = () => {
        dye([{}, { fold: 'ink', leatherdk: 'leather' }, { ivory: 'linen', ink: 'fold' }][variant], build);
        if (slot === 'helm' && is('crew')) band('brass', 29.11, 0.33, 1.52);
      };
    }
    // A is the approved cut. B is wrapped cloth; C is a panelled travelling set.
    // Each addition belongs entirely to one slot, including its bone tags.
    if (variant && lib.sink?.level !== 2) {
      const wrapped = variant === 1;
      const original = { ...slots };
      slots.helm = () => {
        original.helm();
        into('helm');
        if (wrapped) {
          tail(-1.58, 26.42, -1.94, 8.7, 'ivory');
          loft([23.06, 23.74, 24.03].map(y => ring(y, 2.59, 2.54).map(([x,h,z]) => [x,h - x * 0.21,z])), i => i ? 'linen' : trim);
        } else {
          for (const s of [-1, 1]) {
            const a = [s * 2.14, 25.97, 0.35], b = [s * 2.61, 23.53, 0.04];
            limb(a, b, [[0, 0.61], [0.42, 0.88], [0.81, 0.68], [1, 0.43]], i => i === 2 ? edge : rimal ? 'soot' : rank > 2 ? 'glass' : 'linen', 6, { capB: edge });
          }
        }
      };
      slots.coat = () => {
        original.coat();
        into('belt');
        if (wrapped) {
          // Two ends of the broad rear knot fall at different heights.
          tail(-1.06, 14.99, -2.17, camel ? 3.72 : 6.12, 'blue');
          tail(0.53, 14.95, -2.29, camel ? 3.03 : 4.89, 'navy');
          loft([14.03, 14.49].map(y => ring(y, 3.39, 2.6).map(([x,h,z]) => [x,h + x * 0.16,z])), 'white');
        } else {
          pouch(2.21, 11.96, -2.23, 'leatherdk');
          into('collar');
          loft([[20.92, 4.77, 2.77], [21.31, 4.58, 2.68], [22.83, 2.64, 2.55]].map(([y,w,d]) =>
            ring(y,w,d).map(([x,h,z]) => [x,h + Math.min(0,z) * 0.86,z])), i => i ? base : edge);
        }
      };
      slots.arms = () => {
        original.arms();
        for (const j of sides) {
          if (wrapped) {
            into('farm');
            for (const start of [0.42, 0.68]) limb(j.elbow, j.wrist, [[start, 1.32 - start * 0.39], [start + 0.17, 1.29 - start * 0.39]], trim);
          } else {
            into('uarm');
            limb(j.shoulder, j.elbow, [[-0.16, 0.91], [0.09, 1.69], [0.32, 1.63], [0.42, 1.57]],
              i => i === 2 ? edge : armour || is('proofmaster') ? 'glass' : rimal ? 'soot' : 'fold', 8, { capA: edge });
          }
        }
      };
      slots.legs = () => {
        original.legs();
        for (const j of sides) {
          into('shin');
          if (wrapped) {
            for (const start of [0.31, 0.52, 0.73]) limb(j.knee, j.ankle, [[start, 1.69 - start * 0.53], [start + 0.15, 1.61 - start * 0.53]], start === 0.52 ? 'leather' : 'linen');
          } else {
            limb(j.knee, j.ankle, [[0.01, 1.76], [0.14, 1.82], [0.31, 1.51]], i => i ? 'leather' : edge, 8, { capA: 'leatherdk' });
            limb(j.knee, j.ankle, [[0.76, 1.32], [0.91, 1.27]], edge);
          }
        }
      };
    }
    return slots;
  };
  // Select a make independently per slot. Unspecified slots keep the captain's A.
  const mix = (name, choices, seated = false) => {
    const sets = [0, 1, 2].map(v => make(name, v, seated));
    const slots = { ...sets[0] };
    for (const [slot, v] of Object.entries(choices)) {
      if (!Object.hasOwn(slots, slot) || !sets[v]?.[slot]) throw Error('Unknown Qadir slot or make: ' + slot + '/' + v);
      slots[slot] = sets[v][slot];
    }
    return slots;
  };
  return { make, mix, tiers };
}
