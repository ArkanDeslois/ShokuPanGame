using ShokuPan.Core;
using UnityEngine;

namespace ShokuPan.Game
{
    /// <summary>
    /// Datos de balance editables desde el inspector: recetas, familias, ingredientes, estaciones,
    /// mejoras, skills, días y reglas. Cambiar un número aquí cambia el juego sin tocar código.
    /// </summary>
    [CreateAssetMenu(fileName = "GameData", menuName = "ShokuPan/Datos del juego")]
    public class GameDataAsset : ScriptableObject
    {
        // Sin valor inicial a propósito: Unity carga los datos guardados sobre lo que haya, y un valor
        // inicial completo taparía los campos que faltan en un asset viejo (y su versión).
        public GameConfig config;

        /// <summary>Datos de una versión anterior que hay que actualizar.</summary>
        public bool IsOutdated
        {
            get
            {
                return config == null || config.dataVersion < GameConfig.CurrentDataVersion
                       || config.families == null || config.families.Count == 0;
            }
        }

        void Reset()
        {
            config = GameConfig.CreateDefault();
        }

        [ContextMenu("Restaurar las tablas del GDD")]
        public void ResetToGdd()
        {
            config = GameConfig.CreateDefault();
#if UNITY_EDITOR
            UnityEditor.EditorUtility.SetDirty(this);
#endif
        }
    }
}
