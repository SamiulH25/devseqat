// Convert Blockbench .bbmodel (Generic Model with sculpted Mesh elements) directly into Ironfield IMSH parts.
// Supports:
//   1. Single file: node bbmodel_to_imsh.mjs <input.bbmodel> <out.bin> [--merge <base.bin>] [--manifest <file.json>] [--verify]
//   2. Directory:   node bbmodel_to_imsh.mjs --dir <folder> <out.bin> [--merge <base.bin>] [--verify]
//
// Manifest format (<model>.manifest.json, auto-detected next to <model>.bbmodel):
// {
//   "scale": 0.0625, // default 1/16 metre per Blockbench unit
//   "parts": {
//     "horse_body": { "meshes": ["horse_body", "horse_saddle"], "mode": "local", "pivot": [0, 13.6, 0] },
//     "horse_neck": { "meshes": ["horse_neck"], "mode": "bone", "start": [0, 15.84, 11.52], "end": [0, 26.08, 17.92], "fwdHint": [0, 0, 1], "radialScale": 1 },
//     "horse_head": { "meshes": ["horse_head"], "mode": "head", "poll": [0, 26.08, 17.92], "muzzle": [0, 21.28, 24.96] }
//   }
// }
// Also supports direct part-name matching (mesh name or parent group name == IMSH part name) with local pivot [0,0,0],
// plus legacy reference PART_MAP entries for the 4 hero reference models.
import { readFileSync, writeFileSync, existsSync, readdirSync } from 'node:fs';
import { resolve, join, basename } from 'node:path';
import { deflateSync, inflateSync } from 'node:zlib';
import { readImsh, writeImsh } from './imsh_lib.mjs';

const args = process.argv.slice(2);
let dirPath = null, mergePath = null, manifestPath = null, verify = false;
const positional = [];
for (let i = 0; i < args.length; i++) {
  const a = args[i];
  if (a === '--dir') dirPath = args[++i];
  else if (a === '--merge') mergePath = args[++i];
  else if (a === '--manifest') manifestPath = args[++i];
  else if (a === '--verify') verify = true;
  else positional.push(a);
}

const inPath = dirPath ? null : positional[0];
const outPath = dirPath ? positional[0] : positional[1];
if ((!inPath && !dirPath) || !outPath) {
  console.error('Usage: node bbmodel_to_imsh.mjs <in.bbmodel> <out.bin> [--merge <base.bin>] [--manifest <m.json>] [--verify]');
  console.error('   or: node bbmodel_to_imsh.mjs --dir <folder> <out.bin> [--merge <base.bin>] [--verify]');
  process.exit(1);
}

function cross(a, b) {
  return [a[1]*b[2] - a[2]*b[1], a[2]*b[0] - a[0]*b[2], a[0]*b[1] - a[1]*b[0]];
}
function sub(a, b) { return [a[0]-b[0], a[1]-b[1], a[2]-b[2]]; }
function dot(a, b) { return a[0]*b[0] + a[1]*b[1] + a[2]*b[2]; }
function len3(v) { return Math.hypot(v[0], v[1], v[2]); }
function norm(v) {
  const l = len3(v) || 1;
  return [v[0]/l, v[1]/l, v[2]/l];
}

