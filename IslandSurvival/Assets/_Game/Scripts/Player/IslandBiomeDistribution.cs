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

        // R21 (diversity half, no scene): the classifier must always return
        // normalized, non-negative weights and must be able to make every biome
        // the dominant one across realistic height/slope/moisture inputs. This
        // proves the biome set is diverse in its own right; the seed-driven
        // island half lives in WorldSetupEditor.CheckIslandBiomeDiversity.
        public static void CheckBiomeDiversity()
        {
            float[] moistures = { .05f, .2f, .4f, .5f, .6f, .8f, .95f };
            bool[] dominant = new bool[5];
            for (int h = 0; h <= 34; h++)
            for (int s = 0; s <= 13; s++)
            {
                float height = 22f + h * 5f; // sea + 0..170 world units
                float slope = s * 5f;         // 0..65 degrees
                foreach (float moisture in moistures)
                {
                    Weights w = Calculate(height, slope, 22f, moisture);
                    float sum = w.forest + w.beach + w.mountain + w.dry + w.marsh;
                    if (float.IsNaN(sum) || float.IsInfinity(sum) || Mathf.Abs(sum - 1f) > .0001f ||
                        w.forest < 0f || w.beach < 0f || w.mountain < 0f || w.dry < 0f || w.marsh < 0f)
                        throw new System.InvalidOperationException("Классификатор биомов даёт некорректные веса");
                    MarkDominant(w, dominant);
                }
            }
            for (int i = 0; i < dominant.Length; i++)
                if (!dominant[i])
                    throw new System.InvalidOperationException("Классификатор биомов не даёт доминирующий биом: " + BiomeName(i));
        }

        private static void MarkDominant(Weights w, bool[] dominant)
        {
            float max = w.forest;
            if (w.beach > max) max = w.beach;
            if (w.mountain > max) max = w.mountain;
            if (w.dry > max) max = w.dry;
            if (w.marsh > max) max = w.marsh;
            if (w.forest >= max) dominant[0] = true;
            if (w.beach >= max) dominant[1] = true;
            if (w.mountain >= max) dominant[2] = true;
            if (w.dry >= max) dominant[3] = true;
            if (w.marsh >= max) dominant[4] = true;
        }

        private static string BiomeName(int index)
        {
            switch (index)
            {
                case 0: return "лес";
                case 1: return "берег";
                case 2: return "горы";
                case 3: return "сухая равнина";
                default: return "болото";
            }
        }
    }
}
