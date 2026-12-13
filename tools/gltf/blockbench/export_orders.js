// Run through Blockbench MCP as for export_mages.js. Writes Data/meshes/order.bin (kit_order_<order><rank>_...); no
// texture file of its own.
async repo => {
  const fs = requireNativeModule('fs');
  const own = (rgb, grain) => [0, null, rgb, grain];
  const materials = {
    ivory: own([232, 228, 214], 'linen'), silver: own([206, 212, 220], 'steel'), iron: own([62, 62, 68], 'steel'),
    greyfur: own([128, 124, 116], 'wood'), whitefur: own([226, 224, 214], 'wood'), fur: own([106, 74, 50], 'wood'),
    bone: own([217, 203, 166], 'linen'), brass: own([190, 146, 66], 'steel'), featherw: own([236, 234, 224], 'linen'),
    featherk: own([40, 40, 46], 'linen'), plume: own([236, 234, 224], 'linen'), barred: own([150, 150, 156], 'wood'), slate: own([62, 66, 80], 'linen'),
    horsewhite: own([222, 220, 214], 'linen'), horsemane: own([244, 242, 232], 'linen'), horsefrost: own([172, 176, 184], 'linen'), horsefrostmane: own([236, 238, 240], 'linen'),
    blacksteel: own([60, 57, 64], 'steel'), blackdk: own([38, 36, 42], 'steel'), ember: own([232, 112, 34], 'steel'), emberdk: own([160, 48, 26], 'linen'),
    bluesteel: own([86, 112, 156], 'steel'), bluedk: own([52, 68, 100], 'steel'), irondk: own([40, 40, 45], 'steel'), nacredk: own([146, 152, 168], 'steel'),
    nacre: own([190, 196, 206], 'steel'), pearl: own([240, 236, 244], 'steel'),
  };
  const names = ['pyre1', 'pyre2', 'pyre3', 'wolf1', 'wolf2', 'wolf3', 'wing1', 'wing2', 'wing3', 'pearl1', 'pearl2', 'pearl3'];
  // the horses, cut into the game horse's body, neck and head as export_eyrie_kits.js cuts the Eyries' (same frames)
  const body = p => [-p[0] / 16, p[1] / 16 - 1.157, (p[2] + 0.7) / 16];
  const along = (a, b) => { const l = Math.hypot(b[0] - a[0], b[1] - a[1]); return { l, d: [(b[0] - a[0]) / l, (b[1] - a[1]) / l] }; };
  const NECK = [20.2, 8.6], POLL = [31.6, 15.4], MUZZLE = [25.8, 22.0];
  const n = along(NECK, POLL), h = along(POLL, MUZZLE);
  const neck = p => [-p[0] / 16, ((p[1] - NECK[0]) * n.d[0] + (p[2] - NECK[1]) * n.d[1]) / n.l, (-(p[1] - NECK[0]) * n.d[1] + (p[2] - NECK[1]) * n.d[0]) / 16];
  const head = p => [-p[0] / 16, ((p[1] - POLL[0]) * h.d[1] - (p[2] - POLL[1]) * h.d[0]) / 16, ((p[1] - POLL[0]) * h.d[0] + (p[2] - POLL[1]) * h.d[1]) / 16];
  const PARTS = { hbody: ['body', body], hneck: ['neck', neck], hhead: ['head', head] };
  const extra = async ({ pack, load, LEVELS }) => {
    const parts = [];
    for (const kit of ['wing1', 'wing2', 'wing3'])
      for (let level = 0; level < LEVELS.length; level++) {
        const sink = { level, faces: [], canvases: {} };
        const model = await load('gen_orders.js')(repo, sink, null, kit);
        sink.faces = [];
        model.mount();
        for (const [tag, [part, frame]] of Object.entries(PARTS)) {
          const faces = sink.faces.filter(f => f.tag === tag);
          if (faces.length) parts.push([`kit_orderhorse_${kit}_${part}${LEVELS[level]}`, pack(faces, frame, { red: [0, 'red', [166, 40, 34]] })]);
        }
      }
    return parts;
  };
  return eval(fs.readFileSync(repo + '/tools/gltf/blockbench/export_brevon_kits.js', 'utf8'))(repo,
    { name: 'order', own: [], materials, extra, kits: Object.fromEntries(names.map(k => [k, 'gen_orders.js'])) });
}
