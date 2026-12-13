// The knight orders' own troops (docs/pre-demo/TROOP_DESIGN.md "The knight orders"): each shares its realm's signature
// shape (flame, fang, wing, shell), worked into worn armour, and fills cloth with the company's colour (blue/navy),
// while its metal, fur, feather and pearl stay fixed so the order is known in any army. Called by export_orders.js with a kit's name
// (<order><rank>); weapons are Data/weapons.json's, horses the game's mounts.
async (repo, sink, shared, name) => {
  const fs = requireNativeModule('fs');
  const dir = repo + '/tools/gltf/blockbench/';
  const load = f => eval(fs.readFileSync(dir + f, 'utf8'));
  const lib = shared ?? load('bb_brevon_lib.js')(sink);
  const S = await load('gen_brevon_stonewall.js')(repo, sink, lib);
  const { into, mix, face, loft, ring, arc, tube, box, plate, cloth, dye } = lib;
  const Sq = (await load('gen_brevon_riders.js')(repo, sink, lib, 'squire')).SLOTS;
  const Su = (await load('gen_brevon_riders.js')(repo, sink, lib, 'sunsteel')).SLOTS;
  const E = await load('gen_eyrie.js')(repo, sink, lib, 'eyas');
  const { standIn, belt, shieldBody, onShield, CHEST } = S.tools;
  const HY = S.head;
  const pick = (v, ...a) => a[v];

  // ================= shared armour =================
  /// Breastplate over mail, with faulds; `mat` the plate.
  const plated = (mat, trim, skirt = 'mail') => {
    loft(CHEST.map(([y, x, z]) => ring(y, x, z)), mat, { capB: mat });
    loft([ring(19.2, 3.5, 2.55), ring(18.8, 3.52, 2.58)], trim);
    loft([[14.4, 3.0, 2.15], [13.2, 3.3, 2.4]].map(([y, x, z]) => ring(y, x, z)), mat);
    loft([[13.2, 3.3, 2.4], [11.6, 3.55, 2.6], [9.4, 3.85, 2.85]].map(([y, x, z]) => ring(y, x, z)), skirt);
    const was = into('collar');
    loft([ring(21.5, 3.2, 2.2), ring(22.6, 2.2, 1.7)], trim);
    into(was);
    belt();
  };
  /// A tabard front and back, hemmed.
  const tabard = (mat, hem, low = 9.0) => {
    for (const s of [1, -1]) {
      const rows = [[21.2, 1.6, 2.45], [19.1, 1.85, 2.72], [16.5, 1.8, 2.62], [14.4, 1.85, 2.58], [11.8, 2.1, 3.0], [low, 2.35, 3.3]];
      cloth(rows.map(([y, w, z]) => [-1, -0.34, 0.34, 1].map(u => [u * w, y, s * (z - u * u * 0.3)])), i => i === 4 ? hem : mat, [0, 0, s], 0.12, hem);
    }
  };
  /// A long cloak down the back.
  const cloak = (mat, low = 4, hem = null) => cloth([[22.2, 2.7, -2.4], [18.0, 4.0, -3.2], [12.0, 4.5, -3.9], [low + 1.4, 4.9, -4.3], [low, 5.0, -4.45]]
    .map(([y, w, z]) => [-1, -0.45, 0, 0.45, 1].map(u => [u * w, y, z + u * u * 1.1])), i => hem && i === 3 ? hem : mat, [0, 0, -1], 0.14);
  /// A short cape on the shoulders, its hem cut into points when `jag`.
  const mantle = (mat, jag = false, wide = 1) => {
    const was = into('collar');
    const rows = [ring(22.7, 2.3, 2.0), ring(21.7, 3.9 * wide, 2.8), ring(19.9, 4.8 * wide, 3.15)];
    loft(rows, mat);
    if (jag) rows[2].forEach((p, j) => { const q = rows[2][(j + 1) % rows[2].length], c = mix(p, q, 0.5); face([p, q, [c[0] * 1.1, 17.8, c[2] * 1.1]], mat, [0, 19, 0]); });
    into(was);
  };
  // ================= the Pyre: flames worn on the harness, and its helms =================
  /// Brevon's steel pieces blackened.
  const black = (build, gilt = false) => dye({ steel: 'blacksteel', steeldk: 'blackdk', ...(gilt ? {} : { gold: 'ember', golddk: 'emberdk' }) }, build);
  const blackLegs = (legs, gilt) => J => black(() => legs(J), gilt);
  /// A tongue of flame as a plate: `to(u, v, out)` places it, `w` half as wide and `h` as tall as it stands.
  const TONGUE = [[-0.55, 0], [-1.0, 0.24], [-0.6, 0.46], [-0.75, 0.66], [0.3, 1.0], [0.12, 0.66], [0.85, 0.44], [0.9, 0.2], [0.5, 0]];
  const flame = (to, w, h, mat, edge = mat, thick = 0.18, lean = 1) => {
    plate(TONGUE.map(([u, v]) => [u * w * lean, v * h]), to, thick, mat, edge);
  };
  /// A crest of three flames along the comb, the tallest sweeping back.
  const flameCrest = k => {
    for (const [z, h, hw, m] of [[1.1, 2.6, 0.9, 'ember'], [0.0, 4.4, 1.3, 'ember'], [-1.3, 3.2, 1.0, 'emberdk']])
      flame((u, w, t) => [t, HY + 3.1 + w * k, z - u - w * 0.35], hw * k, h, m, 'ember', 0.3);
    box([0, HY + 3.3, 0], [0.45, 0.4, 3.6], 'blacksteel');
  };
  /// A black pauldron with flames licking up and out from it: one at the first rank, more after.
  const flameArm = n => J => {
    black(() => (n > 2 ? Su.arms.a : Sq.arms.a)(J), n > 2);
    into('pad');
    const [x, y, z] = J.shoulder, s = J.side;
    loft([ring(y + 1.4, 0.9, 1.0, 10, x, z), ring(y + 0.3, 2.05, 2.1, 10, x, z), ring(y - 0.7, 2.0, 2.05, 10, x, z)], 'blacksteel', { capB: 'blacksteel' });
    loft([ring(y - 0.55, 2.1, 2.15, 10, x, z), ring(y - 0.9, 2.1, 2.15, 10, x, z)], n > 2 ? 'gold' : 'ember');
    for (const [dz, k] of [[0, 1], [-1.3, 0.72], [1.25, 0.6]].slice(0, n))
      flame((u, w, t) => [x + s * (1.3 + Math.max(0, w) * 0.42 + t), y + 0.2 + w, z + dz - u], 1.15 * k, (2.0 + n * 0.7) * k, 'blacksteel', 'ember', 0.26);
  };
  /// A surcoat before and behind whose hem is burnt into flames.
  const flameCoat = (mat, edge, low) => {
    for (const s of [1, -1]) {
      cloth([[21.2, 1.6, 2.5], [19.1, 1.9, 2.8], [16.5, 1.85, 2.68], [14.4, 1.9, 2.66], [12.0, 2.15, 2.98]].map(([y, w, z]) => [-1, -0.34, 0.34, 1].map(u => [u * w, y, s * (z - u * u * 0.3)])), () => mat, [0, 0, s], 0.12, mat);
      for (const [cx, hw, drop, m] of [[-1.45, 0.9, 1.8, mat], [0.05, 1.1, 0, mat], [1.5, 0.85, 1.2, mat]]) {
        const at = (u, v, t) => [cx + u, 12.1 - v, s * (2.95 + v * 0.1 + t)];
        flame(at, hw, 12.1 - low - drop, m, edge, 0.14, s);
      }
    }
  };
  /// Short flames standing round the neck, taller behind.
  const flameGorget = () => {
    const was = into('collar');
    for (let k = 0; k < 9; k++) {
      const a = (k + 0.5) * Math.PI * 2 / 9, h = Math.cos(a) > 0.5 ? 0.7 : 2.1;
      flame((u, w, t) => { const r = 2.6 + w * 0.42 + t; return [r * Math.sin(a) + u * Math.cos(a), 21.6 + w, r * Math.cos(a) - u * Math.sin(a)]; }, 0.85, h, 'blacksteel', 'ember', 0.16);
    }
    into(was);
  };
  /// A long cloak burning at the hem.
  const flameCloak = (mat, low) => {
    cloth([[22.2, 3.0, -2.5], [17.0, 4.6, -3.7], [11.0, 5.6, -4.6], [low + 4.2, 6.2, -5.2]].map(([y, w, z]) => [-1, -0.6, -0.2, 0.2, 0.6, 1].map((u, j) => [u * w, y, z + u * u * 1.5 + (j % 2 ? 0.35 : 0)])), () => mat, [0, 0, -1], 0.16, mat);
    for (const [x, h, m, k] of [[-4.4, 3.6, 'emberdk', 1], [-1.7, 5.2, 'ember', -1], [1.4, 4.0, 'emberdk', 1], [4.3, 3.4, 'ember', -1]])
      flame((u, v, t) => [x + u, low + 4.4 - v, -5.25 + Math.abs(x) * 0.22 - v * 0.14 - t], 1.6, h, m, 'ember', 0.12, k);
  };
  const flameShield = (field, mark) => () => black(() => {
    shieldBody([[-9.0, 0.8], [-6.6, 2.7], [-3.0, 4.0], [1.0, 4.4], [6.2, 4.4]], () => field, true);
    for (const [cu, hw, h, v0, m] of [[0, 2.3, 8.2, -4.6, mark], [-1.9, 1.1, 4.2, -3.8, 'emberdk'], [1.9, 1.1, 3.6, -3.8, 'emberdk']])
      flame((u, v, t) => onShield(cu + u, v0 + v, 0.75 + t + (cu ? 0 : 0.08)), hw, h, m, mark, 0.14, cu < 0 ? -1 : 1);
  }, mark === 'gold');
  /// A closed sallet: a low skull swept out into a tail behind, a sight under its brow and a bevor over the face.
  const closedSallet = (mat, band, tail = 1) => {
    standIn();
    loft([[0.75, 2.66], [1.3, 2.62], [2.5, 2.25], [3.3, 1.45], [3.65, 0.4]].map(([y, r]) => ring(HY + y, r, r)), (i) => i === 0 ? band : mat, { capB: mat });
    loft([ring(HY + 0.3, 2.56, 2.56), ring(HY + 0.78, 2.66, 2.66)], 'black');
    loft([[-3.0, 2.6], [-2.3, 2.3], [-1.0, 2.5], [0.35, 2.64]].map(([y, r]) => ring(HY + y, r, r)), mat);
    loft([ring(HY - 3.05, 2.66, 2.66), ring(HY - 2.65, 2.45, 2.45)], band);
    box([0, HY - 0.9, 2.55], [0.2, 2.1, 0.22], band);
    plate([[-1.6, 1.5], [-2.9, 0.9], [-2.9 - 1.5 * tail, -0.5], [-2.3, -0.2], [-1.6, 0.75]], (z, y, t) => [t, HY + y, z], 1.7, mat, band);
    box([0, HY + 3.55, -0.1], [0.22, 0.4, 2.0], mat);
  };
  /// An armet: a round close helm, its visor drawn to a point, a sight across it.
  const armet = (mat, trim, point = 1, slit = 'black') => {
    standIn();
    loft([[-2.9, 2.55], [-2.2, 2.2], [-1.2, 2.35], [0.2, 2.6], [1.7, 2.55], [2.8, 1.95], [3.45, 0.7]].map(([y, r]) => ring(HY + y, r, r)), mat, { capB: mat });
    const face = (y, r, out) => [-75, -50, -25, 0, 25, 50, 75].map(d => { const a = d * Math.PI / 180; return [r * Math.sin(a), HY + y, r * Math.cos(a) + out * Math.max(0, 1 - Math.abs(d) / 75)]; });
    loft([face(-1.9, 2.4, 0.3 * point), face(-0.7, 2.66, 1.35 * point), face(0.2, 2.72, 0.75 * point)], mat, { closed: false });
    loft([face(0.2, 2.7, 0.75 * point), face(0.62, 2.68, 0.55 * point)], slit, { closed: false });
    loft([face(0.62, 2.72, 0.6 * point), face(1.25, 2.68, 0.2 * point)], trim, { closed: false });
    loft([ring(HY - 3.0, 2.62, 2.62), ring(HY - 2.6, 2.4, 2.4)], trim);
    tube([[0, HY + 1.6, 2.6], [0, HY + 3.3, 1.2], [0, HY + 3.6, 0], [0, HY + 3.0, -1.8]], [0.16, 0.22, 0.24, 0.14], trim, 5);
    for (const x of [-2.66, 2.66]) box([x, HY + 0.3, 0.6], [0.2, 0.55, 0.55], trim);
  };

  /// A scallop: ribs fanned from `c`, facing `plane` ('z' on the back or breast, 'x' on a shoulder).
  const scallop = (c, r, mat, rib, n = 7, plane = 'z') => {
    for (let i = 0; i < n; i++) {
      const a0 = (-90 + 180 * i / n) * Math.PI / 180, a1 = (-90 + 180 * (i + 1) / n) * Math.PI / 180, am = (a0 + a1) / 2;
      const at = (a, k) => plane === 'z' ? [c[0] + Math.sin(a) * k, c[1] + Math.cos(a) * k, c[2]] : [c[0], c[1] + Math.cos(a) * k, c[2] + Math.sin(a) * k];
      const off = p => plane === 'z' ? [p[0], p[1], p[2] + (c[2] < 0 ? -0.28 : 0.28)] : [p[0] + (c[0] < 0 ? -0.28 : 0.28), p[1], p[2]];
      const back = plane === 'z' ? [c[0], c[1], c[2] - Math.sign(c[2] || 1) * 4] : [c[0] * 0.3, c[1], c[2]];
      face([at(0, 0), at(a0, r), off(at(am, r * 1.14))], mat, back);
      face([at(0, 0), off(at(am, r * 1.14)), at(a1, r)], mat, back);
      if (!sink?.level) tube([at(0, 0), off(at(am, r * 1.12))], [0.14, 0.1], rib, 4);
    }
  };
  // ================= the other orders: one pattern, each with its own stuff and shape =================
  // A shape is a flap hanging from a hem: [across -1..1, down 0..1].
  const FANG = [[-1, 0], [1, 0], [0.85, 0.4], [0.3, 1], [-0.25, 0.55], [-0.75, 0.35]];
  const PLUME = [[-0.85, 0], [0.85, 0], [0.8, 0.65], [0, 1], [-0.8, 0.65]];
  const LOBE = [[-1, 0], [1, 0], [1, 0.55], [0.7, 0.86], [0, 1], [-0.7, 0.86], [-1, 0.55]];
  /// Brevon's pieces in the order's own metal and gilding.
  const metal = (m, dk, trim, build) => dye({ steel: m, steeldk: dk, gold: trim, golddk: trim }, build);
  const legsOf = (m, dk, trim, legs = Sq.legs.a) => J => metal(m, dk, trim, () => legs(J));
  /// A surcoat before and behind, its hem cut into `n` flaps of `shape`, the middle one longest.
  const coat = (shape, n, mat, edge, low) => {
    for (const s of [1, -1]) {
      cloth([[21.2, 1.6, 2.5], [19.1, 1.9, 2.8], [16.5, 1.85, 2.68], [14.4, 1.9, 2.66], [12.0, 2.2, 2.98]].map(([y, w, z]) => [-1, -0.34, 0.34, 1].map(u => [u * w, y, s * (z - u * u * 0.3)])), () => mat, [0, 0, s], 0.12, mat);
      const hw = 2.3 / n;
      for (let i = 0; i < n; i++) {
        const cx = (i - (n - 1) / 2) * hw * 2, drop = 12.1 - low - Math.abs(i - (n - 1) / 2) * 1.3;
        const at = (u, v, t) => [cx * (1 + v * 0.03) + u, 12.1 - v, s * (2.95 + v * 0.1 + t)];
        plate(shape.map(([u, v]) => [u * hw * s, v * drop]), at, 0.14, mat, edge);
        tube(shape.filter(([, v]) => v > 0).map(([u, v]) => at(u * hw * s, v * drop, 0.12)), shape.filter(([, v]) => v > 0).map(() => 0.17), edge, 5);
      }
    }
  };
  /// A cloak whose hem is cut the same way.
  const cloakOf = (shape, mat, edge, low) => {
    cloth([[22.2, 3.0, -2.5], [17.0, 4.6, -3.7], [11.0, 5.6, -4.6], [low + 3.0, 6.2, -5.2]].map(([y, w, z]) => [-1, -0.6, -0.2, 0.2, 0.6, 1].map((u, j) => [u * w, y, z + u * u * 1.5 + (j % 2 ? 0.35 : 0)])), () => mat, [0, 0, -1], 0.16, mat);
    for (const x of [-4.4, -1.5, 1.5, 4.4]) {
      const at = (u, v, t) => [x + u, low + 3.1 - v, -5.25 + Math.abs(x) * 0.22 - v * 0.14 - t];
      plate(shape.map(([u, v]) => [u * 1.55, v * 3.4]), at, 0.12, mat, edge);
      tube(shape.filter(([, v]) => v > 0).map(([u, v]) => at(u * 1.55, v * 3.4, 0.1)), shape.filter(([, v]) => v > 0).map(() => 0.18), edge, 5);
    }
  };
  /// A plate arm in the order's metal under a domed pauldron; `deco` hangs the order's own work on it.
  const arm = (m, dk, trim, deco, gilt = false) => J => {
    metal(m, dk, trim, () => (gilt ? Su.arms.a : Sq.arms.a)(J));
    into('pad');
    const [x, y, z] = J.shoulder;
    loft([ring(y + 1.4, 0.9, 1.0, 10, x, z), ring(y + 0.3, 2.05, 2.1, 10, x, z), ring(y - 0.7, 2.0, 2.05, 10, x, z)], m, { capB: m });
    loft([ring(y - 0.55, 2.1, 2.15, 10, x, z), ring(y - 0.9, 2.1, 2.15, 10, x, z)], trim);
    deco(x, y, z, J.side);
  };
  /// The order's shield: its field, a rim of its metal and its badge. `badge(to)` draws on the face.
  const shield = (m, dk, field, badge) => () => dye({ steel: m, steeldk: dk }, () => {
    shieldBody([[-9.0, 0.8], [-6.6, 2.7], [-3.0, 4.0], [1.0, 4.4], [6.2, 4.4]], () => field, true);
    badge((u, v, t) => onShield(u, v + 0.3, 0.75 + t));
  });
  /// A badge: an outline in units, `k` times over, on `to`.
  const badge = (pts, k, mat) => to => plate(pts.map(([u, v]) => [u * k, v * k]), to, 0.14, mat, mat);
  const WOLF = [[0, -1.6], [-0.55, -1.15], [-0.85, -0.2], [-1.45, 0.2], [-1.3, 1.75], [-0.5, 0.85], [0, 1.0], [0.5, 0.85], [1.3, 1.75], [1.45, 0.2], [0.85, -0.2], [0.55, -1.15]];
  const WING = [[-1.3, -1.6], [-1.4, 0.4], [-0.5, 1.3], [1.7, 1.9], [1.0, 1.0], [1.6, 0.7], [0.8, 0.25], [1.3, -0.15], [0.4, -0.45], [0.7, -1.1], [-0.2, -0.9]];
  const SHELL = [[0, -1.3], [-0.55, -0.9], [-1.55, 0.3], [-1.2, 1.05], [-0.6, 0.85], [0, 1.45], [0.6, 0.85], [1.2, 1.05], [1.55, 0.3], [0.55, -0.9]];
  /// The breast badge, over the coat.
  const breast = (pts, k, mat) => badge(pts, k, mat)((u, v, t) => [u, 17.4 + v, 3.0 + t]);

  // ---- the Wolfsworn: ears on the helm, a muzzle for a visor, bone fangs, fur ----
  const ears = (mat, inner, k) => { for (const x of [-1, 1]) {
    plate([[0.5, 0], [1.1, 2.0 * k], [2.45, 0]].map(([u, v]) => [u * x, v]), (u, v, t) => [u, HY + 2.3 + v, -0.2 + t], 0.3, mat, mat);
    plate([[1.0, 0.2], [1.2, 1.25 * k], [1.95, 0.2]].map(([u, v]) => [u * x, v]), (u, v, t) => [u, HY + 2.3 + v, 0.15 + t], 0.08, inner, inner);
  } };
  const fangs = (x, y, z, s, n) => { for (const [dz, k] of [[0, 1], [-1.35, 0.8], [1.35, 0.8]].slice(0, n))
    tube([[x + s * 1.5, y + 0.2, z + dz], [x + s * 2.7, y - 0.5, z + dz], [x + s * 2.75, y - 0.7 - 1.7 * k, z + dz]], [0.55 * k, 0.38 * k, 0.03], 'bone', 6); };
  const wolfArm = n => arm('iron', 'irondk', 'bone', (x, y, z, s) => {
    fangs(x, y, z, s, n);
    if (n > 2) loft([ring(y + 1.7, 0.7, 0.8, 8, x, z), ring(y + 1.0, 1.7, 1.8, 8, x, z), ring(y + 0.5, 1.9, 2.0, 8, x, z)], 'whitefur', { capA: 'whitefur' });
  });
  const wolfShield = (field, mark) => shield('iron', 'irondk', field, to => { badge(WOLF, 2.5, mark)(to); for (const x of [-0.9, 0.9]) plate([[x - 0.4, 0.2], [x, -0.25], [x + 0.4, 0.2]], (u, v, t) => to(u, v, 0.2 + t), 0.08, 'irondk', 'irondk'); });

  // ---- the Far Wing: feathers in rows, small wings at the temples, a beaked visor ----
  /// A small wing swept back from the side of the helm.
  const helmWings = (mat, tip, k) => { for (const x of [-1, 1]) for (const [i, len] of [[0, 4.4], [1, 3.5], [2, 2.6]]) {
    const y0 = HY + 0.9 - i * 0.55, to = (z, y, t) => [x * (2.72 + i * 0.05 - z * 0.06) + t, y0 + y, z];
    plate([[0.7, -0.35], [0.5, 0.45], [-len * k * 0.55, 1.1 + len * k * 0.3], [-len * k, 0.9 + len * k * 0.5], [-len * k * 0.6, 0.1]], to, 0.12, i === 2 ? tip : mat, tip);
  } };
  const featherRow = (x, y, z, s, rows, mat, tip) => { for (let i = 0; i < rows; i++) for (const f of [-1.15, 0, 1.15])
    plate([[-0.6, 0], [0.6, 0], [0.55, -1.35], [0, -2.1], [-0.55, -1.35]], (u, w, t) => [x + s * (1.75 + i * 0.14 + t - Math.abs(f) * 0.25 - w * 0.12), y - 0.5 - i * 0.95 + w, z + f + u], 0.14, i % 2 ? tip : mat, tip); };
  const wingArm = n => arm('bluesteel', 'bluedk', n > 2 ? 'gold' : 'silver', (x, y, z, s) => {
    featherRow(x, y, z, s, Math.min(n, 2), 'featherw', 'featherk');
    if (n > 1) for (let i = 0; i < n; i++) plate([[-0.45, 0], [0.45, 0], [0.35, 1.8], [0, 2.7 - i * 0.3]], (u, w, t) => [x + s * (1.2 + w * 0.45 + t), y + 0.4 + w * 0.9, z + 0.6 - i * 0.85 + u - w * 0.35], 0.12, i === 1 ? 'featherk' : 'featherw', 'featherk');
  });
  const wingShield = (field, mark) => shield('bluesteel', 'bluedk', field, badge(WING, 2.5, mark));

  // ---- the Pearl Company: shells for pauldrons and crests, scalloped hems, pale plate ----
  /// A shell standing fore and aft on the crown: ribs fanned in a half round.
  const shellComb = (mat, rib, r) => {
    const rim = Array.from({ length: 7 }, (_, i) => { const a = (-90 + 30 * i) * Math.PI / 180; return [Math.sin(a) * r, Math.cos(a) * r]; });
    const edge = rim.flatMap((q, i) => i ? [[(q[0] + rim[i - 1][0]) * 0.57, (q[1] + rim[i - 1][1]) * 0.57], q] : [q]);
    const to = (z, y, t) => [t, HY + 2.9 + y, z - 0.2];
    plate(edge, to, 0.24, mat, rib);
    if (!sink?.level) for (const q of rim.slice(1, -1)) for (const t of [-0.3, 0.3]) tube([to(0, 0.1, t), to(q[0] * 0.95, q[1] * 0.95, t)], [0.12, 0.09], rib, 4);
  };
  const pearl = (x, y, z, r) => loft([ring(y - r, r * 0.55, r * 0.55, 8, x, z), ring(y, r, r, 8, x, z), ring(y + r, r * 0.5, r * 0.5, 8, x, z)], 'pearl', { capA: 'pearl', capB: 'pearl' });
  const shellArm = n => arm('nacre', 'nacredk', n > 2 ? 'gold' : 'silver', (x, y, z, s) => {
    scallop([x + s * 1.75, y - 0.9, z], 1.9 + n * 0.45, 'ivory', n > 2 ? 'gold' : 'silver', 5, 'x');
    pearl(x + s * 2.25, y - 0.7, z, 0.45 + n * 0.08);
  });
  const shellShield = (field, mark) => shield('nacre', 'nacredk', field, to => { badge(SHELL, 2.6, mark)(to); for (const u of [-2.6, -1.4, 0, 1.4, 2.6]) tube([to(0, -2.9, 0.22), to(u, 2.4 - Math.abs(u) * 0.2, 0.22)], [0.2, 0.1], field, 4); });

  // ================= the kits: [helm, torso, arms, legs, shield], v = the make (0..2) =================
  const KITS = {
    // ---- the Pyre (Brevon): blackened harness edged with ember, its shoulders, crests and hems cut as flames, all of
    // it worn. The company's colour is the cloth and the shield's field.
    pyre1: v => [() => { closedSallet('blacksteel', 'ember', pick(v, 1.0, 1.15, 0.9)); flame((u, w, t) => [u, HY + 2.0 + w, 2.45 + t - Math.max(0, w) * 0.35], 0.8, 1.9, 'ember'); },
      () => { black(() => plated('blacksteel', 'ember', 'mail')); flameCoat('blue', 'ember', pick(v, 9.2, 9.8, 8.6)); flame((u, w, t) => [u, 16.6 + w, 3.0 + t], 1.3, 3.2, 'ember'); },
      flameArm(1), blackLegs(Sq.legs.a), flameShield('blacksteel', 'ember')],
    pyre2: v => [() => { armet('blacksteel', 'ember', pick(v, 1.1, 0.9, 1.2)); flameCrest(pick(v, 0.75, 0.66, 0.84)); },
      () => { black(() => plated('blacksteel', 'ember', 'mail')); flameCoat('emberdk', 'ember', pick(v, 7.4, 8.0, 6.8)); flame((u, w, t) => [u, 16.6 + w, 3.0 + t], 1.45, 3.6, 'ember'); cloak('blue', pick(v, 7.0, 6.2, 8.0), 'ember'); },
      flameArm(2), blackLegs(Sq.legs.a), flameShield('blue', 'ember')],
    pyre3: v => [() => { armet('blacksteel', 'gold', pick(v, 1.15, 1.0, 1.3), 'ember'); flameCrest(pick(v, 1.25, 1.12, 1.38)); },
      () => { black(() => plated('blacksteel', 'gold', 'mail')); flameCoat('emberdk', 'gold', pick(v, 5.2, 6.0, 4.6)); flameGorget(); flame((u, w, t) => [u, 16.4 + w, 3.0 + t], 1.6, 4.0, 'gold'); flameCloak('blue', pick(v, 3.0, 2.4, 3.6)); },
      flameArm(3), blackLegs(Su.legs.a, true), flameShield('blacksteel', 'gold')],

    // ---- the Wolfsworn (the Skarlands): black iron, bone and grey fur; the company's colour in the cloth.
    wolf1: v => [() => { closedSallet('iron', 'bone', pick(v, 0.8, 0.95, 0.65)); ears('greyfur', 'irondk', 0.8); },
      () => { metal('iron', 'irondk', 'bone', () => plated('iron', 'bone', 'mail')); coat(FANG, 3, 'blue', 'bone', pick(v, 9.0, 9.6, 8.4)); mantle(pick(v, 'greyfur', 'fur', 'greyfur'), true, 0.95); breast(WOLF, 1.0, 'bone'); },
      wolfArm(1), legsOf('iron', 'irondk', 'bone'), wolfShield('blue', 'bone')],
    wolf2: v => [() => { armet('iron', 'bone', pick(v, 2.1, 1.9, 2.3)); ears('iron', 'bone', 1.0); },
      () => { metal('iron', 'irondk', 'bone', () => plated('iron', 'bone', 'mail')); coat(FANG, 3, 'blue', 'bone', pick(v, 7.4, 8.0, 6.8)); mantle(pick(v, 'greyfur', 'fur', 'greyfur'), true, 1.08); breast(WOLF, 1.1, 'bone'); cloakOf(FANG, 'fur', 'greyfur', pick(v, 6.4, 5.6, 7.2)); },
      wolfArm(2), legsOf('iron', 'irondk', 'bone'), wolfShield('iron', 'bone')],
    wolf3: v => [() => { armet('iron', 'gold', pick(v, 2.3, 2.1, 2.5)); ears('whitefur', 'gold', 1.3); },
      () => { metal('iron', 'irondk', 'gold', () => plated('iron', 'gold', 'mail')); coat(FANG, 3, 'blue', 'gold', pick(v, 5.4, 6.2, 4.8)); mantle('whitefur', true, 1.2); breast(WOLF, 1.25, 'gold'); cloakOf(FANG, 'whitefur', 'greyfur', pick(v, 3.0, 2.4, 3.6)); },
      wolfArm(3), legsOf('iron', 'irondk', 'gold', Su.legs.a), wolfShield('blue', 'gold')],

    // ---- the Far Wing (Naryn): blued steel and white feathers tipped black.
    wing1: v => [() => { closedSallet('bluesteel', 'silver', pick(v, 1.0, 1.15, 0.85)); helmWings('featherw', 'featherk', pick(v, 0.6, 0.7, 0.55)); },
      () => { metal('bluesteel', 'bluedk', 'silver', () => plated('bluesteel', 'silver', 'mail')); coat(PLUME, 5, 'blue', 'featherw', pick(v, 9.2, 9.8, 8.6)); breast(WING, 1.0, 'featherw'); },
      wingArm(1), legsOf('bluesteel', 'bluedk', 'silver'), wingShield('blue', 'featherw')],
    wing2: v => [() => { armet('bluesteel', 'silver', pick(v, 1.9, 1.7, 2.1)); helmWings('featherw', 'featherk', pick(v, 0.95, 0.85, 1.05)); },
      () => { metal('bluesteel', 'bluedk', 'silver', () => plated('bluesteel', 'silver', 'mail')); coat(PLUME, 5, 'blue', 'featherw', pick(v, 7.8, 8.4, 7.2)); breast(WING, 1.1, 'featherw'); cloakOf(PLUME, 'featherw', 'featherk', pick(v, 9.0, 8.2, 9.8)); },
      wingArm(2), legsOf('bluesteel', 'bluedk', 'silver'), wingShield('featherw', 'bluesteel')],
    wing3: v => [() => { armet('bluesteel', 'gold', pick(v, 2.0, 1.8, 2.2)); helmWings('featherw', 'gold', pick(v, 1.4, 1.28, 1.52)); },
      () => { metal('bluesteel', 'bluedk', 'gold', () => plated('bluesteel', 'gold', 'mail')); coat(PLUME, 5, 'blue', 'gold', pick(v, 6.2, 6.8, 5.6)); breast(WING, 1.25, 'gold'); cloakOf(PLUME, 'featherw', 'featherk', pick(v, 6.0, 5.2, 6.8)); },
      wingArm(3), legsOf('bluesteel', 'bluedk', 'gold', Su.legs.a), wingShield('blue', 'gold')],

    // ---- the Pearl Company (Brinemere): pale nacre plate, shells and pearls, gold at the top.
    pearl1: v => [() => { closedSallet('nacre', 'silver', pick(v, 1.0, 1.15, 0.85)); shellComb('ivory', 'silver', pick(v, 1.7, 1.9, 1.5)); },
      () => { metal('nacre', 'nacredk', 'silver', () => plated('nacre', 'silver', 'mail')); coat(LOBE, 3, 'blue', 'ivory', pick(v, 9.4, 10.0, 8.8)); breast(SHELL, 1.1, 'ivory'); },
      shellArm(1), legsOf('nacre', 'nacredk', 'silver'), shellShield('blue', 'ivory')],
    pearl2: v => [() => { armet('nacre', 'silver', pick(v, 1.1, 0.95, 1.25)); shellComb('ivory', 'silver', pick(v, 2.7, 2.5, 2.9)); },
      () => { metal('nacre', 'nacredk', 'silver', () => plated('nacre', 'silver', 'mail')); coat(LOBE, 3, 'blue', 'ivory', pick(v, 7.8, 8.4, 7.2)); breast(SHELL, 1.2, 'ivory'); pearl(0, 16.2, 3.35, 0.55); cloakOf(LOBE, 'blue', 'ivory', pick(v, 7.0, 6.2, 7.8)); },
      shellArm(2), legsOf('nacre', 'nacredk', 'silver'), shellShield('ivory', 'blue')],
    pearl3: v => [() => { armet('nacre', 'gold', pick(v, 1.15, 1.0, 1.3)); shellComb('ivory', 'gold', pick(v, 3.9, 3.6, 4.2)); pearl(0, HY + 3.7, 2.1, 0.55); },
      () => { metal('nacre', 'nacredk', 'gold', () => plated('nacre', 'gold', 'mail')); coat(LOBE, 3, 'blue', 'gold', pick(v, 5.8, 6.4, 5.2)); breast(SHELL, 1.4, 'gold'); pearl(0, 16.0, 3.4, 0.65); cloakOf(LOBE, 'blue', 'gold', pick(v, 3.0, 2.4, 3.6)); scallop([0, 21.4, -3.3], 4.6, 'ivory', 'gold', 7); },
      shellArm(3), legsOf('nacre', 'nacredk', 'gold', Su.legs.a), shellShield('blue', 'gold')],
  };

  // ================= the Far Wing's horses: the Eyries' horse, a little more on it each rank =================
  const HORSES = { wing1: 1, wing2: 2, wing3: 3 };
  const horse = () => {
    const rank = HORSES[name];
    E.tools.mount('plain', 'horsewhite', 'horsemane');
    const tagged = (t, build) => { const was = into(t); build(); into(was); };
    const POLL = [31.6, 15.4], MUZZLE = [25.8, 22.0];
    const l = Math.hypot(MUZZLE[0] - POLL[0], MUZZLE[1] - POLL[1]), d = [(MUZZLE[0] - POLL[0]) / l, (MUZZLE[1] - POLL[1]) / l];
    const HD = (s, v = 0, x = 0) => [x, POLL[0] + d[0] * s + d[1] * v, POLL[1] + d[1] * s - d[0] * v];
    if (rank < 2) return;
    const trim = rank === 3 ? 'gold' : 'silver';
    tagged('hhead', () => {
      loft([[-0.4, 1.9, 1.5], [1.2, 1.95, 1.85], [3.4, 1.75, 1.6], [5.6, 1.5, 1.2], [8.4, 1.25, 0.85]].map(([s, v, w]) => [-1, -0.55, 0, 0.55, 1].map(u => HD(s, v - u * u * 1.2, u * w))), 'bluesteel', { closed: false });
      tube([HD(0, 2.15), HD(3.4, 2.05), HD(8.4, 1.5)], [0.3, 0.28, 0.14], trim, 6);
      for (const x of [-1, 1]) plate([[0, 0], [1.0, 1.9], [0.2, 2.9], [-0.5, 1.6]], (u, v, t) => [x * (1.5 + v * 0.35) + t, POLL[0] + 0.6 + v, POLL[1] - u], 0.12, 'featherw', 'featherk');
    });
    if (rank === 3) tagged('hbody', () => {
      for (const x of [-1, 1]) {
        const rows = [[23.9, 0.0], [20.0, 1.0], [15.0, 1.15], [13.5, 1.3]];
        const cols = [[-13.6, 4.0], [-10.0, 5.3], [-5.0, 5.2], [0.0, 5.0], [5.0, 4.8], [10.0, 4.0], [12.8, 2.4]];
        cloth(rows.map(([y, f]) => cols.map(([z, w]) => [x * (w * (0.35 + f * 0.62) + 0.5), y, z])), () => 'blue', [x, 0, 0], 0.18, 'gold');
        for (let z = -11.4; z <= 10; z += 3.0) {
          const at = (u, v, t) => [x * (6.6 - Math.abs(z) * 0.06 - (z > 8 ? 1.0 : 0) + t + v * 0.04), 13.6 - v, z + u];
          plate([[-1.3, 0], [1.3, 0], [1.1, 2.0], [0, 3.1], [-1.1, 2.0]], at, 0.12, 'featherw', 'gold');
        }
      }
    });
  };

  // ---- shared pieces ----

  const make = (slot, v) => J => {
    const part = KITS[name](v)[slot];
    if (slot === 2 || slot === 3) part(J); else part();
  };
  const three = slot => ({ a: make(slot, 0), b: make(slot, 1), c: make(slot, 2) });
  const SLOTS = { helm: three(0), torso: three(1), arms: three(2), legs: three(3) };
  if (KITS[name](0).length > 4) SLOTS.shield = three(4);
  return { lib, head: HY, grip: S.grip, SLOTS, mount: HORSES[name] ? horse : null };
}
