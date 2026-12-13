using System.Buffers.Binary;
using System.Collections.Concurrent;
using System.IO.Compression;
using System.Text;
using Microsoft.Xna.Framework;

namespace Ironfield;

/// Compact binary 3D modular mesh kit built by the Three.js pipeline (`tools/gltf` -> `Data/meshes/units3d.bin`).
/// Caches all part arrays and Look->Mesh mappings once so per-frame battle rendering allocates ZERO strings or arrays.
sealed partial class MeshKit3D
{
    public readonly struct Vert
    {
        public readonly Vector3 Pos, Norm;
        public readonly float U, V;
        public readonly byte R, G, B;
        public readonly byte MatId;

        public Vert(Vector3 pos, Vector3 norm, float u, float v, byte r, byte g, byte b, byte matId)
        {
            Pos = pos; Norm = norm; U = u; V = v; R = r; G = g; B = b; MatId = matId;
        }
    }

    /// Surface pattern IDs packed into VertexPNCT Color.A high nibble (read by Shaders/unit3d.glsl).
    public const byte PatSmooth = 0, PatMail = 1, PatScale = 2, PatQuilt = 3, PatBrushed = 4, PatFur = 5,
        PatPlateFluted = 6, PatPlateRiveted = 7, PatPlateWorn = 8, PatMailHeavy = 9, PatScaleOrnate = 10,
        PatClothHerring = 11, PatClothPadded = 12, PatClothCheck = 13, PatWoodPlank = 14, PatLeatherTooled = 15;

    /// Pre-resolved modular mesh references for one `Look` (zero string lookups during rendering!).
    public sealed class LookMeshes
    {
        public required Vert[] Chest, Shoulders, PauldronL, PauldronR, Belt, Skirt, TabardPanel;
        public required Vert[] Head, Helm, UArm, FArm, Thigh, Shin, Weapon, Shield;
        public bool Woman, Gown;
        public float HeadMul = 1f;
        public Vector3 HeadShift;
        public required bool FullEnclosedHelm, HoodOrCoif, IsHumanFace, HasCape, HasPlume, HasShield, HasTabard, Surcoat;
        public required byte ChestPat, ShldPat, SkirtPat, LimbPat, LegPat;
        public required byte BeltVarGroup, ShldVarGroup;
        public required string ShieldKind;
        public required bool WeaponEdgeZ, OffHandForward;
        /// His "helm" leaves his hair showing (a kit's band or mask strap).
        public bool BareHead;
        public required float OffHandOffset, BladeReach;
        /// The kit worn over the look (Mesh3D.Kits.cs), empty for none.
        public string Kit = "";
        public string HelmKit = "", ShieldKit = "";
        /// The kit's bare patches for the company's arms, and its other mixes of parts as they are made.
        public Vert[] ShieldArms = Array.Empty<Vert>();
        public float LanceBanner;
        /// The company's banner on a pole from his back (a kit's standard): its size, 0 for none.
        public float BackStandard;
    /// How far up from the butt the lance banner is hoisted: under the point.
    public float LanceTop;
        public bool BackShield;
        public LookMeshes?[]? Mixes;
        public LookMeshes Copy() => (LookMeshes)MemberwiseClone();
    }

    public readonly Dictionary<string, Vert[]> Parts = new();
    readonly ConcurrentDictionary<Look, LookMeshes> lookCache = new();
    /// Continuous progressive LOD ladders (8 QEM-decimated slices from 18% to 100% tris) keyed by base Vert[] reference.
    readonly Dictionary<Vert[], Vert[][]> lodLadders = new(ReferenceEqualityComparer.Instance);
    public const int LodLevels = 8;
    static readonly float[] LodRatios = { 0.18f, 0.28f, 0.38f, 0.50f, 0.62f, 0.74f, 0.87f, 1.00f };

    /// All unique mesh part arrays (base parts + QEM LOD slices) for static GPU atlas packing.
    public IEnumerable<Vert[]> AllPartArrays()
    {
        var seen = new HashSet<Vert[]>(ReferenceEqualityComparer.Instance);
        foreach (var v in Parts.Values) if (v.Length > 0 && seen.Add(v)) yield return v;
        foreach (var ladder in lodLadders.Values)
            foreach (var v in ladder) if (v.Length > 0 && seen.Add(v)) yield return v;
    }

    /// Return the progressively simplified mesh slice for a continuous 0..1 LOD slider value (zero allocations, thread-safe).
    public Vert[] ForLod(Vert[] part, float lod)
    {
        if (lod >= 0.95f || part.Length < 72 || !lodLadders.TryGetValue(part, out var ladder)) return part;
        int idx = Math.Clamp((int)(lod * (LodLevels - 1) + 0.5f), 0, LodLevels - 1);
        return ladder[idx];
    }

    // Pre-cached common, mount, beast, prop, emblem, and LOD parts (zero dictionary lookups in hot loop).
    public Vert[] Plume = Array.Empty<Vert>(), Cape = Array.Empty<Vert>(), Bow = Array.Empty<Vert>();
    public Vert[] Quiver = Array.Empty<Vert>(), Arrow = Array.Empty<Vert>(), Javelin = Array.Empty<Vert>();
    public Vert[] Bolt = Array.Empty<Vert>(), FirePot = Array.Empty<Vert>(), Net = Array.Empty<Vert>(), Harpoon = Array.Empty<Vert>();
    public Vert[] WebSnare = Array.Empty<Vert>(), BannerPole = Array.Empty<Vert>();
    public Vert[][] Emblems = Array.Empty<Vert[]>();
    public Vert[] StarSun = Array.Empty<Vert>();
    /// Tack for the ridden boar and bear (tools/blender/kit.py): on the body, on the head, and the head plate of the better riders.
    public Vert[] BoarTack = Array.Empty<Vert>(), BoarHeadTack = Array.Empty<Vert>(), BoarGuard = Array.Empty<Vert>();
    public Vert[] BearTack = Array.Empty<Vert>(), BearHeadTack = Array.Empty<Vert>(), BearGuard = Array.Empty<Vert>();
    public Vert[] HorseBody = Array.Empty<Vert>(), HorseBodyBarded = Array.Empty<Vert>(), HorseBodyHalf = Array.Empty<Vert>(), HorseBodyScale = Array.Empty<Vert>(), HorseBodyFur = Array.Empty<Vert>();
    public Vert[] HorseNeck = Array.Empty<Vert>(), HorseNeckBarded = Array.Empty<Vert>(), HorseNeckScale = Array.Empty<Vert>();
    public Vert[] HorseHead = Array.Empty<Vert>(), HorseHeadBarded = Array.Empty<Vert>(), HorseHeadScale = Array.Empty<Vert>();
    public Vert[] HorseLegUp = Array.Empty<Vert>(), HorseLegHindUp = Array.Empty<Vert>(), HorseLegLow = Array.Empty<Vert>(), HorseTail = Array.Empty<Vert>();
    public Vert[] CamelBody = Array.Empty<Vert>(), CamelNeck = Array.Empty<Vert>(), CamelHead = Array.Empty<Vert>();
    public Vert[] WolfTack = Array.Empty<Vert>();
    public Vert[] MinotaurBody = Array.Empty<Vert>(), MinotaurHead = Array.Empty<Vert>(), MinotaurShin = Array.Empty<Vert>(), MinotaurAxe = Array.Empty<Vert>();
    public Vert[] GargoyleBody = Array.Empty<Vert>(), GargoyleHead = Array.Empty<Vert>(), GargoyleTail = Array.Empty<Vert>(), GargoyleThigh = Array.Empty<Vert>();
    public Vert[] WereThigh = Array.Empty<Vert>(), WereShank = Array.Empty<Vert>(), WereFoot = Array.Empty<Vert>();
    public Vert[] WolfBody = Array.Empty<Vert>(), WolfHead = Array.Empty<Vert>(), WolfLeg = Array.Empty<Vert>(), WolfTail = Array.Empty<Vert>();
    public Vert[] QuadThigh = Array.Empty<Vert>(), QuadShin = Array.Empty<Vert>();
    public Vert[] HorseShank = Array.Empty<Vert>(), HorseFoot = Array.Empty<Vert>(), QuadShank = Array.Empty<Vert>(), QuadFoot = Array.Empty<Vert>();
    public Vert[] BearBody = Array.Empty<Vert>(), BearHead = Array.Empty<Vert>(), BearLeg = Array.Empty<Vert>();
    public Vert[] BearThigh = Array.Empty<Vert>(), BearShin = Array.Empty<Vert>();
    public Vert[] SpiderAbdomen = Array.Empty<Vert>(), SpiderHead = Array.Empty<Vert>(), SpiderLeg = Array.Empty<Vert>();
    public Vert[] WyvernBody = Array.Empty<Vert>(), WyvernNeck = Array.Empty<Vert>(), WyvernHead = Array.Empty<Vert>();
    public Vert[] WyvernWing = Array.Empty<Vert>(), WyvernLeg = Array.Empty<Vert>(), WyvernTail = Array.Empty<Vert>(), WyvernSting = Array.Empty<Vert>();
    public Vert[] GreatBody = Array.Empty<Vert>(), GreatHead = Array.Empty<Vert>(), Howdah = Array.Empty<Vert>();
    public Vert[] GreatThigh = Array.Empty<Vert>(), GreatShin = Array.Empty<Vert>(), GreatFoot = Array.Empty<Vert>();
    public Vert[] BoarThigh = Array.Empty<Vert>(), BoarFoot = Array.Empty<Vert>(), BearFoot = Array.Empty<Vert>();
    public Vert[] BoarBody = Array.Empty<Vert>(), BoarHead = Array.Empty<Vert>(), BoarLeg = Array.Empty<Vert>();
    public Vert[] HarpyBody = Array.Empty<Vert>(), HarpyHead = Array.Empty<Vert>(), HarpyWing = Array.Empty<Vert>();
    public Vert[] GriffonBody = Array.Empty<Vert>(), GriffonHead = Array.Empty<Vert>();
    public Vert[] BasiliskBody = Array.Empty<Vert>(), BasiliskHead = Array.Empty<Vert>();
    public Vert[] WurmHead = Array.Empty<Vert>(), WurmSeg = Array.Empty<Vert>();
    public Vert[] WerewolfBody = Array.Empty<Vert>(), WerewolfArm = Array.Empty<Vert>();
    /// The Underlain and their lesser creatures (tools/blender/monsters.py), by name.
    public Dictionary<string, Vert[]> Deep = new();
    public Vert[] GolemBody = Array.Empty<Vert>(), GolemHead = Array.Empty<Vert>(), GolemArm = Array.Empty<Vert>(), GolemFist = Array.Empty<Vert>(), GolemShin = Array.Empty<Vert>();
    public Vert[] BruteBody = Array.Empty<Vert>(), BruteHead = Array.Empty<Vert>(), BruteArm = Array.Empty<Vert>(), BruteLeg = Array.Empty<Vert>(), BruteClub = Array.Empty<Vert>();
    public Vert[] WerewolfHead = Array.Empty<Vert>();
    public Vert[] TrollBody = Array.Empty<Vert>(), TrollHead = Array.Empty<Vert>(), TrollForearm = Array.Empty<Vert>(), OgreForearm = Array.Empty<Vert>();
    public Vert[] OgreBody = Array.Empty<Vert>(), OgreHead = Array.Empty<Vert>(), OgreCleaver = Array.Empty<Vert>();
    public Vert[] LodFoot = Array.Empty<Vert>(), LodHorse = Array.Empty<Vert>(), Stump = Array.Empty<Vert>();
    // Pre-cached modular belt & shoulder pools for zero-alloc per-soldier variety within regiments!
    public Vert[][] BeltPoolLight = Array.Empty<Vert[]>(), BeltPoolHeavy = Array.Empty<Vert[]>(), BeltPoolNorth = Array.Empty<Vert[]>();
    public readonly record struct ShoulderRig(Vert[] Collar, Vert[] PauldronL, Vert[] PauldronR);
    public ShoulderRig[] ShldPoolKnight = Array.Empty<ShoulderRig>(), ShldPoolFoot = Array.Empty<ShoulderRig>();
    public Vert[][] ChestPoolPlate = Array.Empty<Vert[]>(), SkirtPoolPlate = Array.Empty<Vert[]>();

