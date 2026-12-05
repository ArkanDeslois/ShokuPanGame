using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ShokuPan.Game
{
    /// <summary>Ventana corta con la que se enseña cada novedad (tutorial, receta nueva, cliente VIP).</summary>
    public class PopupView : MonoBehaviour
    {
        public GameObject root;
        public TextMeshProUGUI titleText;
        public TextMeshProUGUI bodyText;
        public Image icon;
        public Button okButton;

        Action onOk;

        public bool IsOpen { get { return root != null && root.activeSelf; } }

        /// <summary>Arma la jerarquía (se llama al generar la escena, en el editor).</summary>
        public void Build(ArtLibrary art)
        {
            Sprite panel = art.Get("panel");

            Image dim = UiFactory.Image("Novedad", transform, art.Get("white"), Palette.Dim);
            dim.raycastTarget = true;   // tapa el joystick mientras está abierta
            UiFactory.Stretch((RectTransform)dim.transform);
            root = dim.gameObject;

            Image card = UiFactory.Image("Tarjeta", dim.transform, panel, Palette.Paper, true);
            UiFactory.Place((RectTransform)card.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(304f, 290f));

            Image band = UiFactory.Image("Banda", card.transform, panel, Palette.Orange, true);
            UiFactory.Band((RectTransform)band.transform, true, 0f, 44f);
            titleText = UiFactory.Text("Titulo", band.transform, "", 17f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            UiFactory.Stretch(titleText.rectTransform, 8f, 8f);

            icon = UiFactory.Image("Icono", card.transform, art.Get("bread"), Color.white);
            icon.preserveAspect = true;
            UiFactory.Place((RectTransform)icon.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -50f), new Vector2(64f, 64f));

            bodyText = UiFactory.Text("Texto", card.transform, "", 13f, Palette.Ink, TextAlignmentOptions.Top);
            RectTransform body = bodyText.rectTransform;
            body.anchorMin = new Vector2(0f, 0f);
            body.anchorMax = new Vector2(1f, 1f);
            body.offsetMin = new Vector2(16f, 56f);
            body.offsetMax = new Vector2(-16f, -120f);

            okButton = UiFactory.Button("Listo", card.transform, panel, "¡Vamos!", 16f, Palette.Orange, Color.white);
            UiFactory.Place((RectTransform)okButton.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(150f, 38f));

            root.SetActive(false);
        }

        void Awake()
        {
            if (okButton != null) okButton.onClick.AddListener(Confirm);
        }

        public void Show(string title, string body, Sprite iconSprite, Color iconColor, Action onOk)
        {
            this.onOk = onOk;
            titleText.text = title;
            bodyText.text = body;
            icon.enabled = iconSprite != null;
            icon.sprite = iconSprite;
            icon.color = iconColor;
            root.SetActive(true);
        }

        public void Hide()
        {
            onOk = null;
            if (root != null) root.SetActive(false);
        }

        public void Confirm()
        {
            Action action = onOk;
            Hide();
            if (action != null) action();
        }
    }
}