// Legacy reference hero PART_MAP (kept for backward compatibility with tools/gltf/blockbench/reference/*.bbmodel)
const LEGACY_PART_MAP = {
  sculpted_armet_helm: { imsh: ['helm_greathelm', 'helm_armet'], transform: ([x, y, z]) => [x * 0.92 / 16, (y - 24.5) * 0.92 / 16, z * 0.92 / 16] },
  sculpted_hero_plume: { imsh: ['plume'], transform: ([x, y, z]) => [x * 0.92 / 16, (y - 28.0) * 0.92 / 16, (z + 0.20) * 0.92 / 16] },
  sculpted_surcoat_torso: { imsh: ['chest_surcoat'], transform: ([x, y, z]) => [x * 0.94 / 16, y * 0.94 / 16, z * 0.94 / 16] },
  gothic_pauldrons: { imsh: ['shld_pauldrons_steel'], transform: ([x, y, z]) => [x * 0.94 / 16, y * 0.94 / 16, z * 0.94 / 16] },
  sculpted_tunic_skirt: { imsh: ['skirt_tunic'], transform: ([x, y, z]) => [x * 0.94 / 16, y * 0.94 / 16, z * 0.94 / 16] },
  sculpted_hero_cape: { imsh: ['cape'], transform: ([x, y, z]) => [x * 0.94 / 16, y * 0.94 / 16, z * 0.94 / 16] },
  sculpted_heater_shield: {
    imsh: ['shield_heater'],
    transform: ([x, y, z]) => {
      const dx = x - 6.25, dy = y - 14.2, dz = z - 3.15;
      const c = Math.cos(-0.58), s = Math.sin(-0.58);
      return [(dx * c + dz * s) / 16, dy / 16, (-dx * s + dz * c + 0.45) / 16];
    },
  },
  sculpted_hero_longsword: {
    imsh: ['weapon_longsword'],
    transform: ([x, y, z]) => {
      const dx = x - (-5.25), dy = y - 11.4, dz = z - 2.52;
      const c = Math.cos(-0.22), s = Math.sin(-0.22);
      return [dx / 16, (dy * c - dz * s) / 16, (dy * s + dz * c) / 16];
    },
  },
  sculpted_ogre_body: { imsh: ['ogre_body'], transform: ([x, y, z]) => [x / 16, (y - 11.8) / 16, z / 16] },
  sculpted_ogre_head: { imsh: ['ogre_head'], transform: ([x, y, z]) => [x / 16, (y - 27.1) / 16, (z - 2.4) / 16] },
  sculpted_ogre_arm: { imsh: ['brute_arm'], transform: ([x, y, z]) => [(x - 9.0) / 16, (22.6 - y) / 14.5, (z - 1.4) / 16] },
  sculpted_ogre_leg: { imsh: ['brute_leg'], transform: ([x, y, z]) => [(x - 4.6) / 16, (11.5 - y) / 11.5, (z - 0.2) / 16] },
  sculpted_ogre_club: {
    imsh: ['ogre_cleaver'],
    transform: ([x, y, z]) => {
      const dx = x - 11.8, dy = y - 8.2, dz = z - 3.8;
      const cx = Math.cos(-0.38), sx = Math.sin(-0.38);
      const y1 = dy * cx - dz * sx, z1 = dy * sx + dz * cx;
      const cz = Math.cos(0.24), sz = Math.sin(0.24);
      return [(dx * cz - y1 * sz) / 16, (dx * sz + y1 * cz) / 16, z1 / 16];
    },
  },
  sculpted_troll_body: { imsh: ['brute_body'], transform: ([x, y, z]) => [x / 16, (y - 11.8) / 16, z / 16] },
  sculpted_troll_head: { imsh: ['brute_head'], transform: ([x, y, z]) => [x / 16, (y - 25.8) / 16, (z - 3.2) / 16] },
  sculpted_troll_club: {
    imsh: ['brute_club'],
    transform: ([x, y, z]) => {
      const dx = x - 11.4, dy = y - 8.2, dz = z - 3.8;
      const cx = Math.cos(-0.38), sx = Math.sin(-0.38);
      const y1 = dy * cx - dz * sx, z1 = dy * sx + dz * cx;
      const cz = Math.cos(0.24), sz = Math.sin(0.24);
      return [(dx * cz - y1 * sz) / 16, (dx * sz + y1 * cz) / 16, z1 / 16];
    },
  },
  sculpted_levy_hood: { imsh: ['helm_hood'], transform: ([x, y, z]) => [x * 0.94 / 16, (y - 24.4) * 0.94 / 16, z * 0.94 / 16] },
  sculpted_levy_tunic: { imsh: ['chest_tunic'], transform: ([x, y, z]) => [x * 0.94 / 16, y * 0.94 / 16, z * 0.94 / 16] },
  sculpted_levy_collar: { imsh: ['shld_collar_cloth', 'shld_cowl_cloth'], transform: ([x, y, z]) => [x * 0.94 / 16, y * 0.94 / 16, z * 0.94 / 16] },
  sculpted_levy_belt: { imsh: ['belt_pouch', 'belt_leather'], transform: ([x, y, z]) => [x * 0.94 / 16, y * 0.94 / 16, z * 0.94 / 16] },
  sculpted_levy_spear: { imsh: ['weapon_spear'], transform: ([x, y, z]) => [(x + 5.2) / 16, (y - 12.0) / 16, (z - 2.0) / 16] },
  sculpted_levy_shield: {
    imsh: ['shield_round'],
    transform: ([x, y, z]) => {
      const dx = x - 5.8, dy = y - 14.0, dz = z - 2.8;
      const c = Math.cos(-0.55), s = Math.sin(-0.55);
      return [(dx * c + dz * s) / 16, dy / 16, (-dx * s + dz * c + 0.35) / 16];
    },
  },
};

