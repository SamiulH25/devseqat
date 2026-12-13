// Camel body at its mount_camel pivot; the observatory is local to GreatRig's body.
(lib, shared, variant = 0) => {
  const { box, tube, loft, ring, limb, cloth } = lib;
  const { seal } = shared;
  const circle = (x, y, z, r, plane, mat = 'brass', thickness = 0.17) => {
    const pts = Array.from({ length: 17 }, (_, i) => {
      const u = r * Math.cos(i * Math.PI / 8), v = r * Math.sin(i * Math.PI / 8);
      if (plane === 'side') return [x, y + v, z + u];
      if (plane === 'level') return [x + u, y, z + v];
      return [x + u, y + v, z];
    });
    tube(pts, pts.map(() => thickness), mat, 5);
  };
  const blanket = (width, top, length, bottom) => {
    for (const s of [-1, 1]) {
      // B has an embroidered scalloped valance; C has pointed side pennants.
      if (variant) {
        const n = variant === 1 ? 8 : 4;
        const grid = [0, 0.78, 1].map(k => Array.from({ length: n * 2 + 1 }, (_, i) => {
          const t = i / n - 1, drop = i % 2 ? (variant === 1 ? 1.31 : 2.95) : 0;
          return [s * (width + 0.1 + k * 0.27), bottom + t * t * 1.72 + 1.42 - k * (1.38 + drop), t * length];
        }));
        cloth(grid, i => i ? 'white' : 'blue', [s, 0, 0], 0.11, 'navy');
      }
      const rows = [[0, top], [width * 0.76, top - 1.54], [width, bottom + 2.4], [width, bottom + 2], [width, bottom + 0.52], [width, bottom]];
      cloth(rows.map(([x, h]) => [-1, -0.63, 0, 0.63, 1].map(t => [s * x, h + t * t * 1.72, length * t])),
        i => ['ivory', 'ivory', 'white', 'blue', 'navy'][i], [s, 0.3, 0], 0.16, 'linen');
      for (const i of [-1, 0, 1]) circle(s * (width + 0.12), bottom + 4.8 + i * i * 0.76, i * length * 0.58, 1.62, 'side', 'brass');
    }
  };
  const camel = rider => {
    blanket(5.79, 25.5, 9.4, 10.2);
    box([0, 25.91, 0], [4.43, 0.61, 5.26], 'leatherdk');
    for (const s of [-1, 1]) {
      tube([[-4.46, 25.84, s * 5], [-2.72, 27.18, s * 5], [2.72, 27.18, s * 5], [4.46, 25.84, s * 5]], [0.49, 0.53, 0.53, 0.49], 'leather', 6);
      if (rider) circle(s * 2.84, 27.41, 5, 1.19, 'front', 'brass', 0.24);
    }
    if (!rider) {
      limb([5.96, 18.6, -4.9], [6.81, 18.6, -4.9], [[0, 3.48], [0.6, 3.48], [1, 2.4]], 'leatherdk', 12, { capB: 'ink' });
      circle(6.86, 18.6, -4.9, 2.4, 'side', 'ivory');
    }
  };
  const tower = () => {
    blanket(10.5, 7.47, 12.4, -4.18);
    box([0, 7.56, 0], [11.4, 0.76, 13], 'leatherdk');
    box([0, 8, 0], [11.62, 0.25, 13.26], 'brass');
    for (const s of [-1, 1]) {
      for (const z of [-12, 12]) {
        box([s * 10.57, 20, z], [0.34, 12, 0.34], 'brass');
        for (const y of [9, 16, 30]) box([s * 10.57, y, z], [0.62, 0.62, 0.62], 'iron');
      }
      for (const y of [11.35, 15.47]) {
        box([s * 10.59, y, 0], [0.28, 0.27, 12], 'brass');
        box([0, y, s * 12], [10.54, 0.27, 0.28], 'brass');
      }
      for (let j = -2; j <= 2; j++) {
        const x = s * 10.59, z = 3.59 * j;
        loft([[9, 0.81], [10, 1.35], [12.47, 1.29], [13.45, 0.52], [14.34, 0.62]].map(([y, w]) => ring(y, w, w, 8, x, z)), i => i === 3 ? 'brass' : 'glass', { capB: 'linen' });
        box([s * 11.85, 12, z], [0.08, 0.58, 0.15], 'glint');
      }
    }
    box([0, 16.84, 12.64], [0.43, 8.55, 0.43], 'iron');
    circle(0, 22, 13.44, 4.43, 'front', 'brass', 0.34);
    circle(0, 22, 13.44, 4.13, 'level', 'brass', 0.27);
    circle(0, 22, 13.44, 3.73, 'side', 'brass', 0.24);
    seal(0, 22, 14, 2.57, 'glass');
    seal(0, 22, 17.34, 1.49, 'glint');
    const roof = [[-13, 29], [-13, 29.5], [-13, 31], [-11, 32], [0, 34], [11, 32], [13, 31], [13, 29.5], [13, 29]];
    cloth(roof.map(([x, y]) => [-14, -8, 0, 8, 14].map(z => [x, y + z * z / 170, z])),
      i => ['navy', 'blue', 'white', 'ivory', 'ivory', 'white', 'blue', 'navy'][i], [0, 1, 0], 0.23, 'linen');
  };
  return { scout: () => camel(false), rider: () => camel(true), tower };
}
