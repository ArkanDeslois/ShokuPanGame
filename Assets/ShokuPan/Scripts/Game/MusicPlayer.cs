using System.Collections.Generic;
using UnityEngine;

namespace ShokuPan.Game
{
    public enum MusicCue
    {
        None = 0,
        Grandma = 1,   // abuela: la presentación, el tutorial y la historia
        Kitchen = 2,   // cocina: la preparación, con calma
        Rush = 3,      // lleno: la tienda abierta
        Closing = 4    // cierre: al cerrar el local y en el menú del cierre (monedas, estrellas, compras)
    }

    /// <summary>
    /// Música por fase, con fundido entre pistas. Cocina y lleno siguen donde quedaron (el día pasa
    /// de una a otra sin repetir siempre el comienzo); la abuela y el cierre empiezan desde el principio,
    /// y si dos fases seguidas usan la misma pista (cerrar el local y el menú del cierre), no se corta.
    /// Cada pista se repite fundiéndose consigo misma unos segundos antes de terminar, para que el
    /// final (que se apaga) no deje un hueco. Corre con el tiempo real y respeta el volumen de los ajustes.
    /// </summary>
    public class MusicPlayer : MonoBehaviour
    {
        [Header("Pistas")]
        public AudioClip grandma;
        public AudioClip kitchen;
        public AudioClip rush;
        public AudioClip closing;

        [Header("Mezcla")]
        [Range(0f, 1f)] public float volume = 0.55f;
        [Tooltip("Ganancia de cada pista para igualarlas (medidas: cocina y cierre suenan ~2 dB más fuerte que lleno).")]
        public float grandmaGain = 0.94f;
        public float kitchenGain = 0.82f;
        public float rushGain = 1f;
        public float closingGain = 0.8f;
        [Tooltip("Segundos del fundido al cambiar de pista.")]
        public float fadeSeconds = 1.6f;
        [Tooltip("Segundos antes del final en que la pista vuelve a empezar, fundiéndose consigo misma.")]
        public float loopOverlap = 3f;

        class Voice
        {
            public AudioSource source;
            public float gain;        // fundido actual (0 a 1)
            public float target;
            public float speed;       // unidades de gain por segundo
            public float trackGain;
        }

        readonly Voice[] voices = new Voice[2];
        readonly Dictionary<AudioClip, float> resumeAt = new Dictionary<AudioClip, float>();
        int active = -1;
        float master = -1f;

        public MusicCue Cue { get; private set; }

        /// <summary>La pista que se está oyendo (para las pruebas).</summary>
        public AudioClip Playing { get { return active >= 0 ? voices[active].source.clip : null; } }

        void Awake()
        {
            for (int i = 0; i < voices.Length; i++)
            {
                var source = gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.loop = false;
                source.spatialBlend = 0f;
                source.priority = 0;   // la música no se corta por los efectos
                source.volume = 0f;
                voices[i] = new Voice { source = source };
            }
        }

        public void SetCue(MusicCue next)
        {
            if (next == Cue) return;
            Cue = next;
            AudioClip clip = ClipFor(next);
            if (active >= 0 && voices[active].source.clip == clip && clip != null) return;   // la misma pista sigue
            bool resume = next == MusicCue.Kitchen || next == MusicCue.Rush;
            float from = 0f;
            if (resume && clip != null) resumeAt.TryGetValue(clip, out from);
            Switch(clip, from, fadeSeconds, true);
        }

        AudioClip ClipFor(MusicCue cue)
        {
            switch (cue)
            {
                case MusicCue.Grandma: return grandma;
                case MusicCue.Kitchen: return kitchen;
                case MusicCue.Rush: return rush != null ? rush : kitchen;
                case MusicCue.Closing: return closing;
                default: return null;
            }
        }

        float GainFor(AudioClip clip)
        {
            if (clip == null) return 1f;
            if (clip == grandma) return grandmaGain;
            if (clip == kitchen) return kitchenGain;
            if (clip == rush) return rushGain;
            if (clip == closing) return closingGain;
            return 1f;
        }

        /// <summary>La pista nueva entra en la voz libre mientras la actual se apaga.</summary>
        void Switch(AudioClip clip, float from, float seconds, bool remember)
        {
            if (active >= 0)
            {
                Voice old = voices[active];
                if (remember && old.source.clip != null && old.source.isPlaying) resumeAt[old.source.clip] = old.source.time;
                old.target = 0f;
                old.speed = 1f / Mathf.Max(0.05f, seconds);
            }
            if (clip == null)
            {
                active = -1;
                return;
            }

            int next = active == 0 ? 1 : 0;
            Voice voice = voices[next];
            voice.source.Stop();
            voice.source.clip = clip;
            voice.source.time = from > 0f && from < clip.length - loopOverlap - 1f ? from : 0f;
            voice.source.Play();
            voice.gain = 0f;
            voice.target = 1f;
            voice.speed = 1f / Mathf.Max(0.05f, seconds);
            voice.trackGain = GainFor(clip);
            active = next;
        }

        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);

            // El volumen de los ajustes cambia suave, sin saltos.
            float wanted = GameSettings.MusicVolume;
            master = master < 0f ? wanted : Mathf.MoveTowards(master, wanted, dt * 2f);

            // Repetir: unos segundos antes del final, la misma pista vuelve a empezar y se funden.
            if (active >= 0)
            {
                AudioSource source = voices[active].source;
                AudioClip clip = source.clip;
                if (clip != null && source.isPlaying && clip.length > loopOverlap * 2f && clip.length - source.time <= loopOverlap)
                    Switch(clip, 0f, loopOverlap, false);
            }

            for (int i = 0; i < voices.Length; i++)
            {
                Voice v = voices[i];
                v.gain = Mathf.MoveTowards(v.gain, v.target, v.speed * dt);
                v.source.volume = v.gain * v.trackGain * volume * master;
                if (v.gain <= 0f && v.target <= 0f && v.source.isPlaying) v.source.Stop();
            }
        }
    }
}