function buildManifestTransform(spec, defaultScale = 1 / 16) {
  const s = spec.scale ?? defaultScale;
  const mode = spec.mode || 'local';
  if (mode === 'bone') {
    // Exact inverse of Puppet3D.EmitBone(part, a, b, fwdHint, radialScale)
    const a = spec.start.map(v => v * s);
    const b = spec.end.map(v => v * s);
    const fwdHint = spec.fwdHint || [0, 0, 1];
    const rScale = spec.radialScale ?? 1.0;
    const d = sub(b, a);
    const boneLen = len3(d) || 1;
    const uy = d.map(v => v / boneLen);
    let rx = cross(uy, fwdHint);
    if (len3(rx) < 1e-4) rx = cross(uy, [1, 0, 0]);
    rx = norm(rx);
    let fz = norm(cross(rx, uy));
    if (dot(fz, fwdHint) < 0) {
      rx = rx.map(v => -v);
      fz = fz.map(v => -v);
    }
    return ([x, y, z]) => {
      const rel = sub([x * s, y * s, z * s], a);
      return [dot(rel, rx) / rScale, dot(rel, uy) / boneLen, dot(rel, fz) / rScale];
    };
  }
  if (mode === 'head') {
    // Exact inverse of Puppet3D DrawHorse3D head EmitLocal(headMesh, poll, headRight, headUp, headFwd)
    const poll = spec.poll.map(v => v * s);
    const muzzle = spec.muzzle.map(v => v * s);
    const headFwd = norm(sub(muzzle, poll));
    const headRight = norm(cross([0, 1, 0], headFwd));
    const headUp = norm(cross(headFwd, headRight));
    return ([x, y, z]) => {
      const rel = sub([x * s, y * s, z * s], poll);
      return [dot(rel, headRight), dot(rel, headUp), dot(rel, headFwd)];
    };
  }
  // mode === 'local'
  const piv = spec.pivot || [0, 0, 0];
  const off = spec.offset || [0, 0, 0];
  const rx = (spec.rotX || 0) * Math.PI / 180;
  const ry = (spec.rotY || 0) * Math.PI / 180;
  const rz = (spec.rotZ || 0) * Math.PI / 180;
  return ([x, y, z]) => {
    let px = (x - piv[0]), py = (y - piv[1]), pz = (z - piv[2]);
    if (ry) { const c = Math.cos(ry), sn = Math.sin(ry); [px, pz] = [px * c + pz * sn, -px * sn + pz * c]; }
    if (rx) { const c = Math.cos(rx), sn = Math.sin(rx); [py, pz] = [py * c - pz * sn, py * sn + pz * c]; }
    if (rz) { const c = Math.cos(rz), sn = Math.sin(rz); [px, py] = [px * c - py * sn, px * sn + py * c]; }
    return [(px + off[0]) * s, (py + off[1]) * s, (pz + off[2]) * s];
  };
}

