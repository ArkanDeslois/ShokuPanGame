using ShokuPan.Core;
using UnityEngine;

namespace ShokuPan.Game
{
    /// <summary>
    /// Una estación de la panadería en la escena. La simulación toma de aquí dónde está el mueble y
    /// cuál es su zona de activación, así que se puede reacomodar la cocina moviendo objetos.
    /// </summary>
    public class StationView : MonoBehaviour
    {
        public StationType type;
        [Tooltip("Puesto dentro del tipo. En el moldeado, el puesto N es la receta N (por día de desbloqueo).")]
        public int index;
        [Tooltip("Tamaño del mueble en unidades de mundo (16 px = 1).")]
        public Vector2 bodySize = Vector2.one;
        [Tooltip("Centro de la zona de activación, relativo al centro del mueble.")]
        public Vector2 zoneOffset;
        [Tooltip("Tamaño de la zona del piso donde el panadero queda frente a la estación.")]
        public Vector2 zoneSize = Vector2.one;
        public SpriteRenderer body;

        public StationPlacement ToPlacement()
        {
            Vector2 center = transform.position;
            return new StationPlacement
            {
                type = type,
                index = index,
                body = RectF.FromCenter(new Vec2(center.x, center.y), bodySize.x, bodySize.y),
                zone = RectF.FromCenter(new Vec2(center.x + zoneOffset.x, center.y + zoneOffset.y), zoneSize.x, zoneSize.y)
            };
        }

        void OnDrawGizmos()
        {
            Vector3 center = transform.position;
            Gizmos.color = new Color(1f, 1f, 1f, 0.6f);
            Gizmos.DrawWireCube(center, bodySize);
            Gizmos.color = new Color(0.3f, 0.85f, 0.4f, 0.9f);
            Gizmos.DrawWireCube(center + (Vector3)zoneOffset, zoneSize);
        }
    }
}