    /// A U at or past this is a painted texture: cell `floor(U / PaintedFrom) - 1` of the atlas beside the pack (`units3d_tex.png`), the rest of U (and V) in tiles of it.
    public const float PaintedFrom = 100f;

    /// A pack vertex's aux float: 0 = no painted texture, else 1 + cell (6 bits), u and v (9 bits each, 256 steps a tile); negative for cells 64 and on.
    static (float U, float V) PaintedUv(int aux)
    {
        if (aux == 0) return (0f, 0f);
        int a = Math.Abs(aux) - 1, cell = (a & 63) + (aux < 0 ? 64 : 0);
        return ((cell + 1) * PaintedFrom + ((a >> 6) & 511) / 256f, ((a >> 15) & 511) / 256f);
    }

    /// The painted textures beside the mesh pack in use, null if it has none.
    public static string? PaintedTexPath()
    {
        var pack = Environment.GetEnvironmentVariable("IRONFIELD_MESH_PACK");
        var packs = !string.IsNullOrWhiteSpace(pack) && File.Exists(pack) ? new[] { pack }
            : new[] { AppContext.BaseDirectory, Directory.GetCurrentDirectory() }.Select(d => Path.Combine(d, "Data", "meshes", "units3d.bin")).ToArray();
        return packs.Select(p => p[..^Path.GetExtension(p).Length] + "_tex.png").FirstOrDefault(File.Exists);
    }

    public static MeshKit3D? TryLoad()
    {
        // Experimental packs can be previewed in the real renderer without overwriting Data/meshes.
        var overridePath = Environment.GetEnvironmentVariable("IRONFIELD_MESH_PACK");
        if (!string.IsNullOrWhiteSpace(overridePath) && File.Exists(overridePath)) return Load(overridePath);
        foreach (var dir in new[] { AppContext.BaseDirectory, Directory.GetCurrentDirectory() })
        {
            var path = Path.Combine(dir, "Data", "meshes", "units3d.bin");
            if (File.Exists(path)) return Load(path);
        }
        return null;
    }

    /// One IMSH pack's parts, added to the kit. `buildLods`: build progressive QEM LOD ladders (only unit kits use `ForLod`).
    void ReadParts(string path, bool buildLods = true, List<Vert[]>? lodPending = null)
    {
        using var fs = File.OpenRead(path);
        // A big pack may be gzipped whole (town.bin): told by its first two bytes.
        bool zipped = fs.ReadByte() == 0x1f && fs.ReadByte() == 0x8b;
        fs.Position = 0;
        using Stream stream = zipped ? new BufferedStream(new GZipStream(fs, CompressionMode.Decompress), 1 << 16) : new BufferedStream(fs, 1 << 16);
        using var br = new BinaryReader(stream, Encoding.UTF8);
        var magic = Encoding.ASCII.GetString(br.ReadBytes(4));
        if (magic != "IMSH") throw new InvalidDataException($"bad mesh pack magic: {magic}");
        uint ver = br.ReadUInt32();
        if (ver != 1) throw new InvalidDataException($"unsupported mesh pack version: {ver}");
        uint partCount = br.ReadUInt32();
        byte[] vbuf = Array.Empty<byte>();
        for (int p = 0; p < partCount; p++)
        {
            ushort nlen = br.ReadUInt16();
            string name = Encoding.UTF8.GetString(br.ReadBytes(nlen));
            uint vcount = br.ReadUInt32();
            int byteLen = checked((int)vcount * 36);
            if (vbuf.Length < byteLen) vbuf = new byte[Math.Max(byteLen, vbuf.Length * 2)];
            stream.ReadExactly(vbuf, 0, byteLen);
            var span = vbuf.AsSpan(0, byteLen);
            var verts = new Vert[vcount];
            for (int i = 0, o = 0; i < (int)vcount; i++, o += 36)
            {
                float px = BinaryPrimitives.ReadSingleLittleEndian(span.Slice(o, 4));
                float py = BinaryPrimitives.ReadSingleLittleEndian(span.Slice(o + 4, 4));
                float pz = BinaryPrimitives.ReadSingleLittleEndian(span.Slice(o + 8, 4));
                float nx = BinaryPrimitives.ReadSingleLittleEndian(span.Slice(o + 12, 4));
                float ny = BinaryPrimitives.ReadSingleLittleEndian(span.Slice(o + 16, 4));
                float nz = BinaryPrimitives.ReadSingleLittleEndian(span.Slice(o + 20, 4));
                float mat = BinaryPrimitives.ReadSingleLittleEndian(span.Slice(o + 24, 4));
                int painted = (int)BinaryPrimitives.ReadSingleLittleEndian(span.Slice(o + 28, 4));
                byte r = span[o + 32], g = span[o + 33], b = span[o + 34];
                var (pu, pv) = PaintedUv(painted);
                verts[i] = new Vert(new Vector3(px, py, pz), new Vector3(nx, ny, nz), pu, pv, r, g, b, (byte)Math.Clamp((int)MathF.Round(mat), 0, 16)); // 16: a town's roof (CampStage)
            }
            // Compute seamless per-triangle box-projected object-local (U, V) in meters so procedural armor patterns never swim or stretch.
            for (int i = 0; i + 2 < verts.Length; i += 3)
            {
                if (verts[i].U >= PaintedFrom) continue; // its own painted texture
                var p0 = verts[i].Pos; var p1 = verts[i + 1].Pos; var p2 = verts[i + 2].Pos;
                var fn = Vector3.Cross(p1 - p0, p2 - p0);
                float ax = MathF.Abs(fn.X), ay = MathF.Abs(fn.Y), az = MathF.Abs(fn.Z);
                for (int k = 0; k < 3; k++)
                {
                    ref readonly var v = ref verts[i + k];
                    float u, vv;
                    if (ay >= ax && ay >= az) { u = v.Pos.X; vv = v.Pos.Z; }
                    else if (ax >= az) { u = v.Pos.Z; vv = v.Pos.Y; }
                    else { u = v.Pos.X; vv = v.Pos.Y; }
                    verts[i + k] = new Vert(v.Pos, v.Norm, u, vv, v.R, v.G, v.B, v.MatId);
                }
            }
            // Skin and hair take no surface pattern (its tile seam would run down the middle of a face): one flat texel.
            if (name.StartsWith("head_") || name.StartsWith("lid_") || name.StartsWith("nose_") || name.StartsWith("hair_") || name.StartsWith("beard_") || name == "chest_gown")
                for (int i = 0; i < verts.Length; i++)
                    if (verts[i].MatId is 9 or 10 && verts[i].U < PaintedFrom) { var v = verts[i]; verts[i] = new Vert(v.Pos, v.Norm, 0.2f, 0.2f, v.R, v.G, v.B, v.MatId); }
            Liveried(name, verts);
            Parts[name] = verts;
            if (buildLods && verts.Length >= 72 && !name.StartsWith("lod_", StringComparison.Ordinal))
            {
                if (lodPending != null) lodPending.Add(verts);
                else lodLadders[verts] = BuildLodLadder(verts);
            }
        }
    }

    /// Sleeves and collar take the banner's second colour, so a man is never one colour from head to knee.
    static void Liveried(string name, Vert[] verts)
    {
        int from = name.StartsWith("uarm_cloth") || name.StartsWith("farm_cloth") ? 1
            : name.StartsWith("shld_collar_cloth") || name.StartsWith("shld_cowl_cloth") ? 2 : 0;
        if (from == 0) return;
        for (int i = 0; i < verts.Length; i++)
            if (verts[i].MatId == from) { var v = verts[i]; verts[i] = new Vert(v.Pos, v.Norm, v.U, v.V, v.R, v.G, v.B, UnitMatTable.SecondSlot); }
    }

    /// Packs made in Blender and laid over the unit pack: missiles and thrown gear (war_assets.py), armour (kit.py).
    internal void ReadExtra(string packPath, string file, bool buildLods = true, List<Vert[]>? lodPending = null)
    {
        string path = Path.Combine(Path.GetDirectoryName(packPath)!, file);
        if (!File.Exists(path)) path = Path.Combine(AppContext.BaseDirectory, "Data", "meshes", file);
        if (File.Exists(path)) ReadParts(path, buildLods, lodPending);
    }

    /// Load a standalone prop/scenery pack (camp, town, map props, field props) without unit extras or QEM LOD decimation.
    public static MeshKit3D LoadPack(string path, params string[] extras)
    {
        var kit = new MeshKit3D();
        kit.ReadParts(path, buildLods: false);
        foreach (var extra in extras) kit.ReadExtra(path, extra, buildLods: false);
        return kit;
    }

