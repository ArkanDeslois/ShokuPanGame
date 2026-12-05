using System;
using UnityEngine;

namespace ShokuPan.Game
{
    /// <summary>
    /// Ajustes del jugador: idioma, música, efectos de sonido y vibración. Son del teléfono, no de la
    /// partida, así que van en PlayerPrefs y no en el guardado (borrar la partida no los cambia).
    /// El volumen va por niveles, de 0 (apagado) a MaxLevel, como las barritas del menú.
    /// </summary>
    public static class GameSettings
    {
        public const int MaxLevel = 5;
        public const int DefaultMusicLevel = 4;
        public const int DefaultSfxLevel = 5;

        const string LanguageKey = "shokupan.language";
        const string MusicKey = "shokupan.music";
        const string SfxKey = "shokupan.sfx";
        const string HapticsKey = "shokupan.haptics";

        public static int MusicLevel { get; private set; }
        public static int SfxLevel { get; private set; }
        public static bool Haptics { get; private set; }
        public static Language Language { get { return Loc.Current; } }

        /// <summary>Falso en las pruebas: los ajustes que cambien no quedan guardados en el editor.</summary>
        public static bool Persist { get; private set; }

        /// <summary>Cambió el volumen o la vibración (el idioma avisa por Loc.Changed).</summary>
        public static event Action Changed;

        public static float MusicVolume { get { return MusicLevel / (float)MaxLevel; } }
        public static float SfxVolume { get { return SfxLevel / (float)MaxLevel; } }

        static int musicBeforeMute = DefaultMusicLevel;
        static int sfxBeforeMute = DefaultSfxLevel;

        static GameSettings()
        {
            MusicLevel = DefaultMusicLevel;
            SfxLevel = DefaultSfxLevel;
            Haptics = true;
        }

        /// <summary>
        /// Lee los ajustes guardados. Sin persist (las pruebas) se usan los de fábrica, con el idioma
        /// pedido o el del teléfono.
        /// </summary>
        public static void Load(bool persist, Language? forcedLanguage = null)
        {
            Persist = persist;
            Language language = forcedLanguage ?? Loc.SystemDefault();
            int music = DefaultMusicLevel;
            int sfx = DefaultSfxLevel;
            bool haptics = true;

            if (persist)
            {
                if (forcedLanguage == null && PlayerPrefs.HasKey(LanguageKey))
                    language = PlayerPrefs.GetInt(LanguageKey) == (int)Language.English ? Language.English : Language.Spanish;
                music = PlayerPrefs.GetInt(MusicKey, DefaultMusicLevel);
                sfx = PlayerPrefs.GetInt(SfxKey, DefaultSfxLevel);
                haptics = PlayerPrefs.GetInt(HapticsKey, 1) != 0;
            }

            MusicLevel = Mathf.Clamp(music, 0, MaxLevel);
            SfxLevel = Mathf.Clamp(sfx, 0, MaxLevel);
            Haptics = haptics;
            musicBeforeMute = MusicLevel > 0 ? MusicLevel : DefaultMusicLevel;
            sfxBeforeMute = SfxLevel > 0 ? SfxLevel : DefaultSfxLevel;
            Loc.Set(language);
            Notify();
        }

        public static void SetLanguage(Language language)
        {
            if (Persist)
            {
                PlayerPrefs.SetInt(LanguageKey, (int)language);
                PlayerPrefs.Save();
            }
            Loc.Set(language);
        }

        public static void SetMusicLevel(int level)
        {
            level = Mathf.Clamp(level, 0, MaxLevel);
            if (level == MusicLevel) return;
            MusicLevel = level;
            if (level > 0) musicBeforeMute = level;
            Save(MusicKey, level);
        }

        public static void SetSfxLevel(int level)
        {
            level = Mathf.Clamp(level, 0, MaxLevel);
            if (level == SfxLevel) return;
            SfxLevel = level;
            if (level > 0) sfxBeforeMute = level;
            Save(SfxKey, level);
        }

        /// <summary>Apaga la música o la vuelve a poner al nivel que tenía.</summary>
        public static void ToggleMusic()
        {
            SetMusicLevel(MusicLevel > 0 ? 0 : musicBeforeMute);
        }

        public static void ToggleSfx()
        {
            SetSfxLevel(SfxLevel > 0 ? 0 : sfxBeforeMute);
        }

        public static void SetHaptics(bool on)
        {
            if (on == Haptics) return;
            Haptics = on;
            Save(HapticsKey, on ? 1 : 0);
        }

        static void Save(string key, int value)
        {
            if (Persist)
            {
                PlayerPrefs.SetInt(key, value);
                PlayerPrefs.Save();
            }
            Notify();
        }

        static void Notify()
        {
            if (Changed != null) Changed();
        }
    }
}
