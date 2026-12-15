using UnityEngine;

namespace IslandSurvival.Player
{
    // Shared terrain classification keeps visual layers and resource placement aligned.
    public static class IslandBiomeDistribution
    {
        public struct Weights
        {
            public float forest, beach, mountain, dry, marsh;
        }

        public static Weights Calculate(float height, float slope, float sea, float moisture)
        {
            float beach = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(sea + 2f, sea + 10f, height));
            float mountain = Mathf.Max(
                Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(sea + 48f, sea + 105f, height)),
                Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(22f, 42f, slope)));
            mountain *= 1f - beach;
            float inland = Mathf.Clamp01(1f - beach - mountain);
            float marsh = inland * (1f - Mathf.SmoothStep(.22f, .52f, moisture)) *
                (1f - Mathf.SmoothStep(sea + 16f, sea + 32f, height));
            float dry = inland * Mathf.SmoothStep(.58f, .82f, moisture) *
                (1f - Mathf.SmoothStep(sea + 58f, sea + 92f, height));
            float forest = Mathf.Max(0f, inland - marsh - dry);
            float total = beach + mountain + marsh + dry + forest;
            if (total <= .0001f) return new Weights { forest = 1f };
            return new Weights
            {
                forest = forest / total, beach = beach / total, mountain = mountain / total,
                dry = dry / total, marsh = marsh / total
            };
        }

        public static float Moisture(float u, float v)
        {
            // This coordinate noise is shared with the editor terrain painter.
            return Mathf.PerlinNoise(u * 7.3f, v * 7.3f);
        }

        // Permanent high-altitude cover for the generated island. Seasonal weather
        // remains a separate runtime effect and does not repaint terrain data.
        public static float SnowCover(float height, float slope, float sea)
        {
            if (float.IsNaN(height) || float.IsInfinity(height) ||
                float.IsNaN(slope) || float.IsInfinity(slope) ||
                float.IsNaN(sea) || float.IsInfinity(sea))
                return 0f;

            float elevation = Mathf.SmoothStep(0f, 1f,
                Mathf.InverseLerp(sea + 100f, sea + 150f, height));
            float exposedRock = Mathf.Lerp(1f, .55f,
                Mathf.SmoothStep(38f, 60f, Mathf.Max(0f, slope)));
            return Mathf.Clamp01(elevation * exposedRock);
        }

        public static float ResourceSuitability(ResourceKind kind, Weights biome)
        {
            switch (kind)
            {
                case ResourceKind.Wood: return Mathf.Clamp01(biome.forest + biome.dry * .15f);
                case ResourceKind.Stone: return Mathf.Clamp01(biome.mountain + biome.dry * .2f + biome.marsh * .1f);
                case ResourceKind.IronOre: return biome.mountain;
                case ResourceKind.Berries: return Mathf.Clamp01(biome.forest + biome.dry * .35f);
                case ResourceKind.DrinkingWater: return Mathf.Clamp01(biome.marsh + biome.forest * .2f);
                default: return 1f;
            }
        }
    }
}