    public static MeshKit3D Load(string path)
    {
        var kit = new MeshKit3D();
        var lodPending = new List<Vert[]>(512);
        kit.ReadParts(path, buildLods: true, lodPending);
        kit.ReadExtra(path, "war.bin", buildLods: true, lodPending);
        kit.ReadExtra(path, "kit.bin", buildLods: true, lodPending);
        kit.ReadExtra(path, "monsters.bin", buildLods: true, lodPending);
        kit.ReadExtra(path, "brevon.bin", buildLods: false);
        kit.ReadExtra(path, "skar.bin", buildLods: false);
        kit.ReadExtra(path, "eyrie.bin", buildLods: false);
        kit.ReadExtra(path, "vespra.bin", buildLods: false);
        kit.ReadExtra(path, "qadir.bin", buildLods: false);
        kit.ReadExtra(path, "brine.bin", buildLods: false);
        kit.ReadExtra(path, "tarn.bin", buildLods: false);
        kit.ReadExtra(path, "crag.bin", buildLods: false);
        kit.ReadExtra(path, "salt.bin", buildLods: false);
            kit.ReadExtra(path, "bandit.bin", buildLods: false);
        kit.ReadExtra(path, "mage.bin", buildLods: false);
        kit.ReadExtra(path, "order.bin", buildLods: false);
        kit.FarKitLevels();
        kit.ComposeWeapons(path, lodPending);
        kit.Plume = kit.Get("plume"); kit.Cape = kit.Get("cape"); kit.Bow = kit.Get("weapon_bow");
        kit.Quiver = kit.Get("quiver"); kit.Arrow = kit.Get("weapon_arrow"); kit.Javelin = kit.Get("weapon_javelin");
        kit.Bolt = kit.Get("weapon_bolt"); kit.FirePot = kit.Get("weapon_firepot"); kit.Net = kit.Get("missile_net"); kit.Harpoon = kit.Get("weapon_harpoon");
        kit.WebSnare = kit.Get("web_snare"); kit.BannerPole = kit.Get("banner_pole");
        kit.Emblems = new Vert[9][];
        kit.Emblems[(int)Emblem.Chevron] = kit.Get("emblem_chevron");
        kit.Emblems[(int)Emblem.Saltire] = kit.Get("emblem_saltire");
        kit.Emblems[(int)Emblem.Lozenge] = kit.Get("emblem_lozenge");
        kit.Emblems[(int)Emblem.None] = Array.Empty<Vert>();
        kit.Emblems[(int)Emblem.Bend] = kit.Get("emblem_bend");
        kit.Emblems[(int)Emblem.Cross] = kit.Get("emblem_cross");
        kit.Emblems[(int)Emblem.Pale] = kit.Get("emblem_pale");
        kit.Emblems[(int)Emblem.Fess] = kit.Get("emblem_fess");
        kit.Emblems[(int)Emblem.Sun] = kit.Get("emblem_sun");
        kit.StarSun = kit.Get("emblem_star");
        (kit.GreatBody, kit.GreatHead, kit.Howdah) = (kit.Get("great_body"), kit.Get("great_head"), kit.Get("howdah"));
        (kit.GreatThigh, kit.GreatShin, kit.GreatFoot) = (kit.Get("great_thigh"), kit.Get("great_shin"), kit.Get("great_foot"));
        kit.BoarTack = kit.Get("tack_boar"); kit.BoarHeadTack = kit.Get("tack_boar_head"); kit.BoarGuard = kit.Get("guard_boar");
        kit.BearTack = kit.Get("tack_bear"); kit.BearHeadTack = kit.Get("tack_bear_head"); kit.BearGuard = kit.Get("guard_bear");
        kit.HorseBody = kit.Get("horse_body"); kit.HorseBodyBarded = kit.Get("horse_body_barded");
        kit.HorseBodyHalf = kit.Get("horse_body_half"); if (kit.HorseBodyHalf.Length == 0) kit.HorseBodyHalf = kit.HorseBodyBarded;
        kit.HorseBodyScale = kit.Get("horse_body_scale"); kit.HorseBodyFur = kit.Get("horse_body_fur");
        kit.HorseNeck = kit.Get("horse_neck"); kit.HorseNeckBarded = kit.Get("horse_neck_barded"); kit.HorseNeckScale = kit.Get("horse_neck_scale");
        kit.HorseHead = kit.Get("horse_head"); kit.HorseHeadBarded = kit.Get("horse_head_barded"); kit.HorseHeadScale = kit.Get("horse_head_scale");
        (kit.HorseShank, kit.HorseFoot, kit.QuadShank, kit.QuadFoot) = (kit.Get("horse_shank"), kit.Get("horse_foot"), kit.Get("quad_shank"), kit.Get("quad_foot"));
        kit.HorseLegUp = kit.Get("horse_leg_up");
        kit.HorseLegHindUp = kit.Get("horse_leg_hind_up"); if (kit.HorseLegHindUp.Length == 0) kit.HorseLegHindUp = kit.HorseLegUp;
        kit.HorseLegLow = kit.Get("horse_leg_low"); kit.HorseTail = kit.Get("horse_tail");
        kit.CamelBody = kit.Get("camel_body"); kit.CamelNeck = kit.Get("camel_neck"); kit.CamelHead = kit.Get("camel_head");
        kit.WolfBody = kit.Get("wolf_body"); kit.WolfHead = kit.Get("wolf_head"); kit.WolfLeg = kit.Get("wolf_leg"); kit.WolfTail = kit.Get("wolf_tail"); kit.WolfTack = kit.Get("wolf_tack");
        kit.QuadThigh = kit.Get("quad_thigh"); kit.QuadShin = kit.Get("quad_shin");
        kit.BearBody = kit.Get("bear_body"); kit.BearHead = kit.Get("bear_head"); kit.BearLeg = kit.Get("bear_leg");
        kit.BearThigh = kit.Get("bear_thigh"); kit.BearShin = kit.Get("bear_shin");
        kit.SpiderAbdomen = kit.Get("spider_abdomen"); kit.SpiderHead = kit.Get("spider_head"); kit.SpiderLeg = kit.Get("spider_leg");
        kit.WyvernBody = kit.Get("wyvern_body"); kit.WyvernNeck = kit.Get("wyvern_neck"); kit.WyvernHead = kit.Get("wyvern_head");
        kit.WyvernWing = kit.Get("wyvern_wing"); kit.WyvernLeg = kit.Get("wyvern_leg"); kit.WyvernTail = kit.Get("wyvern_tail"); kit.WyvernSting = kit.Get("wyvern_sting");
        kit.BoarThigh = kit.Get("boar_thigh"); kit.BoarFoot = kit.Get("boar_foot"); kit.BearFoot = kit.Get("bear_foot");
        kit.BoarBody = kit.Get("boar_body"); kit.BoarHead = kit.Get("boar_head"); kit.BoarLeg = kit.Get("boar_leg");
        kit.HarpyBody = kit.Get("harpy_body"); kit.HarpyHead = kit.Get("harpy_head"); kit.HarpyWing = kit.Get("harpy_wing");
        kit.GriffonBody = kit.Get("griffon_body"); kit.GriffonHead = kit.Get("griffon_head");
        kit.BasiliskBody = kit.Get("basilisk_body"); kit.BasiliskHead = kit.Get("basilisk_head");
        kit.WurmHead = kit.Get("wurm_head"); kit.WurmSeg = kit.Get("wurm_seg");
        (kit.WereThigh, kit.WereShank, kit.WereFoot) = (kit.Get("werewolf_thigh"), kit.Get("werewolf_shank"), kit.Get("werewolf_foot"));
        (kit.MinotaurBody, kit.MinotaurHead, kit.MinotaurShin, kit.MinotaurAxe) = (kit.Get("minotaur_body"), kit.Get("minotaur_head"), kit.Get("minotaur_shin"), kit.Get("minotaur_axe"));
        (kit.GargoyleBody, kit.GargoyleHead, kit.GargoyleTail, kit.GargoyleThigh) = (kit.Get("gargoyle_body"), kit.Get("gargoyle_head"), kit.Get("gargoyle_tail"), kit.Get("gargoyle_thigh"));
        kit.WerewolfBody = kit.Get("werewolf_body"); kit.WerewolfArm = kit.Get("werewolf_arm");
        (kit.GolemBody, kit.GolemHead, kit.GolemArm, kit.GolemFist, kit.GolemShin) = (kit.Get("golem_body"), kit.Get("golem_head"), kit.Get("golem_arm"), kit.Get("golem_fist"), kit.Get("golem_shin"));
        foreach (var n in "grubber_mound focus_azure focus_northern focus_steppe focus_southern focus_crimson focus_league focus_order".Split(' '))
            kit.Deep[n] = kit.Get(n);
        kit.BruteBody = kit.Get("brute_body"); kit.BruteHead = kit.Get("brute_head"); kit.BruteArm = kit.Get("brute_arm"); kit.BruteLeg = kit.Get("brute_leg"); kit.BruteClub = kit.Get("brute_club");
        kit.WerewolfHead = kit.Get("werewolf_head"); if (kit.WerewolfHead.Length == 0) kit.WerewolfHead = kit.WolfHead;
        kit.TrollBody = kit.Get("troll_body"); if (kit.TrollBody.Length == 0) kit.TrollBody = kit.BruteBody;
        kit.TrollHead = kit.Get("troll_head"); if (kit.TrollHead.Length == 0) kit.TrollHead = kit.BruteHead;
        kit.TrollForearm = kit.Get("troll_forearm"); if (kit.TrollForearm.Length == 0) kit.TrollForearm = kit.BruteArm;
        kit.OgreForearm = kit.Get("ogre_forearm"); if (kit.OgreForearm.Length == 0) kit.OgreForearm = kit.BruteArm;
        kit.OgreBody = kit.Get("ogre_body"); kit.OgreHead = kit.Get("ogre_head"); kit.OgreCleaver = kit.Get("ogre_cleaver");
        kit.LoadPeople();
        kit.BuildPauldronSplits(lodPending);
        // Build progressive LOD ladders across cores (only for unique parts still live in kit.Parts).
        var live = new HashSet<Vert[]>(kit.Parts.Values, ReferenceEqualityComparer.Instance);
        var unique = new List<Vert[]>(lodPending.Count);
        var seen = new HashSet<Vert[]>(ReferenceEqualityComparer.Instance);
        foreach (var v in lodPending) if (live.Contains(v) && seen.Add(v)) unique.Add(v);
        var built = new Vert[unique.Count][][];
        Parallel.For(0, unique.Count, i => built[i] = BuildLodLadder(unique[i]));
        for (int i = 0; i < unique.Count; i++) kit.lodLadders[unique[i]] = built[i];
        kit.LodFoot = kit.Get("lod_foot"); kit.LodHorse = kit.Get("lod_horse");
        kit.Stump = BuildStump(); kit.Parts["stump"] = kit.Stump;
        kit.BeltPoolLight = new[] { kit.Get("belt_leather"), kit.Get("belt_pouch"), kit.Get("belt_baldric") };
        kit.BeltPoolHeavy = new[] { kit.Get("belt_plate"), kit.Get("belt_leather"), kit.Get("belt_baldric"), kit.Get("belt_gilded") };
        kit.BeltPoolNorth = new[] { kit.Get("belt_cross_straps"), kit.Get("belt_baldric"), kit.Get("belt_pouch") };
        kit.ShldPoolKnight = new[] { kit.GetShoulderRig("shld_pauldrons_steel"), kit.GetShoulderRig("shld_pauldrons_fluted"), kit.GetShoulderRig("shld_pauldrons_lance"), kit.GetShoulderRig("shld_pauldrons_dark") };
        kit.ShldPoolFoot = new[] { kit.GetShoulderRig("shld_mail_aventail"), kit.GetShoulderRig("shld_gorget_steel"), kit.GetShoulderRig("shld_pauldrons_steel") };
        kit.ChestPoolPlate = new[] { kit.Get("chest_plate"), kit.Get("chest_plate_fluted"), kit.Get("chest_plate_dark"), kit.Get("chest_breastplate") };
        kit.SkirtPoolPlate = new[] { kit.Get("skirt_fauld_steel"), kit.Get("skirt_fauld_long"), kit.Get("skirt_fauld_dark") };
        return kit;
    }

