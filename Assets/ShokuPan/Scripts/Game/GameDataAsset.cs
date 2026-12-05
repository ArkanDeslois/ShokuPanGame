using ShokuPan.Core;
using UnityEngine;

namespace ShokuPan.Game
{
    /// <summary>
    /// Datos de balance editables desde el inspector: recetas, ingredientes, estaciones, mejoras,
    /// skills, días y reglas. Cambiar un número aquí cambia el juego sin tocar código.
    /// </summary>
    [CreateAssetMenu(fileName = "GameData", menuName = "ShokuPan/Datos del juego")]
    public class GameDataAsset : ScriptableObject
    {
        public GameConfig config = GameConfig.CreateDefault();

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
