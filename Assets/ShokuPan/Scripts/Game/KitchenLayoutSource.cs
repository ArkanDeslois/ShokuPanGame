using System.Collections.Generic;
using ShokuPan.Core;
using UnityEngine;

namespace ShokuPan.Game
{
    /// <summary>Arma la distribución que usa la simulación a partir de los objetos de la escena.</summary>
    public class KitchenLayoutSource : MonoBehaviour
    {
        [Tooltip("Centro del piso caminable (posición de los pies del panadero).")]
        public Vector2 walkCenter;
        public Vector2 walkSize = new Vector2(6.5f, 9.25f);
        public Transform playerStart;
        public Transform customerEntry;
        public List<Transform> queueSpots = new List<Transform>();
        public List<StationView> stations = new List<StationView>();

        public KitchenLayout Build()
        {
            var layout = new KitchenLayout();
            layout.walkArea = RectF.FromCenter(new Vec2(walkCenter.x, walkCenter.y), walkSize.x, walkSize.y);
            layout.playerStart = playerStart != null ? ToVec(playerStart.position) : layout.walkArea.Center;
            layout.customerEntry = customerEntry != null ? ToVec(customerEntry.position) : new Vec2(0f, -12f);

            for (int i = 0; i < queueSpots.Count; i++)
                if (queueSpots[i] != null) layout.queueSpots.Add(ToVec(queueSpots[i].position));

            for (int i = 0; i < stations.Count; i++)
                if (stations[i] != null) layout.stations.Add(stations[i].ToPlacement());

            return layout;
        }

        static Vec2 ToVec(Vector3 v)
        {
            return new Vec2(v.x, v.y);
        }

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.75f, 0.2f, 0.9f);
            Gizmos.DrawWireCube(walkCenter, walkSize);
        }
    }
}
