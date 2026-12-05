using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace ShokuPan.Game
{
    /// <summary>Atajos para armar interfaz por código (en el editor al generar la escena y en juego).</summary>
    public static class UiFactory
    {
        /// <summary>Tipografía de todo el juego (monogram); null = la de TextMeshPro por defecto.</summary>
        public static TMP_FontAsset Font;
        /// <summary>Material de la tipografía con contorno, para textos sobre fondos cargados.</summary>
        public static Material OutlineMaterial;
        /// <summary>
        /// Los tamaños del código están pensados para LiberationSans; monogram tiene las mayúsculas
        /// más bajas, así que se agrandan con este factor para que se lean igual.
        /// </summary>
        public static float FontSizeScale = 1f;

        public static void UseFont(ArtLibrary art)
        {
            Font = art != null ? art.font : null;
            OutlineMaterial = art != null ? art.fontOutline : null;
            FontSizeScale = Font != null ? art.fontSizeScale : 1f;
        }

        /// <summary>Le pone contorno oscuro al texto (comparte un solo material, no rompe el batching).</summary>
        public static void Outline(TMP_Text label)
        {
            if (OutlineMaterial != null && label != null) label.fontSharedMaterial = OutlineMaterial;
        }
        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            go.layer = parent != null ? parent.gameObject.layer : 0;
            return rt;
        }

        public static Image Image(string name, Transform parent, Sprite sprite, Color color, bool sliced = false)
        {
            RectTransform rt = Rect(name, parent);
            var image = rt.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            if (sliced && sprite != null) image.type = UnityEngine.UI.Image.Type.Sliced;
            return image;
        }

        public static TextMeshProUGUI Text(string name, Transform parent, string text, float size, Color color,
                                           TextAlignmentOptions align = TextAlignmentOptions.Center,
                                           FontStyles style = FontStyles.Normal)
        {
            RectTransform rt = Rect(name, parent);
            var label = rt.gameObject.AddComponent<TextMeshProUGUI>();
            if (Font != null) label.font = Font;
            label.text = text;
            label.fontSize = size * FontSizeScale;
            label.color = color;
            label.alignment = align;
            // La fuente pixel no tiene negrita; la simulada se ve borrosa, así que se omite.
            label.fontStyle = Font != null ? style & ~FontStyles.Bold : style;
            label.raycastTarget = false;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.overflowMode = TextOverflowModes.Overflow;
            return label;
        }

        public static Button Button(string name, Transform parent, Sprite background, string label, float fontSize,
                                    Color backgroundColor, Color labelColor, UnityAction onClick = null)
        {
            Image image = Image(name, parent, background, backgroundColor, true);
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 1f, 1f, 0.92f);
            colors.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(1f, 1f, 1f, 0.45f);
            button.colors = colors;
            var navigation = button.navigation;
            navigation.mode = Navigation.Mode.None;
            button.navigation = navigation;
            if (onClick != null) button.onClick.AddListener(onClick);
            image.gameObject.AddComponent<ButtonJuice>();

            TextMeshProUGUI text = Text("Label", image.transform, label, fontSize, labelColor, TextAlignmentOptions.Center, FontStyles.Bold);
            Stretch((RectTransform)text.transform);
            return button;
        }

        /// <summary>Ocupa todo el padre, con márgenes opcionales.</summary>
        public static void Stretch(RectTransform rt, float left = 0f, float right = 0f, float top = 0f, float bottom = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }

        /// <summary>Tamaño fijo anclado a un punto del padre.</summary>
        public static void Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
        }

        /// <summary>Banda horizontal: ocupa el ancho del padre y se ancla arriba o abajo.</summary>
        public static void Band(RectTransform rt, bool top, float offset, float height, float left = 0f, float right = 0f)
        {
            float y = top ? 1f : 0f;
            rt.anchorMin = new Vector2(0f, y);
            rt.anchorMax = new Vector2(1f, y);
            rt.pivot = new Vector2(0.5f, y);
            rt.offsetMin = new Vector2(left, 0f);
            rt.offsetMax = new Vector2(-right, 0f);
            rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, top ? -offset : offset);
            rt.sizeDelta = new Vector2(rt.sizeDelta.x, height);
        }

        public static void Clear(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                GameObject child = parent.GetChild(i).gameObject;
                if (Application.isPlaying)
                {
                    // Destroy espera al final del frame; se desactiva ya para que no cuente en el layout.
                    child.SetActive(false);
                    Object.Destroy(child);
                }
                else Object.DestroyImmediate(child);
            }
        }
    }
}
