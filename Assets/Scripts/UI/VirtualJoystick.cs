using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace TankOne
{
    /// <summary>
    /// Reusable touch/mouse virtual joystick supporting full 2D aiming or horizontal movement.
    /// </summary>
    public class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] private RectTransform background;
        [SerializeField] private RectTransform knob;
        [SerializeField] private float handleRange = 48f;
        [SerializeField] private bool horizontalOnly;

        public Vector2 Value { get; private set; }
        public event Action<Vector2> OnValueChanged;

        private Canvas _rootCanvas;

        public void Configure(RectTransform bg, RectTransform k, float range, bool horizOnly)
        {
            background = bg;
            knob = k;
            handleRange = range;
            horizontalOnly = horizOnly;
        }

        private void Awake()
        {
            _rootCanvas = GetComponentInParent<Canvas>();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            UpdateKnob(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            UpdateKnob(eventData);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            Value = Vector2.zero;
            if (knob != null) knob.anchoredPosition = Vector2.zero;
            OnValueChanged?.Invoke(Value);
        }

        private void UpdateKnob(PointerEventData eventData)
        {
            if (background == null) return;
            if (_rootCanvas == null) _rootCanvas = GetComponentInParent<Canvas>();

            Camera cam = _rootCanvas != null && _rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay
                ? _rootCanvas.worldCamera
                : null;

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(background, eventData.position, cam, out Vector2 localPt))
                return;

            float maxRadius = Mathf.Max(20f, background.rect.width * 0.42f);
            Vector2 normalized = localPt / maxRadius;
            if (horizontalOnly) normalized.y = 0f;

            if (normalized.magnitude > 1f) normalized.Normalize();

            Value = normalized;
            if (knob != null) knob.anchoredPosition = normalized * handleRange;
            OnValueChanged?.Invoke(Value);
        }
    }
}