    /// Low-poly ragged crimson flesh cap with pale bone nub at the center (+Y points outward from the cut).
    static Vert[] BuildStump()
    {
        const int seg = 8;
        var list = new List<Vert>(seg * 12);
        const float rOuter = 0.058f, rBone = 0.022f, hFlesh = 0.018f, hBone = 0.036f;
        var topCenter = new Vector3(0, hBone, 0);
        for (int i = 0; i < seg; i++)
        {
            float a0 = i * MathF.Tau / seg, a1 = (i + 1) * MathF.Tau / seg;
            float j0 = 0.88f + ((i * 37) % 5) * 0.055f, j1 = 0.88f + (((i + 1) * 37) % 5) * 0.055f;
            var o0 = new Vector3(MathF.Cos(a0) * rOuter * j0, 0, MathF.Sin(a0) * rOuter * j0);
            var o1 = new Vector3(MathF.Cos(a1) * rOuter * j1, 0, MathF.Sin(a1) * rOuter * j1);
            var f0 = new Vector3(MathF.Cos(a0) * rOuter * 0.82f * j0, hFlesh, MathF.Sin(a0) * rOuter * 0.82f * j0);
            var f1 = new Vector3(MathF.Cos(a1) * rOuter * 0.82f * j1, hFlesh, MathF.Sin(a1) * rOuter * 0.82f * j1);
            var b0 = new Vector3(MathF.Cos(a0) * rBone, hFlesh * 1.1f, MathF.Sin(a0) * rBone);
            var b1 = new Vector3(MathF.Cos(a1) * rBone, hFlesh * 1.1f, MathF.Sin(a1) * rBone);
            var nSide = Vector3.Normalize(new Vector3(MathF.Cos((a0 + a1) * 0.5f), 0.35f, MathF.Sin((a0 + a1) * 0.5f)));
            // Outer flesh collar
            list.Add(new Vert(o0, nSide, 0, 0, 96, 12, 12, 0));
            list.Add(new Vert(o1, nSide, 0, 0, 96, 12, 12, 0));
            list.Add(new Vert(f1, Vector3.UnitY, 0, 0, 134, 16, 16, 0));
            list.Add(new Vert(o0, nSide, 0, 0, 96, 12, 12, 0));
            list.Add(new Vert(f1, Vector3.UnitY, 0, 0, 134, 16, 16, 0));
            list.Add(new Vert(f0, Vector3.UnitY, 0, 0, 134, 16, 16, 0));
            // Flesh ring to bone rim
            list.Add(new Vert(f0, Vector3.UnitY, 0, 0, 134, 16, 16, 0));
            list.Add(new Vert(f1, Vector3.UnitY, 0, 0, 134, 16, 16, 0));
            list.Add(new Vert(b1, Vector3.UnitY, 0, 0, 148, 20, 18, 0));
            list.Add(new Vert(f0, Vector3.UnitY, 0, 0, 134, 16, 16, 0));
            list.Add(new Vert(b1, Vector3.UnitY, 0, 0, 148, 20, 18, 0));
            list.Add(new Vert(b0, Vector3.UnitY, 0, 0, 148, 20, 18, 0));
            // Pale bone nub
            var nBone = Vector3.Normalize(new Vector3(MathF.Cos((a0 + a1) * 0.5f) * 0.4f, 1f, MathF.Sin((a0 + a1) * 0.5f) * 0.4f));
            list.Add(new Vert(b0, nBone, 0, 0, 218, 202, 178, 0));
            list.Add(new Vert(b1, nBone, 0, 0, 218, 202, 178, 0));
            list.Add(new Vert(topCenter, Vector3.UnitY, 0, 0, 228, 214, 192, 0));
        }
        return list.ToArray();
    }

    public Vert[] Get(string name) => Parts.TryGetValue(name, out var v) ? v : Array.Empty<Vert>();

    public ShoulderRig GetShoulderRig(string key, bool woman = false) =>
        new(WornSplit(key, woman, "__collar", Worn(key, woman)),
            WornSplit(key, woman, "__pad_l", Array.Empty<Vert>()),
            WornSplit(key, woman, "__pad_r", Array.Empty<Vert>()));

    Vert[] WornSplit(string key, bool woman, string suffix, Vert[] fallback)
    {
        if (key.Length == 0) return Array.Empty<Vert>();
        string baseKey = woman && Parts.ContainsKey(key + "_f") ? key + "_f" : key;
        return Parts.TryGetValue(baseKey + suffix, out var v) ? v : fallback;
    }

    /// Split outer left/right shoulder pads (pauldrons, lamellar/scale/mail guards) off torso-space `shld_*` meshes by
    /// connected triangle islands, baking them into shoulder-joint local space so they sit cleanly on the shoulder and
    /// articulate with each upper arm instead of clipping statically on the torso.
    void BuildPauldronSplits(List<Vert[]>? lodPending = null)
    {
        const float sx = 0.84f, sy = 0.96f, sz = 0.88f; // matches Puppet3D TorsoScaleX/Y/Z
        foreach (var name in Parts.Keys.Where(k => k.StartsWith("shld_", StringComparison.Ordinal) && !k.Contains("__")).ToList())
        {
            var src = Parts[name];
            int nTris = src.Length / 3;
            if (nTris == 0) continue;

            // Union-find connected triangle islands by quantized vertex position (0.5 cm).
            var parent = new int[nTris];
            for (int i = 0; i < nTris; i++) parent[i] = i;
            int Find(int a) { while (parent[a] != a) { parent[a] = parent[parent[a]]; a = parent[a]; } return a; }
            void Unite(int a, int b) { a = Find(a); b = Find(b); if (a != b) parent[a] = b; }

            var vmap = new Dictionary<(int, int, int), int>(src.Length);
            for (int t = 0; t < nTris; t++)
            {
                for (int j = 0; j < 3; j++)
                {
                    var p = src[t * 3 + j].Pos;
                    var key = ((int)MathF.Round(p.X * 200f), (int)MathF.Round(p.Y * 200f), (int)MathF.Round(p.Z * 200f));
                    if (vmap.TryGetValue(key, out int prev)) Unite(t, prev);
                    else vmap[key] = t;
                }
            }

            var bounds = new Dictionary<int, (float MinX, float MaxX)>();
            for (int t = 0; t < nTris; t++)
            {
                int r = Find(t);
                (float MinX, float MaxX) b = bounds.TryGetValue(r, out var cur) ? cur : (99f, -99f);
                for (int j = 0; j < 3; j++)
                {
                    float x = src[t * 3 + j].Pos.X;
                    if (x < b.MinX) b.MinX = x;
                    if (x > b.MaxX) b.MaxX = x;
                }
                bounds[r] = b;
            }

            bool hasOuterPad = bounds.Values.Any(b => (b.MinX <= -0.34f && b.MaxX <= 0.02f) || (b.MaxX >= 0.34f && b.MinX >= -0.02f));
            if (!hasOuterPad) continue; // pure collar, gorget, shawl, or fur mantle: stays on torso

            bool hasCenter = bounds.Values.Any(b => b.MinX < -0.10f && b.MaxX > 0.10f);
            var collar = new List<Vert>();
            var left = new List<Vert>();
            var right = new List<Vert>();

            for (int t = 0; t < nTris; t++)
            {
                var b = bounds[Find(t)];
                List<Vert> dst;
                if (!hasCenter)
                    dst = b.MaxX <= 0.02f ? left : b.MinX >= -0.02f ? right : collar;
                else
                    dst = (b.MinX <= -0.34f && b.MaxX <= -0.10f) ? left
                        : (b.MaxX >= 0.34f && b.MinX >= 0.10f) ? right
                        : collar;
                dst.Add(src[t * 3]);
                dst.Add(src[t * 3 + 1]);
                dst.Add(src[t * 3 + 2]);
            }

            bool isWoman = name.EndsWith("_f", StringComparison.Ordinal);
            float wf = isWoman ? 0.90f : 1f;
            float pivX = hasCenter ? 0.285f : 0.275f;
            float pivY = hasCenter ? 1.265f : 1.280f;

            Vert[] BakePad(List<Vert> list, int side)
            {
                if (list.Count == 0) return Array.Empty<Vert>();
                var arr = new Vert[list.Count];
                float psx = sx * wf, psy = sy * wf, psz = sz * wf;
                float isx = 1f / psx, isy = 1f / psy, isz = 1f / psz;
                for (int i = 0; i < list.Count; i++)
                {
                    var v = list[i];
                    var np = new Vector3((v.Pos.X - side * pivX) * psx, (v.Pos.Y - pivY) * psy, v.Pos.Z * psz);
                    var nn = Vector3.Normalize(new Vector3(v.Norm.X * isx, v.Norm.Y * isy, v.Norm.Z * isz));
                    arr[i] = new Vert(np, nn, v.U, v.V, v.R, v.G, v.B, v.MatId);
                }
                return arr;
            }

            void Register(string suffix, Vert[] arr)
            {
                Parts[name + suffix] = arr;
                if (arr.Length >= 72)
                {
                    if (lodPending != null) lodPending.Add(arr);
                    else lodLadders[arr] = BuildLodLadder(arr);
                }
            }

            Register("__collar", collar.ToArray());
            Register("__pad_l", BakePad(left, -1));
            Register("__pad_r", BakePad(right, +1));
        }
    }

