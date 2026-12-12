using System.Collections.Generic;
using UnityEngine;
using Unity.AI.Navigation;

// One generated instance lives under _GEN. It owns only the assets it creates.
// All scenery is decorative: gameplay keeps the existing 8 x 8 GridCell board.
public sealed class VoidMapBiomeScenery : MonoBehaviour
{
    [field: SerializeField] public VoidMapBiome Biome { get; private set; }
    [field: SerializeField] public int StructureCount { get; private set; }
    [field: SerializeField] public int VegetationCount { get; private set; }
    [SerializeField, HideInInspector] List<Material> ownedMaterials = new List<Material>();
    [SerializeField, HideInInspector] List<Mesh> ownedMeshes = new List<Mesh>();
    readonly List<Vector4> occupied = new List<Vector4>(); // x, z, radius, unused
    VoidMapGeneratorGPU map;
    System.Random random;
    VoidMapBiomePalette palette;
    Material stone, darkStone, wood, wall, roof, leaf, leafLight, accent;
    Mesh pyramid, gable;

    public void Build(VoidMapGeneratorGPU generator)
    {
        map = generator;
        Biome = map.ActiveBiome;
        palette = VoidMapBiomeCatalog.Get(Biome);
        random = new System.Random(unchecked(map.seed * 397 ^ 0x4B10));
        gameObject.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
        stone = MaterialFor(palette.rock);
        darkStone = MaterialFor(palette.rockDark);
        wood = MaterialFor(palette.wood);
        wall = MaterialFor(palette.wall);
        roof = MaterialFor(palette.roof);
        leaf = MaterialFor(palette.foliage);
        leafLight = MaterialFor(palette.foliageLight);
        accent = MaterialFor(palette.accent, true);
        pyramid = PyramidMesh();
        gable = GableMesh();

        // Generate landmarks first, reserving their complete footprint for later plants.
        int count = Mathf.Clamp(map.biomeStructureCount + Mathf.Clamp(map.phase, 0, 5), 3, 18);
        float rotation = Next() * Mathf.PI * 2f;
        for (int i = 0; i < count; i++)
        {
            int kind = i % 3;
            float radius = kind == 2 ? 3.8f : 3.2f;
            Vector3 position;
            float heightRange;
            if (!TryPosition(radius, 1.8f, rotation + i * Mathf.PI * 2f / count,
                out position, out heightRange)) continue;
            var building = Group(StructureName(kind), transform, position);
            building.localRotation = Quaternion.Euler(0, 90 - Mathf.Atan2(position.z, position.x) * Mathf.Rad2Deg, 0);
            // A foundation spans the sampled slope instead of leaving corners floating.
            float depth = heightRange + .35f;
            Box(building, "Foundation", new Vector3(0, -depth * .5f, 0),
                new Vector3(radius * 1.35f, depth, radius * 1.35f), stone);
            switch (Biome)
            {
                case VoidMapBiome.Desert:
                    if (kind == 0) AdobeHouse(building);
                    else if (kind == 1) Obelisk(building);
                    else SandstoneRuin(building);
                    break;
                case VoidMapBiome.Snow:
                    if (kind == 1) Watchtower(building, true);
                    else Cabin(building, true, kind == 2);
                    break;
                case VoidMapBiome.Volcanic:
                    if (kind == 0) Forge(building);
                    else if (kind == 1) BasaltShrine(building);
                    else BasaltGate(building);
                    break;
                default:
                    if (kind == 1) Watchtower(building, false);
                    else Cabin(building, false, kind == 2);
                    break;
            }
            occupied.Add(new Vector4(position.x, position.z, radius, 0));
            map.lastHousePositions.Add(new Vector3(position.x, 0, position.z));
            StructureCount++;
        }

        int plants = Mathf.Clamp(Mathf.RoundToInt(map.forestCount * palette.vegetationDensity), 0, 180);
        plants = Mathf.RoundToInt(plants * Mathf.Lerp(1f, .55f, Mathf.Clamp01(map.phase / 5f)));
        for (int i = 0; i < plants; i++)
        {
            float h = Mathf.Lerp(3.2f, 5.2f, Next());
            float radius = Biome == VoidMapBiome.Forest ? h * .33f : 1.15f;
            Vector3 position;
            float slope;
            if (!TryPosition(radius, 1.35f, Next() * Mathf.PI * 2, out position, out slope)) continue;
            position.y = map.TerrainHeight(position.x, position.z);
            var plant = Group(PlantName(), transform, position);
            plant.localRotation = Quaternion.Euler(0, Next() * 360, 0);
            switch (Biome)
            {
                case VoidMapBiome.Desert: Cactus(plant, h * .65f); break;
                case VoidMapBiome.Snow: Pine(plant, h); break;
                case VoidMapBiome.Volcanic:
                    if (i % 3 == 0) DeadTree(plant, h * .65f); else BasaltColumns(plant, h * .65f);
                    break;
                default: Broadleaf(plant, h); break;
            }
            occupied.Add(new Vector4(position.x, position.z, radius, 0));
            VegetationCount++;
        }
        for (int i = 0; i < 24; i++)
        {
            Vector3 position;
            float slope;
            if (!TryPosition(.9f, 1f, Next() * Mathf.PI * 2, out position, out slope)) continue;
            position.y = map.TerrainHeight(position.x, position.z);
            var rock = Group(Biome == VoidMapBiome.Snow ? "IceOutcrop" : "RockOutcrop", transform, position);
            Part(rock, PrimitiveType.Sphere, "Rock", new Vector3(0,.3f,0), new Vector3(1.2f,.9f,1.1f), stone);
            if (Biome == VoidMapBiome.Snow)
                Part(rock, PrimitiveType.Sphere, "SnowCap", new Vector3(0,.63f,0), new Vector3(1.1f,.35f,1f), roof);
            occupied.Add(new Vector4(position.x, position.z, .9f, 0));
        }
    }

