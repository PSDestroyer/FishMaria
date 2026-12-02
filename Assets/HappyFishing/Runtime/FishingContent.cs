using System;
using UnityEngine;

namespace HappyFishing
{
    [Serializable]
    public sealed class FishingProfile
    {
        public int coins = 150;
        public int rod;
        public int bait;
        public int selectedWorld;
        public int totalFish;
        public int playSeconds;
        public float music = .5f;
        public float effects = .7f;
        public bool vibration = true;
        public bool hints = true;
        public bool easy;
        public string language = "en";
        public int[] baitStock = new int[24];
        public bool[] ownedRods = new bool[6];
        public FishRecord[] fish = new FishRecord[64];
        public LevelRecord[] levels = new LevelRecord[24];
        public bool[] announced = new bool[4];

        public void Initialize()
        {
            for (int i = 0; i < fish.Length; i++) fish[i] ??= new FishRecord();
            for (int i = 0; i < levels.Length; i++) levels[i] ??= new LevelRecord();
            ownedRods[0] = true;
        }

        public int Discovered(int world)
        {
            int count = 0;
            for (int i = world * 16; i < (world + 1) * 16; i++)
                if (fish[i].discovered) count++;
            return count;
        }

        public bool WorldOpen(int world) => world == 0 || Discovered(world - 1) == 16;
        public bool LevelOpen(int world, int level) => WorldOpen(world) &&
            (level == 0 || levels[world * 6 + level - 1].complete);
    }

    [Serializable]
    public sealed class FishRecord
    {
        public bool discovered;
        public bool showDiscovery;
        public int caught;
        public int stored;
        public float best;
    }

    [Serializable]
    public sealed class LevelRecord
    {
        public bool complete;
        public bool showUnlock;
        public int caught;
        public int newSpecies;
        public float best;
        public int coins;
        public bool masterKept;
    }

    [Flags]
    internal enum LevelObjectives
    {
        None = 0,
        Catch = 1,
        Discovery = 2,
        Weight = 4,
        All = Catch | Discovery | Weight
    }

    internal static class FishingContent
    {
        public static readonly string[] Worlds = { "Lake", "River", "Sea", "Ocean" };
        public static readonly string[] WorldDescriptions =
        {
            "A peaceful lake with familiar fish. Perfect for beginners!",
            "Fast water, stronger fish, and new species to discover.",
            "Cast off the coast and explore reefs, coves and tides.",
            "Head into open water in search of the largest fish."
        };
        public static readonly string[][] Locations =
        {
            new[] { "Sunny Pier", "Quiet Shore", "Lily Haven", "Pine Point", "Bluewater Bay", "Sunset Lake" },
            new[] { "Willow Bend", "Pebble Run", "Old Bridge", "Rapid Reach", "Silver Falls", "Deep Channel" },
            new[] { "Coral Cove", "Harbor Mouth", "Kelp Garden", "Rocky Coast", "Tidal Reef", "Blue Shelf" },
            new[] { "Open Water", "Drift Line", "Seamount", "Twilight Bank", "Deep Blue", "The Abyss" }
        };
        public static readonly string[][] Species =
        {
            new[] { "Roach","Perch","Rudd","Bream","Crucian Carp","Tench","Common Carp","Zander","Northern Pike","Brown Bullhead","Bluegill","Pumpkinseed","Silver Bream","Grass Carp","Lake Trout","Golden Pike" },
            new[] { "River Dace","Chub","Barbel","Grayling","Rainbow Trout","Brook Trout","Ide","Asp","White Sucker","Freshwater Drum","Burbot","Walleye","Channel Catfish","Atlantic Salmon","Sterlet","Sturgeon King" },
            new[] { "Sardine","Anchovy","Mackerel","Gar","Sea Bass","Herring","Red Mullet","Black Bream","Flounder","Gilt-head Bream","Bonito","Pollock","Cod","Snapper","Grouper","Reef Monarch" },
            new[] { "Flying Fish","Mahi-Mahi","Albacore","Skipjack","Wahoo","King Mackerel","Yellowfin","Amberjack","Barracuda","Sailfish","Swordfish","Halibut","Bigeye Tuna","Bluefin Tuna","Black Marlin","Abyssal Marlin" }
        };
        public static readonly string[][] Baits =
        {
            new[] { "Worm","Bread","Corn","Insect Bait","Fish Bait","Catfish Bait" },
            new[] { "River Worm","Insect Bait","Fly Bait","Spinner Bait","Heavy Fish Bait","Giant Catfish Bait" },
            new[] { "Small Shrimp","Fish Pieces","Mackerel Bait","Squid Bait","Deep Sea Bait","Halibut Bait" },
            new[] { "Ocean Squid","Flying Fish Lure","Tuna Lure","Heavy Lure","Swordfish Lure","Marlin Bait" }
        };
        public static readonly string[] Rods =
            { "Starter Rod", "Lake Pro Rod", "River Master Rod", "Sea Explorer Rod", "Ocean Pro Rod", "Legendary Rod" };
        public static readonly int[] Capacity = { 10, 35, 80, 120, 250, 450 };
        public static readonly int[] RodPrices = { 0, 600, 1800, 4200, 5400, 7000 };
        private static readonly int[] LakeFishArt = { 9, 8, 7, 6, 5, 4, 1, 3, 2, 0, 10, 11, 12, 13, 14, 15 };
        private static readonly int[] RodLevels = { 0, 6, 12, 18, 21, 23 };
        private static readonly float[] WeightScale = { 1f, 3.6f, 8.3f, 12.5f };