    public LookMeshes Resolve(Look look)
    {
        if (lookCache.TryGetValue(look, out var cached)) return cached;
        bool bones = look.Body == "bones" || look.Face == "skull";
        string limbTag = bones ? "bones" : MapLimb(look.Body);
        string legTag = bones ? "bones" : MapLimb(look.Legs);
        string helmKey = MapHelm(look.Head);
        string headKey = look.Face switch
        {
            "goblin" => "head_goblin",
            "troll" => "head_troll",
            "skull" => "head_skull",
            "ghoul" => "head_ghoul",
            _ when look.Head == "war_mane" => "head_1", // the far head: haired and bearded
            _ => $"head_{(look.Visage >= 0 ? Variety.Parts(look.Visage).Style : 0)}",
        };
        var (chestKey, shldKey, beltKey, skirtKey, forceTabard, beltVar, shldVar) = MapArmorLayers(look.Body);
        // Heavy knights with tabards/surcoats show prominent faction surcoats and tunic skirts over their steel harness.
        if (look.Tabard && chestKey is "chest_plate" or "chest_plate_fluted" or "chest_plate_dark")
        {
            chestKey = "chest_surcoat";
            if (skirtKey is "skirt_fauld_steel" or "skirt_fauld_long" or "skirt_fauld_dark")
                skirtKey = "skirt_tunic";
        }
        else if (look.Body == "plate_surcoat" && skirtKey == "skirt_fauld_steel")
        {
            skirtKey = "skirt_tunic";
        }
        // Kobs go bare: their own hide, strap and loincloth. Armoured Hobs keep their armour over their own legs.
        bool kob = look.Face == "goblin", kobBare = kob && look.Body is "rags" or "fur";
        if (kobBare) { limbTag = "kob"; (chestKey, shldKey, beltKey, skirtKey) = ("chest_kob", look.Body == "fur" ? shldKey : "", "", ""); }
        if (kob && look.Legs == "hide") legTag = "kob";
        // The Draugs wear their own swollen flesh, on a Kob's limbs grown to a man's size.
        if (look.Face == "ghoul") { (chestKey, shldKey, beltKey, skirtKey) = ("chest_draug", "", "", ""); limbTag = legTag = "kob"; }
        bool woman = look.Woman;
        if (look.Gown) (chestKey, shldKey, beltKey, skirtKey, forceTabard) = GownLayers(look.Body, chestKey, shldKey, beltKey);
        // A weapon with a recipe whose parts are all modelled is drawn from them; the rest keep their one old model.
        var def = Weapons.Of(look.Weapon);
        string plainKey = look.Weapon != "none" ? MapWeapon(def.Base != "" ? def.Base : look.Weapon) : "";
        string weaponKey = Parts.ContainsKey("made_" + look.Weapon) ? "made_" + look.Weapon : plainKey;
        string shieldKey = look.Shield != "none" ? MapShield(look.Shield) : "";
        static byte LayerPat(string k) => k switch
        {
            "chest_mail" or "chest_rusty_mail" or "skirt_rags_mail" or "chest_tarn_habit" or "shld_mail_aventail" or "skirt_mail" => PatMail,
            "chest_lamellar" or "chest_scale" or "chest_jarl_scale" or "chest_lamellar_khan" or "chest_lacquered_lamellar" or "shld_lamellar" or "shld_scale" or "skirt_lamellar" or "skirt_scale" => PatScale,
            "skirt_rags" or "chest_patched_gambeson" or "chest_torn_tabard" or "shld_rag_cloak" or "chest_tunic" or "chest_surcoat" or "chest_brigandine" or "chest_robe" or "chest_jubbah" or "chest_buffcoat" or "chest_oilskin" or "chest_slashed" or "chest_kazaghand" or "chest_corsair_vest" or "chest_reed_cloak" or "shld_collar_cloth" or "shld_cowl_cloth" or "shld_tarn_mantle" or "skirt_tunic" or "skirt_deel" or "skirt_kaftan" or "skirt_tabard" or "chest_gown" or "skirt_gown" => PatQuilt,
            "chest_crag_plaid" => PatClothCheck,
            "chest_bear_pelt" or "shld_bear_mantle" or "shld_fur_mantle" or "shld_wolf_mantle" => PatFur,
            "chest_plate" or "chest_plate_fluted" or "chest_plate_dark" or "chest_plate_gilded" or "chest_breastplate" or "chest_mirror" or "chest_plate_lily" or "chest_plate_vespran" or "chest_plate_tarn" or "chest_plate_hollow" or "chest_mirror_qadir" or "chest_plate_lantern" or "chest_grey_plate" or "shld_gorget_steel" or "shld_pauldrons_steel" or "shld_pauldrons_gilded" or "shld_pauldrons_fluted" or "shld_pauldrons_dark" or "shld_pauldrons_lance" or "shld_pauldrons_hollow" or "skirt_fauld_steel" or "skirt_fauld_gilded" or "skirt_fauld_dark" or "skirt_fauld_long" or "skirt_tarn_scapular" or "skirt_fauld_hollow" => PatBrushed,
            _ => PatSmooth,
        };
        byte LimbPatOf(string tag) => tag switch { "mail" => PatMail, "plate" => PatBrushed, "cloth" => PatQuilt, _ => PatSmooth };
        bool armoured = look.Face == "man" && (limbTag is "plate" or "mail" || look.Body == "breastplate");
        bool showTabardPanel = (forceTabard || look.Tabard || armoured) && chestKey != "chest_robe" && chestKey != "chest_bones" && skirtKey != "skirt_kaftan" && skirtKey != "skirt_deel" && chestKey != "chest_surcoat";
        var resolved = new LookMeshes
        {
            Woman = woman,
            Gown = look.Gown,
            Chest = Worn(chestKey, woman),
            Shoulders = WornSplit(shldKey, woman, "__collar", Worn(shldKey, woman)),
            PauldronL = WornSplit(shldKey, woman, "__pad_l", Array.Empty<Vert>()),
            PauldronR = WornSplit(shldKey, woman, "__pad_r", Array.Empty<Vert>()),
            Belt = Worn(beltKey, woman),
            Skirt = Worn(skirtKey, woman),
            TabardPanel = showTabardPanel ? Worn("skirt_tabard", woman) : Array.Empty<Vert>(),
            Head = Get(headKey),
            Helm = helmKey.Length > 0 ? Get(helmKey) : Array.Empty<Vert>(),
            UArm = Get($"uarm_{limbTag}"),
            FArm = Get($"farm_{limbTag}"),
            Thigh = Get($"thigh_{legTag}"),
            Shin = Get($"shin_{legTag}"),
            Weapon = weaponKey.Length > 0 ? Get(weaponKey) : Array.Empty<Vert>(),
            Shield = shieldKey.Length > 0 ? Get(shieldKey) : Array.Empty<Vert>(),
            FullEnclosedHelm = helmKey is "helm_lily_great" or "helm_sun_slit" or "helm_greathelm" or "helm_austere_greathelm" or "helm_greathelm_wings" or "helm_greathelm_sun" or "helm_greathelm_horns" or "helm_dragon" or "helm_armet" or "helm_bascinet" or "helm_lily_armet" or "helm_rose_sallet" or "helm_tarn_cowl" or "helm_hollow_crown" or "helm_sky_mask",
            HoodOrCoif = helmKey is "helm_sack_hood" or "helm_hood" or "helm_coif" or "helm_tarn_cowl",
            IsHumanFace = look.Face == "man",
            HeadMul = kob ? 1.34f : look.Face is "skull" or "ghoul" ? 1.12f : 1f,
            HeadShift = kob ? new Vector3(0, -0.06f, 0.07f) : look.Face == "ghoul" ? new Vector3(0, -0.07f, 0.09f) : Vector3.Zero, // carried low and forward: a hunch
            HasCape = look.Cape,
            HasPlume = look.Plume,
            HasShield = look.Shield != "none",
            HasTabard = look.Tabard,
            Surcoat = chestKey == "chest_surcoat",
            ChestPat = LayerPat(chestKey),
            ShldPat = LayerPat(shldKey),
            SkirtPat = LayerPat(skirtKey),
            LimbPat = LimbPatOf(limbTag),
            LegPat = LimbPatOf(legTag),
            BeltVarGroup = beltVar,
            ShldVarGroup = shldVar,
            ShieldKind = shieldKey,
            WeaponEdgeZ = EdgeZ(plainKey),
            OffHandForward = plainKey is "weapon_spear" or "weapon_boar_spear" or "weapon_marsh_fork" or "weapon_pike" or "weapon_halberd" or "weapon_glaive" or "weapon_atgeir" or "weapon_billhook" or "weapon_poleaxe" or "weapon_lucerne_hammer" or "weapon_great_maul" or "weapon_goedendag" or "weapon_partisan",
            OffHandOffset = plainKey switch
            {
                "weapon_greatsword" or "weapon_flamberge" or "weapon_kriegsmesser" => 0.24f,
                "weapon_longsword" => 0.18f,
                "weapon_daneaxe" or "weapon_great_maul" => 0.32f,
                "weapon_spear" or "weapon_boar_spear" or "weapon_marsh_fork" or "weapon_pike" or "weapon_halberd" or "weapon_glaive" or "weapon_atgeir" or "weapon_billhook" or "weapon_poleaxe" or "weapon_lucerne_hammer" or "weapon_goedendag" or "weapon_partisan" => 0.34f,
                _ => 0.22f,
            },
            BladeReach = weaponKey switch
            {
                "weapon_greatsword" or "weapon_flamberge" or "weapon_kriegsmesser" => 1.38f,
                "weapon_daneaxe" or "weapon_great_maul" => 1.36f,
                "weapon_longsword" => 1.12f,
                "weapon_halberd" or "weapon_glaive" or "weapon_atgeir" or "weapon_billhook" or "weapon_poleaxe" or "weapon_lucerne_hammer" or "weapon_partisan" => 1.88f,
                "weapon_pike" or "weapon_lance" or "weapon_cane_lance" or "weapon_hooked_lance" or "weapon_stradiot_lance" => 2.10f,
                "weapon_spear" or "weapon_boar_spear" or "weapon_marsh_fork" or "weapon_goedendag" => 1.60f,
                "weapon_scimitar" or "weapon_steppe_sabre" => 0.94f,
                _ => 0.84f,
            },
        };
        Wear(resolved, look);
        lookCache.TryAdd(look, resolved);
        return resolved;
    }

