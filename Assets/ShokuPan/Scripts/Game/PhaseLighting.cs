using ShokuPan.Core;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ShokuPan.Game
{
    /// <summary>
    /// La luz de la escena cambia con cada fase para avisar sin texto: azul con lámparas cálidas en
    /// la preparación, luz plena con la tienda abierta y naranja de atardecer en el cierre.
    /// </summary>
    public class PhaseLighting : MonoBehaviour
    {
        public Light2D globalLight;
        public Light2D[] lamps;

        [Header("Preparación")]
        public Color prepColor = new Color(0.60f, 0.70f, 1f);
        public float prepIntensity = 0.82f;
        public float prepLamps = 1.1f;

        [Header("Tienda abierta")]
        public Color openColor = Color.white;
        public float openIntensity = 1f;
        public float openLamps = 0f;

        [Header("Cierre")]
        public Color closeColor = new Color(1f, 0.74f, 0.50f);
        public float closeIntensity = 0.95f;
        public float closeLamps = 0.4f;

        [Tooltip("Segundos que tarda en mezclarse la luz al cambiar de fase.")]
        public float blendSeconds = 1.2f;

        public void Apply(Phase phase, float dt, bool instant)
        {
            Color color;
            float intensity;
            float lampIntensity;
            switch (phase)
            {
                case Phase.Prep:
                    color = prepColor;
                    intensity = prepIntensity;
                    lampIntensity = prepLamps;
                    break;
                case Phase.Open:
                    color = openColor;
                    intensity = openIntensity;
                    lampIntensity = openLamps;
                    break;
                default:
                    color = closeColor;
                    intensity = closeIntensity;
                    lampIntensity = closeLamps;
                    break;
            }

            float k = instant || blendSeconds <= 0f ? 1f : 1f - Mathf.Exp(-3f * dt / blendSeconds);

            if (globalLight != null)
            {
                globalLight.color = Color.Lerp(globalLight.color, color, k);
                globalLight.intensity = Mathf.Lerp(globalLight.intensity, intensity, k);
            }

            if (lamps == null) return;
            for (int i = 0; i < lamps.Length; i++)
            {
                if (lamps[i] == null) continue;
                lamps[i].intensity = Mathf.Lerp(lamps[i].intensity, lampIntensity, k);
            }
        }
    }
}
