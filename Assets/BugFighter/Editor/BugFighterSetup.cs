using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BugFighter.EditorTools
{
    /// <summary>
    /// One-click project setup: generates every MoveData / BugData / Roster asset and a
    /// ready-to-play scene. After this, all tuning happens on the generated assets.
    /// </summary>
    public static class BugFighterSetup
    {
        const string Root = "Assets/BugFighter";
        const string MovesFolder = Root + "/Data/Moves";
        const string BugsFolder = Root + "/Data/Bugs";
        const string ResourcesFolder = Root + "/Resources";
        const string ScenesFolder = Root + "/Scenes";
        const string RosterPath = ResourcesFolder + "/Roster.asset";
        const string ScenePath = ScenesFolder + "/Fight.unity";

        [MenuItem("Bug Fighter/Setup Project (roster + scene)", priority = 0)]
        public static void SetupProject()
        {
            if (!BuildRoster()) return;
            CreateScene();
        }

        [MenuItem("Bug Fighter/Rebuild Roster Assets", priority = 20)]
        public static void RebuildRosterMenu()
        {
            BuildRoster();
        }

        [MenuItem("Bug Fighter/Create Fight Scene", priority = 21)]
        public static void CreateSceneMenu()
        {
            CreateScene();
        }

        // ---------- Scene ----------

        static void CreateScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EnsureFolder(ScenesFolder);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            new GameObject("Bootstrap").AddComponent<GameBootstrap>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            AssetDatabase.SaveAssets();
            Debug.Log("Bug Fighter: scene created at " + ScenePath + ". Press Play.");
        }

        // ---------- Roster ----------

        static bool BuildRoster()
        {
            if (File.Exists(RosterPath))
            {
                bool overwrite = EditorUtility.DisplayDialog("Bug Fighter",
                    "A roster already exists. Rebuilding replaces every generated bug and move asset, including any tuning you did on them.",
                    "Rebuild", "Keep existing");
                if (!overwrite) return true;
                AssetDatabase.DeleteAsset(MovesFolder);
                AssetDatabase.DeleteAsset(BugsFolder);
                AssetDatabase.DeleteAsset(RosterPath);
            }

            EnsureFolder(MovesFolder);
            EnsureFolder(BugsFolder);
            EnsureFolder(ResourcesFolder);

            BugData[] bugs =
            {
                Ant(), Roach(), Beetle(), Bee(), Fly(), Termite(), Millipede(), Spider(), StinkBug(), Mantis()
            };

            RosterData roster = ScriptableObject.CreateInstance<RosterData>();
            roster.bugs = bugs;
            AssetDatabase.CreateAsset(roster, RosterPath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Bug Fighter: created " + bugs.Length + " bugs in " + BugsFolder);
            return true;
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            Directory.CreateDirectory(path);
            AssetDatabase.Refresh();
        }

        // ---------- Builders ----------

        static BugData Bug(string name, string tagline, float power, int speed, float reach, Action<BugData> configure)
        {
            BugData bug = ScriptableObject.CreateInstance<BugData>();
            bug.displayName = name;
            bug.tagline = tagline;
            configure(bug);

            bug.punchLight = Move(name, "Punch Light", m =>
            {
                m.tier = MoveTier.Light;
                Frames(m, 4 + speed, 3, 8 + speed);
                Hit(m, Scale(4, power), 0, 6, 14, 9, 2f);
                Box(m, reach * 1.25f, 0.8f);
                m.meterGain = 6;
            });
            bug.kickLight = Move(name, "Kick Light", m =>
            {
                m.tier = MoveTier.Light;
                Frames(m, 6 + speed, 3, 10 + speed);
                Hit(m, Scale(5, power), 1, 8, 15, 10, 2.5f);
                Box(m, reach * 1.3f, 0.7f);
                m.lungeSpeed = 1f;
                m.meterGain = 6;
            });
            bug.punchHeavy = Move(name, "Punch Heavy", m =>
            {
                m.tier = MoveTier.Heavy;
                Frames(m, 9 + speed, 4, 16 + speed);
                Hit(m, Scale(9, power), 2, 18, 20, 13, 3.5f);
                Box(m, reach * 1.45f, 0.85f);
                m.meterGain = 10;
            });
            bug.kickHeavy = Move(name, "Kick Heavy", m =>
            {
                m.tier = MoveTier.Heavy;
                Frames(m, 12 + speed, 4, 20 + speed);
                Hit(m, Scale(11, power), 2, 22, 22, 15, 5f);
                Box(m, reach * 1.5f, 0.8f);
                m.knockdown = true;
                m.lungeSpeed = 1.5f;
                m.meterGain = 10;
            });

            AssetDatabase.CreateAsset(bug, BugsFolder + "/" + Sanitize(name) + ".asset");
            return bug;
        }

        static MoveData Special(string bug, string name, GestureShape gesture, Action<MoveData> configure)
        {
            return Move(bug, name, m =>
            {
                m.tier = MoveTier.Special;
                m.gesture = gesture;
                Frames(m, 10, 4, 20);
                Hit(m, 12, 3, 15, 22, 14, 4f);
                Box(m, 1.6f, 0.9f);
                m.meterGain = 12;
                configure(m);
            });
        }

        static MoveData Super(string bug, string name, GestureShape gesture, Action<MoveData> configure)
        {
            return Move(bug, name, m =>
            {
                m.tier = MoveTier.Super;
                m.gesture = gesture;
                Frames(m, 10, 6, 30);
                Hit(m, 30, 8, 40, 30, 18, 7f);
                Box(m, 1.9f, 1.2f);
                m.knockdown = true;
                m.meterGain = 0;
                m.meterCost = Fighter.MaxMeter;
                configure(m);
            });
        }

        static MoveData Move(string bug, string name, Action<MoveData> configure)
        {
            MoveData move = ScriptableObject.CreateInstance<MoveData>();
            move.displayName = name;
            configure(move);
            AssetDatabase.CreateAsset(move, MovesFolder + "/" + Sanitize(bug) + "_" + Sanitize(name) + ".asset");
            return move;
        }

        static void Frames(MoveData m, int startup, int active, int recovery)
        {
            m.startup = Mathf.Max(2, startup);
            m.active = Mathf.Max(1, active);
            m.recovery = Mathf.Max(4, recovery);
        }

        static void Hit(MoveData m, int damage, int chip, int guardDamage, int hitstun, int blockstun, float knockback)
        {
            m.damage = damage;
            m.chipDamage = chip;
            m.guardDamage = guardDamage;
            m.hitstun = hitstun;
            m.blockstun = blockstun;
            m.knockback = knockback;
        }

        /// <summary>Hitbox that starts just in front of the body and extends 'length' forward.</summary>
        static void Box(MoveData m, float length, float height)
        {
            m.hitboxOffset = new Vector2(0.2f + length * 0.5f, 0.55f);
            m.hitboxSize = new Vector2(length, height);
        }

        static void Shot(MoveData m, float speed, float size, int lifetime, Color color)
        {
            m.spawnsProjectile = true;
            m.hitboxSize = Vector2.zero;
            m.projectileSpeed = speed;
            m.projectileSize = new Vector2(size, size);
            m.projectileLifetime = lifetime;
            m.projectileColor = color;
            Frames(m, 12, 2, 22);
        }

        static int Scale(int value, float factor)
        {
            return Mathf.Max(1, Mathf.RoundToInt(value * factor));
        }

        static string Sanitize(string value)
        {
            return value.Replace(" ", "").Replace("'", "").Replace("-", "");
        }

        static void Look(BugData b, Color body, Color accent, int segments, float segW, float segH, int legPairs)
        {
            b.bodyColor = body;
            b.accentColor = accent;
            b.segmentCount = segments;
            b.segmentSize = new Vector2(segW, segH);
            b.legPairs = legPairs;
            b.hurtboxSize = new Vector2(Mathf.Clamp(segments * segW * 0.6f, 0.8f, 1.3f), 1f);
        }

        // ---------- The bugs ----------

        static BugData Ant()
        {
            return Bug("Ant", "Balanced rushdown", 1f, 0, 1f, b =>
            {
                b.maxHealth = 100; b.walkSpeed = 2.4f; b.preferredRange = 1.25f;
                Look(b, new Color(0.55f, 0.2f, 0.15f), new Color(0.3f, 0.1f, 0.08f), 3, 0.45f, 0.4f, 3);
                b.specialA = Special("Ant", "Mandible Rush", GestureShape.QuarterForward, m => { m.lungeSpeed = 6f; Frames(m, 8, 6, 18); });
                b.specialB = Special("Ant", "Acid Spit", GestureShape.Vee, m => { m.damage = 8; Shot(m, 6f, 0.3f, 90, new Color(0.7f, 1f, 0.3f)); });
                b.super = Super("Ant", "Colony Swarm", GestureShape.Star, m => { m.lungeSpeed = 5f; Frames(m, 10, 8, 30); });
            });
        }

        static BugData Roach()
        {
            return Bug("Roach", "Fast and hard to kill", 0.85f, -1, 1f, b =>
            {
                b.maxHealth = 115; b.walkSpeed = 3f; b.preferredRange = 1.2f;
                Look(b, new Color(0.45f, 0.28f, 0.14f), new Color(0.25f, 0.15f, 0.08f), 3, 0.5f, 0.34f, 3);
                b.specialA = Special("Roach", "Skitter Strike", GestureShape.QuarterForward, m => { m.damage = 9; m.lungeSpeed = 9f; Frames(m, 6, 5, 16); });
                b.specialB = Special("Roach", "Hard Shell", GestureShape.Circle, m => { m.armored = true; m.knockdown = true; m.lungeSpeed = 2.5f; Frames(m, 14, 5, 22); });
                b.super = Super("Roach", "Unkillable", GestureShape.Zed, m => { m.damage = 26; m.armored = true; m.lungeSpeed = 4f; });
            });
        }

        static BugData Beetle()
        {
            return Bug("Beetle", "Slow, armored heavy hitter", 1.3f, 2, 1.05f, b =>
            {
                b.maxHealth = 130; b.walkSpeed = 1.7f; b.preferredRange = 1.3f; b.hornLength = 0.5f;
                Look(b, new Color(0.15f, 0.25f, 0.4f), new Color(0.08f, 0.12f, 0.2f), 3, 0.6f, 0.55f, 3);
                b.specialA = Special("Beetle", "Horn Toss", GestureShape.Semicircle, m => { m.damage = 16; m.knockdown = true; m.knockback = 6f; Frames(m, 12, 4, 24); });
                b.specialB = Special("Beetle", "Shell Charge", GestureShape.QuarterForward, m => { m.damage = 14; m.armored = true; m.lungeSpeed = 5f; Frames(m, 12, 8, 24); });
                b.super = Super("Beetle", "Goliath Slam", GestureShape.Star, m => { m.damage = 36; m.armored = true; m.guardDamage = 100; Frames(m, 20, 6, 34); });
            });
        }

        static BugData Bee()
        {
            return Bug("Bee", "Keeps away with stingers", 0.9f, 0, 1.15f, b =>
            {
                b.maxHealth = 85; b.walkSpeed = 2.6f; b.preferredRange = 1.6f; b.hasWings = true; b.hoverHeight = 0.4f;
                Look(b, new Color(0.95f, 0.75f, 0.1f), new Color(0.15f, 0.12f, 0.1f), 3, 0.42f, 0.4f, 3);
                b.specialA = Special("Bee", "Stinger Shot", GestureShape.QuarterForward, m => { m.damage = 9; m.poisonFrames = 120; Shot(m, 8f, 0.25f, 80, new Color(1f, 0.9f, 0.3f)); });
                b.specialB = Special("Bee", "Dive Bomb", GestureShape.Vee, m => { m.lungeSpeed = 7f; Frames(m, 9, 6, 20); });
                b.super = Super("Bee", "Hive Fury", GestureShape.Circle, m => { m.damage = 28; m.poisonFrames = 240; m.poisonDamagePerTick = 2; Shot(m, 7f, 0.8f, 120, new Color(1f, 0.8f, 0.1f)); });
            });
        }

        static BugData Fly()
        {
            return Bug("Fly", "Fastest, fragile", 0.75f, -2, 0.95f, b =>
            {
                b.maxHealth = 75; b.walkSpeed = 3.4f; b.preferredRange = 1.15f; b.hasWings = true; b.hoverHeight = 0.45f;
                Look(b, new Color(0.25f, 0.35f, 0.3f), new Color(0.6f, 0.15f, 0.15f), 2, 0.5f, 0.42f, 3);
                b.specialA = Special("Fly", "Buzz Blitz", GestureShape.Zed, m => { m.damage = 8; m.lungeSpeed = 10f; Frames(m, 5, 5, 14); });
                b.specialB = Special("Fly", "Gut Spray", GestureShape.QuarterBack, m => { m.damage = 6; m.slowFrames = 180; Shot(m, 5f, 0.4f, 90, new Color(0.6f, 0.7f, 0.3f)); });
                b.super = Super("Fly", "Maggot Storm", GestureShape.Cross, m => { m.damage = 24; m.lungeSpeed = 6f; Frames(m, 7, 8, 26); });
            });
        }

        static BugData Termite()
        {
            return Bug("Termite", "Chews through guards", 0.95f, 0, 1f, b =>
            {
                b.maxHealth = 95; b.walkSpeed = 2.2f; b.preferredRange = 1.25f;
                Look(b, new Color(0.9f, 0.82f, 0.62f), new Color(0.6f, 0.4f, 0.2f), 3, 0.42f, 0.38f, 3);
                b.specialA = Special("Termite", "Wood Chipper", GestureShape.Circle, m => { m.damage = 8; m.chipDamage = 5; m.guardDamage = 60; Frames(m, 9, 8, 20); });
                b.specialB = Special("Termite", "Soldier Snap", GestureShape.QuarterForward, m => { m.damage = 13; m.lungeSpeed = 3f; });
                b.super = Super("Termite", "Mound Collapse", GestureShape.Tee, m => { m.damage = 26; m.unblockable = true; Frames(m, 22, 6, 30); });
            });
        }

        static BugData Millipede()
        {
            return Bug("Millipede", "Long reach and poison", 1f, 1, 1.35f, b =>
            {
                b.maxHealth = 105; b.walkSpeed = 1.9f; b.preferredRange = 1.8f;
                Look(b, new Color(0.35f, 0.2f, 0.3f), new Color(0.8f, 0.5f, 0.2f), 7, 0.3f, 0.3f, 7);
                b.specialA = Special("Millipede", "Coil Whip", GestureShape.Semicircle, m => { m.damage = 11; Box(m, 2.6f, 0.8f); Frames(m, 12, 5, 22); });
                b.specialB = Special("Millipede", "Toxin Secretion", GestureShape.Vee, m => { m.damage = 5; m.poisonFrames = 300; m.poisonDamagePerTick = 2; Box(m, 1.9f, 0.9f); });
                b.super = Super("Millipede", "Thousand Legs", GestureShape.Zed, m => { m.lungeSpeed = 5f; Box(m, 2.4f, 1.2f); });
            });
        }

        static BugData Spider()
        {
            return Bug("Spider", "Webs and venom", 1f, 0, 1.1f, b =>
            {
                b.maxHealth = 95; b.walkSpeed = 2.5f; b.preferredRange = 1.4f; b.specialClass = true; b.unlockWins = 3;
                Look(b, new Color(0.18f, 0.16f, 0.2f), new Color(0.75f, 0.1f, 0.1f), 2, 0.6f, 0.5f, 4);
                b.specialA = Special("Spider", "Web Shot", GestureShape.QuarterForward, m => { m.damage = 5; m.slowFrames = 240; Shot(m, 7f, 0.45f, 90, Color.white); });
                b.specialB = Special("Spider", "Fang Pounce", GestureShape.Semicircle, m => { m.damage = 11; m.lungeSpeed = 8f; m.poisonFrames = 180; Frames(m, 9, 6, 20); });
                b.super = Super("Spider", "Cocoon", GestureShape.Star, m => { m.damage = 28; m.slowFrames = 300; });
            });
        }

        static BugData StinkBug()
        {
            return Bug("Stink Bug", "Gas clouds and a tough shield", 1.05f, 1, 1f, b =>
            {
                b.maxHealth = 110; b.walkSpeed = 2f; b.preferredRange = 1.3f; b.unlockWins = 6;
                Look(b, new Color(0.4f, 0.5f, 0.25f), new Color(0.25f, 0.3f, 0.15f), 2, 0.7f, 0.5f, 3);
                b.specialA = Special("Stink Bug", "Stink Cloud", GestureShape.Circle, m => { m.damage = 6; m.poisonFrames = 300; m.poisonDamagePerTick = 2; Shot(m, 2.5f, 0.9f, 200, new Color(0.6f, 0.75f, 0.2f, 0.7f)); });
                b.specialB = Special("Stink Bug", "Shield Bash", GestureShape.QuarterForward, m => { m.damage = 13; m.armored = true; m.lungeSpeed = 4f; });
                b.super = Super("Stink Bug", "Noxious Blast", GestureShape.Cross, m => { m.damage = 24; m.unblockable = true; m.poisonFrames = 300; m.poisonDamagePerTick = 2; Frames(m, 18, 6, 30); });
            });
        }

        static BugData Mantis()
        {
            return Bug("Mantis", "Deadly scythes, glass jaw", 1.2f, 0, 1.2f, b =>
            {
                b.maxHealth = 90; b.walkSpeed = 2.3f; b.preferredRange = 1.5f; b.unlockWins = 10;
                Look(b, new Color(0.35f, 0.7f, 0.3f), new Color(0.2f, 0.45f, 0.2f), 4, 0.38f, 0.32f, 3);
                b.specialA = Special("Mantis", "Scythe Slash", GestureShape.Vee, m => { m.damage = 15; Box(m, 2f, 1f); Frames(m, 7, 4, 20); });
                b.specialB = Special("Mantis", "Raptor Grab", GestureShape.QuarterBack, m => { m.unblockable = true; m.knockdown = true; Box(m, 1.2f, 0.9f); Frames(m, 14, 3, 26); });
                b.super = Super("Mantis", "Guillotine", GestureShape.Tee, m => { m.damage = 38; Frames(m, 12, 5, 34); });
            });
        }
    }
}
