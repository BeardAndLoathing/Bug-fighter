using UnityEngine;

namespace BugFighter
{
    /// <summary>
    /// Axis-aligned box used for both hurtboxes (where a bug can be hit) and hitboxes
    /// (where an attack is live). Pure math, no Unity physics, so results are deterministic.
    /// </summary>
    public readonly struct CombatBox
    {
        public readonly float MinX;
        public readonly float MaxX;
        public readonly float MinY;
        public readonly float MaxY;

        public CombatBox(Vector2 center, Vector2 size)
        {
            MinX = center.x - size.x * 0.5f;
            MaxX = center.x + size.x * 0.5f;
            MinY = center.y - size.y * 0.5f;
            MaxY = center.y + size.y * 0.5f;
        }

        public bool Overlaps(in CombatBox other)
        {
            return MinX < other.MaxX && MaxX > other.MinX && MinY < other.MaxY && MaxY > other.MinY;
        }

        /// <summary>Middle of the overlapping region, used to place hit sparks.</summary>
        public Vector2 ContactPoint(in CombatBox other)
        {
            float x = (Mathf.Max(MinX, other.MinX) + Mathf.Min(MaxX, other.MaxX)) * 0.5f;
            float y = (Mathf.Max(MinY, other.MinY) + Mathf.Min(MaxY, other.MaxY)) * 0.5f;
            return new Vector2(x, y);
        }
    }
}
