using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Genies.Sdk;
using UnityEngine;

namespace DressingRoom
{
    /// <summary>
    /// Defines male avatar base identity, curated wearable outfits, and body size presets
    /// for the Virtual Fit Dressing Room.
    /// </summary>
    public static class DressingRoomOutfitCatalog
    {
        public readonly struct AssetEntry
        {
            public readonly string AssetId;
            public readonly string Version;

            public AssetEntry(string assetId, string version)
            {
                AssetId = assetId;
                Version = version;
            }
        }

        public readonly struct OutfitColorScheme
        {
            public readonly bool OverrideColors;
            public readonly Color TopColor;
            public readonly Color BottomColor;
            public readonly Color ShoeColor;
            public readonly float ShoeSmoothness;

            public OutfitColorScheme(Color topColor, Color bottomColor, Color shoeColor, float shoeSmoothness = 0.28f)
            {
                OverrideColors = true;
                TopColor = topColor;
                BottomColor = bottomColor;
                ShoeColor = shoeColor;
                ShoeSmoothness = shoeSmoothness;
            }
        }

        public readonly struct OutfitPreset
        {
            public readonly string DisplayName;
            public readonly OutfitColorScheme ColorScheme;
            public readonly AssetEntry[] Wearables;

            public OutfitPreset(string displayName, params AssetEntry[] wearables)
            {
                DisplayName = displayName;
                ColorScheme = default;
                Wearables = wearables;
            }

            public OutfitPreset(string displayName, OutfitColorScheme colorScheme, params AssetEntry[] wearables)
            {
                DisplayName = displayName;
                ColorScheme = colorScheme;
                Wearables = wearables;
            }
        }

        public readonly struct SizePreset
        {
            public readonly string Label;
            public readonly float UniformScale;
            public readonly IReadOnlyDictionary<string, float> BodyAttributes;

            public SizePreset(string label, float uniformScale, IReadOnlyDictionary<string, float> bodyAttributes)
            {
                Label = label;
                UniformScale = uniformScale;
                BodyAttributes = bodyAttributes;
            }
        }

        /// <summary>
        /// Core male avatar parts (male body shape, head features, eyes, eyebrows, hair, facial hair).
        /// </summary>
        public static readonly AssetEntry[] MaleBaseAssets =
        {
            new("AvatarBase/recmDqoKYpEG1TQV", "1.0.0"), // Unified skeleton / race container
            new("AvatarBase/recmdZ4c4ENEO817", "1.0.0"), // Male body shape
            new("AvatarBase/rec8rmVwUelN6ikDw", "1.0.0"), // Nose
            new("AvatarBase/rec7TIb2dkM125D6k", "1.0.0"), // Male jaw
            new("AvatarBase/recBiIYOL9QuLNMqq", "1.0.0"), // Male eyes
            new("AvatarEyes/recme09FGV50gdvv", "1"),     // Iris color
            new("Flair/recnT8NqYQEpDvtdI", "9"),         // Eyebrows
            new("Flair/rec77MkRoHD28riKs", "2"),         // Eyelashes
            new("WardrobeGear/recTNxVJz1lKOw1qV", "10"), // Short dark male hair
            new("WardrobeGear/rec8qpkbTPHRtSXlC", "7"),  // Light facial stubble
        };

        /// <summary>
        /// Default skin, hair, and eyebrow colors for the male avatar.
        /// </summary>
        public static readonly GenieColorEntry[] MaleColors =
        {
            new(GenieColor.Skin, new Color(0.7411765f, 0.61960787f, 0.49019608f, 1f)),
            new(GenieColor.HairBase, new Color(0.047058824f, 0.047058824f, 0.047058824f, 1f)),
            new(GenieColor.HairR, new Color(0.0627451f, 0.05882353f, 0.0627451f, 1f)),
            new(GenieColor.HairG, new Color(0.07450981f, 0.07450981f, 0.078431375f, 1f)),
            new(GenieColor.HairB, new Color(0f, 0f, 0f, 1f)),
            new(GenieColor.EyebrowsBase, new Color(0.36862746f, 0.2627451f, 0f, 1f)),
            new(GenieColor.EyebrowsR, new Color(0.36862746f, 0.2627451f, 0f, 1f)),
            new(GenieColor.EyebrowsG, new Color(0.36862746f, 0.2627451f, 0f, 1f)),
            new(GenieColor.EyebrowsB, new Color(0.36862746f, 0.2627451f, 0f, 1f)),
        };