function collectMeshVerts(el, texMat, transform, outVerts, own = null) {
  const orig = own ? [0, 0, 0] : el.origin || [0, 0, 0];
  const rot = el.rotation || [0, 0, 0];
  const hasRot = rot[0] || rot[1] || rot[2];
  const rx = rot[0] * Math.PI / 180, ry = rot[1] * Math.PI / 180, rz = rot[2] * Math.PI / 180;

  function worldPt(p) {
    let [px, py, pz] = p;
    if (hasRot) {
      // Three.js Euler XYZ order (Blockbench default)
      if (rx) { const c = Math.cos(rx), s = Math.sin(rx); [py, pz] = [py * c - pz * s, py * s + pz * c]; }
      if (ry) { const c = Math.cos(ry), s = Math.sin(ry); [px, pz] = [px * c + pz * s, -px * s + pz * c]; }
      if (rz) { const c = Math.cos(rz), s = Math.sin(rz); [px, py] = [px * c - py * s, px * s + py * c]; }
    }
    return [px + orig[0], py + orig[1], pz + orig[2]];
  }

  for (const face of Object.values(el.faces || {})) {
    const fv = face.vertices;
    if (!fv || fv.length < 3) continue;
    const matId = own?.slot ?? texMat.get(face.texture) ?? 0;
    const tex = texMat.painted?.get(face.texture);
    const pts = fv.map(id => {
      const p = el.vertices[id];
      const t = p ? transform(worldPt(p)) : null;
      if (t && tex && face.uv?.[id]) { t[3] = face.uv[id][0] / tex.uw; t[4] = face.uv[id][1] / tex.uh; }
      return t;
    });
    if (tex && pts.every(p => p && p.length === 5)) wrapUv(pts);
    if (pts.some(p => !p)) continue;

    let ordered = pts;
    if (pts.length === 4) {
      const c = [0,1,2].map(k => (pts[0][k]+pts[1][k]+pts[2][k]+pts[3][k])/4);
      const e0 = sub(pts[1], pts[0]), e1 = sub(pts[2], pts[0]);
      let n0 = cross(e0, e1);
      if (len3(n0) < 1e-7) n0 = cross(sub(pts[2], pts[0]), sub(pts[3], pts[0]));
      n0 = norm(n0);
      const u = norm(sub(pts[0], c));
      const v = cross(n0, u);
      ordered = [...pts].sort((a, b) => {
        const da = sub(a, c), db = sub(b, c);
        return Math.atan2(dot(da, v), dot(da, u)) - Math.atan2(dot(db, v), dot(db, u));
      });
    }
    if (own?.scale && own.scale[0] * own.scale[1] * own.scale[2] < 0) ordered = [...ordered].reverse(); // a mirrored piece
    const fn = norm(cross(sub(ordered[1], ordered[0]), sub(ordered[2], ordered[0])));
    for (let i = 1; i < ordered.length - 1; i++) {
      const tri = [ordered[0], ordered[i], ordered[i + 1]];
      // Skip degenerate zero-area triangles
      const area2 = len3(cross(sub(tri[1], tri[0]), sub(tri[2], tri[0])));
      if (area2 < 1e-9) continue;
      for (const p of tri) {
        const ao = Math.round((0.88 + 0.12 * Math.max(0, Math.min(1, fn[1] * 0.5 + 0.5))) * 255);
        outVerts.push([p[0], p[1], p[2], fn[0], fn[1], fn[2], matId, ao, ao, ao, tex && p.length === 5 ? auxOf(tex.cell, p[3], p[4]) : 0]);
      }
    }
  }
}

// Painted textures. A texture bigger than 16x16 is a painted one: it gets a 64x64 cell of the atlas written beside the pack
// (`<out>_tex.png`, 8x16 cells). What the game multiplies over the palette slot is texel / base, the base being the texture's
// commonest colour (or the hex its name ends in, `m11_torso_8a6440`), so a beast keeps its tint: stored halved, mid grey = unchanged.
const CELL = 64, ATLAS = 512, ATLAS_H = 1024;
const atlas = Buffer.alloc(ATLAS * ATLAS_H * 4, 128);
let cells = 0;
const cellOf = new Map(); // same pixels over the same base share a cell, so kits can copy each other's textures

