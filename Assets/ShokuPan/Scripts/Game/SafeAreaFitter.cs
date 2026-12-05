using UnityEngine;

namespace ShokuPan.Game
{
    /// <summary>Ajusta un panel al área segura de la pantalla (muescas y bordes redondeados).</summary>
    [RequireComponent(typeof(RectTransform))]
    public class SafeAreaFitter : MonoBehaviour
    {
        Rect applied;
        int width;
        int height;

        void OnEnable()
        {
            Apply();
        }

        void Update()
        {
            if (Screen.safeArea != applied || Screen.width != width || Screen.height != height) Apply();
        }

        void Apply()
        {
            width = Screen.width;
            height = Screen.height;
            applied = Screen.safeArea;
            if (width <= 0 || height <= 0) return;

            var rt = (RectTransform)transform;
            rt.anchorMin = new Vector2(applied.xMin / width, applied.yMin / height);
            rt.anchorMax = new Vector2(applied.xMax / width, applied.yMax / height);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
