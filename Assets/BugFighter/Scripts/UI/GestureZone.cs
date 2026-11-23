using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BugFighter
{
    /// <summary>
    /// The swipe pad. Records one finger's stroke, draws it with pooled dots, shows a numbered
    /// trace guide for the selected move, and reports which of the fighter's shapes was drawn.
    /// </summary>
    [RequireComponent(typeof(Image))]
    public sealed class GestureZone : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        const int MaxPoints = 200;
        const int GuidePathDots = 32;
        const int MaxKeyDots = 8;
        const float PointSpacing = 14f;
        const float MinStrokeExtent = 70f;
        const float TrailLinger = 0.35f;
        const float GuideFill = 0.6f;
        const int NoPointer = int.MinValue;

        /// <summary>Raised when a stroke ends. GestureShape.None means nothing matched.</summary>
        public Action<GestureShape> ShapeTraced;

        RectTransform rect;
        readonly Vector2[] points = new Vector2[MaxPoints];
        int pointCount;
        int pointerId = NoPointer;
        Vector2 strokeMin;
        Vector2 strokeMax;

        readonly Image[] trail = new Image[MaxPoints];
        readonly Image[] guidePath = new Image[GuidePathDots];
        readonly Image[] keyDots = new Image[MaxKeyDots];
        readonly TextMeshProUGUI[] keyLabels = new TextMeshProUGUI[MaxKeyDots];
        readonly Vector2[] guideScratch = new Vector2[GuidePathDots];
        TextMeshProUGUI feedback;
        TextMeshProUGUI hint;
        float trailTimer;
        float feedbackTimer;
        int trailShown;

        GestureShape shapeA;
        GestureShape shapeB;
        GestureShape shapeC;

        public void Build()
        {
            rect = (RectTransform)transform;
            Color guideColor = new Color(1f, 1f, 1f, 0.22f);
            for (int i = 0; i < GuidePathDots; i++)
            {
                guidePath[i] = UIFactory.Dot("GuidePath", rect, 12f, guideColor);
                guidePath[i].gameObject.SetActive(false);
            }
            for (int i = 0; i < MaxKeyDots; i++)
            {
                keyDots[i] = UIFactory.Dot("GuideKey", rect, 58f, new Color(1f, 0.85f, 0.3f, 0.55f));
                keyLabels[i] = UIFactory.Label("Number", keyDots[i].transform, NumberStrings.Get(i + 1), 34f,
                    new Color(0.15f, 0.1f, 0.05f), 0f, 0f, 1f, 1f, TextAlignmentOptions.Center);
                keyDots[i].gameObject.SetActive(false);
            }
            Color trailColor = new Color(0.55f, 1f, 0.75f, 0.95f);
            for (int i = 0; i < MaxPoints; i++)
            {
                trail[i] = UIFactory.Dot("Trail", rect, 20f, trailColor);
                trail[i].gameObject.SetActive(false);
            }
            hint = UIFactory.Label("Hint", rect, "", 30f, new Color(1f, 1f, 1f, 0.6f), 0.04f, 0.02f, 0.96f, 0.12f, TextAlignmentOptions.Center);
            feedback = UIFactory.Label("Feedback", rect, "", 54f, Color.white, 0.04f, 0.86f, 0.96f, 0.99f, TextAlignmentOptions.Center);
        }

        public void SetShapes(GestureShape a, GestureShape b, GestureShape c)
        {
            shapeA = a;
            shapeB = b;
            shapeC = c;
        }

        /// <summary>Shows the numbered points to trace for a shape.</summary>
        public void ShowGuide(GestureShape shape)
        {
            Vector2[] keys = GestureLibrary.GetKeyPoints(shape);
            float size = Mathf.Min(rect.rect.width, rect.rect.height) * GuideFill;
            bool hasShape = keys.Length >= 2;

            if (hasShape) GestureRecognizer.Resample(keys, keys.Length, guideScratch, GuidePathDots);
            for (int i = 0; i < GuidePathDots; i++)
            {
                guidePath[i].gameObject.SetActive(hasShape);
                if (hasShape) guidePath[i].rectTransform.anchoredPosition = guideScratch[i] * size;
            }

            int step = keys.Length <= 6 ? 1 : 3;
            int shown = 0;
            for (int i = 0; i < keys.Length && shown < MaxKeyDots; i += step)
            {
                bool repeatsStart = i > 0 && Vector2.Distance(keys[i], keys[0]) < 0.01f;
                if (repeatsStart) continue;
                keyDots[shown].gameObject.SetActive(true);
                keyDots[shown].rectTransform.anchoredPosition = keys[i] * size;
                shown++;
            }
            for (int i = shown; i < MaxKeyDots; i++) keyDots[i].gameObject.SetActive(false);

            hint.text = hasShape ? GestureLibrary.GetHint(shape) : "Tap a move above to see its shape";
        }

        public void ShowFeedback(string text, Color color)
        {
            feedback.text = text;
            feedback.color = color;
            feedbackTimer = 0.9f;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (pointerId != NoPointer) return;
            pointerId = eventData.pointerId;
            HideTrail();
            pointCount = 0;
            trailTimer = 0f;
            Vector2 local;
            if (!ToLocal(eventData, out local)) return;
            strokeMin = local;
            strokeMax = local;
            AddPoint(local);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != pointerId || pointCount == 0) return;
            Vector2 local;
            if (!ToLocal(eventData, out local)) return;
            if (Vector2.Distance(local, points[pointCount - 1]) < PointSpacing) return;
            AddPoint(local);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != pointerId) return;
            pointerId = NoPointer;
            trailTimer = TrailLinger;

            Vector2 extent = strokeMax - strokeMin;
            if (pointCount < 4 || Mathf.Max(extent.x, extent.y) < MinStrokeExtent) return;

            float score;
            GestureShape shape = GestureRecognizer.Recognize(points, pointCount, shapeA, shapeB, shapeC, out score);
            if (ShapeTraced != null) ShapeTraced(shape);
        }

        bool ToLocal(PointerEventData eventData, out Vector2 local)
        {
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, eventData.position, eventData.pressEventCamera, out local);
        }

        void AddPoint(Vector2 local)
        {
            if (pointCount >= MaxPoints) return;
            points[pointCount] = local;
            strokeMin = Vector2.Min(strokeMin, local);
            strokeMax = Vector2.Max(strokeMax, local);
            Image dot = trail[pointCount];
            dot.rectTransform.anchoredPosition = local;
            dot.gameObject.SetActive(true);
            pointCount++;
            trailShown = pointCount;
        }

        void HideTrail()
        {
            for (int i = 0; i < trailShown; i++) trail[i].gameObject.SetActive(false);
            trailShown = 0;
        }

        void Update()
        {
            if (trailTimer > 0f)
            {
                trailTimer -= Time.deltaTime;
                if (trailTimer <= 0f && pointerId == NoPointer) HideTrail();
            }
            if (feedbackTimer > 0f)
            {
                feedbackTimer -= Time.deltaTime;
                if (feedbackTimer <= 0f) feedback.text = "";
            }
        }

        void OnDisable()
        {
            pointerId = NoPointer;
            HideTrail();
        }
    }
}