    // Reserve the circumscribed footprint, not just the building's pivot.
    bool TryPosition(float radius, float maxSlope, float sector, out Vector3 position, out float heightRange)
    {
        position = Vector3.zero; heightRange = 0;
        float inner = (4f * map.chessTile + map.arenaDecorationMargin) * Mathf.Sqrt(2) + radius + .5f;
        float outer = map.islandRadius - radius - 3f;
        if (outer <= inner) return false;
        for (int attempt = 0; attempt < 64; attempt++)
        {
            float angle = sector + (Next() - .5f) * (attempt < 24 ? 1f : Mathf.PI * 2f);
            float distance = Mathf.Sqrt(Mathf.Lerp(inner * inner, outer * outer, Next()));
            var p = new Vector3(Mathf.Cos(angle) * distance, 0, Mathf.Sin(angle) * distance);
            if (map.IsInsideArena(p, radius + .5f)) continue;
            bool blocked = false;
            foreach (var existing in occupied)
            {
                float clearance = radius + existing.z + .45f;
                if (new Vector2(p.x - existing.x, p.z - existing.y).sqrMagnitude < clearance * clearance)
                { blocked = true; break; }
            }
            if (blocked) continue;
            // Check the whole footprint against craters, including small ones between sample points.
            foreach (var bite in map.voidBites)
            {
                float clearance = bite.z + radius + 1.5f;
                if (new Vector2(p.x - bite.x, p.z - bite.y).sqrMagnitude < clearance * clearance)
                { blocked = true; break; }
            }
            if (blocked) continue;
            float low = map.TerrainHeight(p.x, p.z), high = low;
            for (int sample = 0; sample < 8; sample++)
            {
                float a = sample * Mathf.PI / 4;
                float y = map.TerrainHeight(p.x + Mathf.Cos(a) * radius, p.z + Mathf.Sin(a) * radius);
                low = Mathf.Min(low, y); high = Mathf.Max(high, y);
            }
            if (low < -.3f || high - low > maxSlope) continue;
            position = new Vector3(p.x, high + .15f, p.z);
            heightRange = high - low;
            return true;
        }
        return false;
    }

