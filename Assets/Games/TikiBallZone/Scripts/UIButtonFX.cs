using UnityEngine;
using UnityEngine.EventSystems;

namespace TikiBallZone
{
    /// <summary>Memberikan animasi scale hover & tekan yang halus pada tombol UI.</summary>
    public class UIButtonFX : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        public float hoverScale = 1.07f;
        public float pressScale = 0.94f;
        public float speed = 18f;

        bool _hovered;
        bool _pressed;
        float _current = 1f;

        void OnDisable()
        {
            _hovered = false;
            _pressed = false;
            _current = 1f;
            transform.localScale = Vector3.one;
        }

        void Update()
        {
            float target = _pressed ? pressScale : (_hovered ? hoverScale : 1f);
            _current = Mathf.Lerp(_current, target, 1f - Mathf.Exp(-speed * Time.unscaledDeltaTime));
            transform.localScale = Vector3.one * _current;
        }

        public void OnPointerEnter(PointerEventData eventData) { _hovered = true; }
        public void OnPointerExit(PointerEventData eventData) { _hovered = false; _pressed = false; }
        public void OnPointerDown(PointerEventData eventData) { _pressed = true; }
        public void OnPointerUp(PointerEventData eventData) { _pressed = false; }
    }
}
