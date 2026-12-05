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

        [Header("Tipografía")]
        [Tooltip("monogram (CC0): fuente pixel redondeada, en todo el juego.")]
        public TMPro.TMP_FontAsset font;
        [Tooltip("La misma fuente con contorno oscuro, para textos sobre el mundo.")]
        public Material fontOutline;
        [Tooltip("Multiplica los tamaños de texto del código (pensados para LiberationSans).")]
        public float fontSizeScale = 1.6f;

        Dictionary<string, Sprite> map;
        readonly HashSet<string> warned = new HashSet<string>();

        public Sprite Get(string name)
        {
            Sprite sprite = TryGet(name);
            if (sprite == null && warned.Add(name)) Debug.LogWarning("ArtLibrary: falta el sprite '" + name + "'", this);
            return sprite;
        }

        /// <summary>Como Get, pero sin avisar si falta (para arte opcional, como el pan de una receta nueva).</summary>
        public Sprite TryGet(string name)
        {
            if (map == null)
            {
                map = new Dictionary<string, Sprite>();
                for (int i = 0; i < sprites.Count; i++)
                    if (sprites[i] != null && !string.IsNullOrEmpty(sprites[i].name)) map[sprites[i].name] = sprites[i].sprite;
            }

            Sprite sprite;
            return name != null && map.TryGetValue(name, out sprite) ? sprite : null;
        }

        /// <summary>Pan de la receta; si no tiene arte propio, null (se usa el pan genérico teñido).</summary>
        public Sprite Bread(string recipeId)
        {
            return string.IsNullOrEmpty(recipeId) ? null : TryGet("bread_" + recipeId);
        }

        /// <summary>Relleno cocido de la plancha; si no tiene arte propio, el chorizo.</summary>
        public Sprite Filling(string fillingId)
        {
            return TryGet("filling_" + fillingId) ?? TryGet("filling_chorizo");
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
