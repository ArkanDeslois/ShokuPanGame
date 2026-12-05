using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ShokuPan.Game
{
    /// <summary>
    /// Joystick flotante: aparece donde se pone el pulgar. Ocupa toda la pantalla por detrás del resto
    /// de la interfaz; cuando hay un menú abierto, el menú recibe los toques y el joystick no.
    /// </summary>
    public class JoystickView : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler,
                                IInitializePotentialDragHandler
    {
        public RectTransform baseRing;
        public RectTransform knob;
        [Tooltip("Recorrido del pulgar hasta el borde, en unidades del canvas (360 de ancho).")]
        public float radius = 46f;

        /// <summary>Vector del joystick, magnitud de 0 a 1.</summary>
        public Vector2 Value { get; private set; }
        public bool Held { get; private set; }

        RectTransform area;
        Vector2 origin;
        int pointerId;

        public void Build(Sprite circle)
        {
            // Zona táctil invisible que cubre la pantalla. Lleva un alfa mínimo (no cero) para que
            // el canvas no la descarte y siga recibiendo los toques.
            var touch = gameObject.GetComponent<Image>();
            if (touch == null) touch = gameObject.AddComponent<Image>();
            touch.color = new Color(0f, 0f, 0f, 0.004f);
            touch.raycastTarget = true;

            Image ring = UiFactory.Image("Base", transform, circle, new Color(1f, 1f, 1f, 0.22f));
            baseRing = (RectTransform)ring.transform;
            UiFactory.Place(baseRing, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * radius * 2.4f);

            Image stick = UiFactory.Image("Knob", transform, circle, new Color(1f, 1f, 1f, 0.6f));
            knob = (RectTransform)stick.transform;
            UiFactory.Place(knob, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * radius * 1.1f);

            baseRing.gameObject.SetActive(false);
            knob.gameObject.SetActive(false);
        }

        void Awake()
        {
            area = (RectTransform)transform;
        }

        void OnDisable()
        {
            Release();
        }

        /// <summary>Sin umbral de arrastre: el panadero responde desde el primer píxel.</summary>
        public void OnInitializePotentialDrag(PointerEventData e)
        {
            e.useDragThreshold = false;
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (Held) return;
            if (!Local(e, out origin)) return;

            Held = true;
            pointerId = e.pointerId;
            Value = Vector2.zero;
            if (baseRing != null)
            {
                baseRing.anchoredPosition = origin;
                baseRing.gameObject.SetActive(true);
            }
            if (knob != null)
            {
                knob.anchoredPosition = origin;
                knob.gameObject.SetActive(true);
            }
        }

        public void OnDrag(PointerEventData e)
        {
            if (!Held || e.pointerId != pointerId) return;
            Vector2 now;
            if (!Local(e, out now)) return;

            Vector2 delta = Vector2.ClampMagnitude(now - origin, radius);
            Value = delta / radius;
            if (knob != null) knob.anchoredPosition = origin + delta;
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (!Held || e.pointerId != pointerId) return;
            Release();
        }

        public void Release()
        {
            Held = false;
            Value = Vector2.zero;
            if (baseRing != null) baseRing.gameObject.SetActive(false);
            if (knob != null) knob.gameObject.SetActive(false);
        }

        bool Local(PointerEventData e, out Vector2 point)
        {
            if (area == null) area = (RectTransform)transform;
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(area, e.position, e.pressEventCamera, out point);
        }
    }
}