    /// Map every one of the 29+ body armor IDs to a curated 4-layer modular combo: (Chest, Shoulders, Belt, Skirt, TabardPanel, BeltVarGroup, ShldVarGroup).
    static (string Chest, string Shld, string Belt, string Skirt, bool Tabard, byte BeltVar, byte ShldVar) MapArmorLayers(string body) => body switch
    {
        "bones"             => ("chest_bones", "", "", "", false, 0, 0),
        "robe"              => ("chest_robe", "shld_cowl_cloth", "belt_stole", "", false, 0, 0),
        "shroud"            => ("chest_robe", "shld_linen_shawl", "belt_sash_dark", "", false, 0, 0),
        "plate_lily"        => ("chest_plate_lily", "shld_pauldrons_fluted", "belt_gilded", "skirt_fauld_long", false, 0, 0),
        "plate_vespran"     => ("chest_plate_vespran", "shld_pauldrons_dark", "belt_gilded", "skirt_fauld_dark", false, 0, 0),
        "plate_tarn"        => ("chest_plate_tarn", "shld_tarn_mantle", "belt_leather", "skirt_tarn_scapular", false, 0, 0),
        "plate_hollow"      => ("chest_plate_hollow", "shld_pauldrons_hollow", "belt_plate", "skirt_fauld_hollow", false, 0, 0),
        "jarl_scale"        => ("chest_jarl_scale", "shld_wolf_mantle", "belt_cross_straps", "skirt_scale", false, 0, 0),
        "mirror_qadir"      => ("chest_mirror_qadir", "shld_lamellar", "belt_sash_trim", "skirt_mail", false, 0, 0),
        "lamellar_khan"     => ("chest_lamellar_khan", "shld_lamellar", "belt_sash_dark", "skirt_lamellar", false, 0, 0),
        "plate_lantern"     => ("chest_plate_lantern", "shld_pauldrons_gilded", "belt_plate", "skirt_fauld_long", false, 0, 0),
        "jubbah"            => ("chest_jubbah", "shld_linen_shawl", "belt_sash_trim", "skirt_kaftan", false, 0, 0),
        "tarn_habit"        => ("chest_tarn_habit", "shld_tarn_mantle", "belt_leather", "skirt_mail", false, 0, 0),
        "buffcoat"          => ("chest_buffcoat", "shld_gorget_steel", "belt_pouch", "skirt_tunic", false, 1, 0),
        "oilskin_coat"      => ("chest_oilskin", "", "belt_leather", "skirt_tunic", false, 1, 0),
        "slashed_doublet"   => ("chest_slashed", "", "belt_leather", "skirt_tunic", false, 0, 0),
        "crag_plaid"        => ("chest_crag_plaid", "shld_fur_collar", "belt_leather", "skirt_tunic", false, 3, 0),
        "bear_pelt"         => ("chest_bear_pelt", "shld_bear_mantle", "belt_trophy", "skirt_tunic", false, 3, 0),
        "kazaghand"         => ("chest_kazaghand", "", "belt_sash_trim", "skirt_kaftan", false, 0, 0),
        "corsair_vest"      => ("chest_corsair_vest", "", "belt_sash_trim", "skirt_kaftan", false, 0, 0),
        "lacquered_lamellar" => ("chest_lacquered_lamellar", "shld_lamellar", "belt_sash_dark", "skirt_lamellar", false, 0, 0),
        "reed_cloak"        => ("chest_reed_cloak", "", "belt_leather", "skirt_tunic", false, 1, 0),
        "grey_plate_surcoat" => ("chest_grey_plate", "shld_pauldrons_dark", "belt_leather", "skirt_tarn_scapular", false, 0, 0),
        "plate_gilded"      => ("chest_plate_gilded", "shld_pauldrons_gilded", "belt_gilded", "skirt_fauld_gilded", true, 0, 0),
        "plate_fluted"      => ("chest_plate_fluted", "shld_pauldrons_fluted", "belt_plate", "skirt_fauld_long", false, 2, 0),
        "plate_dark"        => ("chest_plate_dark", "shld_pauldrons_dark", "belt_plate", "skirt_fauld_dark", false, 2, 0),
        "plate_lance"       => ("chest_plate", "shld_pauldrons_lance", "belt_plate", "skirt_fauld_long", false, 2, 0),
        "plate_surcoat"     => ("chest_surcoat", "shld_pauldrons_steel", "belt_plate", "skirt_fauld_steel", true, 2, 1),
        "plate_fur"         => ("chest_plate_dark", "shld_fur_mantle", "belt_cross_straps", "skirt_fauld_dark", false, 3, 0),
        "plate"             => ("chest_plate", "shld_pauldrons_steel", "belt_plate", "skirt_fauld_steel", false, 2, 1),
        "breastplate"       => ("chest_breastplate", "shld_gorget_steel", "belt_pouch", "skirt_tunic", false, 1, 2),
        "mirror"            => ("chest_mirror", "shld_lamellar", "belt_sash_dark", "skirt_mail", false, 0, 0),
        "brigandine_gilded" => ("chest_brigandine", "shld_pauldrons_gilded", "belt_gilded", "skirt_fauld_gilded", false, 0, 0),
        "brigandine"        => ("chest_brigandine", "shld_pauldrons_steel", "belt_leather", "skirt_mail", false, 1, 2),
        "coatofplates"      => ("chest_brigandine", "shld_mail_aventail", "belt_baldric", "skirt_tunic", false, 1, 2),
        "mail_hauberk"      => ("chest_mail", "shld_mail_aventail", "belt_baldric", "skirt_mail", false, 1, 0),
        "mail_fur"          => ("chest_mail", "shld_fur_mantle", "belt_cross_straps", "skirt_mail", false, 3, 0),
        "mail"              => ("chest_surcoat", "shld_mail_aventail", "belt_pouch", "skirt_mail", false, 1, 0),
        "lamellar_gilded"   => ("chest_lamellar", "shld_pauldrons_gilded", "belt_gilded", "skirt_lamellar", false, 0, 0),
        "lamellar_dark"     => ("chest_scale", "shld_lamellar", "belt_sash_dark", "skirt_mail", false, 0, 0),
        "lamellar"          => ("chest_lamellar", "shld_lamellar", "belt_sash_dark", "skirt_lamellar", false, 0, 0),
        "scale_iron"        => ("chest_scale", "shld_gorget_steel", "belt_pouch", "skirt_fauld_steel", false, 1, 0),
        "scale"             => ("chest_scale", "shld_scale", "belt_baldric", "skirt_scale", false, 1, 0),
        "fur"               => ("chest_leather", "shld_fur_mantle", "belt_cross_straps", "skirt_tunic", false, 3, 0),
        "gambeson_fur"      => ("chest_tunic", "shld_fur_mantle", "belt_pouch", "skirt_tunic", false, 3, 0),
        "deel_fur"          => ("chest_tunic", "shld_fur_mantle", "belt_sash_trim", "skirt_deel", false, 0, 0),
        "deel"              => ("chest_tunic", "shld_fur_collar", "belt_sash_trim", "skirt_deel", false, 0, 0),
        "kaftan"            => ("chest_tunic", "shld_linen_shawl", "belt_sash_trim", "skirt_kaftan", false, 0, 0),
        "burnous"           => ("chest_tunic", "shld_linen_shawl", "belt_sash_dark", "skirt_kaftan", false, 0, 0),
        "jupon"             => ("chest_surcoat", "shld_gorget_steel", "belt_gilded", "skirt_tunic", false, 0, 0),
        "leather"           => ("chest_leather", "", "belt_baldric", "skirt_tunic", false, 1, 0),
        "rags"              => ("chest_leather", "", "belt_leather", "skirt_tunic", false, 0, 0),
        "gambeson"          => ("chest_tunic", "shld_collar_cloth", "belt_pouch", "skirt_tunic", false, 1, 0),
        "linen_doublet"     => ("chest_slashed", "", "belt_leather", "skirt_tunic", false, 0, 0),
        "sailor_vest"       => ("chest_corsair_vest", "", "belt_sash_trim", "skirt_tunic", false, 0, 0),
        "marsh_smock"       => ("chest_reed_cloak", "", "belt_leather", "skirt_tunic", false, 1, 0),
        "novice_habit"      => ("chest_robe", "", "belt_leather", "skirt_tarn_scapular", false, 0, 0),
        "padded_habit"      => ("chest_tunic", "shld_tarn_mantle", "belt_leather", "skirt_tarn_scapular", false, 0, 0),
        "crag_tunic"        => ("chest_crag_plaid", "", "belt_leather", "skirt_tunic", false, 3, 0),
        "mariner_jerkin"    => ("chest_oilskin", "", "belt_leather", "skirt_tunic", false, 1, 0),
        "wolf_hide"         => ("chest_leather", "shld_fur_collar", "belt_cross_straps", "skirt_tunic", false, 3, 0),
        "fyrd_smock"        => ("chest_tunic", "", "belt_leather", "skirt_tunic", false, 1, 0),
        "glass_lamellar"    => ("chest_glass_lamellar", "shld_glass", "", "skirt_glass", false, 0, 0),
        "fire_coat"         => ("chest_fire_coat", "", "", "skirt_scholar", false, 0, 0),
        "siphon_coat"       => ("chest_siphon_coat", "", "", "skirt_scholar", false, 0, 0),
        "quartered_surcoat" => ("chest_quartered_surcoat", "", "belt_leather", "skirt_mail", false, 0, 0),
        "half_plate" => ("chest_half_plate", "", "belt_leather", "skirt_tunic", false, 0, 0),
        "silk_lamellar" => ("chest_silk_lamellar", "shld_lamellar", "", "skirt_lamellar", false, 0, 0),
        "tug_lamellar" => ("chest_tug_lamellar", "shld_pauldrons_gilded", "", "skirt_lamellar", false, 0, 0),
        "boarding_jack" => ("chest_boarding_jack", "", "belt_leather", "skirt_tunic", false, 0, 0),
        "scapular_plate" => ("chest_scapular", "shld_pauldrons_dark", "belt_leather", "skirt_fauld_steel", false, 0, 0),
        "war_paint"         => ("chest_war_paint", "shld_pelt", "belt_trophy", "skirt_pelt", false, 0, 0),
        "patched_gambeson"  => ("chest_patched_gambeson", "", "belt_leather", "skirt_rags", false, 0, 0),
        "patched_leather"   => ("chest_patched_leather", "shld_rag_cloak", "belt_leather", "skirt_rags", false, 0, 0),
        "rusty_mail"        => ("chest_rusty_mail", "", "belt_leather", "skirt_rags_mail", false, 0, 0),
        "torn_tabard"       => ("chest_torn_tabard", "shld_rag_cloak", "belt_leather", "skirt_rags", false, 0, 0),
        "odd_plate"         => ("chest_odd_plate", "", "belt_leather", "skirt_rags", false, 0, 0),
        "raider_hide"       => ("chest_leather", "shld_fur_collar", "belt_leather", "skirt_tunic", false, 3, 0),
        _                   => ("chest_tunic", "", "belt_leather", "skirt_tunic", false, 1, 0),
    };

    static string MapLimb(string gear) => gear switch
    {
        "bones" => "bones",
        "war_paint" => "bare",
        "quartered_surcoat" or "tug_lamellar" => "mail",
        "scapular_plate" => "plate",
        "glass_lamellar" or "fire_coat" or "siphon_coat" => "scholar",
        "plate" or "plate_fluted" or "plate_surcoat" or "plate_gilded" or "plate_fur" or "plate_dark" or "plate_lance" or "breastplate" or "splint" or "mirror" or "plate_lily" or "plate_vespran" or "plate_tarn" or "plate_hollow" or "plate_lantern" or "grey_plate_surcoat" => "plate",
        "rusty_mail" or "mail" or "mail_hauberk" or "coatofplates" or "brigandine" or "brigandine_gilded" or "mail_fur" or "lamellar" or "scale" or "scale_iron" or "lamellar_gilded" or "lamellar_dark" or "jarl_scale" or "mirror_qadir" or "lamellar_khan" or "tarn_habit" or "kazaghand" or "lacquered_lamellar" => "mail",
        _ => "cloth",
    };