        /// <summary>
        /// Male outfits selectable from the side panel.
        /// </summary>
        public static readonly OutfitPreset[] Outfits =
        {
            new OutfitPreset(
                "Urban Jacket",
                new AssetEntry("WardrobeGear/976d13497f65ae04", "0"), // Crisp white jacket
                new AssetEntry("WardrobeGear/ba7383afc44bfe0d", "0"), // Crisp white cuffed pants
                new AssetEntry("WardrobeGear/9677fa88aa645dfc", "0")  // Crisp white high-tops
            ),
            new OutfitPreset(
                "Smart Formal",
                new OutfitColorScheme(
                    topColor: new Color(0.14f, 0.25f, 0.47f, 1f),    // Royal Navy Blue shirt
                    bottomColor: new Color(0.20f, 0.22f, 0.26f, 1f), // Charcoal Slate trousers
                    shoeColor: new Color(0.45f, 0.23f, 0.11f, 1f),   // Cognac Brown leather boots
                    shoeSmoothness: 0.40f
                ),
                new AssetEntry("WardrobeGear/b7a46051fd012ecf", "0"), // Button-down shirt
                new AssetEntry("WardrobeGear/0afd6330787bf2a2", "0"), // Dress pants
                new AssetEntry("WardrobeGear/9d4d773c4e5c16ea", "0")  // Suede boots
            ),
            new OutfitPreset(
                "Casual Hoodie",
                new OutfitColorScheme(
                    topColor: new Color(0.55f, 0.14f, 0.19f, 1f),    // Deep Burgundy hoodie
                    bottomColor: new Color(0.17f, 0.24f, 0.38f, 1f), // Deep Indigo denim jeans
                    shoeColor: new Color(0.17f, 0.18f, 0.21f, 1f),   // Graphite Black sneakers
                    shoeSmoothness: 0.22f
                ),
                new AssetEntry("WardrobeGear/9347d7d122a19568", "0"), // Pullover hoodie
                new AssetEntry("WardrobeGear/d506d6266ee70d95", "0"), // Denim jeans
                new AssetEntry("WardrobeGear/330cc0fb7c7c5752", "0")  // Canvas sneakers
            ),
            new OutfitPreset(
                "Summer Polo",
                new OutfitColorScheme(
                    topColor: new Color(0.12f, 0.42f, 0.33f, 1f),    // Forest Emerald polo
                    bottomColor: new Color(0.68f, 0.59f, 0.45f, 1f), // Warm Sand khaki shorts
                    shoeColor: new Color(0.48f, 0.31f, 0.19f, 1f),   // Saddle Tan suede sneakers
                    shoeSmoothness: 0.26f
                ),
                new AssetEntry("WardrobeGear/60c32e9dd0b61b93", "0"), // Buttoned polo
                new AssetEntry("WardrobeGear/14e98fd6ddf3e80b", "0"), // Khaki shorts
                new AssetEntry("WardrobeGear/c3a89bc45f9a9ad9", "0")  // Summer sneakers
            ),
        };

        /// <summary>
        /// Clothing/body size progression (S -> M -> L -> XL).
        /// </summary>
        public static readonly SizePreset[] Sizes =
        {
            new SizePreset("S", 0.94f, new Dictionary<string, float>
            {
                { "WeightArms", 0.0f },
                { "WeightHeadNeck", 0.0f },
                { "WeightLegs", 0.0f },
                { "WeightLowerTorso", 0.0f },
                { "WeightUpperTorso", 0.0f },
                { "Belly", 0.0f },
                { "Waist", 0.0f },
                { "ShoulderSize", 0.0f },
                { "HipSize", 0.0f },
            }),
            new SizePreset("M", 1.02f, new Dictionary<string, float>
            {
                { "WeightArms", 0.40266746f },
                { "WeightHeadNeck", 0.4905737f },
                { "WeightLegs", 0.29774708f },
                { "WeightLowerTorso", 0.099249005f },
                { "WeightUpperTorso", 0.11059177f },
                { "Belly", 0.50f },
                { "Waist", 0.25521177f },
                { "ShoulderSize", 0.39042902f },
                { "HipSize", 0.048206627f },
            }),
            new SizePreset("L", 1.10f, new Dictionary<string, float>
            {
                { "WeightArms", 0.8053349f },
                { "WeightHeadNeck", 0.9811474f },
                { "WeightLegs", 0.59549415f },
                { "WeightLowerTorso", 0.19849801f },
                { "WeightUpperTorso", 0.22118354f },
                { "Belly", 1.0f },
                { "Waist", 0.51042354f },
                { "ShoulderSize", 0.78085804f },
                { "HipSize", 0.096413255f },
            }),
            new SizePreset("XL", 1.18f, new Dictionary<string, float>
            {
                { "WeightArms", 1.0f },
                { "WeightHeadNeck", 1.0f },
                { "WeightLegs", 0.85f },
                { "WeightLowerTorso", 0.42f },
                { "WeightUpperTorso", 0.46f },
                { "Belly", 1.0f },
                { "Waist", 0.85f },
                { "ShoulderSize", 1.0f },
                { "HipSize", 0.30f },
            }),
        };

