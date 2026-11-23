using UnityEngine;

namespace BugFighter
{
    /// <summary>Stats, look and move list for one bug.</summary>
    [CreateAssetMenu(fileName = "Bug", menuName = "Bug Fighter/Bug", order = 0)]
    public sealed class BugData : ScriptableObject
    {
        [Header("Identity")]
        public string displayName = "Bug";
        public string tagline = "";
        [Tooltip("Total player wins needed to unlock. 0 = starter.")]
        public int unlockWins;
        [Tooltip("Shown as a special class in the select screen (e.g. the spider).")]
        public bool specialClass;

        [Header("Stats")]
        public int maxHealth = 100;
        public float walkSpeed = 2.4f;
        [Tooltip("Distance the bug automatically tries to hold from its opponent.")]
        public float preferredRange = 1.25f;
        public Vector2 hurtboxOffset = new Vector2(0f, 0.55f);
        public Vector2 hurtboxSize = new Vector2(0.9f, 1f);

        [Header("Look (procedural placeholder rig)")]
        public Color bodyColor = Color.gray;
        public Color accentColor = Color.white;
        [Range(2, 8)] public int segmentCount = 3;
        public Vector2 segmentSize = new Vector2(0.45f, 0.4f);
        [Range(1, 8)] public int legPairs = 3;
        public bool hasWings;
        public float hornLength;
        [Tooltip("Height the body floats above the ground (flyers).")]
        public float hoverHeight;

        [Header("Moves")]
        public MoveData punchLight;
        public MoveData punchHeavy;
        public MoveData kickLight;
        public MoveData kickHeavy;
        public MoveData specialA;
        public MoveData specialB;
        public MoveData super;

        public MoveData GetMove(FighterCommand command)
        {
            switch (command)
            {
                case FighterCommand.PunchLight: return punchLight;
                case FighterCommand.PunchHeavy: return punchHeavy;
                case FighterCommand.KickLight: return kickLight;
                case FighterCommand.KickHeavy: return kickHeavy;
                case FighterCommand.SpecialA: return specialA;
                case FighterCommand.SpecialB: return specialB;
                case FighterCommand.Super: return super;
                default: return null;
            }
        }
    }
}