function pngDecode(buf) {
  let o = 8, w = 0, h = 0, type = 6; const idat = [];
  while (o < buf.length) {
    const n = buf.readUInt32BE(o), t = buf.toString('ascii', o + 4, o + 8), d = buf.subarray(o + 8, o + 8 + n);
    if (t === 'IHDR') { w = d.readUInt32BE(0); h = d.readUInt32BE(4); type = d[9]; if (d[8] !== 8 || (type !== 6 && type !== 2)) throw new Error('want an 8-bit RGB(A) PNG'); }
    if (t === 'IDAT') idat.push(d);
    o += 12 + n;
  }
  const bpp = type === 6 ? 4 : 3, raw = inflateSync(Buffer.concat(idat)), row = w * bpp, px = Buffer.alloc(row * h);
  for (let y = 0; y < h; y++) for (let i = 0; i < row; i++) {
    const f = raw[y * (row + 1)], x = raw[y * (row + 1) + 1 + i];
    const a = i >= bpp ? px[y * row + i - bpp] : 0, b = y ? px[(y - 1) * row + i] : 0, c = y && i >= bpp ? px[(y - 1) * row + i - bpp] : 0;
    const p = a + b - c, pa = Math.abs(p - a), pb = Math.abs(p - b), pc = Math.abs(p - c);
    px[y * row + i] = x + [0, a, b, (a + b) >> 1, pa <= pb && pa <= pc ? a : pb <= pc ? b : c][f];
  }
  return { w, h, bpp, px };
}

function pngEncode(w, h, rgba) {
  const raw = Buffer.alloc((w * 4 + 1) * h);
  for (let y = 0; y < h; y++) rgba.copy(raw, y * (w * 4 + 1) + 1, y * w * 4, (y + 1) * w * 4);
  const chunk = (t, d) => {
    const b = Buffer.concat([Buffer.from(t, 'ascii'), d]); let c = ~0;
    for (const x of b) { c ^= x; for (let k = 0; k < 8; k++) c = c & 1 ? (c >>> 1) ^ 0xEDB88320 : c >>> 1; }
    const out = Buffer.alloc(b.length + 8); out.writeUInt32BE(d.length, 0); b.copy(out, 4); out.writeUInt32BE(~c >>> 0, b.length + 4); return out;
  };
  const ihdr = Buffer.alloc(13); ihdr.writeUInt32BE(w, 0); ihdr.writeUInt32BE(h, 4); ihdr[8] = 8; ihdr[9] = 6;
  return Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), chunk('IHDR', ihdr), chunk('IDAT', deflateSync(raw)), chunk('IEND', Buffer.alloc(0))]);
}

function paintedCells(bb, label) {
  const map = new Map();
  (bb.textures || []).forEach((t, idx) => {
    if (!t.source?.startsWith('data:image/png;base64,')) return;
    const { w, h, bpp, px } = pngDecode(Buffer.from(t.source.slice(22), 'base64'));
    if (w <= 16 && h <= 16) return;
    if (w !== CELL || h !== CELL) throw new Error(`${label} ${t.name}: a painted texture must be ${CELL}x${CELL}, not ${w}x${h}`);
    const count = new Map();
    for (let i = 0; i < px.length; i += bpp) { const k = px.readUIntBE(i, 3); count.set(k, (count.get(k) ?? 0) + 1); }
    const named = /_([0-9a-f]{6})$/i.exec(t.name);
    const base = named ? parseInt(named[1], 16) : [...count].sort((a, b) => b[1] - a[1])[0][0], bc = [base >> 16, (base >> 8) & 255, base & 255].map(v => Math.max(v, 1));
    const key = base + ':' + px.toString('base64');
    if (cellOf.has(key)) {
      const e = { cell: cellOf.get(key), uw: t.uv_width || w, uh: t.uv_height || h };
      map.set(idx, e); if (t.uuid) map.set(t.uuid, e);
      return;
    }
    if (cells >= (ATLAS / CELL) * (ATLAS_H / CELL)) throw new Error('painted atlas is full');
    const cell = cells++, cx = (cell % 8) * CELL, cy = Math.floor(cell / 8) * CELL;
    for (let y = 0; y < CELL; y++) for (let x = 0; x < CELL; x++) {
      const s = (y * CELL + x) * bpp, d = ((cy + y) * ATLAS + cx + x) * 4;
      for (let k = 0; k < 3; k++) atlas[d + k] = Math.min(255, Math.round(px[s + k] / bc[k] * 128));
      atlas[d + 3] = 255;
    }
    cellOf.set(key, cell);
    const e = { cell, uw: t.uv_width || w, uh: t.uv_height || h };
    map.set(idx, e); if (t.uuid) map.set(t.uuid, e);
    console.log(`  painted ${label} ${t.name} -> cell ${cell}`);
  });
  return map;
}

