#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class VoidMapBiomeChecks
{
    [MenuItem("Entropy Loop/Check generated biome")]
    static void Check()
    {
        var map = Selection.activeGameObject ? Selection.activeGameObject.GetComponent<VoidMapGeneratorGPU>() : null;
        if (!map) map = UnityEngine.Object.FindFirstObjectByType<VoidMapGeneratorGPU>();
        if (!map) { Debug.LogWarning("Select the map generator first."); return; }
        if (map.IsGenerating) { Debug.LogWarning("Wait for generation to finish.", map); return; }
        int failures = 0;
        Action<bool, string> require = (condition, message) => {
            if (!condition) { Debug.LogError("Biome check: " + message, map); failures++; }
        };

        int[] seeds = { int.MinValue, -12345, -1, 0, 1, 2, 3, 12345, int.MaxValue };
        foreach (int seed in seeds)
        {
            var result = VoidMapBiomeCatalog.Resolve(VoidMapBiome.Automatic, seed);
            require(result >= VoidMapBiome.Forest && result <= VoidMapBiome.Volcanic, "Invalid automatic biome.");
            foreach (VoidMapBiome manual in new[] { VoidMapBiome.Forest, VoidMapBiome.Desert, VoidMapBiome.Snow, VoidMapBiome.Volcanic })
                require(VoidMapBiomeCatalog.Resolve(manual, seed) == manual, "Manual biome ignored.");
        }
        var roots = new List<Transform>();
        foreach (Transform child in map.transform)
            if (child.name == "_GEN" && child.gameObject.activeSelf) roots.Add(child);
        require(roots.Count == 1, "Expected one active _GEN root.");
        if (roots.Count != 1) return;
        var root = roots[0];
        require(root.position.sqrMagnitude < .0001f, "Generated root moved away from world origin.");
        var tiles = root.GetComponentsInChildren<GridCell>();
        require(tiles.Length == 64, "Expected 64 gameplay tiles.");
        var tileNames = new HashSet<string>();
        float start = -3.5f * map.chessTile;
        foreach (var tile in tiles)
        {
            require(tileNames.Add(tile.name), "Duplicate tile " + tile.name);
            string[] name = tile.name.Split('_');
            int x, z;
            bool valid = name.Length == 3 && int.TryParse(name[1], out x) && int.TryParse(name[2], out z);
            require(valid, "Invalid tile name " + tile.name);
            if (!valid) continue;
            x = int.Parse(name[1]); z = int.Parse(name[2]);
            require(x >= 0 && x < 8 && z >= 0 && z < 8, "Tile outside the grid.");
            var expected = new Vector3(start+x*map.chessTile, map.TerrainHeight(0,0)+map.arenaRaise+.07f, start+z*map.chessTile);
            require((tile.transform.position-expected).sqrMagnitude < .0001f, "Tile moved off its grid position.");
            var collider = tile.GetComponent<Collider>();
            require(collider && collider.enabled, "Tile collider missing.");
        }
        if (!map.generateBiomes) { Debug.LogWarning("Enable Generate Biomes to check themed scenery.", map); return; }
        var biomes = root.GetComponentsInChildren<VoidMapBiomeScenery>();
        require(biomes.Length == 1, "Expected one biome scenery group.");
        if (biomes.Length != 1) return;
        var scenery = biomes[0];
        require(scenery.Biome == map.ActiveBiome, "Selection changed: generate the map again.");
        require(scenery.StructureCount > 0, "No structure fits. Check island size and terrain slopes.");
        foreach (var collider in scenery.GetComponentsInChildren<Collider>(true))
            require(!collider.enabled, "Decorative collider is still active.");
        float half = 4f * map.chessTile + map.arenaDecorationMargin;
        foreach (var renderer in scenery.GetComponentsInChildren<MeshRenderer>(true))
        {
            var b = renderer.bounds;
            require(b.min.x > half || b.max.x < -half || b.min.z > half || b.max.z < -half,
                "Scenery overlaps the reserved arena: " + renderer.name);
            foreach (var material in renderer.sharedMaterials)
                require(material && material.shader && material.shader.isSupported, "Missing or unsupported biome material.");
        }
        foreach (string legacy in new[] { "Village", "Forest", "Lake", "Castle", "Roads" })
            require(root.Find(legacy) == null, "Legacy scenery mixed with biome: " + legacy);
        require(root.Find("Entropy structures") == null || root.Find("Entropy structures").childCount == 0,
            "Generic landmarks mixed with themed buildings.");
        if (failures == 0)
            Debug.Log("Biome checks passed: " + scenery.Biome + ", " + scenery.StructureCount +
                " structures, " + scenery.VegetationCount + " plants, 64 tiles. Check the visuals and gameplay in Play mode too.", map);
    }
}
#endif
