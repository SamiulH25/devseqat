// Compile Blockbench .bbmodel keyframe animations into Ironfield's compact binary IANM format.
// Usage:
//   node tools/gltf/bbanim_to_ianm.mjs <in.bbmodel> <out.ianm> [--fps 30] [--rig humanoid]
//   node tools/gltf/bbanim_to_ianm.mjs --dir tools/gltf/blockbench/rigs Data/anims/units.ianm [--fps 30]
import { readFileSync, writeFileSync, readdirSync, mkdirSync } from 'node:fs';
import { resolve, join, dirname, basename } from 'node:path';

const args = process.argv.slice(2);
let dirPath = null, fps = 30, rigOverride = null;
const pos = [];
for (let i = 0; i < args.length; i++) {
  if (args[i] === '--dir') dirPath = args[++i];
  else if (args[i] === '--fps') fps = Math.max(10, Math.min(60, parseFloat(args[++i]) || 30));
  else if (args[i] === '--rig') rigOverride = args[++i];
  else pos.push(args[i]);
}
const inPath = dirPath ? null : pos[0];
const outPath = dirPath ? pos[0] : pos[1];
if ((!inPath && !dirPath) || !outPath) {
  console.error('Usage: node bbanim_to_ianm.mjs <in.bbmodel> <out.ianm> [--fps 30] [--rig humanoid]');
  console.error('   or: node bbanim_to_ianm.mjs --dir <folder> <out.ianm> [--fps 30]');
  process.exit(1);
}

// Quaternion & Matrix helpers (right-handed, Blockbench / Three.js ZYX Euler in degrees)
function quatFromEulerDeg(rx, ry, rz) {
  const hx = rx * Math.PI / 360, hy = ry * Math.PI / 360, hz = rz * Math.PI / 360;
  const cx = Math.cos(hx), sx = Math.sin(hx);
  const cy = Math.cos(hy), sy = Math.sin(hy);
  const cz = Math.cos(hz), sz = Math.sin(hz);
  // ZYX intrinsic == XYZ extrinsic (Blockbench default bone rotation order)
  return [
    sx * cy * cz - cx * sy * sz,
    cx * sy * cz + sx * cy * sz,
    cx * cy * sz - sx * sy * cz,
    cx * cy * cz + sx * sy * sz
  ];
}
function quatMul(a, b) {
  return [
    a[3]*b[0] + a[0]*b[3] + a[1]*b[2] - a[2]*b[1],
    a[3]*b[1] - a[0]*b[2] + a[1]*b[3] + a[2]*b[0],
    a[3]*b[2] + a[0]*b[1] - a[1]*b[0] + a[2]*b[3],
    a[3]*b[3] - a[0]*b[0] - a[1]*b[1] - a[2]*b[2]
  ];
}
function quatNorm(q) {
  const l = Math.hypot(q[0], q[1], q[2], q[3]) || 1;
  return [q[0]/l, q[1]/l, q[2]/l, q[3]/l];
}
function quatInv(q) { return [-q[0], -q[1], -q[2], q[3]]; }
function quatRotateVec(q, v) {
  const [qx, qy, qz, qw] = q;
  const [vx, vy, vz] = v;
  const tx = 2 * (qy * vz - qz * vy);
  const ty = 2 * (qz * vx - qx * vz);
  const tz = 2 * (qx * vy - qy * vx);
  return [
    vx + qw * tx + (qy * tz - qz * ty),
    vy + qw * ty + (qz * tx - qx * tz),
    vz + qw * tz + (qx * ty - qy * tx)
  ];
}

function parseVal(dp) {
  if (!dp) return [0, 0, 0];
  return [Number(dp.x) || 0, Number(dp.y) || 0, Number(dp.z) || 0];
}

function catmullRom(p0, p1, p2, p3, t) {
  const t2 = t * t, t3 = t2 * t;
  return [0, 1, 2].map(k =>
    0.5 * ((2 * p1[k]) + (-p0[k] + p2[k]) * t + (2 * p0[k] - 5 * p1[k] + 4 * p2[k] - p3[k]) * t2 + (-p0[k] + 3 * p1[k] - 3 * p2[k] + p3[k]) * t3)
  );
}

