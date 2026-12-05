using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ShokuPan.Game
{
    /// <summary>Respuesta al tocar un botón: se hunde al apretar y rebota al soltar.</summary>
    public class ButtonJuice : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        Selectable selectable;

        void Awake()
        {
            selectable = GetComponent<Selectable>();
        }

        bool Active
        {
            get { return selectable == null || selectable.IsInteractable(); }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (Active) Juice.Squash(transform, 0.9f, 0.9f, 0.12f);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (Active) Juice.Punch(transform, 0.1f, 0.2f);
        }
    }
}
