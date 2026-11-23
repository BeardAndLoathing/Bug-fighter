using TMPro;
using UnityEngine;

namespace BugFighter
{
    /// <summary>Pooled floating damage number.</summary>
    [RequireComponent(typeof(TextMeshPro))]
    public sealed class DamageNumber : MonoBehaviour
    {
        const float Duration = 0.7f;

        TextMeshPro label;
        Transform cachedTransform;
        ComponentPool<DamageNumber> pool;
        Vector3 origin;
        Color color;
        float age;

        void Awake()
        {
            cachedTransform = transform;
            label = GetComponent<TextMeshPro>();
            label.alignment = TextAlignmentOptions.Center;
            label.fontSize = 4f;
            label.fontStyle = FontStyles.Bold;
            label.raycastTarget = false;
            label.rectTransform.sizeDelta = new Vector2(3f, 1f);
            Renderer meshRenderer = GetComponent<Renderer>();
            if (meshRenderer != null) meshRenderer.sortingOrder = 40;
        }

        public void Play(ComponentPool<DamageNumber> owner, Vector2 position, int amount, bool heavy)
        {
            pool = owner;
            origin = new Vector3(position.x, position.y, 0f);
            color = heavy ? new Color(1f, 0.8f, 0.25f) : Color.white;
            age = 0f;
            label.text = NumberStrings.Get(amount);
            label.fontSize = heavy ? 5f : 3.6f;
            label.color = color;
            cachedTransform.position = origin;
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
            cachedTransform.position = origin + new Vector3(0f, t * 0.7f, 0f);
            Color c = color;
            c.a = 1f - t * t;
            label.color = c;
        }
    }
}