    static string MapHelm(string head)
    {
        if (head is "" or "none") return "";
        string h = SpriteSheet.HelmBase(head);
        return h switch
        {
            "lily_armet" => "helm_lily_armet",
            "rose_sallet" => "helm_rose_sallet",
            "tarn_cowl" => "helm_tarn_cowl",
            "hollow_crown" => "helm_hollow_crown",
            "wolfsworn" => "helm_wolfsworn",
            "falcon_kulah" => "helm_falcon_kulah",
            "sky_mask" => "helm_sky_mask",
            "lantern_burgonet" => "helm_lantern_burgonet",
            "greathelm_wings" or "winged_sallet" => "helm_greathelm_wings",
            "greathelm_sun" or "greathelm_crown" => "helm_greathelm_sun",
            "greathelm_horns" or "ibex" => "helm_greathelm_horns",
            "dragon" or "lion" => "helm_dragon",
            "bascinet" => "helm_bascinet",
            "armet" or "faceplate" or "frogmouth" => "helm_armet",
            "austere_greathelm" => "helm_austere_greathelm",
            "greathelm" or "greathelm_sugarloaf" or "greathelm_visor" => "helm_greathelm",
            "bucket" => "helm_austere_greathelm", // Tarn's own: the great helm's brasses make a cross
            "sallet_crest" => "helm_sallet_crest",
            "sallet" or "sallet_visored" or "sallet_bevor" => "helm_sallet",
            "barbute" or "barbute_crest" => "helm_barbute",
            "cabasset" or "arsenal_pot" => "helm_cabasset",
            "cervelliere" => "helm_coif",
            "wool_coif" => "helm_hood",
            "sack_hood" => "helm_sack_hood",
            "boar_helm" => "helm_boar",
            "lily_great" => "helm_lily_great",
            "burgonet" => "helm_burgonet",
            "feather_cap" => "helm_feather_cap",
            "wolf_fur" => "helm_wolf_fur",
            "veil_pot" => "helm_veil_pot",
            "sun_slit" => "helm_sun_slit",
            "lens_helm" => "helm_lens",
            "glass_visor" => "helm_glass_visor",
            "war_mane" => "", // no helm: the man's own wild hair (Variety.Hairway)
            "antler_helm" => "helm_antler",
            "dented_pot" => "helm_dented_pot",
            "half_visor" => "helm_half_visor",
            "felt_bonnet" => "helm_brigand_hat",
            "sea_cap" => "helm_cap",
            "morion" => "helm_morion",
            "kettle_bevor" => "helm_kettle_bevor",
            "kettle" or "kettle_brimmed" or "chapel" => "helm_kettle",
            "spangen_horns" or "steppe_horns" => "helm_spangen_horns",
            "spangen" or "spangen_spectacle" or "spangen_wolf" or "galea" => "helm_spangen",
            "bearhead" or "whitebear" => "helm_bearhead",
            "tug" => "helm_tug",
            "steppe_plumed_helm" => "helm_steppe_plumed",
            "steppe" or "steppe_mask" or "kulah" => "helm_steppe",
            "spike_turban" => "helm_spike_turban",
            "turban" or "litham" or "corsair" => "helm_turban",
            "spike" => "helm_spike",
            "coif" => "helm_coif",
            "vendel_helm" => "helm_vendel",
            "gjermundbu" => "helm_spangen",
            "nasal" => "helm_nasal",
            "brigand_hat" => "helm_brigand_hat",
            "hood" => "helm_hood",
            "furcap" => "helm_furcap",
            _ => "helm_cap",
        };
    }

    static string MapWeapon(string w) => w switch
    {
        "schiavona" => "weapon_schiavona",
        "steppe_sabre" => "weapon_steppe_sabre",
        "scimitar" or "saber" => "weapon_scimitar",
        "falchion" => "weapon_falchion",
        "flamberge" => "weapon_flamberge",
        "kriegsmesser" => "weapon_kriegsmesser",
        "greatsword" or "greatsword_claymore" => "weapon_greatsword",
        "longsword" or "longsword_estoc" or "longsword_gilded" => "weapon_longsword",
        "great_maul" => "weapon_great_maul",
        "warhammer" or "hammer" or "maul" => "weapon_warhammer",
        "morningstar" => "weapon_morningstar",
        "shestoper" => "weapon_shestoper",
        "mace" => "weapon_mace",
        "daneaxe" or "daneaxe_bearded" or "bardiche" => "weapon_daneaxe",
        "tabarzin" => "weapon_tabarzin",
        "throwing_axe" => "weapon_throwing_axe",
        "boarding_axe" => "weapon_boarding_axe",
        "axe" or "axe_bearded" => "weapon_axe",
        "glaive" => "weapon_glaive",
        "atgeir" => "weapon_atgeir",
        "billhook" => "weapon_billhook",
        "halberd" => "weapon_halberd",
        "lucerne_hammer" => "weapon_lucerne_hammer",
        "poleaxe" => "weapon_poleaxe",
        "goedendag" => "weapon_goedendag",
        "partisan" => "weapon_partisan",
        "stradiot_lance" => "weapon_stradiot_lance",
        "hooked_lance" => "weapon_hooked_lance",
        "cane_lance" => "weapon_cane_lance",
        "lance" or "pennonlance" => "weapon_lance",
        "pike" => "weapon_pike",
        "jarid" => "weapon_jarid",
        "gonne" => "kit_qadir_cadet_weapon_a_weapon",
        "firepot" => "weapon_firepot",
        "net" => "weapon_net",
        "harpoon" => "weapon_harpoon",
        "javelin" => "weapon_javelin",
        "marsh_fork" => "weapon_marsh_fork",
        "boar_spear" => "weapon_boar_spear",
        "spear" or "spear_winged" => "weapon_spear",
        "crossbow" or "crossbow_heavy" or "arbalest" => "weapon_crossbow",
        "bow" or "bow_horn" or "longbow" or "recurve" => "weapon_bow",
        "sling" => "weapon_sling",
        "club" => "weapon_club",
        "staff" or "crozier" => "weapon_staff",
        _ => "weapon_sword",
    };

    static string MapShield(string sh) => sh switch
    {
        "plank" => "shield_plank",
        "notched_heater" => "shield_notched",
        "engraved_rotella" => "shield_engraved",
        "ship_pavise" => "shield_ship_pavise",
        "sun_kite" => "shield_sun_kite",
        "mirror_shield" => "shield_mirror",
        "war_round" => "shield_war_round",
        "cracked_kite" => "shield_cracked_kite",
        "lantern_pavise" => "shield_lantern_pavise",
        "tarn_kite" => "shield_tarn_kite",
        "sun_kalkan" => "shield_sun_kalkan",
        "pavise" => "shield_pavise",
        "tower" => "shield_tower",
        "kalkan" or "dhal" => "shield_kalkan",
        "kite" => "shield_kite",
        "rotella" or "buckler" => "shield_rotella",
        "round" or "round_bossed" or "round_iron" or "targe" => "shield_round",
        _ => "shield_heater",
    };

    // ---------- Progressive QEM Mesh Decimator (builds continuous 8-slice LOD ladder per part at load time) ----------

    struct Quadric
    {
        public double a00, a01, a02, a03, a11, a12, a13, a22, a23, a33;
        public void AddPlane(double a, double b, double c, double d, double w = 1.0)
        {
            a00 += a * a * w; a01 += a * b * w; a02 += a * c * w; a03 += a * d * w;
            a11 += b * b * w; a12 += b * c * w; a13 += b * d * w;
            a22 += c * c * w; a23 += c * d * w; a33 += d * d * w;
        }
        public static Quadric operator +(in Quadric x, in Quadric y) => new()
        {
            a00 = x.a00 + y.a00, a01 = x.a01 + y.a01, a02 = x.a02 + y.a02, a03 = x.a03 + y.a03,
            a11 = x.a11 + y.a11, a12 = x.a12 + y.a12, a13 = x.a13 + y.a13,
            a22 = x.a22 + y.a22, a23 = x.a23 + y.a23, a33 = x.a33 + y.a33,
        };
        public double Eval(Vector3 p)
        {
            double x = p.X, y = p.Y, z = p.Z;
            return a00 * x * x + 2 * a01 * x * y + 2 * a02 * x * z + 2 * a03 * x
                 + a11 * y * y + 2 * a12 * y * z + 2 * a13 * y
                 + a22 * z * z + 2 * a23 * z + a33;
        }
    }