    string StructureName(int kind)
    {
        switch (Biome)
        {
            case VoidMapBiome.Desert: return kind == 0 ? "AdobeHouse" : kind == 1 ? "SunObelisk" : "SandstoneRuin";
            case VoidMapBiome.Snow: return kind == 1 ? "StoneWatchtower" : kind == 2 ? "MountainLodge" : "SnowChalet";
            case VoidMapBiome.Volcanic: return kind == 0 ? "BasaltForge" : kind == 1 ? "EmberShrine" : "BasaltGate";
            default: return kind == 1 ? "WoodWatchtower" : kind == 2 ? "ForesterLodge" : "WoodCabin";
        }
    }

    string PlantName()
    {
        switch (Biome)
        {
            case VoidMapBiome.Desert: return "Cactus";
            case VoidMapBiome.Snow: return "SnowPine";
            case VoidMapBiome.Volcanic: return "BasaltOrDeadwood";
            default: return "ForestTree";
        }
    }

    void Cabin(Transform parent, bool snow, bool large)
    {
        float width = large ? 4.1f : 3.2f, depth = large ? 3.6f : 2.8f;
        Box(parent, "TimberWalls", new Vector3(0,1.05f,0), new Vector3(width,2.1f,depth), wall);
        for (int i = 0; i < 6; i++)
        {
            float y = .2f + i * .34f;
            Box(parent, "FrontLog", new Vector3(0,y,-depth*.5f-.04f), new Vector3(width+.16f,.12f,.15f), wood);
            Box(parent, "BackLog", new Vector3(0,y,depth*.5f+.04f), new Vector3(width+.16f,.12f,.15f), wood);
        }
        Shape(parent, "PitchedRoof", gable, new Vector3(0,2.1f,0),
            new Vector3(width+.65f,snow ? 1.8f : 1.15f,depth+.65f), roof);
        Box(parent, "Door", new Vector3(0,.7f,-depth*.5f-.13f), new Vector3(.65f,1.4f,.12f), wood);
        Box(parent, "Step", new Vector3(0,.12f,-depth*.5f-.4f), new Vector3(1.1f,.24f,.65f), stone);
        for (int side = -1; side <= 1; side += 2)
        {
            Box(parent, "WindowFrame", new Vector3(side*width*.31f,1.2f,-depth*.5f-.13f), new Vector3(.7f,.7f,.13f), wood);
            Box(parent, "WarmWindow", new Vector3(side*width*.31f,1.2f,-depth*.5f-.21f), new Vector3(.47f,.46f,.04f), accent);
        }
        Box(parent, "StoneChimney", new Vector3(width*.26f,2.5f,.5f), new Vector3(.48f,2.3f,.55f), stone);
        if (snow) Box(parent, "ChimneySnow", new Vector3(width*.26f,3.7f,.5f), new Vector3(.65f,.15f,.7f), roof);
    }

    void Watchtower(Transform parent, bool snow)
    {
        if (snow)
            Box(parent, "StoneTower", new Vector3(0,1.75f,0), new Vector3(2f,3.5f,2f), stone);
        else
            for (int x = -1; x <= 1; x += 2) for (int z = -1; z <= 1; z += 2)
                Box(parent, "Support", new Vector3(x*.85f,1.7f,z*.85f), new Vector3(.3f,3.4f,.3f), wood);
        Box(parent, "Platform", new Vector3(0,3.35f,0), new Vector3(2.6f,.25f,2.6f), wood);
        for (int x = -1; x <= 1; x += 2) for (int z = -1; z <= 1; z += 2)
            Box(parent, "RoofPost", new Vector3(x,4f,z), new Vector3(.15f,1.2f,.15f), wood);
        Shape(parent, "TowerRoof", pyramid, new Vector3(0,4.55f,0), new Vector3(3.1f,1.15f,3.1f), roof);
        for (int i = 0; i < 8; i++)
            Box(parent, "LadderRung", new Vector3(0,.25f+i*.4f,-1.15f), new Vector3(.7f,.1f,.12f), wood);
    }

