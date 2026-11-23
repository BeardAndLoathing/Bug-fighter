using UnityEngine;

namespace BugFighter
{
    /// <summary>
    /// Procedural placeholder rig: body segments, head, legs, optional wings and horn, all built
    /// from generated sprites and posed from the fighter's FSM state. Replace with real sprites
    /// or a skinned rig later; nothing in the combat code depends on this class.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BugVisual : MonoBehaviour
    {
        const float LegLength = 0.34f;
        const int MaxRenderers = 40;

        Fighter fighter;
        BugData data;
        Transform rig;
        Transform head;
        Transform wingA;
        Transform wingB;
        readonly Transform[] legs = new Transform[16];
        int legCount;
        readonly SpriteRenderer[] renderers = new SpriteRenderer[MaxRenderers];
        readonly Color[] baseColors = new Color[MaxRenderers];
        int rendererCount;
        float bodyY;
        float headBaseX;

        public void Build(Fighter owner, BugData bug)
        {
            fighter = owner;
            data = bug;
            if (rig != null) Destroy(rig.gameObject);
            rendererCount = 0;
            legCount = 0;
            wingA = null;
            wingB = null;

            rig = new GameObject("Rig").transform;
            rig.SetParent(transform, false);

            Vector2 seg = bug.segmentSize;
            float spacing = seg.x * 0.78f;
            int count = Mathf.Max(2, bug.segmentCount);
            bodyY = bug.hoverHeight + LegLength + seg.y * 0.5f;
            float backX = -(count - 1) * spacing * 0.5f;

            // Legs first (drawn behind the body).
            int pairs = Mathf.Clamp(bug.legPairs, 1, 8);
            float legSpan = (count - 1) * spacing * 0.8f;
            for (int i = 0; i < pairs; i++)
            {
                float t = pairs == 1 ? 0.5f : (float)i / (pairs - 1);
                float x = -legSpan * 0.5f + legSpan * t;
                for (int side = 0; side < 2; side++)
                {
                    Color legColor = side == 0 ? bug.accentColor * 0.75f : bug.accentColor;
                    legColor.a = 1f;
                    SpriteRenderer leg = AddPart("Leg", SpriteFactory.SquareTopPivot, new Vector3(x + side * 0.05f, bodyY - seg.y * 0.2f, 0f),
                        new Vector3(0.06f, LegLength + seg.y * 0.3f, 1f), legColor, side == 0 ? 0 : 1);
                    if (legCount < legs.Length) legs[legCount++] = leg.transform;
                }
            }

            // Body segments from the back to the front; the last one is the head.
            for (int i = 0; i < count - 1; i++)
            {
                float grow = i == 0 ? 1.15f : 1f;
                Color c = i % 2 == 0 ? bug.bodyColor : Color.Lerp(bug.bodyColor, bug.accentColor, 0.25f);
                AddPart("Segment", SpriteFactory.Circle, new Vector3(backX + i * spacing, bodyY, 0f),
                    new Vector3(seg.x * grow, seg.y * grow, 1f), c, 2);
            }

            headBaseX = backX + (count - 1) * spacing;
            head = new GameObject("Head").transform;
            head.SetParent(rig, false);
            head.localPosition = new Vector3(headBaseX, bodyY + seg.y * 0.05f, 0f);
            AddPart("Skull", SpriteFactory.Circle, Vector3.zero, new Vector3(seg.x * 0.85f, seg.y * 0.85f, 1f),
                Color.Lerp(bug.bodyColor, bug.accentColor, 0.45f), 3, head);
            AddPart("Eye", SpriteFactory.Circle, new Vector3(seg.x * 0.2f, seg.y * 0.12f, 0f), new Vector3(seg.y * 0.24f, seg.y * 0.24f, 1f),
                new Color(0.08f, 0.08f, 0.1f), 4, head);
            // Mandibles.
            SpriteRenderer jaw = AddPart("Jaw", SpriteFactory.SquareTopPivot, new Vector3(seg.x * 0.3f, -seg.y * 0.1f, 0f),
                new Vector3(0.06f, seg.y * 0.45f, 1f), bug.accentColor, 4, head);
            jaw.transform.localRotation = Quaternion.Euler(0f, 0f, 55f);

            if (bug.hornLength > 0f)
            {
                SpriteRenderer horn = AddPart("Horn", SpriteFactory.SquareTopPivot, new Vector3(seg.x * 0.25f, seg.y * 0.3f, 0f),
                    new Vector3(0.09f, bug.hornLength, 1f), bug.accentColor, 4, head);
                horn.transform.localRotation = Quaternion.Euler(0f, 0f, 150f);
            }

            if (bug.hasWings)
            {
                Color wingColor = new Color(1f, 1f, 1f, 0.5f);
                Vector3 wingScale = new Vector3(seg.x * 1.5f, seg.y * 0.7f, 1f);
                wingA = AddPart("WingA", SpriteFactory.Circle, new Vector3(backX + spacing * 0.6f, bodyY + seg.y * 0.55f, 0f), wingScale, wingColor, 5).transform;
                wingB = AddPart("WingB", SpriteFactory.Circle, new Vector3(backX + spacing * 0.2f, bodyY + seg.y * 0.5f, 0f), wingScale * 0.85f, wingColor, 5).transform;
                wingA.localRotation = Quaternion.Euler(0f, 0f, 25f);
                wingB.localRotation = Quaternion.Euler(0f, 0f, 40f);
            }
        }

        SpriteRenderer AddPart(string partName, Sprite sprite, Vector3 localPosition, Vector3 scale, Color color, int order, Transform parent = null)
        {
            GameObject go = new GameObject(partName);
            Transform t = go.transform;
            t.SetParent(parent != null ? parent : rig, false);
            t.localPosition = localPosition;
            t.localScale = scale;
            SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = color;
            renderer.sortingOrder = order + (fighter != null && fighter.IsPlayer ? 10 : 0);
            SpriteFactory.ApplySpriteMaterial(renderer);
            if (rendererCount < MaxRenderers)
            {
                renderers[rendererCount] = renderer;
                baseColors[rendererCount] = color;
                rendererCount++;
            }
            return renderer;
        }

        void Update()
        {
            if (fighter == null || rig == null || data == null) return;

            float time = Time.time;
            float facing = fighter.Facing;
            Vector3 offset = Vector3.zero;
            float tilt = 0f;
            float squash = 1f;
            float legSwing = 0f;
            float headTilt = 0f;
            Color tint = Color.white;

            switch (fighter.StateId)
            {
                case FighterStateId.Idle:
                    offset.y = Mathf.Sin(time * 4f) * 0.02f;
                    break;

                case FighterStateId.Walk:
                    legSwing = 28f;
                    offset.y = Mathf.Abs(Mathf.Sin(time * 14f)) * 0.03f;
                    break;

                case FighterStateId.Block:
                case FighterStateId.Blockstun:
                    squash = 0.82f;
                    offset.x = -0.08f;
                    headTilt = -35f;
                    tint = new Color(0.7f, 0.8f, 1f);
                    break;

                case FighterStateId.Attack:
                    PoseAttack(ref offset, ref headTilt, ref tilt);
                    break;

                case FighterStateId.Hitstun:
                    tilt = 16f;
                    offset.x = -0.1f;
                    tint = new Color(1f, 0.55f, 0.5f);
                    break;

                case FighterStateId.Knockdown:
                case FighterStateId.KO:
                    tilt = 180f;
                    offset.y = bodyY + data.segmentSize.y * 0.5f;
                    legSwing = fighter.StateId == FighterStateId.KO ? 0f : 40f;
                    tint = new Color(0.85f, 0.75f, 0.75f);
                    break;

                case FighterStateId.GetUp:
                {
                    float t = Mathf.Clamp01(fighter.StateFrame / (float)GetUpState.Frames);
                    tilt = Mathf.Lerp(180f, 0f, t);
                    offset.y = Mathf.Lerp(bodyY + data.segmentSize.y * 0.5f, 0f, t);
                    break;
                }

                case FighterStateId.Victory:
                    offset.y = Mathf.Abs(Mathf.Sin(time * 7f)) * 0.3f;
                    headTilt = 20f;
                    break;
            }

            if (fighter.PoisonFrames > 0) tint *= Color.Lerp(Color.white, new Color(0.6f, 1f, 0.5f), 0.5f + 0.5f * Mathf.Sin(time * 10f));
            if (fighter.SlowFrames > 0) tint *= new Color(0.75f, 0.85f, 1f);

            rig.localScale = new Vector3(facing, squash, 1f);
            rig.localPosition = new Vector3(offset.x * facing, offset.y, 0f);
            rig.localRotation = Quaternion.Euler(0f, 0f, tilt * facing);
            head.localRotation = Quaternion.Euler(0f, 0f, headTilt);

            for (int i = 0; i < legCount; i++)
            {
                float swing = legSwing == 0f ? 0f : Mathf.Sin(time * 20f + i * 1.7f) * legSwing;
                legs[i].localRotation = Quaternion.Euler(0f, 0f, swing);
            }

            if (wingA != null)
            {
                float flap = 0.55f + 0.45f * Mathf.Sin(time * 55f);
                Vector3 a = wingA.localScale;
                a.y = data.segmentSize.y * 0.7f * flap;
                wingA.localScale = a;
                Vector3 b = wingB.localScale;
                b.y = data.segmentSize.y * 0.6f * (1.1f - flap);
                wingB.localScale = b;
            }

            for (int i = 0; i < rendererCount; i++)
            {
                Color c = baseColors[i];
                c.r *= tint.r;
                c.g *= tint.g;
                c.b *= tint.b;
                renderers[i].color = c;
            }
        }

        void PoseAttack(ref Vector3 offset, ref float headTilt, ref float tilt)
        {
            MoveData move = fighter.CurrentMove;
            if (move == null) return;
            int frame = fighter.StateFrame;
            int startup = fighter.EffectiveStartup;
            float reach = move.tier == MoveTier.Light ? 0.22f : 0.4f;

            if (frame < startup)
            {
                float t = frame / (float)Mathf.Max(1, startup);
                offset.x = -0.14f * t;
                headTilt = 25f * t;
                tilt = 6f * t;
            }
            else if (frame < startup + move.active)
            {
                offset.x = reach;
                headTilt = -30f;
                tilt = -8f;
            }
            else
            {
                float t = (frame - startup - move.active) / (float)Mathf.Max(1, move.recovery);
                offset.x = Mathf.Lerp(reach, 0f, t);
                headTilt = Mathf.Lerp(-30f, 0f, t);
                tilt = Mathf.Lerp(-8f, 0f, t);
            }
        }
    }
}