function evalChannel(kfs, t) {
  if (!kfs || kfs.length === 0) return [0, 0, 0];
  if (kfs.length === 1 || t <= kfs[0].time) return kfs[0].val;
  if (t >= kfs[kfs.length - 1].time) return kfs[kfs.length - 1].val;
  let idx = 0;
  while (idx < kfs.length - 2 && kfs[idx + 1].time <= t) idx++;
  const a = kfs[idx], b = kfs[idx + 1];
  const span = b.time - a.time;
  const u = span > 1e-6 ? Math.max(0, Math.min(1, (t - a.time) / span)) : 0;
  if (a.interp === 'step') return a.val;
  if (a.interp === 'catmullrom' || b.interp === 'catmullrom') {
    const p0 = kfs[Math.max(0, idx - 1)].val;
    const p3 = kfs[Math.min(kfs.length - 1, idx + 2)].val;
    return catmullRom(p0, a.val, b.val, p3, u);
  }
  return [
    a.val[0] + (b.val[0] - a.val[0]) * u,
    a.val[1] + (b.val[1] - a.val[1]) * u,
    a.val[2] + (b.val[2] - a.val[2]) * u
  ];
}

function extractBones(bb) {
  const bones = [];
  function walk(nodes, parentIdx) {
    for (const n of nodes || []) {
      if (typeof n !== 'object' || !n.name) continue;
      const idx = bones.length;
      bones.push({
        uuid: n.uuid,
        name: n.name,
        parent: parentIdx,
        origin: n.origin || [0, 0, 0],
        rotation: n.rotation || [0, 0, 0]
      });
      walk(n.children, idx);
    }
  }
  walk(bb.outliner, -1);
  return bones;
}

function compileFile(filePath) {
  const bb = JSON.parse(readFileSync(resolve(filePath), 'utf8'));
  const bones = extractBones(bb);
  const rigName = rigOverride || basename(filePath, '.bbmodel').replace(/^rig_/, '');
  const clips = [];
  const scale = 1 / 16;

  for (const anim of bb.animations || []) {
    const rawName = (anim.name || 'clip').replace(/^animation\./, '');
    const length = Math.max(0.05, Number(anim.length) || 1.0);
    const loop = anim.loop === 'loop' || anim.loop === true;
    const frameCount = Math.max(2, Math.round(length * fps) + 1);

    // Organize keyframes per bone uuid & channel
    const byBone = new Map();
    for (const [uuid, animator] of Object.entries(anim.animators || {})) {
      const rot = [], posK = [];
      for (const kf of animator.keyframes || []) {
        const entry = {
          time: Number(kf.time) || 0,
          interp: kf.interpolation || 'linear',
          val: parseVal(kf.data_points?.[0])
        };
        if (kf.channel === 'rotation') rot.push(entry);
        else if (kf.channel === 'position') posK.push(entry);
      }
      rot.sort((a, b) => a.time - b.time);
      posK.sort((a, b) => a.time - b.time);
      byBone.set(uuid, { rot, pos: posK });
      if (animator.name) byBone.set(animator.name, { rot, pos: posK });
    }

    // Precompute accumulated rest-pose world quaternions so child origins (which Blockbench stores in world space at rest)
    // are converted cleanly into parent-local rest space without double-rotating when a parent has non-zero rest rotation!
    const restWorldQuat = new Array(bones.length);
    const localRestOff = new Array(bones.length);
    for (let b = 0; b < bones.length; b++) {
      const bone = bones[b];
      const rq = quatNorm(quatFromEulerDeg(bone.rotation[0], bone.rotation[1], bone.rotation[2]));
      if (bone.parent < 0) {
        restWorldQuat[b] = rq;
        localRestOff[b] = [bone.origin[0] * scale, bone.origin[1] * scale, bone.origin[2] * scale];
      } else {
        const pBone = bones[bone.parent];
        const pRQ = restWorldQuat[bone.parent];
        restWorldQuat[b] = quatNorm(quatMul(pRQ, rq));
        const worldOff = [
          (bone.origin[0] - pBone.origin[0]) * scale,
          (bone.origin[1] - pBone.origin[1]) * scale,
          (bone.origin[2] - pBone.origin[2]) * scale
        ];
        localRestOff[b] = quatRotateVec(quatInv(pRQ), worldOff);
      }
    }

    const frames = new Float32Array(frameCount * bones.length * 7);
    for (let f = 0; f < frameCount; f++) {
      const t = (f / (frameCount - 1)) * length;
      const worldPos = new Array(bones.length);
      const worldQuat = new Array(bones.length);

      for (let b = 0; b < bones.length; b++) {
        const bone = bones[b];
        const tracks = byBone.get(bone.uuid) || byBone.get(bone.name);
        const dRot = tracks ? evalChannel(tracks.rot, t) : [0, 0, 0];
        const dPos = tracks ? evalChannel(tracks.pos, t) : [0, 0, 0];

        const localQ = quatNorm(quatFromEulerDeg(
          bone.rotation[0] + dRot[0],
          bone.rotation[1] + dRot[1],
          bone.rotation[2] + dRot[2]
        ));

        if (bone.parent < 0) {
          worldPos[b] = [
            (bone.origin[0] + dPos[0]) * scale,
            (bone.origin[1] + dPos[1]) * scale,
            (bone.origin[2] + dPos[2]) * scale
          ];
          worldQuat[b] = localQ;
        } else {
          const pPos = worldPos[bone.parent];
          const pQ = worldQuat[bone.parent];
          const lro = localRestOff[b];
          const relOffset = [
            lro[0] + dPos[0] * scale,
            lro[1] + dPos[1] * scale,
            lro[2] + dPos[2] * scale
          ];
          const rotOff = quatRotateVec(pQ, relOffset);
          worldPos[b] = [pPos[0] + rotOff[0], pPos[1] + rotOff[1], pPos[2] + rotOff[2]];
          worldQuat[b] = quatNorm(quatMul(pQ, localQ));
        }

        const o = (f * bones.length + b) * 7;
        frames[o] = worldPos[b][0];
        frames[o + 1] = worldPos[b][1];
        frames[o + 2] = worldPos[b][2];
        frames[o + 3] = worldQuat[b][0];
        frames[o + 4] = worldQuat[b][1];
        frames[o + 5] = worldQuat[b][2];
        frames[o + 6] = worldQuat[b][3];
      }
    }

    clips.push({
      name: rawName,
      rig: rigName,
      length,
      fps,
      flags: loop ? 1 : 0,
      boneNames: bones.map(b => b.name),
      frameCount,
      frames
    });
    console.log(`  clip "${rigName}:${rawName}" (${length.toFixed(2)}s, ${frameCount} frames, ${bones.length} bones, ${loop ? 'loop' : 'once'})`);
  }
  return clips;
}

