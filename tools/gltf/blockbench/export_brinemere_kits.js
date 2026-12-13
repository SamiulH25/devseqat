// Run through Blockbench MCP as for export_brevon_kits.js. Writes Data/meshes/brine.bin; no texture file of its own.
async repo => {
  const fs = requireNativeModule('fs');
  const load = file => eval(fs.readFileSync(repo + '/tools/gltf/blockbench/' + file + '.js', 'utf8'));
  const names = ['recruit', 'pike', 'pikevet', 'xbow', 'xbowvet', 'arbalest', 'guard', 'guardvet', 'rider', 'ridervet', 'heir', 'warden', 'harbour', 'sling', 'punt', 'reedwarden'];
  // the Fenmen's reed and mud are their own colours, never the army's; they borrow the grain of wood
  const materials = { reed: [0, null, [168, 147, 80], 'wood'], reeddk: [0, null, [110, 98, 54], 'wood'], mud: [0, null, [80, 86, 66], 'leather'] };
  return load('export_brevon_kits')(repo, { name: 'brine', own: [], materials, kits: Object.fromEntries(names.map(k => [k, 'gen_brinemere_kit.js'])) });
}
