namespace TypeCastRPG
{
    // Different enemy archetypes with varying stats and rewards.
    public enum EnemyType { Normal, Fast, Tank, Flying, Elite }

    public class Enemy
    {
        // The word the player must type to defeat this enemy.
        public string Word = "";

        // Position in world coordinates (pixels).
        public float X;
        public float Y;

        // Movement speed (pixels per tick scaled by timer delta).
        public float Speed;

        // Logical type which influences HP, speed, color and rewards.
        public EnemyType Type = EnemyType.Normal;

        // Health properties. MaxHP is set when the enemy is spawned.
        public int HP = 1;
        public int MaxHP = 1;

        // Whether this enemy is a boss (special handling elsewhere).
        public bool IsBoss;

        // Visual appearance and size.
        public Color BodyColor = Color.IndianRed;
        public float Size = 40f;

        // For simple death flash effects: >0 while playing a flash.
        public float FlashTimer;

        // XP / score reward given when this enemy is defeated.
        public int XPReward = 5;

        // When locked, this is the current target of typed input.
        public bool IsLocked = false;
    }

    public class Arena
    {
        public string Name = "";
        public Color SkyTop;
        public Color SkyBottom;
        public Color Ground;

        public static readonly Arena[] All =
        {
            new Arena { Name = "Whispering Forest", SkyTop = Color.FromArgb(30, 60, 40), SkyBottom = Color.FromArgb(60, 110, 70), Ground = Color.FromArgb(35, 70, 40) },
            new Arena { Name = "Shadow Cave",        SkyTop = Color.FromArgb(20, 20, 35), SkyBottom = Color.FromArgb(55, 45, 80),  Ground = Color.FromArgb(30, 25, 45) },
            new Arena { Name = "Frost Peak",         SkyTop = Color.FromArgb(35, 55, 80), SkyBottom = Color.FromArgb(140, 180, 210), Ground = Color.FromArgb(200, 220, 235) },
            new Arena { Name = "Volcanic Ruins",     SkyTop = Color.FromArgb(40, 15, 10), SkyBottom = Color.FromArgb(120, 40, 20), Ground = Color.FromArgb(50, 20, 15) }
        };
    }

    public static class WordBank
    {
        public static readonly string[] Tier1 =
        {
            "cat", "run", "sun", "fire", "leaf", "rock", "wind", "star", "bolt", "glow"
        };

        public static readonly string[] Tier2 =
        {
            "shadow", "dragon", "thunder", "crystal", "phantom", "ember", "spirit", "hollow", "frost", "spark"
        };

        public static readonly string[] Tier3 =
        {
            "incantation", "obliterate", "whirlwind", "cataclysm", "nightmare", "banishment", "conjuring", "eradicate"
        };

        public static readonly string[] Tier4 =
        {
            "abracadabra", "necromancer", "annihilation", "supernatural", "thaumaturgy", "unstoppable", "malevolent"
        };

        public static string[] TierFor(int level)
        {
            int tier = Math.Min(level / 3 + 1, 4);
            return tier switch
            {
                1 => Tier1,
                2 => Tier2,
                3 => Tier3,
                _ => Tier4
            };
        }

        public static readonly string[] BossSentences =
        {
            "the ancient flame awakens now",
            "shadows rise beneath the frozen moon",
            "only true magic can break this curse",
            "speak the final words to seal your fate",
            "darkness bends to those who do not fear it",
            "the last ember burns brighter than the sun"
        };
    }
}
