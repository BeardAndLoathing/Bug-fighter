using UnityEngine;

namespace BugFighter
{
    /// <summary>Pooled projectile. Moved and collision-tested by the FightManager's fixed tick.</summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class Projectile : MonoBehaviour
    {
        public Fighter Owner { get; private set; }
        public MoveData Move { get; private set; }
        public float X { get; private set; }
        public float Y { get; private set; }
        public int FramesLeft { get; private set; }

        SpriteRenderer spriteRenderer;
        Transform cachedTransform;
        int direction;

        void Awake()
        {
            cachedTransform = transform;
            spriteRenderer = GetComponent<SpriteRenderer>();
            spriteRenderer.sprite = SpriteFactory.Circle;
            spriteRenderer.sortingOrder = 20;
            SpriteFactory.ApplySpriteMaterial(spriteRenderer);
        }

        public void Launch(Fighter owner, MoveData move)
        {
            Owner = owner;
            Move = move;
            direction = owner.Facing;
            X = owner.X + owner.Facing * 0.6f;
            Y = owner.Data.hurtboxOffset.y + owner.Data.hoverHeight;
            FramesLeft = move.projectileLifetime;
            spriteRenderer.color = move.projectileColor;
            cachedTransform.localScale = new Vector3(move.projectileSize.x, move.projectileSize.y, 1f);
            cachedTransform.position = new Vector3(X, Y, 0f);
        }

        public void SimTick()
        {
            X += direction * Move.projectileSpeed * Fighter.SimDelta;
            FramesLeft--;
        }

        public CombatBox Hitbox
        {
            get { return new CombatBox(new Vector2(X, Y), Move.projectileSize); }
        }

        void Update()
        {
            cachedTransform.position = new Vector3(X, Y, 0f);
        }
    }
}
