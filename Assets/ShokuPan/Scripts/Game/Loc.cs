using System;
using UnityEngine;

namespace ShokuPan.Game
{
    public enum Language
    {
        Spanish = 0,
        English = 1
    }

    /// <summary>
    /// Idioma del juego. Los textos viven en Texts (y los de los datos, en GameData con su versión
    /// en inglés); aquí solo se elige cuál mostrar y se avisa a las vistas cuando cambia.
    /// </summary>
    public static class Loc
    {
        public static Language Current { get; private set; }

        /// <summary>Cambió el idioma: las vistas vuelven a escribir sus textos.</summary>
        public static event Action Changed;

        public static bool English { get { return Current == Language.English; } }

        /// <summary>El texto en el idioma actual.</summary>
        public static string T(string es, string en)
        {
            return Current == Language.English ? en : es;
        }

        /// <summary>Como T, pero si falta la traducción queda el español (para los datos editables).</summary>
        public static string Pick(string es, string en)
        {
            return Current == Language.English && !string.IsNullOrEmpty(en) ? en : es ?? "";
        }

        public static void Set(Language language)
        {
            if (language == Current) return;
            Current = language;
            if (Changed != null) Changed();
        }

        /// <summary>El del teléfono: español si está en español, si no inglés.</summary>
        public static Language SystemDefault()
        {
            switch (Application.systemLanguage)
            {
                case SystemLanguage.Spanish:
                case SystemLanguage.Catalan:
                case SystemLanguage.Basque:
                    return Language.Spanish;
                default:
                    return Language.English;
            }
        }

        public static string NativeName(Language language)
        {
            return language == Language.English ? "English" : "Español";
        }
    }
}