    void AdobeHouse(Transform parent)
    {
        Box(parent, "AdobeWalls", new Vector3(0,1.1f,0), new Vector3(3.4f,2.2f,3f), wall);
        Box(parent, "FlatRoof", new Vector3(0,2.28f,0), new Vector3(3.65f,.2f,3.25f), stone);
        for (int side = -1; side <= 1; side += 2)
            Box(parent, "Parapet", new Vector3(side*1.65f,2.5f,0), new Vector3(.18f,.4f,3.2f), wall);
        Box(parent, "Door", new Vector3(0,.75f,-1.54f), new Vector3(.8f,1.5f,.12f), wood);
        Box(parent, "CanvasAwning", new Vector3(0,1.8f,-2f), new Vector3(2.3f,.12f,1.2f), roof);
        for (int side = -1; side <= 1; side += 2)
            Box(parent, "AwningPost", new Vector3(side, .85f,-2.45f), new Vector3(.12f,1.7f,.12f), wood);
        Part(parent, PrimitiveType.Sphere, "ClayJar", new Vector3(1.2f,.35f,-1.9f), new Vector3(.55f,.7f,.55f), roof);
    }

    void Obelisk(Transform parent)
    {
        Box(parent, "Plinth", new Vector3(0,.2f,0), new Vector3(2.8f,.4f,2.8f), wall);
        Box(parent, "Shaft", new Vector3(0,2f,0), new Vector3(.9f,3.2f,.9f), stone);
        Shape(parent, "Point", pyramid, new Vector3(0,3.6f,0), new Vector3(.9f,.8f,.9f), roof);
        for (int i = 0; i < 3; i++)
            Box(parent, "TurquoiseInlay", new Vector3(0,1f+i*.7f,-.46f), new Vector3(.2f,.3f,.03f), accent);
        for (int side = -1; side <= 1; side += 2)
            Box(parent, "BrokenColumn", new Vector3(side*1.4f,.65f,1.2f), new Vector3(.45f,1.3f,.45f), wall);
    }

    void SandstoneRuin(Transform parent)
    {
        for (int side = -1; side <= 1; side += 2)
        {
            for (int i = 0; i < 4; i++)
                Box(parent, "Masonry", new Vector3(side*1.5f,.3f+i*.58f,0), new Vector3(.78f,.54f,.85f), i % 2 == 0 ? wall : stone);
            Box(parent, "ArchShoulder", new Vector3(side*.96f,2.48f,0), new Vector3(1f,.55f,.85f), wall);
            Part(parent, PrimitiveType.Sphere, "Rubble", new Vector3(side*1.3f,.2f,-1.2f), new Vector3(.8f,.45f,.65f), stone);
        }
        Box(parent, "ArchKeystone", new Vector3(0,2.8f,0), new Vector3(1.1f,.6f,.85f), wall);
        Box(parent, "BrokenWall", new Vector3(1.5f,.5f,1.3f), new Vector3(.7f,1f,2.2f), stone);
    }

    void Forge(Transform parent)
    {
        Box(parent, "Furnace", new Vector3(0,.95f,.55f), new Vector3(2.8f,1.9f,1.8f), darkStone);
        Box(parent, "FireOpening", new Vector3(0,.75f,-.37f), new Vector3(1.1f,.9f,.06f), accent);
        Box(parent, "FurnaceChimney", new Vector3(.7f,2.6f,.7f), new Vector3(.8f,2f,.8f), stone);
        Box(parent, "AnvilStand", new Vector3(-1,.35f,-1.5f), new Vector3(.6f,.7f,.6f), wood);
        Box(parent, "Anvil", new Vector3(-1,.85f,-1.5f), new Vector3(1.1f,.3f,.4f), darkStone);
        Shape(parent, "Slag", pyramid, new Vector3(1.1f,0,-1.2f), new Vector3(.9f,.55f,.8f), stone);
    }