    static Vert[][] BuildLodLadder(Vert[] src)
    {
        int triCount = src.Length / 3;
        var ladder = new Vert[LodLevels][];
        ladder[LodLevels - 1] = src;

        // 1. Weld coincident vertices within each material slot so material boundaries never bleed.
        var weldMap = new Dictionary<(int, int, int, byte), int>(src.Length / 2);
        var vPos = new List<Vector3>(src.Length / 2);
        var vCol = new List<(byte R, byte G, byte B, byte Mat)>(src.Length / 2);
        var tris = new (int A, int B, int C, bool Dead)[triCount];

        int GetVert(in Vert v)
        {
            var key = ((int)MathF.Round(v.Pos.X * 2000f), (int)MathF.Round(v.Pos.Y * 2000f), (int)MathF.Round(v.Pos.Z * 2000f), v.MatId);
            if (weldMap.TryGetValue(key, out int id)) return id;
            id = vPos.Count;
            weldMap[key] = id;
            vPos.Add(v.Pos);
            vCol.Add((v.R, v.G, v.B, v.MatId));
            return id;
        }

        int alive = 0;
        for (int t = 0; t < triCount; t++)
        {
            int a = GetVert(src[t * 3]), b = GetVert(src[t * 3 + 1]), c = GetVert(src[t * 3 + 2]);
            bool dead = a == b || b == c || c == a;
            tris[t] = (a, b, c, dead);
            if (!dead) alive++;
        }

        int vCount = vPos.Count;
        var pos = vPos.ToArray();
        var col = vCol.ToArray();
        var Q = new Quadric[vCount];
        var vTris = new List<int>[vCount];
        for (int i = 0; i < vCount; i++) vTris[i] = new List<int>(6);

        var edgeCounts = new Dictionary<long, int>(triCount * 2);
        static long EdgeKey(int u, int v) => u < v ? ((long)u << 32) | (uint)v : ((long)v << 32) | (uint)u;

        for (int t = 0; t < triCount; t++)
        {
            if (tris[t].Dead) continue;
            var (a, b, c, _) = tris[t];
            vTris[a].Add(t); vTris[b].Add(t); vTris[c].Add(t);
            var n = Vector3.Cross(pos[b] - pos[a], pos[c] - pos[a]);
            float len = n.Length();
            if (len > 1e-7f)
            {
                n /= len;
                double d = -(n.X * pos[a].X + n.Y * pos[a].Y + n.Z * pos[a].Z);
                Q[a].AddPlane(n.X, n.Y, n.Z, d);
                Q[b].AddPlane(n.X, n.Y, n.Z, d);
                Q[c].AddPlane(n.X, n.Y, n.Z, d);
            }
            long e0 = EdgeKey(a, b), e1 = EdgeKey(b, c), e2 = EdgeKey(c, a);
            edgeCounts[e0] = edgeCounts.GetValueOrDefault(e0) + 1;
            edgeCounts[e1] = edgeCounts.GetValueOrDefault(e1) + 1;
            edgeCounts[e2] = edgeCounts.GetValueOrDefault(e2) + 1;
        }

        // Preserve open/material-seam silhouette edges with a perpendicular boundary quadric penalty.
        var border = new bool[vCount];
        foreach (var kv in edgeCounts)
            if (kv.Value == 1) { border[(int)(kv.Key >> 32)] = true; border[(int)(uint)kv.Key] = true; }

        // 2. Priority queue of candidate edge collapses within the same material slot.
        var pq = new PriorityQueue<(int U, int V, int GenU, int GenV, Vector3 Target), double>(edgeCounts.Count);
        var gen = new int[vCount];
        var removed = new bool[vCount];

        void PushEdge(int u, int v)
        {
            if (u == v || removed[u] || removed[v] || col[u].Mat != col[v].Mat) return;
            var q = Q[u] + Q[v];
            Vector3 pu = pos[u], pv = pos[v], pm = (pu + pv) * 0.5f;
            double eu = q.Eval(pu), ev = q.Eval(pv), em = q.Eval(pm);
            Vector3 best = pm; double err = em;
            if (eu < err) { err = eu; best = pu; }
            if (ev < err) { err = ev; best = pv; }
            if (border[u] && border[v]) err += 0.002;
            else if (border[u] || border[v]) { best = border[u] ? pu : pv; err = q.Eval(best) + 0.001; }
            // Tiny edge-length tie-breaker so shortest detail edges collapse first.
            err += Vector3.DistanceSquared(pu, pv) * 1e-4;
            pq.Enqueue((u, v, gen[u], gen[v], best), err);
        }

        foreach (var kv in edgeCounts)
            PushEdge((int)(kv.Key >> 32), (int)(uint)kv.Key);

        Vert[] BakeSlice()
        {
            int n = 0;
            for (int t = 0; t < triCount; t++) if (!tris[t].Dead) n++;
            if (n == 0) return src;
            var outV = new Vert[n * 3];
            int k = 0;
            for (int t = 0; t < triCount; t++)
            {
                if (tris[t].Dead) continue;
                var (a, b, c, _) = tris[t];
                var pa = pos[a]; var pb = pos[b]; var pc = pos[c];
                var fn = Vector3.Cross(pb - pa, pc - pa);
                float fl = fn.Length();
                var nrm = fl > 1e-7f ? fn / fl : Vector3.UnitY;
                float ax = MathF.Abs(nrm.X), ay = MathF.Abs(nrm.Y), az = MathF.Abs(nrm.Z);
                for (int j = 0; j < 3; j++)
                {
                    int vi = j == 0 ? a : j == 1 ? b : c;
                    var p = pos[vi];
                    var vc = col[vi];
                    float uu, vv;
                    if (ay >= ax && ay >= az) { uu = p.X; vv = p.Z; }
                    else if (ax >= az) { uu = p.Z; vv = p.Y; }
                    else { uu = p.X; vv = p.Y; }
                    ref readonly var own = ref src[t * 3 + j]; // a painted corner keeps its place on the texture
                    if (own.U >= PaintedFrom) { uu = own.U; vv = own.V; }
                    outV[k++] = new Vert(p, nrm, uu, vv, vc.R, vc.G, vc.B, vc.Mat);
                }
            }
            return outV;
        }

        // 3. Progressively collapse from LodLevels-2 down to 0, baking a slice at each ratio threshold.
        int nextSlot = LodLevels - 2;
        int minTris = Math.Max(8, (int)(triCount * LodRatios[0]));
        while (nextSlot >= 0 && alive > minTris && pq.Count > 0)
        {
            var (u, v, gu, gv, target) = pq.Dequeue();
            if (removed[u] || removed[v] || gen[u] != gu || gen[v] != gv) continue;

            // Collapse v -> u
            pos[u] = target;
            Q[u] = Q[u] + Q[v];
            border[u] |= border[v];
            removed[v] = true;
            gen[u]++;

            var vList = vTris[v];
            for (int i = 0; i < vList.Count; i++)
            {
                int ti = vList[i];
                if (tris[ti].Dead) continue;
                var tr = tris[ti];
                int a = tr.A == v ? u : tr.A;
                int b = tr.B == v ? u : tr.B;
                int c = tr.C == v ? u : tr.C;
                if (a == b || b == c || c == a)
                {
                    tris[ti].Dead = true;
                    alive--;
                }
                else
                {
                    tris[ti] = (a, b, c, false);
                    vTris[u].Add(ti);
                }
            }
            vList.Clear();

            // Re-score incident edges of u
            var uList = vTris[u];
            for (int i = 0; i < uList.Count; i++)
            {
                int ti = uList[i];
                if (tris[ti].Dead) continue;
                var tr = tris[ti];
                if (tr.A != u) PushEdge(u, tr.A);
                if (tr.B != u) PushEdge(u, tr.B);
                if (tr.C != u) PushEdge(u, tr.C);
            }

            while (nextSlot >= 0 && alive <= Math.Max(8, (int)(triCount * LodRatios[nextSlot])))
            {
                ladder[nextSlot] = BakeSlice();
                nextSlot--;
            }
        }

        // Fill any remaining lowest slots with the most-decimated slice achieved.
        Vert[] last = nextSlot < LodLevels - 2 ? ladder[nextSlot + 1] : src;
        while (nextSlot >= 0) ladder[nextSlot--] = last;
        return ladder;
    }


}

/// Fast pre-resolved 14-slot material table per unit (supports human visages, non-human races, mounts, and beasts).
struct UnitMatTable
{
    public const int Slots = 15;
    /// The banner's second colour: sleeves and collar (moved there by `MeshKit3D.Liveried` as the pack is read).
    public const byte SecondSlot = 14;
    public static readonly float[] Metals =
    {
        0f, 0f, 0f, 0f, 0.95f, 0.55f, 0.90f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f
    };
    /// Quantized metallic nibbles (0..15) packed into VertexPNCT Color.A low nibble.
    public static readonly byte[] MetalQ =
    {
        0, 0, 0, 0, 14, 9, 14, 0, 0, 0, 0, 0, 0, 0, 0
    };

    /// Each land's outlaws wear their own faded dye over the brigands' brown (drawing only): cloth, its shadow, trim.
    static readonly Dictionary<string, (Color Cloth, Color Dark, Color Trim)> OutlawDye = new()
    {
        ["azure"] = (new(86, 104, 132), new(52, 62, 82), new(160, 150, 128)),
        ["crimson"] = (new(138, 72, 58), new(86, 46, 40), new(176, 146, 96)),
        ["northern"] = (new(88, 104, 66), new(54, 64, 44), new(158, 146, 112)),
        ["southern"] = (new(176, 140, 82), new(112, 88, 54), new(206, 192, 156)),
        ["steppe"] = (new(76, 112, 108), new(46, 70, 68), new(178, 150, 92)),
        ["league"] = (new(110, 82, 120), new(70, 52, 78), new(168, 164, 160)),
        ["order"] = (new(150, 148, 140), new(94, 92, 88), new(124, 62, 52)),
    };

    /// After Fill: an outlaw on the brigands' palette takes his land's dye.
    public static void Dress(Unit u, Color tint, Span<Vector3> cols)
    {
        var tv = tint.ToVector3();
        Vector3 Pack(Color c, float boost) => c.ToVector3() * boost * tv;
        // Monsters wear what they find, never a side's colours.
        if (u.Type.Wild && u.Type.Breed is "goblin" or "undead")
        {
            bool dead = u.Type.Breed == "undead";
            cols[1] = Pack(dead ? new Color(86, 92, 84) : new Color(106, 78, 50), 1.1f);
            cols[2] = Pack(dead ? new Color(52, 56, 54) : new Color(66, 50, 36), 1.1f);
            cols[3] = Pack(dead ? new Color(134, 188, 170) : new Color(214, 160, 48), 1.2f);
            cols[SecondSlot] = cols[1];
            if (dead) // grave iron: pitted, green where the brass was
            {
                cols[4] = Pack(new Color(104, 102, 96), 1f);
                cols[5] = Pack(new Color(70, 68, 66), 1f);
                cols[6] = Pack(new Color(92, 124, 96), 1f);
            }
            return;
        }
        if (u.Palette != 3) return;
        if (Campaign.OutlawHome(u.Type.Id) is not { } land || !OutlawDye.TryGetValue(land, out var dye))
        {
            if (u.Rag is { } plain) cols[1] = cols[SecondSlot] = Pack(plain, 1.16f);
            return;
        }
        cols[1] = Pack(dye.Cloth, 1.16f);
        cols[2] = Pack(dye.Dark, 1.18f);
        cols[3] = Pack(dye.Trim, 1.24f);
        cols[SecondSlot] = cols[1];
        if (u.Rag is { } rag) cols[1] = cols[SecondSlot] = Pack(rag, 1.16f);
    }

    public static void Fill(int paletteIdx, int visage, int coatIdx, bool camel, Color tint, Span<Vector3> cols, string face = "man", Heraldry? arms = null)
    {
        var side = Style.Sides[Math.Clamp(paletteIdx, 0, Style.Sides.Length - 1)];
        var (sk, hr, _) = visage >= 0 ? Variety.Parts(visage) : (-1, -1, 0);
        Color skin = face switch
        {
            "goblin" => Style.GoblinSkin,
            "troll" => new Color(118, 128, 96),
            "skull" => Style.Bone,
            "ghoul" => new Color(152, 160, 146),
            _ => sk >= 0 ? Variety.Skins[sk] : Style.Skin,
        };
        Color hair = hr >= 0 ? Variety.Hairs[hr] : Style.Hair;
        var coatVec = camel ? Style.CamelCoat : Style.Coats[Math.Abs(coatIdx) % Style.Coats.Length];
        var tv = tint.ToVector3();

        Vector3 Pack(Color c, float boost = 1f) => new(
            MathF.Min(1f, c.R * (boost / 255f)) * tv.X,
            MathF.Min(1f, c.G * (boost / 255f)) * tv.Y,
            MathF.Min(1f, c.B * (boost / 255f)) * tv.Z);

        cols[0] = tv;
        var livery = Livery.Of(arms ?? side);
        cols[1] = Pack(livery.Main, 1.04f);
        cols[2] = Pack(Color.Lerp(livery.Main, Color.Black, 0.45f));
        cols[3] = Pack(livery.Third, 1.12f);
        cols[SecondSlot] = Pack(livery.Second, 1.04f);
        cols[4] = Pack(new Color(196, 204, 218));
        cols[5] = Pack(new Color(110, 116, 128));
        cols[6] = Pack(Style.Brass);
        cols[7] = Pack(new Color(128, 86, 52));
        cols[8] = Pack(new Color(146, 102, 60));
        cols[9] = Pack(skin);
        cols[10] = Pack(hair);
        cols[11] = Vector3.Clamp(coatVec * 1.04f, Vector3.Zero, Vector3.One) * tv;
        cols[12] = Vector3.Clamp(coatVec * 0.38f, Vector3.Zero, Vector3.One) * tv;
        cols[13] = Pack(new Color(60, 46, 38));
    }

    /// Fill material slots 11..13 for a 3D beast (wolf/hound/warg, bear, spider, wyvern).
    public static void FillBeast(Color body, Color accent, Color dark, Color tint, Span<Vector3> cols)
    {
        var tv = tint.ToVector3();
        Vector3 Pack(Color c) => new(c.R / 255f * tv.X, c.G / 255f * tv.Y, c.B / 255f * tv.Z);
        cols[0] = tv;
        cols[3] = Pack(new Color(238, 178, 52));
        cols[4] = Pack(new Color(148, 154, 162));
        cols[6] = Pack(new Color(196, 136, 44));
        cols[9] = Pack(Color.Lerp(body, new Color(232, 220, 198), 0.36f));
        cols[10] = Pack(Color.Lerp(body, dark, 0.48f));
        cols[11] = Pack(body);
        cols[12] = Pack(accent);
        cols[13] = Pack(dark);
    }

}
