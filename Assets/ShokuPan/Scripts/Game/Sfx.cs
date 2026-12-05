using ShokuPan.Core;
using UnityEngine;

namespace ShokuPan.Game
{
    /// <summary>
    /// Sonido provisional generado por código: un tono al llenarse cada anillo, campanilla al entrar
    /// un cliente, caja registradora al cobrar y un aviso suave cuando un anillo pasa a rojo.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class Sfx : MonoBehaviour
    {
        public bool muted;
        [Range(0f, 1f)] public float volume = 0.5f;

        const int Rate = 22050;

        AudioSource source;
        AudioClip ready, red, bell, cash, lost, pick, spoil, buy, wash, phase, trash, blip, fanfare;
        float lastBlip = -1f;

        void Awake()
        {
            source = GetComponent<AudioSource>();
            source.playOnAwake = false;

            ready = Notes("ready", new[] { 880f, 1175f }, 0.09f, 9f);
            red = Notes("red", new[] { 330f, 330f }, 0.12f, 10f);
            bell = Notes("bell", new[] { 1568f, 2093f }, 0.16f, 7f);
            cash = Notes("cash", new[] { 1047f, 1319f, 1568f }, 0.06f, 12f);
            lost = Notes("lost", new[] { 392f, 294f }, 0.16f, 6f);
            pick = Notes("pick", new[] { 660f }, 0.05f, 25f);
            spoil = Notes("spoil", new[] { 196f, 147f }, 0.2f, 5f);
            buy = Notes("buy", new[] { 784f, 988f }, 0.07f, 12f);
            wash = Notes("wash", new[] { 1245f, 1480f }, 0.05f, 20f);
            phase = Notes("phase", new[] { 523f, 659f, 784f }, 0.12f, 6f);
            trash = Notes("trash", new[] { 220f }, 0.08f, 18f);
            blip = Notes("blip", new[] { 1320f }, 0.018f, 70f);
            fanfare = Notes("fanfare", new[] { 784f, 988f, 1175f, 1568f }, 0.08f, 6f);
        }

        /// <summary>Tecleo del cuadro de diálogo, como en los RPG de antes (uno cada 45 ms como mucho).</summary>
        public void Blip()
        {
            if (Time.unscaledTime - lastBlip < 0.045f) return;
            lastBlip = Time.unscaledTime;
            Play(blip, 0.35f);
        }

        /// <summary>Fanfarria corta al comprar una mejora o una habilidad.</summary>
        public void Fanfare()
        {
            Play(fanfare, 1f);
        }

        public void Play(GameEvent e)
        {
            switch (e.type)
            {
                case GameEventType.RingReady: Play(ready); break;
                case GameEventType.RingSpoiling: Play(red); break;
                case GameEventType.ItemSpoiled: Play(spoil); break;
                case GameEventType.BreadDiscarded: Play(trash); break;
                case GameEventType.ItemPicked:
                case GameEventType.ItemDeposited:
                case GameEventType.OrderPicked:
                case GameEventType.OrderReturned:
                case GameEventType.BreadStocked:
                case GameEventType.FillingDeposited:
                case GameEventType.WorkStarted: Play(pick); break;
                case GameEventType.TrayWashed: Play(wash); break;
                case GameEventType.CustomerEntered: Play(bell); break;
                case GameEventType.CustomerServed: Play(cash); break;
                case GameEventType.CustomerLost: Play(lost); break;
                case GameEventType.Purchased: Play(buy); break;
                case GameEventType.Trashed: Play(trash); break;
                case GameEventType.PhaseChanged:
                case GameEventType.TutorialFinished:
                case GameEventType.DayPassed: Play(phase); break;
                case GameEventType.DayFailed: Play(lost); break;
            }
        }

        /// <summary>Muestra del volumen al cambiarlo en los ajustes.</summary>
        public void Preview()
        {
            Play(buy);
        }

        /// <summary>Toque de un botón de los ajustes.</summary>
        public void Tap()
        {
            Play(pick, 0.8f);
        }

        void Play(AudioClip clip, float scale = 1f)
        {
            float level = muted ? 0f : volume * scale * GameSettings.SfxVolume;   // el volumen de los ajustes
            if (level <= 0f || clip == null || source == null) return;
            source.PlayOneShot(clip, level);
        }

        /// <summary>Notas seguidas, cada una con ataque corto y caída exponencial.</summary>
        static AudioClip Notes(string name, float[] frequencies, float noteSeconds, float decay)
        {
            int perNote = Mathf.Max(1, (int)(Rate * noteSeconds));
            int tail = (int)(Rate * 0.12f);
            var data = new float[perNote * frequencies.Length + tail];

            for (int n = 0; n < frequencies.Length; n++)
            {
                int start = n * perNote;
                for (int i = 0; start + i < data.Length; i++)
                {
                    float t = i / (float)Rate;
                    float envelope = Mathf.Exp(-decay * t) * Mathf.Min(1f, t * 400f);
                    if (envelope < 0.001f && i > perNote) break;
                    float wave = Mathf.Sin(2f * Mathf.PI * frequencies[n] * t)
                                 + 0.35f * Mathf.Sin(4f * Mathf.PI * frequencies[n] * t);
                    data[start + i] += wave * envelope * 0.3f;
                }
            }

            AudioClip clip = AudioClip.Create(name, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