    void BasaltShrine(Transform parent)
    {
        Box(parent, "LowerStep", new Vector3(0,.13f,0), new Vector3(3.6f,.26f,3.6f), darkStone);
        Box(parent, "UpperStep", new Vector3(0,.4f,0), new Vector3(2.6f,.28f,2.6f), stone);
        Shape(parent, "EmberHeart", pyramid, new Vector3(0,.54f,0), new Vector3(.8f,1.5f,.8f), accent);
        for (int x = -1; x <= 1; x += 2) for (int z = -1; z <= 1; z += 2)
            Box(parent, "BasaltPillar", new Vector3(x*1.3f,1.25f,z*1.3f), new Vector3(.5f,2.5f,.5f), darkStone);
        Shape(parent, "Canopy", pyramid, new Vector3(0,2.5f,0), new Vector3(3.5f,1.1f,3.5f), roof);
    }

    void BasaltGate(Transform parent)
    {
        for (int side = -1; side <= 1; side += 2)
        {
            Box(parent, "GatePillar", new Vector3(side*1.65f,1.6f,0), new Vector3(.9f,3.2f,1f), darkStone);
            Box(parent, "EmberSeam", new Vector3(side*1.65f,1.7f,-.52f), new Vector3(.09f,2.2f,.04f), accent);
        }
        Box(parent, "Lintel", new Vector3(0,3.4f,0), new Vector3(4.3f,.5f,1.2f), stone);
        Shape(parent, "BrokenCrest", pyramid, new Vector3(0,3.65f,0), new Vector3(1.2f,.7f,1.2f), darkStone);
    }

    void Broadleaf(Transform parent, float h)
    {
        parent.gameObject.AddComponent<TreeOccluder>();
        Part(parent, PrimitiveType.Cylinder, "Trunk", new Vector3(0,h*.32f,0), new Vector3(.3f,h*.32f,.3f), wood);
        Part(parent, PrimitiveType.Sphere, "Crown", new Vector3(0,h*.72f,0), new Vector3(h*.60f,h*.62f,h*.60f), leaf);
        Part(parent, PrimitiveType.Sphere, "CrownLight", new Vector3(h*.1f,h*.89f,0), new Vector3(h*.37f,h*.35f,h*.42f), leafLight);
    }

    void Pine(Transform parent, float h)
    {
        parent.gameObject.AddComponent<TreeOccluder>();
        Part(parent, PrimitiveType.Cylinder, "Trunk", new Vector3(0,h*.4f,0), new Vector3(.24f,h*.4f,.24f), wood);
        for (int i = 0; i < 3; i++)
        {
            float width = 1.55f - i*.32f, bottom = h*.20f+i*h*.19f;
            Shape(parent, "PineTier", pyramid, new Vector3(0,bottom,0), new Vector3(width,h*.40f,width), leaf);
            Shape(parent, "SnowTier", pyramid, new Vector3(0,bottom+h*.10f,0), new Vector3(width*.80f,h*.32f,width*.80f), leafLight);
        }
    }

    void Cactus(Transform parent, float h)
    {
        Part(parent, PrimitiveType.Cylinder, "Stem", new Vector3(0,h*.5f,0), new Vector3(.38f,h*.5f,.38f), leaf);
        for (int side = -1; side <= 1; side += 2)
        {
            Box(parent, "Arm", new Vector3(side*.3f,h*(side < 0 ? .4f : .6f),0), new Vector3(.6f,.22f,.24f), leaf);
            Part(parent, PrimitiveType.Cylinder, "ArmTip", new Vector3(side*.58f,h*(side < 0 ? .52f : .72f),0), new Vector3(.23f,h*.12f,.23f), leafLight);
        }
    }

    void BasaltColumns(Transform parent, float h)
    {
        for (int i = 0; i < 3; i++)
        {
            float height = h*(.45f+i*.22f);
            Part(parent, PrimitiveType.Cylinder, "BasaltColumn", new Vector3((i-1)*.52f,height*.5f,0), new Vector3(.48f,height*.5f,.48f), darkStone);
            if (i == 1) Box(parent, "EmberVein", new Vector3(0,height*.45f,-.25f), new Vector3(.045f,height*.6f,.025f), accent);
        }
    }

