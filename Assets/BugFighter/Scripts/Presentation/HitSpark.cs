using UnityEngine;

namespace BugFighter
{
    /// <summary>Pooled impact flash.</summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class HitSpark : MonoBehaviour
    {
        const float Duration = 0.18f;

        SpriteRenderer spriteRenderer;
        Transform cachedTransform;
        ComponentPool<HitSpark> pool;
        Color color;
        float size;
        float age;

        void Awake()
        {
            cachedTransform = transform;
            spriteRenderer = GetComponent<SpriteRenderer>();
            spriteRenderer.sprite = SpriteFactory.Circle;
            spriteRenderer.sortingOrder = 30;
            SpriteFactory.ApplySpriteMaterial(spriteRenderer);
        }

        public void Play(ComponentPool<HitSpark> owner, Vector2 position, Color tint, float scale)
        {
            pool = owner;
            color = tint;
            size = scale;
            age = 0f;
            cachedTransform.position = new Vector3(position.x, position.y, 0f);
            Apply(0f);
        }

        void Update()
        {
            age += Time.deltaTime;
            float t = age / Duration;
            if (t >= 1f)
            {
                pool.Release(this);
                return;
            }
            Apply(t);
        }

        void Apply(float t)
        {
            float scale = size * (0.3f + t * 0.9f);
            cachedTransform.localScale = new Vector3(scale, scale, 1f);
            Color c = color;
            c.a = 1f - t;
            spriteRenderer.color = c;
        }
    }
}
