// Run through Blockbench MCP as for export_brevon_kits.js. Writes Data/meshes/mage.bin (kit_mage_<people><rank>_...); no
// texture file of its own.
async repo => {
  const fs = requireNativeModule('fs');
  const own = (rgb, grain) => [0, null, rgb, grain];
  const materials = {
    wool: own([139, 137, 128], 'linen'), wooldk: own([85, 83, 78], 'linen'), fur: own([106, 74, 50], 'wood'), frost: own([222, 216, 202], 'linen'),
    hide: own([139, 100, 64], 'leather'), bone: own([217, 203, 166], 'linen'), brass: own([190, 146, 66], 'steel'), glass: own([126, 178, 168], 'steel'),
    brew: own([110, 160, 70], 'linen'), ember: own([255, 178, 74]), herb: own([116, 130, 72], 'linen'),
    plume: own([232, 225, 207], 'linen'), barred: own([184, 156, 116], 'wood'), slate: own([68, 71, 83], 'linen'),
  };
  const names = ['azure1', 'azure2', 'azure3', 'azure4', 'crimson1', 'crimson2', 'crimson3', 'league1', 'league2', 'league3', 'league4',
    'northern1', 'northern2', 'northern3', 'northern4', 'steppe1', 'steppe2', 'steppe3', 'steppe4', 'order1'];
  return eval(fs.readFileSync(repo + '/tools/gltf/blockbench/export_brevon_kits.js', 'utf8'))(repo,
    { name: 'mage', own: [], materials, kits: Object.fromEntries(names.map(k => [k, 'gen_mages.js'])) });
}
