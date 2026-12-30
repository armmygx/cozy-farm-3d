using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace CozyFarm
{
    /// <summary>
    /// ปรับขอบเขต UI อัตโนมัติตาม Safe Area ของมือถือแนวนอน (รองรับรอยบาก iPhone / กล้องหน้า Android)
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class CozySafeAreaPanel : MonoBehaviour
    {
        private RectTransform _rect;
        private Rect _lastSafeArea;
        private Vector2Int _lastScreenSize;

        private void Awake()
        {
            _rect = GetComponent<RectTransform>();
            ApplySafeArea();
        }

        private void Update()
        {
            if (_lastSafeArea != Screen.safeArea || _lastScreenSize.x != Screen.width || _lastScreenSize.y != Screen.height)
                ApplySafeArea();
        }

        private void ApplySafeArea()
        {
            Rect sa = Screen.safeArea;
            _lastSafeArea = sa;
            _lastScreenSize = new Vector2Int(Screen.width, Screen.height);

            if (Screen.width <= 0 || Screen.height <= 0) return;

            Vector2 anchorMin = sa.position;
            Vector2 anchorMax = sa.position + sa.size;
            anchorMin.x /= Screen.width;
            anchorMin.y /= Screen.height;
            anchorMax.x /= Screen.width;
            anchorMax.y /= Screen.height;

            _rect.anchorMin = anchorMin;
            _rect.anchorMax = anchorMax;
            _rect.offsetMin = Vector2.zero;
            _rect.offsetMax = Vector2.zero;
        }
    }

    /// <summary>
    /// จอยสติ๊กแบบลอยตัวขนาดเล็กโปร่งใส (Floating Translucent Virtual Joystick)
    /// - ขนาดเล็กกะทัดรัด สีจางสบายตา ไม่บังฉาก
    /// - ย้ายไปตรงจุดที่นิ้วแตะทันที และฐานจอยขยับตามนิ้วเวลาลากไกล
    /// - หากแตะสั้นๆ ในโหมด "ทั้งสองแบบ" จะส่งต่อให้ระบบจิ้มเดิน/ทำฟาร์มอัตโนมัติ
    /// </summary>
    public class CozyVirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public RectTransform zoneRect;
        public RectTransform baseRect;
        public RectTransform handleRect;
        public CanvasGroup visualGroup;
        public float maxRadius = 38f;
        public float idleAlpha = 0.22f;
        public float activeAlpha = 0.44f;

        public Action<Vector2> onQuickTapPassthrough;

        public Vector2 InputVector { get; private set; }
        public bool IsDragging { get; private set; }

        private int _activePointerId = int.MinValue;
        private Vector2 _downScreenPos;
        private float _downTime;
        private bool _movedBeyondTap;

        private void Awake()
        {
            if (zoneRect == null) zoneRect = GetComponent<RectTransform>();
            ResetToIdle();
        }

        private void OnEnable()
        {
            ApplySettingsScale();
            ResetToIdle();
            CozySettings.OnChanged += ApplySettingsScale;
        }

        private void OnDisable()
        {
            CozySettings.OnChanged -= ApplySettingsScale;
            ResetToIdle();
        }

        public void ApplySettingsScale()
        {
            float baseDia = CozySettings.JoystickSize == 0 ? 92f : (CozySettings.JoystickSize == 2 ? 136f : 110f);
            float knobDia = baseDia * 0.42f;
            maxRadius = baseDia * 0.36f;
            if (baseRect != null) baseRect.sizeDelta = new Vector2(baseDia, baseDia);
            if (handleRect != null) handleRect.sizeDelta = new Vector2(knobDia, knobDia);
            if (!IsDragging) PlaceAtRestCorner();
        }

        private void PlaceAtRestCorner()
        {
            if (zoneRect == null || baseRect == null) return;
            Rect r = zoneRect.rect;
            if (r.width > 10f && r.height > 10f)
                baseRect.anchoredPosition = new Vector2(-r.width * 0.5f + 98f, -r.height * 0.5f + 92f);
            else
                baseRect.anchoredPosition = new Vector2(-240f, -180f);
        }

        private void ResetToIdle()
        {
            _activePointerId = int.MinValue;
            IsDragging = false;
            InputVector = Vector2.zero;
            if (handleRect != null) handleRect.anchoredPosition = Vector2.zero;
            if (visualGroup != null) visualGroup.alpha = idleAlpha;
            PlaceAtRestCorner();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_activePointerId != int.MinValue) return;
            if (zoneRect == null || baseRect == null || handleRect == null) return;

            _activePointerId = eventData.pointerId;
            _downScreenPos = eventData.position;
            _downTime = Time.unscaledTime;
            _movedBeyondTap = false;
            IsDragging = true;
            InputVector = Vector2.zero;

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(zoneRect, eventData.position, eventData.pressEventCamera, out Vector2 localPt))
            {
                baseRect.anchoredPosition = localPt;
            }
            handleRect.anchoredPosition = Vector2.zero;
            if (visualGroup != null) visualGroup.alpha = activeAlpha;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != _activePointerId) return;
            if (zoneRect == null || baseRect == null || handleRect == null) return;

            if ((eventData.position - _downScreenPos).sqrMagnitude > 144f)
                _movedBeyondTap = true;

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(zoneRect, eventData.position, eventData.pressEventCamera, out Vector2 localPt))
            {
                Vector2 delta = localPt - baseRect.anchoredPosition;
                float dist = delta.magnitude;
                if (dist > maxRadius)
                {
                    // ฐานจอยขยับตามนิ้วอย่างนุ่มนวลเวลาลากเกินรัศมี
                    Vector2 dir = delta / dist;
                    baseRect.anchoredPosition = localPt - dir * maxRadius;
                    delta = dir * maxRadius;
                }
                handleRect.anchoredPosition = delta;
                InputVector = delta / Mathf.Max(1f, maxRadius);
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != _activePointerId) return;
            bool wasQuickTap = !_movedBeyondTap && (Time.unscaledTime - _downTime) < 0.25f;
            Vector2 pos = eventData.position;
            ResetToIdle();

            if (wasQuickTap && CozySettings.ControlMode == CozyControlMode.Both)
                onQuickTapPassthrough?.Invoke(pos);
        }

        public void OnPointerCancel(PointerEventData eventData)
        {
            if (eventData.pointerId != _activePointerId) return;
            ResetToIdle();
        }
    }

    /// <summary>
    /// ตัวรับสัมผัสหน้าจอ 3D สำหรับระบบ "จิ้มเดิน + ปาดนิ้วปลูก/รดน้ำ/เก็บผัก"
    /// </summary>
    public class CozyViewportTouchCatcher : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public Action<Vector2, bool> onScreenTouch;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (CozySettings.ControlMode == CozyControlMode.Joystick) return;
            onScreenTouch?.Invoke(eventData.position, false);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (CozySettings.ControlMode == CozyControlMode.Joystick) return;
            onScreenTouch?.Invoke(eventData.position, true);
        }

        public void OnPointerUp(PointerEventData eventData) { }
    }
}