// Shift a face's UVs by whole tiles so none is below 0 (the pack holds 0 to just under 2 tiles).
function wrapUv(pts) {
  for (const k of [3, 4]) { const f = Math.floor(Math.min(...pts.map(p => p[k])) + 1e-6); for (const p of pts) p[k] -= f; }
}
function auxOf(cell, u, v) {
  const q = x => Math.min(511, Math.max(0, Math.round(x * 256)));
  const a = 1 + (cell & 63) + q(u) * 64 + q(v) * 32768; // 24 bits: a float32 holds it exactly
  return cell < 64 ? a : -a;
}

function packVerts(verts) {
  const buf = Buffer.allocUnsafe(verts.length * 36);
  const dv = new DataView(buf.buffer, buf.byteOffset, buf.byteLength);
  for (let i = 0; i < verts.length; i++) {
    const [px, py, pz, nx, ny, nz, matId, r, g, b, aux = 0] = verts[i];
    const o = i * 36;
    dv.setFloat32(o, px, true);
    dv.setFloat32(o + 4, py, true);
    dv.setFloat32(o + 8, pz, true);
    dv.setFloat32(o + 12, nx, true);
    dv.setFloat32(o + 16, ny, true);
    dv.setFloat32(o + 20, nz, true);
    dv.setFloat32(o + 24, matId, true);
    dv.setFloat32(o + 28, aux, true);
    buf[o + 32] = r; buf[o + 33] = g; buf[o + 34] = b; buf[o + 35] = 255;
  }
  return buf;
}

function verifyPart(name, verts) {
  const errors = [];
  if (verts.length === 0) errors.push('0 triangles');
  let mn = [1e9,1e9,1e9], mx = [-1e9,-1e9,-1e9];
  for (const v of verts) {
    for (let k = 0; k < 6; k++) if (!Number.isFinite(v[k])) { errors.push('NaN/Inf vertex'); break; }
    if (v[6] < 0 || v[6] > 13) errors.push(`matId out of range: ${v[6]}`);
    for (let k = 0; k < 3; k++) { if (v[k] < mn[k]) mn[k] = v[k]; if (v[k] > mx[k]) mx[k] = v[k]; }
  }
  const span = Math.max(mx[0]-mn[0], mx[1]-mn[1], mx[2]-mn[2]);
  if (span > 12) errors.push(`suspiciously huge span ${span.toFixed(2)}m`);
  if (errors.length) console.warn(`  [VERIFY WARN] ${name}: ${errors.join(', ')}`);
  return errors.length === 0;
}

