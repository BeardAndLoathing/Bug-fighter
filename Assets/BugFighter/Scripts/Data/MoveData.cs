using UnityEngine;

namespace BugFighter
{
    /// <summary>Frame data and effects for one attack. Tune these assets, not code.</summary>
    [CreateAssetMenu(fileName = "Move", menuName = "Bug Fighter/Move", order = 1)]
    public sealed class MoveData : ScriptableObject
    {
        [Header("Identity")]
        public string displayName = "Move";
        public MoveTier tier = MoveTier.Light;
        [Tooltip("Shape traced in the gesture zone. None for button normals.")]
        public GestureShape gesture = GestureShape.None;

        [Header("Frame data (60 fps)")]
        [Min(1)] public int startup = 5;
        [Min(1)] public int active = 3;
        [Min(1)] public int recovery = 10;

        [Header("On hit / block")]
        public int damage = 5;
        public int chipDamage = 1;
        [Tooltip("Guard meter removed when blocked. 100 breaks a full guard.")]
        public int guardDamage = 8;
        public int hitstun = 14;
        public int blockstun = 9;
        [Tooltip("Units per second pushed away from the attacker.")]
        public float knockback = 2f;
        public bool knockdown;
        public bool unblockable;

        [Header("Hitbox (relative to fighter, +x is forward). Zero size = no melee hitbox")]
        public Vector2 hitboxOffset = new Vector2(0.85f, 0.55f);
        public Vector2 hitboxSize = new Vector2(1.3f, 0.7f);

        [Header("Motion")]
        [Tooltip("Forward speed during startup and active frames.")]
        public float lungeSpeed;
        [Tooltip("Takes damage but is not stunned during startup and active frames.")]
        public bool armored;

        [Header("Projectile")]
        public bool spawnsProjectile;
        public float projectileSpeed = 6f;
        public Vector2 projectileSize = new Vector2(0.35f, 0.35f);
        public int projectileLifetime = 90;
        public Color projectileColor = Color.white;

        [Header("Status effects on hit")]
        public int poisonFrames;
        public int poisonDamagePerTick = 1;
        public int slowFrames;

        [Header("Venom meter")]
        public int meterGain = 6;
        public int meterCost;

        public int TotalFrames
        {
            get { return startup + active + recovery; }
        }

        public bool HasMeleeHitbox
        {
            get { return hitboxSize.x > 0f && hitboxSize.y > 0f; }
        }
    }
}