    void DeadTree(Transform parent, float h)
    {
        Box(parent, "CharredTrunk", new Vector3(0,h*.5f,0), new Vector3(.25f,h,.25f), wood);
        for (int side = -1; side <= 1; side += 2)
            Box(parent, "DeadBranch", new Vector3(side*.3f,h*.68f,0), new Vector3(.15f,h*.45f,.15f), wood).localRotation = Quaternion.Euler(0,0,-side*38);
    }

    Transform Group(string label, Transform parent, Vector3 position)
    {
        var go = new GameObject(label);
        go.layer = map.gameObject.layer;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        return go.transform;
    }

    Transform Box(Transform parent, string label, Vector3 position, Vector3 scale, Material material)
        => Part(parent, PrimitiveType.Cube, label, position, scale, material);

    Transform Part(Transform parent, PrimitiveType type, string label, Vector3 position, Vector3 scale, Material material)
    {
        var go = EntropyLowPoly.CreatePrimitive(type);
        go.name = label; go.layer = map.gameObject.layer;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position; go.transform.localScale = scale;
        go.GetComponent<MeshRenderer>().sharedMaterial = material;
        var collider = go.GetComponent<Collider>();
        if (collider) { collider.enabled = false; Release(collider); }
        return go.transform;
    }

    void Shape(Transform parent, string label, Mesh mesh, Vector3 position, Vector3 scale, Material material)
    {
        var part = Group(label, parent, position);
        part.localScale = scale;
        part.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        part.gameObject.AddComponent<MeshRenderer>().sharedMaterial = material;
    }

    Material MaterialFor(Color color, bool emissive = false)
    {
        var material = new Material(Shader.Find("Standard"));
        material.name = "Biome " + Biome;
        material.color = VoidMapBiomeCatalog.Corrupt(color, map.phase);
        material.SetFloat("_Glossiness", .12f); material.enableInstancing = true;
        if (emissive)
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", material.color * .65f);
        }
        ownedMaterials.Add(material);
        return material;
    }

    Mesh PyramidMesh()
    {
        return FlatMesh("Biome pyramid", new[] {
            new Vector3(-.5f,0,-.5f), new Vector3(.5f,0,-.5f), new Vector3(.5f,0,.5f),
            new Vector3(-.5f,0,.5f), Vector3.up },
            new[] {0,4,1, 1,4,2, 2,4,3, 3,4,0, 0,1,2, 0,2,3});
    }

    Mesh GableMesh()
    {
        return FlatMesh("Biome gable", new[] {
            new Vector3(-.5f,0,-.5f), new Vector3(.5f,0,-.5f), new Vector3(0,1,-.5f),
            new Vector3(-.5f,0,.5f), new Vector3(.5f,0,.5f), new Vector3(0,1,.5f) },
            new[] {0,2,1, 3,4,5, 0,3,5, 0,5,2, 1,2,5, 1,5,4, 0,1,4, 0,4,3});
    }

    Mesh FlatMesh(string label, Vector3[] source, int[] indices)
    {
        var vertices = new Vector3[indices.Length];
        var triangles = new int[indices.Length];
        for (int i = 0; i < indices.Length; i++) { vertices[i] = source[indices[i]]; triangles[i] = i; }
        var mesh = new Mesh { name = label, vertices = vertices, triangles = triangles };
        mesh.RecalculateNormals(); mesh.RecalculateBounds(); ownedMeshes.Add(mesh);
        return mesh;
    }

    float Next() => (float)random.NextDouble();

    static void Release(Object item)
    {
        if (!item) return;
        if (Application.isPlaying) Destroy(item); else DestroyImmediate(item);
    }

    void OnDestroy()
    {
        foreach (var material in ownedMaterials) Release(material);
        foreach (var mesh in ownedMeshes) Release(mesh);
    }
}