function processBbmodel(filePath, parts, explicitManifest = null) {
  const abs = resolve(filePath);
  const bb = JSON.parse(readFileSync(abs, 'utf8'));
  const texMat = new Map();
  (bb.textures || []).forEach((t, idx) => {
    const name = t.name || '';
    const m = /^m(\d+)(?:\b|_)/i.exec(name);
    const slot = m ? Math.min(13, Math.max(0, parseInt(m[1], 10))) : 0;
    texMat.set(idx, slot);
    if (t.uuid) texMat.set(t.uuid, slot);
  });

  texMat.painted = paintedCells(bb, basename(abs, '.bbmodel'));

  // Build element lookup by name & UUID, plus group membership
  const meshByName = new Map();
  const meshByUuid = new Map();
  for (const el of bb.elements || []) {
    if (el.type !== 'mesh') continue;
    meshByName.set(el.name, el);
    if (el.uuid) meshByUuid.set(el.uuid, el);
  }
  const groupMeshes = new Map();
  function walkOutliner(nodes) {
    for (const n of nodes || []) {
      if (typeof n === 'object' && n.name) {
        const list = [];
        const collect = (ch) => {
          for (const c of ch || []) {
            if (typeof c === 'string') { const m = meshByUuid.get(c); if (m) list.push(m); }
            else if (typeof c === 'object' && c.children) collect(c.children);
          }
        };
        collect(n.children);
        if (list.length) groupMeshes.set(n.name, list);
        walkOutliner(n.children);
      }
    }
  }
  walkOutliner(bb.outliner);

  const autoManifest = abs.replace(/\.bbmodel$/i, '.manifest.json');
  const mPath = explicitManifest || (existsSync(autoManifest) ? autoManifest : null);

  if (mPath) {
    const manifest = JSON.parse(readFileSync(resolve(mPath), 'utf8'));
    const defScale = manifest.scale ?? (1 / 16);
    console.log(`Exporting ${basename(abs)} via manifest ${basename(mPath)}:`);
    for (const [partName, spec] of Object.entries(manifest.parts || {})) {
      const transform = buildManifestTransform(spec, defScale);
      const targets = [], ownVerts = [];
      if (spec.group && groupMeshes.has(spec.group)) {
        targets.push(...groupMeshes.get(spec.group));
      }
      // mode "own": the mesh's own local coordinates, wherever it lies on the bench, so one mesh can serve many parts.
      // An entry may be { mesh, slot, at, scale }: the same mesh in another palette slot, moved or resized.
      for (const entry of spec.mode === 'own' ? spec.meshes : []) {
        const e = typeof entry === 'string' ? { mesh: entry } : entry;
        const m = meshByName.get(e.mesh);
        if (!m) { console.warn(`  [WARN] ${partName}: mesh "${e.mesh}" not found in ${basename(abs)}`); continue; }
        const k = e.scale ?? [1, 1, 1], at = e.at ?? [0, 0, 0];
        ownVerts.push([m, ([x, y, z]) => transform([x * k[0] + at[0], y * k[1] + at[1], z * k[2] + at[2]]), e]);
      }
      for (const mName of spec.mode === 'own' ? [] : spec.meshes || []) {
        const m = meshByName.get(mName);
        if (m) targets.push(m);
        else if (groupMeshes.has(mName)) targets.push(...groupMeshes.get(mName));
        else console.warn(`  [WARN] mesh/group "${mName}" not found in ${basename(abs)}`);
      }
      if (!targets.length && !ownVerts.length) continue;
      const verts = [];
      for (const el of targets) collectMeshVerts(el, texMat, transform, verts);
      for (const [el, at, e] of ownVerts) { collectMeshVerts(el, texMat, at, verts, e); targets.push(el); }
      if (verify) verifyPart(partName, verts);
      const buf = packVerts(verts);
      const outNames = Array.isArray(spec.imsh) ? spec.imsh : [partName];
      for (const outName of outNames) {
        parts.set(outName, buf);
        console.log(`  ${outName} <- [${targets.map(t => t.name).join(', ')}]: ${verts.length / 3} tris`);
      }
    }
    return;
  }

  // Fallback: legacy PART_MAP
  console.log(`Exporting ${basename(abs)} via legacy PART_MAP:`);
  for (const el of bb.elements || []) {
    if (el.type !== 'mesh') continue;
    const spec = LEGACY_PART_MAP[el.name];
    if (!spec) continue;
    const verts = [];
    collectMeshVerts(el, texMat, spec.transform, verts);
    if (verify) verifyPart(el.name, verts);
    const buf = packVerts(verts);
    for (const name of spec.imsh) {
      parts.set(name, buf);
      console.log(`  ${name} <- ${el.name}: ${verts.length / 3} tris`);
    }
  }
}

const parts = mergePath ? readImsh(resolve(mergePath)) : new Map();

if (dirPath) {
  const absDir = resolve(dirPath);
  const files = readdirSync(absDir).filter(f => f.endsWith('.bbmodel')).sort();
  for (const f of files) processBbmodel(join(absDir, f), parts);
} else {
  processBbmodel(inPath, parts, manifestPath);
}

if (cells) writeFileSync(resolve(outPath).replace(/\.bin$/, '') + '_tex.png', pngEncode(ATLAS, ATLAS_H, atlas));
const stats = writeImsh(resolve(outPath), parts);
console.log(`Wrote ${outPath}: ${stats.parts} parts, ${stats.tris} tris, ${stats.kb} KB`);
