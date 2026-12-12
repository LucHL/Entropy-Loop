using UnityEngine;

public enum VoidMapBiome
{
    Automatic = 0,
    Forest = 1,
    Desert = 2,
    Snow = 3,
    Volcanic = 4
}

// Shared by the ground, scenery and weather. Phase corruption is applied afterwards.
public sealed class VoidMapBiomePalette
{
    public readonly Color ground, groundLight, soil, rock, rockDark, shore;
    public readonly Color wood, foliage, foliageLight, wall, roof, accent, fog;
    public readonly float vegetationDensity;

    public VoidMapBiomePalette(Color ground, Color groundLight, Color soil,
        Color rock, Color rockDark, Color shore, Color wood, Color foliage,
        Color foliageLight, Color wall, Color roof, Color accent, Color fog, float density)
    {
        this.ground = ground; this.groundLight = groundLight; this.soil = soil;
        this.rock = rock; this.rockDark = rockDark; this.shore = shore;
        this.wood = wood; this.foliage = foliage; this.foliageLight = foliageLight;
        this.wall = wall; this.roof = roof; this.accent = accent; this.fog = fog;
        vegetationDensity = density;
    }
}

public static class VoidMapBiomeCatalog
{
    static Color C(float r, float g, float b) => new Color(r, g, b);

    static readonly VoidMapBiomePalette Forest = new VoidMapBiomePalette(
        C(.20f,.34f,.23f), C(.33f,.46f,.28f), C(.34f,.27f,.19f),
        C(.43f,.46f,.39f), C(.23f,.27f,.24f), C(.59f,.53f,.36f),
        C(.32f,.20f,.12f), C(.16f,.35f,.20f), C(.36f,.51f,.24f),
        C(.51f,.34f,.20f), C(.24f,.18f,.12f), C(.98f,.69f,.27f), C(.49f,.59f,.52f), .65f);
    static readonly VoidMapBiomePalette Desert = new VoidMapBiomePalette(
        C(.74f,.53f,.28f), C(.87f,.68f,.39f), C(.66f,.44f,.24f),
        C(.64f,.42f,.27f), C(.39f,.26f,.19f), C(.90f,.73f,.45f),
        C(.39f,.26f,.14f), C(.22f,.40f,.25f), C(.38f,.51f,.29f),
        C(.79f,.59f,.37f), C(.60f,.34f,.22f), C(.19f,.65f,.67f), C(.76f,.63f,.44f), .24f);
    static readonly VoidMapBiomePalette Snow = new VoidMapBiomePalette(
        C(.78f,.87f,.91f), C(.94f,.97f,.98f), C(.54f,.65f,.70f),
        C(.43f,.52f,.59f), C(.25f,.33f,.40f), C(.69f,.82f,.89f),
        C(.31f,.23f,.19f), C(.13f,.29f,.29f), C(.88f,.95f,.97f),
        C(.43f,.30f,.23f), C(.91f,.96f,.99f), C(.99f,.65f,.24f), C(.63f,.75f,.85f), .48f);
    static readonly VoidMapBiomePalette Volcanic = new VoidMapBiomePalette(
        C(.22f,.19f,.20f), C(.33f,.28f,.27f), C(.29f,.22f,.20f),
        C(.27f,.25f,.28f), C(.12f,.11f,.15f), C(.38f,.31f,.28f),
        C(.17f,.12f,.11f), C(.25f,.17f,.14f), C(.40f,.23f,.17f),
        C(.24f,.22f,.26f), C(.14f,.13f,.17f), C(1f,.30f,.055f), C(.36f,.26f,.25f), .20f);

    public static VoidMapBiome Resolve(VoidMapBiome selection, int seed)
    {
        if (selection >= VoidMapBiome.Forest && selection <= VoidMapBiome.Volcanic)
            return selection;
        // Unsigned modulo accepts int.MinValue too. Consecutive level seeds rotate biomes.
        return (VoidMapBiome)(1 + unchecked((uint)seed) % 4u);
    }

    public static VoidMapBiomePalette Get(VoidMapBiome biome)
    {
        switch (biome)
        {
            case VoidMapBiome.Desert: return Desert;
            case VoidMapBiome.Snow: return Snow;
            case VoidMapBiome.Volcanic: return Volcanic;
            default: return Forest;
        }
    }

    public static Color Corrupt(Color color, int phase)
    {
        float amount = Mathf.Pow(Mathf.Clamp01((phase - 1) / 4f), 1.7f) * .65f;
        return Color.Lerp(color, new Color(.12f,.07f,.17f), amount);
    }
}
