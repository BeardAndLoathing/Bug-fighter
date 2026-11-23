using UnityEngine;

namespace BugFighter
{
    /// <summary>
    /// Fighting-game camera for the top part of a portrait screen: follows the midpoint,
    /// zooms with fighter distance and shakes on hits. Self-contained so the project compiles
    /// on both Cinemachine 2 and 3; swap for a Cinemachine rig when real art goes in.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Camera))]
    public sealed class FightCamera : MonoBehaviour
    {
        const float MinSize = 2.1f;
        const float MaxSize = 5.5f;
        const float FramingPadding = 1.4f;

        Camera cam;
        Transform cachedTransform;
        Fighter first;
        Fighter second;
        float size = 3f;
        float centerX;
        float shake;

        void Awake()
        {
            cam = GetComponent<Camera>();
            cachedTransform = transform;
        }

        /// <summary>screenSplit is the fraction of the screen height reserved for controls at the bottom.</summary>
        public void Configure(float screenSplit, Color background)
        {
            cam.orthographic = true;
            cam.orthographicSize = size;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = background;
            cam.rect = new Rect(0f, screenSplit, 1f, 1f - screenSplit);
            cachedTransform.position = new Vector3(0f, 1.5f, -10f);
        }

        public void SetTargets(Fighter a, Fighter b)
        {
            first = a;
            second = b;
        }

        public void Shake(float amount)
        {
            if (amount > shake) shake = amount;
        }

        void LateUpdate()
        {
            float targetX = 0f;
            float distance = 3.2f;
            if (first != null && second != null)
            {
                targetX = (first.X + second.X) * 0.5f;
                distance = Mathf.Abs(first.X - second.X);
            }

            float aspect = Mathf.Max(0.1f, cam.aspect);
            float targetSize = Mathf.Clamp((distance * 0.5f + FramingPadding) / aspect, MinSize, MaxSize);
            float blend = 1f - Mathf.Exp(-6f * Time.deltaTime);
            size = Mathf.Lerp(size, targetSize, blend);
            centerX = Mathf.Lerp(centerX, targetX, blend);
            cam.orthographicSize = size;

            Vector3 position = new Vector3(centerX, size * 0.62f - 0.35f, -10f);
            if (shake > 0f)
            {
                Vector2 offset = Random.insideUnitCircle * shake;
                position.x += offset.x;
                position.y += offset.y;
                shake = Mathf.MoveTowards(shake, 0f, Time.deltaTime * 1.6f);
            }
            cachedTransform.position = position;
        }
    }
}
