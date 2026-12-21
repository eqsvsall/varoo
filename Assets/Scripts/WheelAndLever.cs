using UnityEngine;
using UnityEngine.EventSystems;

namespace Frenix
{
    /// <summary>
    /// Setir yang bisa diputar penuh 360° (dan sedikit lebih, sampai 540° untuk rasa).
    /// Satu putaran penuh = kemudi penuh. Dilepas, setir kembali ke tengah.
    /// </summary>
    public class SteeringWheelUI : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public RectTransform visual;
        public const float MaxAngle = 540f;
        public const float FullLock = 360f;

        /// <summary>Sudut setir, searah jarum jam positif (derajat).</summary>
        public float angle;
        public bool Held { get; private set; }
        public float Value { get { return Mathf.Clamp(angle / FullLock, -1f, 1f); } }

        RectTransform rt;
        float lastPointer;

        void Awake() { rt = (RectTransform)transform; }

        bool Pointer(PointerEventData e, out float deg)
        {
            deg = 0f;
            Vector2 lp;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, e.position, null, out lp)) return false;
            if (lp.magnitude < 25f) return false;
            deg = Mathf.Atan2(lp.y, lp.x) * Mathf.Rad2Deg;
            return true;
        }

        public void OnPointerDown(PointerEventData e)
        {
            Held = true;
            float a;
            if (Pointer(e, out a)) lastPointer = a;
        }

        public void OnDrag(PointerEventData e)
        {
            float a;
            if (!Pointer(e, out a)) return;
            float d = Mathf.DeltaAngle(lastPointer, a); // berlawanan jarum jam positif
            lastPointer = a;
            angle = Mathf.Clamp(angle - d, -MaxAngle, MaxAngle);
        }

        public void OnPointerUp(PointerEventData e) { Held = false; }

        void Update()
        {
            if (!Held) angle = Mathf.MoveTowards(angle, 0f, (140f + Mathf.Abs(angle) * 1.3f) * Time.unscaledDeltaTime);
            if (visual != null) visual.localRotation = Quaternion.Euler(0f, 0f, -angle);
        }
    }

    /// <summary>Tuas gas: atas = maju, bawah = mundur, tengah = netral. Tuas tetap di posisinya saat dilepas.</summary>
    public class ThrottleLeverUI : MonoBehaviour, IPointerDownHandler, IDragHandler
    {
        public RectTransform handle;
        public float Value { get; private set; }
        RectTransform rt;

        void Awake() { rt = (RectTransform)transform; }

        void Set(PointerEventData e)
        {
            Vector2 lp;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, e.position, null, out lp)) return;
            float half = rt.rect.height * 0.5f - 50f;
            float v = Mathf.Clamp(lp.y / half, -1f, 1f);
            if (Mathf.Abs(v) < 0.09f) v = 0f;
            Value = v;
        }

        public void OnPointerDown(PointerEventData e) { Set(e); }
        public void OnDrag(PointerEventData e) { Set(e); }

        public void Neutral() { Value = 0f; }

        void Update()
        {
            if (handle != null)
            {
                float half = rt.rect.height * 0.5f - 50f;
                handle.anchoredPosition = new Vector2(0f, Value * half);
            }
        }
    }
}