        public static bool RodAvailable(FishingProfile profile, int rod) =>
            profile.LevelOpen(RodLevels[rod] / 6, RodLevels[rod] % 6);
        public static bool BaitAvailable(FishingProfile profile, int bait) =>
            profile.LevelOpen(bait / 6, bait % 6);
        public static int BaitPrice(int bait) => 20 + (bait / 6) * 30 + (bait % 6) * 5;
        public static int CatchGoal(int level) => 8 + level;
        public static int DiscoveryGoal(int level) => level == 5 ? 1 : 2;
        public static int Reward(int world, int level) => (120 + 100 * level) * (1 << world);
        public static float WeightGoal(int world, int level) => world == 3 && level == 5
            ? 250f : (3.5f + .6f * level) * WeightScale[world];
        public static LevelObjectives CompletedObjectives(LevelRecord record, int world, int level)
        {
            if (record.complete) return LevelObjectives.All;

            LevelObjectives completed = LevelObjectives.None;
            if (record.caught >= CatchGoal(level)) completed |= LevelObjectives.Catch;
            if (record.newSpecies >= DiscoveryGoal(level) && (level != 5 || record.masterKept))
                completed |= LevelObjectives.Discovery;
            if (record.best > WeightGoal(world, level)) completed |= LevelObjectives.Weight;
            return completed;
        }

        public static float MaxWeight(int world, int species)
        {
            if (world == 3 && species == 15) return 450f;
            if (world == 3 && species >= 9) return 190f + (species - 9) * 12f;
            return (4.6f + .32f * species) * WeightScale[world];
        }
        public static float MinWeight(int world, int species) => world == 3 && species == 15 ? 280f : MaxWeight(world, species) * .55f;
        public static int FishValue(int world, int species, float weight) =>
            Mathf.RoundToInt(20 + 6 * weight + species * 2 + world * 4);
        public static int RequiredRod(int world, int level)
        {
            int stage = world * 6 + level;
            for (int rod = RodLevels.Length - 1; rod > 0; rod--)
                if (stage >= RodLevels[rod]) return rod;
            return 0;
        }

        public static bool Compatible(int bait, int world, int species)
        {
            if (bait / 6 != world) return false;
            int kind = bait % 6;
            return species == 15 ? kind == 5 : kind == 0 || species % 3 == kind % 3;
        }

        public static string LakeSpeciesArt(int species) => "fish" + LakeFishArt[species];
    }
}
