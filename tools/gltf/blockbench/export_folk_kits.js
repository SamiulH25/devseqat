// Run through Blockbench MCP as for export_brevon_kits.js. Writes Data/meshes/crag.bin and salt.bin (the Cragfolk and the
// Saltmen, each with its own second colour); no texture files of their own. salt.bin also holds the ponies' tack.
async repo => {
  const fs = requireNativeModule('fs');
  const load = file => eval(fs.readFileSync(repo + '/tools/gltf/blockbench/' + file + '.js', 'utf8'));
  const own = (rgb, grain) => [0, null, rgb, grain];
  const shared = {
    iron: own([93, 98, 109], 'steeldk'), irondk: own([60, 63, 72], 'steeldk'), edge: own([169, 174, 182], 'steel'),
    wool: own([139, 137, 128], 'linen'), wooldk: own([85, 83, 78], 'linen'), white: own([217, 212, 198], 'linen'),
    fur: own([91, 73, 56], 'wood'), bone: own([216, 204, 170], 'linen'), bonedk: own([157, 144, 112], 'linen'), ember: own([255, 178, 74]),
    field: [1, null, null, 'blue'],
  };
  const build = (name, names, materials, extra) => load('export_brevon_kits')(repo, { name, own: [], materials, extra, kits: Object.fromEntries(names.map(k => [k, 'gen_folk_kit.js'])) });
  const crag = await build('crag', ['herdsman', 'hireling', 'halberdier', 'oldcompany'],
    { ...shared, arms: own([232, 197, 106], 'linen'), felt: own([106, 75, 52], 'linen') });
  const materials = { ...shared, arms: own([233, 226, 204], 'linen'), salt: own([214, 208, 189], 'linen'), seal: own([87, 92, 96], 'linen'), sealdk: own([52, 56, 61], 'linen'),
    rope: own([181, 156, 106], 'linen'), dun: own([179, 154, 116], 'linen'), grey: own([143, 145, 140], 'linen'), dark: own([59, 50, 44], 'linen') };
  const tack = ({ pack, LEVELS }) => {
    const parts = [];
    LEVELS.forEach((suffix, level) => {
      const s = { level, faces: [], canvases: {} }, lib = load('bb_brevon_lib')(s), S = load('gen_saltmen')(repo, 'kit', lib);
      for (const [rank, kit] of ['wreck', 'net', 'tide'].entries()) {
        s.faces = []; lib.into('tack'); S.tack(rank + 1, false);
        parts.push(['kit_salttack_' + kit + suffix, pack(s.faces, ([x, y, z]) => [-x / 16, (y - 13.6) / 16, z / 16])]);
      }
    });
    return parts;
  };
  const salt = await build('salt', ['watch', 'wreck', 'net', 'tide'], materials, tack);
  return { crag: crag.trianglesAMan, salt: salt.trianglesAMan };
}
