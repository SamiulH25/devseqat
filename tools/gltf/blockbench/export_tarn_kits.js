// Run through Blockbench MCP as for export_brevon_kits.js. Writes Data/meshes/tarn.bin; no texture file of its own.
async repo => {
  const fs = requireNativeModule('fs');
  const load = file => eval(fs.readFileSync(repo + '/tools/gltf/blockbench/' + file + '.js', 'utf8'));
  const names = ['novice', 'pike', 'pikewarden', 'greatwarden', 'lamp', 'lamplighter', 'bowbrother', 'harpooner', 'outrider', 'tracker',
    'slayer3', 'slayer4', 'grandslayer', 'chaplain', 'gravespeaker', 'saint', 'gatewatch', 'passbill', 'halberd', 'passbow', 'arbalest'];
  // the Chapter's blackened iron, greys and furs are its own in every army; `field` alone takes the company's colour
  const own = (rgb, grain) => [0, null, rgb, grain];
  const materials = {
    iron: own([93, 98, 109], 'steeldk'), irondk: own([60, 63, 72], 'steeldk'), edge: own([169, 174, 182], 'steel'),
    wool: own([139, 137, 128], 'linen'), wooldk: own([85, 83, 78], 'linen'), white: own([217, 212, 198], 'linen'), arms: own([227, 215, 168], 'linen'),
    fur: own([91, 73, 56], 'wood'), bone: own([216, 204, 170], 'linen'), ember: own([255, 178, 74]),
    field: [1, null, null, 'blue'],
  };
  return load('export_brevon_kits')(repo, { name: 'tarn', own: [], materials, kits: Object.fromEntries(names.map(k => [k, 'gen_tarn_kit.js'])) });
}