        /// <summary>
        /// Builds the combined list of asset requests (male base + selected outfit) with explicit version and LOD parameters.
        /// </summary>
        public static List<(string assetId, Dictionary<string, string> parameters)> BuildLoadoutRequests(
            int outfitIndex,
            string lod = "2")
        {
            int safeIndex = ((outfitIndex % Outfits.Length) + Outfits.Length) % Outfits.Length;
            var outfit = Outfits[safeIndex];
            var requests = new List<(string, Dictionary<string, string>)>(MaleBaseAssets.Length + outfit.Wearables.Length);

            AppendEntries(requests, MaleBaseAssets, lod);
            AppendEntries(requests, outfit.Wearables, lod);
            return requests;
        }

        /// <summary>
        /// Builds a Genies NAF AvatarDefinition JSON string (JsonVersion 2-0-0) for the selected male outfit and size.
        /// Using SetDefinitionAsync after PrecacheAvatarAssetsByDefinitionAsync lets the SDK resolve live CDN versions automatically.
        /// </summary>
        public static string BuildDefinitionJson(int outfitIndex, int sizeIndex)
        {
            int safeOutfit = ((outfitIndex % Outfits.Length) + Outfits.Length) % Outfits.Length;
            int safeSize = ((sizeIndex % Sizes.Length) + Sizes.Length) % Sizes.Length;
            var outfit = Outfits[safeOutfit];
            var size = Sizes[safeSize];

            var sb = new StringBuilder(1024);
            sb.Append("{\"JsonVersion\":\"2-0-0\",\"equippedAssetIds\":[");

            bool firstAsset = true;
            foreach (var entry in MaleBaseAssets)
            {
                if (!firstAsset) sb.Append(',');
                firstAsset = false;
                AppendJsonString(sb, entry.AssetId);
            }

            foreach (var entry in outfit.Wearables)
            {
                if (!firstAsset) sb.Append(',');
                firstAsset = false;
                AppendJsonString(sb, entry.AssetId);
            }

            sb.Append("],\"colors\":{");
            bool firstColor = true;
            foreach (var entry in MaleColors)
            {
                if (!entry.Value.HasValue)
                {
                    continue;
                }

                if (!firstColor) sb.Append(',');
                firstColor = false;
                Color c = entry.Value.Value;
                AppendJsonString(sb, entry.ColorId);
                sb.Append(":{\"r\":").Append(c.r.ToString(CultureInfo.InvariantCulture))
                  .Append(",\"g\":").Append(c.g.ToString(CultureInfo.InvariantCulture))
                  .Append(",\"b\":").Append(c.b.ToString(CultureInfo.InvariantCulture))
                  .Append(",\"a\":").Append(c.a.ToString(CultureInfo.InvariantCulture))
                  .Append('}');
            }

            sb.Append("},\"bodyAttributes\":{");
            bool firstAttr = true;
            foreach (var kvp in size.BodyAttributes)
            {
                if (!firstAttr) sb.Append(',');
                firstAttr = false;
                AppendJsonString(sb, kvp.Key);
                sb.Append(':').Append(kvp.Value.ToString(CultureInfo.InvariantCulture));
            }

            sb.Append("},\"equippedTattooIds\":{}}");
            return sb.ToString();
        }

        private static void AppendJsonString(StringBuilder sb, string value)
        {
            sb.Append('"').Append(value.Replace("\\", "\\\\").Replace("\"", "\\\"")).Append('"');
        }

        private static void AppendEntries(
            List<(string assetId, Dictionary<string, string> parameters)> target,
            AssetEntry[] entries,
            string lod)
        {
            foreach (var entry in entries)
            {
                target.Add((
                    entry.AssetId,
                    new Dictionary<string, string>
                    {
                        { "v", entry.Version },
                        { "lod", lod }
                    }
                ));
            }
        }
    }
}
