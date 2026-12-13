// Vespra's Blockbench troops (gen_vespra*.js; preview_vespra.js shows them) cut into the parts the game poses, by
// export_brevon_kits.js. Run in Blockbench through its MCP server (risky_eval); the open project is not touched:
//   eval(requireNativeModule('fs').readFileSync('<repo>/tools/gltf/blockbench/export_vespra_kits.js','utf8'))('<repo>')
// Writes Data/meshes/vespra.bin (kit_vespra_<kit>_...). Vespra has no pixels of its own, the atlas being full: its four
// stuffs beyond Brevon's (undyed shirt linen, bone, ember, the black iron `char`) take their colour from the game and their pixels from Brevon's.
async (repo) => {
  const fs = requireNativeModule('fs');
  const SWORDS = 'gen_vespra.js', POLE = 'gen_vespra_pole.js', HORSE = 'gen_vespra_horse.js', FLAME = 'gen_vespra_flame.js';
  const kits = {
    militia: SWORDS, ward: SWORDS, greatsword: SWORDS, roseblade: SWORDS,
    billman: POLE, partisan: POLE, bowman: POLE, longbow: POLE,
    hobilar: HORSE, lancer: HORSE,
    cadet: FLAME, squire: FLAME, knight: FLAME,
  };
  // as in export_brevon_kits.js: [the slot the game colours, the texture whose base is its plain colour, the colour of slot 0,
  // another texture whose pixels it borrows]
  const materials = {
    shirt: [0, null, [226, 221, 205], 'linen'],
    bone: [0, null, [217, 203, 166], 'skin'],
    ember: [0, null, [232, 116, 30], 'steeldk'],
    char: [0, null, [92, 86, 84], 'steel'],
  };
  return eval(fs.readFileSync(repo + '/tools/gltf/blockbench/export_brevon_kits.js', 'utf8'))(repo, { name: 'vespra', kits, materials, own: [] });
}
