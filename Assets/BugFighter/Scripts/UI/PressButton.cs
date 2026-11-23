using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BugFighter
{
    /// <summary>Touch button with separate down / up / click callbacks (hold-to-block needs down and up).</summary>
    [RequireComponent(typeof(Image))]
    public sealed class PressButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
    {
        public Action Down;
        public Action Up;
        public Action Click;
        public TextMeshProUGUI Label;

        Image image;
        Color baseColor;
        bool colorCached;
        bool interactable = true;
        bool pressed;

        void Awake()
        {
            CacheColor();
        }

        void CacheColor()
        {
            if (colorCached) return;
            image = GetComponent<Image>();
            baseColor = image.color;
            colorCached = true;
        }

        public bool IsPressed
        {
            get { return pressed; }
        }

        public void SetColor(Color color)
        {
            CacheColor();
            baseColor = color;
            image.color = pressed ? color * 0.65f : color;
        }

        public void SetInteractable(bool value)
        {
            CacheColor();
            interactable = value;
            Color c = baseColor;
            c.a = value ? baseColor.a : baseColor.a * 0.45f;
            image.color = c;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (!interactable) return;
            pressed = true;
            Color c = baseColor * 0.65f;
            c.a = baseColor.a;
            image.color = c;
            if (Down != null) Down();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!pressed) return;
            pressed = false;
            image.color = baseColor;
            if (Up != null) Up();
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (!interactable) return;
            if (Click != null) Click();
        }

        void OnDisable()
        {
            if (!pressed) return;
            pressed = false;
            if (colorCached) image.color = baseColor;
            if (Up != null) Up();
        }
    }
}
