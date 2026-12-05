using System;
using System.Collections.Generic;
using UnityEngine;

namespace ShokuPan.Game
{
    /// <summary>
    /// Sprites del juego por nombre. Hoy apunta al arte provisional; para pasar al arte final basta
    /// con sobrescribir los PNG o cambiar aquí la referencia de cada nombre.
    /// </summary>
    [CreateAssetMenu(fileName = "ArtLibrary", menuName = "ShokuPan/Biblioteca de arte")]
    public class ArtLibrary : ScriptableObject
    {
        [Serializable]
        public class Entry
        {
            public string name;
            public Sprite sprite;
        }

        public List<Entry> sprites = new List<Entry>();

        Dictionary<string, Sprite> map;
        readonly HashSet<string> warned = new HashSet<string>();

        public Sprite Get(string name)
        {
            if (map == null)
            {
                map = new Dictionary<string, Sprite>();
                for (int i = 0; i < sprites.Count; i++)
                    if (sprites[i] != null && !string.IsNullOrEmpty(sprites[i].name)) map[sprites[i].name] = sprites[i].sprite;
            }

            Sprite sprite;
            if (map.TryGetValue(name, out sprite) && sprite != null) return sprite;
            if (warned.Add(name)) Debug.LogWarning("ArtLibrary: falta el sprite '" + name + "'", this);
            return null;
        }

        public void Set(string name, Sprite sprite)
        {
            for (int i = 0; i < sprites.Count; i++)
            {
                if (sprites[i].name != name) continue;
                sprites[i].sprite = sprite;
                map = null;
                return;
            }
            sprites.Add(new Entry { name = name, sprite = sprite });
            map = null;
        }

        void OnEnable()
        {
            map = null;
        }
    }
}