const files = dirPath
  ? readdirSync(resolve(dirPath)).filter(f => f.endsWith('.bbmodel')).sort().map(f => join(resolve(dirPath), f))
  : [resolve(inPath)];

const allClips = [];
for (const f of files) {
  console.log(`Compiling ${basename(f)}:`);
  allClips.push(...compileFile(f));
}

// Serialize IANM v1 binary
const chunks = [];
function u8(v) { const b = Buffer.alloc(1); b.writeUInt8(v); chunks.push(b); }
function u16(v) { const b = Buffer.alloc(2); b.writeUInt16LE(v); chunks.push(b); }
function u32(v) { const b = Buffer.alloc(4); b.writeUInt32LE(v); chunks.push(b); }
function f32(v) { const b = Buffer.alloc(4); b.writeFloatLE(v); chunks.push(b); }
function str(s) { const sb = Buffer.from(s, 'utf8'); u16(sb.length); chunks.push(sb); }

chunks.push(Buffer.from('IANM', 'ascii'));
u32(1); // version
u32(allClips.length);

for (const c of allClips) {
  str(c.name);
  str(c.rig);
  f32(c.length);
  f32(c.fps);
  u8(c.flags);
  u16(c.boneNames.length);
  u16(c.frameCount);
  for (const bn of c.boneNames) str(bn);
  chunks.push(Buffer.from(c.frames.buffer, c.frames.byteOffset, c.frames.byteLength));
}

const outAbs = resolve(outPath);
mkdirSync(dirname(outAbs), { recursive: true });
const finalBuf = Buffer.concat(chunks);
writeFileSync(outAbs, finalBuf);
console.log(`Wrote ${outPath}: ${allClips.length} clips, ${(finalBuf.length / 1024).toFixed(1)} KB`);
