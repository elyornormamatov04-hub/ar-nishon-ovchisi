using System;
using UnityEngine;

namespace ARTargetHunter
{
    /// <summary>
    /// Data for one level. All distances are in "arena units": the arena radius is 1,
    /// and the whole arena is scaled to the real world by <see cref="GameSettings.ArenaScale"/>.
    /// UI texts are Uzbek (Latin) written with the ASCII apostrophe so every Android font can show them.
    /// </summary>
    [Serializable]
    public class LevelDefinition
    {
        public int number;
        public string title;
        public string tagline;
        public Color accent;

        public float timeLimit;
        public int lives = 3;

        // Targets
        public int staticTargets;
        public int movingTargets;
        public float targetMoveSpeed;      // oscillations per second
        public float targetMoveAmplitude;  // arena units

        // 3D characters (creatures)
        public int walkingCharacters;      // walk around the arena
        public int armoredCharacters;      // of the walkers: wear a helmet, need 2 hits
        public float characterSpeed;       // arena units per second
        public int castles;                // Angry Birds-style towers, each with one creature on top

        // Flying enemies
        public int dronesToDestroy;
        public int maxDronesAlive;
        public float droneSpeed;           // arena units per second
        public float droneSpawnInterval;   // seconds

        // Hazards, pickups, obstacles
        public int bombs;
        public int coins;
        public int hearts;
        public int crates;
        public int walls;
        public bool rotatingBarrier;
        public float barrierSpeed;         // degrees per second

        public int TargetsToDestroy => staticTargets + movingTargets;
        public int CharactersToDefeat => walkingCharacters + castles;

        public string ObjectiveText
        {
            get
            {
                string s = $"{TargetsToDestroy} ta nishon va {CharactersToDefeat} ta jonzotni";
                if (dronesToDestroy > 0) s = $"{TargetsToDestroy} ta nishon, {CharactersToDefeat} ta jonzot va {dronesToDestroy} ta dronni";
                return s + $" {Mathf.RoundToInt(timeLimit)} soniyada yo'q qiling.";
            }
        }

        public string RulesText
        {
            get
            {
                var s = "- Ekranga teging: energiya shari otiladi.\n";
                s += "- Yashil jonzotlar yuradi: ularni quvib uring.\n";
                if (armoredCharacters > 0) s += "- Dubulg'ali jonzotga 2 marta tegish kerak.\n";
                if (castles > 0) s += "- Qal'ani buzing: tepadagi jonzot yiqilsa ham hisoblanadi.\n";
                if (bombs > 0) s += "- Qora bombaga TEGMANG: -1 hayot.\n";
                if (dronesToDestroy > 0) s += "- Dronlar ko'k kristallga yetsa: -1 hayot.\n";
                if (coins > 0) s += "- Oltin tanga: +50 ball va +3 soniya.\n";
                if (hearts > 0) s += "- Yurak: +1 hayot.\n";
                return s.TrimEnd('\n');
            }
        }
    }

    /// <summary>The three playable levels with increasing difficulty.</summary>
    public static class LevelCatalog
    {
        public static readonly LevelDefinition[] Levels =
        {
            new LevelDefinition
            {
                number = 1, title = "MASHQ MAYDONI", tagline = "Turg'un nishonlar va sekin jonzotlar",
                accent = new Color(0.20f, 0.85f, 0.55f),
                timeLimit = 60f, lives = 3,
                staticTargets = 4, movingTargets = 0,
                walkingCharacters = 2, armoredCharacters = 0, characterSpeed = 0.07f, castles = 0,
                dronesToDestroy = 0,
                bombs = 2, coins = 3, hearts = 0, crates = 2, walls = 0
            },
            new LevelDefinition
            {
                number = 2, title = "JONZOTLAR HUJUMI", tagline = "Harakatlanuvchi nishonlar, qal'a va dronlar",
                accent = new Color(1.00f, 0.65f, 0.15f),
                timeLimit = 75f, lives = 3,
                staticTargets = 2, movingTargets = 3, targetMoveSpeed = 0.35f, targetMoveAmplitude = 0.28f,
                walkingCharacters = 3, armoredCharacters = 0, characterSpeed = 0.12f, castles = 1,
                dronesToDestroy = 3, maxDronesAlive = 2, droneSpeed = 0.11f, droneSpawnInterval = 5f,
                bombs = 3, coins = 3, hearts = 1, crates = 2, walls = 0
            },
            new LevelDefinition
            {
                number = 3, title = "QAL'A JANGI", tagline = "Tez va zirhli jonzotlar, ikki qal'a, devorlar",
                accent = new Color(1.00f, 0.25f, 0.40f),
                timeLimit = 90f, lives = 3,
                staticTargets = 2, movingTargets = 4, targetMoveSpeed = 0.6f, targetMoveAmplitude = 0.33f,
                walkingCharacters = 4, armoredCharacters = 2, characterSpeed = 0.2f, castles = 2,
                dronesToDestroy = 5, maxDronesAlive = 3, droneSpeed = 0.17f, droneSpawnInterval = 3.5f,
                bombs = 4, coins = 4, hearts = 1, crates = 2, walls = 3,
                rotatingBarrier = false
            }
        };

        public static int Count => Levels.Length;
        public static LevelDefinition Get(int index) => Levels[Mathf.Clamp(index, 0, Levels.Length - 1)];
    }
}
