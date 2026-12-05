using ShokuPan.Core;
using UnityEngine;
using UnityEngine.UI;

namespace ShokuPan.Game
{
    /// <summary>
    /// El anillo de tres estados del GDD: blanco mientras se llena, verde cuando está listo y rojo
    /// vaciándose cuando el producto se echa a perder. De color plano y nítido, fuera del estilo pixel.
    /// </summary>
    public class RingView
    {
        readonly RectTransform root;
        readonly Image fill;
        float punch;

        public RingView(RectTransform parent, Sprite ring, Sprite ringBack, float size)
        {
            root = UiFactory.Rect("Ring", parent);
            UiFactory.Place(root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * size);

            Image back = UiFactory.Image("Back", root, ringBack, Palette.RingBack);
            UiFactory.Stretch((RectTransform)back.transform);

            fill = UiFactory.Image("Fill", root, ring, Palette.RingFilling);
            UiFactory.Stretch((RectTransform)fill.transform);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Radial360;
            fill.fillOrigin = (int)Image.Origin360.Top;
            fill.fillClockwise = true;

            root.gameObject.SetActive(false);
        }

        public void SetWorldPosition(Vector2 world)
        {
            root.anchoredPosition = world * KitchenView.UiScale;
        }

        public Vector2 WorldPosition
        {
            get { return root.anchoredPosition / KitchenView.UiScale; }
        }

        /// <summary>"Pop" del anillo cuando se completa.</summary>
        public void Punch()
        {
            punch = 1f;
        }

        public void Show(RingState state, float fraction, float time)
        {
            bool visible = state == RingState.Filling || state == RingState.Ready || state == RingState.Spoiling;
            if (root.gameObject.activeSelf != visible) root.gameObject.SetActive(visible);
            if (!visible) return;

            float scale = 1f;
            switch (state)
            {
                case RingState.Filling:
                    fill.color = Palette.RingFilling;
                    fill.fillAmount = fraction;
                    break;
                case RingState.Ready:
                    fill.color = Palette.RingReady;
                    fill.fillAmount = 1f;
                    scale = 1f + 0.07f * Mathf.Sin(time * 6f);
                    break;
                case RingState.Spoiling:
                    fill.color = Palette.RingSpoiling;
                    fill.fillAmount = fraction;
                    scale = 1f + 0.12f * Mathf.Abs(Mathf.Sin(time * 10f));
                    break;
            }
            if (punch > 0f)
            {
                scale *= 1f + 0.45f * Mathf.Sin(punch * Mathf.PI) * punch;
                punch = Mathf.Max(0f, punch - Time.deltaTime * 4f);
            }
            root.localScale = new Vector3(scale, scale, 1f);
        }

        public void Hide()
        {
            if (root.gameObject.activeSelf) root.gameObject.SetActive(false);
        }

        public void Destroy()
        {
            if (root != null) Object.Destroy(root.gameObject);
        }
    }
}
