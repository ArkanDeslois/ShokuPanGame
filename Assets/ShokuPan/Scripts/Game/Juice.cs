using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ShokuPan.Game
{
    /// <summary>
    /// Game feel liviano hecho a mano: rebotes, aplastes, saltos, sacudidas, objetos que vuelan,
    /// destellos y partículas recicladas (sprites en el mundo, imágenes en la interfaz). Sin
    /// post-procesado ni paquetes externos. Usa el tiempo del juego, así que se acelera con
    /// timeScale como todo lo demás.
    /// </summary>
    public class Juice : MonoBehaviour
    {
        static Juice instance;

        /// <summary>Material de las partículas (el de sprites sin luces de URP).</summary>
        public static Material ParticleMaterial;

        public static Juice Get()
        {
            if (instance == null)
            {
                var go = new GameObject("Juice");
                instance = go.AddComponent<Juice>();
            }
            return instance;
        }

        void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        // ------------------------------------------------------------------
        // Animaciones de transform
        // ------------------------------------------------------------------

        enum Channel { Scale, Position }
        enum Kind { Punch, Squash, PopIn, Hop, Shake, FlyLocal }

        class Tween
        {
            public Transform target;
            public Channel channel;
            public Kind kind;
            public float time;
            public float duration;
            public float amount;
            public Vector3 from;
            public Vector3 to;
            public Vector2 squash;
            public int hops;
            public float arc;
        }

        readonly List<Tween> tweens = new List<Tween>();
        readonly Dictionary<Transform, Vector3> baseScale = new Dictionary<Transform, Vector3>();
        readonly Dictionary<Transform, Vector3> basePosition = new Dictionary<Transform, Vector3>();

        /// <summary>Rebote de escala: crece y vuelve con un pequeño resorte.</summary>
        public static void Punch(Transform t, float amount = 0.2f, float duration = 0.22f)
        {
            if (t == null) return;
            Tween tw = Get().StartTween(t, Channel.Scale, Kind.Punch, duration);
            tw.amount = amount;
        }

        /// <summary>Aplaste o estirón (x, y multiplican la escala) que vuelve a la forma normal.</summary>
        public static void Squash(Transform t, float x, float y, float duration = 0.18f)
        {
            if (t == null) return;
            Tween tw = Get().StartTween(t, Channel.Scale, Kind.Squash, duration);
            tw.squash = new Vector2(x, y);
        }

        /// <summary>Aparece desde cero con un poco de rebote.</summary>
        public static void PopIn(Transform t, float duration = 0.28f)
        {
            if (t == null) return;
            Get().StartTween(t, Channel.Scale, Kind.PopIn, duration);
        }

        /// <summary>Saltito (o varios) hacia arriba, en posición local.</summary>
        public static void Hop(Transform t, float height = 0.25f, float duration = 0.3f, int hops = 1)
        {
            if (t == null) return;
            Tween tw = Get().StartTween(t, Channel.Position, Kind.Hop, duration);
            tw.amount = height;
            tw.hops = Mathf.Max(1, hops);
        }

        /// <summary>Sacudida horizontal que se apaga.</summary>
        public static void Shake(Transform t, float amount = 0.08f, float duration = 0.3f)
        {
            if (t == null) return;
            Tween tw = Get().StartTween(t, Channel.Position, Kind.Shake, duration);
            tw.amount = amount;
        }

        /// <summary>Vuela de una posición local a otra, en arco.</summary>
        public static void FlyLocal(Transform t, Vector3 fromLocal, Vector3 toLocal, float duration = 0.16f, float arc = 0.4f)
        {
            if (t == null) return;
            Juice j = Get();
            Tween tw = j.StartTween(t, Channel.Position, Kind.FlyLocal, duration);
            tw.from = fromLocal;
            tw.to = toLocal;
            tw.arc = arc;
            j.basePosition[t] = toLocal;
            t.localPosition = fromLocal;
        }

        Tween StartTween(Transform t, Channel channel, Kind kind, float duration)
        {
            // Una sola animación por canal y transform; la base se conserva para no acumular deriva.
            for (int i = tweens.Count - 1; i >= 0; i--)
                if (tweens[i].target == t && tweens[i].channel == channel) tweens.RemoveAt(i);

            if (channel == Channel.Scale && !baseScale.ContainsKey(t)) baseScale[t] = t.localScale;
            if (channel == Channel.Position && !basePosition.ContainsKey(t)) basePosition[t] = t.localPosition;

            var tw = new Tween { target = t, channel = channel, kind = kind, duration = Mathf.Max(0.01f, duration) };
            tweens.Add(tw);
            return tw;
        }

        void UpdateTweens(float dt)
        {
            for (int i = tweens.Count - 1; i >= 0; i--)
            {
                Tween tw = tweens[i];
                if (tw.target == null)
                {
                    tweens.RemoveAt(i);
                    continue;
                }

                tw.time += dt;
                float k = Mathf.Clamp01(tw.time / tw.duration);
                bool done = k >= 1f;

                if (tw.channel == Channel.Scale)
                {
                    Vector3 b = baseScale[tw.target];
                    Vector3 s = b;
                    switch (tw.kind)
                    {
                        case Kind.Punch:
                            s = b * (1f + tw.amount * Mathf.Sin(k * Mathf.PI) * (1f - k * 0.5f));
                            break;
                        case Kind.Squash:
                        {
                            float spring = Mathf.Cos(k * Mathf.PI * 1.5f) * (1f - k);
                            s = new Vector3(b.x * (1f + (tw.squash.x - 1f) * spring), b.y * (1f + (tw.squash.y - 1f) * spring), b.z);
                            break;
                        }
                        case Kind.PopIn:
                            s = b * EaseOutBack(k);
                            break;
                    }
                    tw.target.localScale = done ? b : s;
                    if (done) baseScale.Remove(tw.target);
                }
                else
                {
                    Vector3 b = basePosition[tw.target];
                    Vector3 p = b;
                    switch (tw.kind)
                    {
                        case Kind.Hop:
                        {
                            float phase = k * tw.hops;
                            float local = phase - Mathf.Floor(phase);
                            float decay = 1f - Mathf.Floor(phase) / (tw.hops + 1f);
                            p = b + Vector3.up * (tw.amount * decay * 4f * local * (1f - local));
                            break;
                        }
                        case Kind.Shake:
                            p = b + Vector3.right * (tw.amount * Mathf.Sin(k * Mathf.PI * 8f) * (1f - k));
                            break;
                        case Kind.FlyLocal:
                        {
                            float e = 1f - (1f - k) * (1f - k);
                            p = Vector3.Lerp(tw.from, tw.to, e) + Vector3.up * (tw.arc * Mathf.Sin(k * Mathf.PI));
                            break;
                        }
                    }
                    tw.target.localPosition = done ? b : p;
                    if (done) basePosition.Remove(tw.target);
                }

                if (done) tweens.RemoveAt(i);
            }
        }

        static float EaseOutBack(float k)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            float x = k - 1f;
            return 1f + c3 * x * x * x + c1 * x * x;
        }

        // ------------------------------------------------------------------
        // Partículas y objetos que vuelan (sprites reciclados)
        // ------------------------------------------------------------------

        class Particle
        {
            public SpriteRenderer renderer;
            public Image image;   // partícula de interfaz (ui = true): posición local en su capa
            public bool ui;
            public Vector2 position;
            public Vector2 velocity;
            public float gravity;
            public float drag;
            public float life;
            public float maxLife;
            public float startScale;
            public float endScale;
            public float spin;
            public Color color;
            // Vuelo en arco de un punto a otro (si duration > 0).
            public Vector2 from;
            public Vector2 to;
            public float arc;
            public float delay;
            public Action landed;
            public bool flying;

            /// <summary>Su objeto sigue vivo (una capa de interfaz puede destruirse con su menú).</summary>
            public bool Alive { get { return ui ? image != null : renderer != null; } }
            public Transform Transform { get { return ui ? image.transform : renderer.transform; } }

            public void SetVisible(bool on)
            {
                if (ui) image.enabled = on;
                else renderer.enabled = on;
            }

            public void SetColor(Color c)
            {
                if (ui) image.color = c;
                else renderer.color = c;
            }

            public void Place()
            {
                if (ui) image.rectTransform.localPosition = new Vector3(position.x, position.y, 0f);
                else renderer.transform.position = position;
            }
        }

        readonly List<Particle> particles = new List<Particle>();
        readonly Stack<SpriteRenderer> pool = new Stack<SpriteRenderer>();
        readonly Stack<Image> uiPool = new Stack<Image>();
        const int MaxParticles = 260;

        /// <summary>
        /// Ráfaga de partículas: salen en un abanico (dirección y apertura en grados), con gravedad
        /// (negativa = suben), se encogen y se desvanecen.
        /// </summary>
        public static void Burst(Sprite sprite, Vector2 position, int count, Color color, float speedMin, float speedMax,
                                 float gravity, float life, int order, float scale = 1f, float direction = 90f,
                                 float spread = 360f, float endScale = 0.3f)
        {
            if (sprite == null) return;
            Juice j = Get();
            for (int i = 0; i < count; i++)
            {
                if (j.particles.Count >= MaxParticles) return;
                float angle = (direction + UnityEngine.Random.Range(-spread, spread) * 0.5f) * Mathf.Deg2Rad;
                float speed = UnityEngine.Random.Range(speedMin, speedMax);
                Particle p = j.Spawn(sprite, order);
                p.position = position;
                p.velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed;
                p.gravity = gravity;
                p.drag = 2.5f;
                p.maxLife = life * UnityEngine.Random.Range(0.75f, 1.15f);
                p.startScale = scale;
                p.endScale = scale * endScale;
                p.spin = UnityEngine.Random.Range(-180f, 180f);
                p.color = color;
                j.particles.Add(p);
            }
        }

        /// <summary>Un sprite que vuela en arco de un punto a otro (panes a la vitrina, monedas...).</summary>
        public static void Toss(Sprite sprite, Color color, Vector2 from, Vector2 to, float duration, float arc,
                                int order, float delay = 0f, float scale = 1f, Action landed = null)
        {
            if (sprite == null)
            {
                if (landed != null) landed();
                return;
            }
            Juice j = Get();
            Particle p = j.Spawn(sprite, order);
            p.flying = true;
            p.from = from;
            p.to = to;
            p.position = from;
            p.arc = arc;
            p.delay = delay;
            p.maxLife = Mathf.Max(0.05f, duration);
            p.startScale = scale;
            p.endScale = scale;
            p.color = color;
            p.landed = landed;
            p.renderer.enabled = delay <= 0f;
            j.particles.Add(p);
        }

        Particle Spawn(Sprite sprite, int order)
        {
            SpriteRenderer r = null;
            while (r == null && pool.Count > 0) r = pool.Pop();
            if (r == null)
            {
                var go = new GameObject("Particula");
                go.transform.SetParent(transform, false);
                r = go.AddComponent<SpriteRenderer>();
                if (ParticleMaterial != null) r.sharedMaterial = ParticleMaterial;
            }
            r.gameObject.SetActive(true);
            r.enabled = true;
            r.sprite = sprite;
            r.sortingOrder = order;
            r.transform.localRotation = Quaternion.identity;
            return new Particle { renderer = r, life = 0f };
        }

        // ------------------------------------------------------------------
        // Lo mismo sobre la interfaz: imágenes recicladas en una capa del canvas
        // ------------------------------------------------------------------

        /// <summary>
        /// Ráfaga de partículas sobre la interfaz. layer es una capa estirada del canvas (la última
        /// hija, para quedar encima de todo); la posición va en el mundo (el transform.position de un
        /// elemento de la interfaz) y velocidades, gravedad y tamaño en unidades del canvas.
        /// </summary>
        public static void UiBurst(RectTransform layer, Sprite sprite, Vector3 worldPosition, int count, Color color,
                                   float speedMin, float speedMax, float gravity, float life, float size,
                                   float direction = 90f, float spread = 360f, float endScale = 0.3f)
        {
            if (sprite == null || layer == null) return;
            Juice j = Get();
            Vector2 at = layer.InverseTransformPoint(worldPosition);
            for (int i = 0; i < count; i++)
            {
                if (j.particles.Count >= MaxParticles) return;
                float angle = (direction + UnityEngine.Random.Range(-spread, spread) * 0.5f) * Mathf.Deg2Rad;
                float speed = UnityEngine.Random.Range(speedMin, speedMax);
                Particle p = j.SpawnUi(layer, sprite, size);
                p.position = at;
                p.velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed;
                p.gravity = gravity;
                p.drag = 2.2f;
                p.maxLife = life * UnityEngine.Random.Range(0.75f, 1.15f);
                p.startScale = 1f;
                p.endScale = endScale;
                p.spin = UnityEngine.Random.Range(-360f, 360f);
                p.color = color;
                p.Place();
                j.particles.Add(p);
            }
        }

        /// <summary>Una imagen que vuela en arco sobre la interfaz (las monedas de una compra...).</summary>
        public static void UiToss(RectTransform layer, Sprite sprite, Color color, Vector3 fromWorld, Vector3 toWorld,
                                  float duration, float arc, float size, float delay = 0f, Action landed = null)
        {
            if (sprite == null || layer == null)
            {
                if (landed != null) landed();
                return;
            }
            Juice j = Get();
            Particle p = j.SpawnUi(layer, sprite, size);
            p.flying = true;
            p.from = layer.InverseTransformPoint(fromWorld);
            p.to = layer.InverseTransformPoint(toWorld);
            p.position = p.from;
            p.arc = arc;
            p.delay = delay;
            p.maxLife = Mathf.Max(0.05f, duration);
            p.startScale = 1f;
            p.endScale = 1f;
            p.color = color;
            p.landed = landed;
            p.Place();
            p.image.enabled = delay <= 0f;
            j.particles.Add(p);
        }

        Particle SpawnUi(RectTransform layer, Sprite sprite, float size)
        {
            Image image = null;
            while (image == null && uiPool.Count > 0) image = uiPool.Pop();
            if (image == null)
            {
                var go = new GameObject("ParticulaUI", typeof(RectTransform));
                image = go.AddComponent<Image>();
                image.raycastTarget = false;
                image.preserveAspect = true;
            }
            RectTransform rt = image.rectTransform;
            if (rt.parent != layer) rt.SetParent(layer, false);
            rt.SetAsLastSibling();
            image.gameObject.layer = layer.gameObject.layer;
            image.gameObject.SetActive(true);
            image.enabled = true;
            image.sprite = sprite;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(size, size);
            rt.localRotation = Quaternion.identity;
            rt.localScale = Vector3.one;
            return new Particle { image = image, ui = true, life = 0f };
        }

        void UpdateParticles(float dt)
        {
            for (int i = particles.Count - 1; i >= 0; i--)
            {
                Particle p = particles[i];
                if (!p.Alive)
                {
                    particles.RemoveAt(i);   // su capa se destruyó con el menú
                    continue;
                }
                if (p.flying && p.delay > 0f)
                {
                    p.delay -= dt;
                    if (p.delay > 0f) continue;
                    p.SetVisible(true);
                }

                p.life += dt;
                float k = Mathf.Clamp01(p.life / p.maxLife);
                Transform t = p.Transform;

                if (p.flying)
                {
                    float e = k * k * (3f - 2f * k);
                    p.position = Vector2.Lerp(p.from, p.to, e) + Vector2.up * (p.arc * Mathf.Sin(k * Mathf.PI));
                    p.Place();
                    float s = p.startScale * (1f + 0.15f * Mathf.Sin(k * Mathf.PI));
                    t.localScale = new Vector3(s, s, 1f);
                    p.SetColor(p.color);
                }
                else
                {
                    p.velocity.y -= p.gravity * dt;
                    p.velocity *= Mathf.Max(0f, 1f - p.drag * dt);
                    p.position += p.velocity * dt;
                    p.Place();
                    float s = Mathf.Lerp(p.startScale, p.endScale, k);
                    t.localScale = new Vector3(s, s, 1f);
                    t.Rotate(0f, 0f, p.spin * dt);
                    Color c = p.color;
                    c.a *= 1f - k * k;
                    p.SetColor(c);
                }

                if (k < 1f) continue;
                Action landed = p.landed;
                Recycle(p);
                particles.RemoveAt(i);
                if (landed != null) landed();
            }
        }

        void Recycle(Particle p)
        {
            if (!p.Alive) return;
            if (p.ui)
            {
                p.image.gameObject.SetActive(false);
                uiPool.Push(p.image);
                return;
            }
            p.renderer.gameObject.SetActive(false);
            pool.Push(p.renderer);
        }

        /// <summary>Borra todo lo que esté en el aire (al empezar un día).</summary>
        public static void ClearParticles()
        {
            if (instance == null) return;
            for (int i = 0; i < instance.particles.Count; i++) instance.Recycle(instance.particles[i]);
            instance.particles.Clear();
        }

        // ------------------------------------------------------------------
        // Destellos que se desvanecen
        // ------------------------------------------------------------------

        class Fade
        {
            public Graphic graphic;
            public float time;
            public float duration;
            public float from;
            public bool destroy;
        }

        readonly List<Fade> fades = new List<Fade>();

        /// <summary>El gráfico se desvanece desde su alfa actual; con destroy, se borra al terminar.</summary>
        public static void FadeOut(Graphic graphic, float duration, bool destroy)
        {
            if (graphic == null) return;
            Juice j = Get();
            for (int i = j.fades.Count - 1; i >= 0; i--)
                if (j.fades[i].graphic == graphic) j.fades.RemoveAt(i);
            j.fades.Add(new Fade { graphic = graphic, duration = Mathf.Max(0.01f, duration), from = graphic.color.a, destroy = destroy });
        }

        void UpdateFades(float dt)
        {
            for (int i = fades.Count - 1; i >= 0; i--)
            {
                Fade f = fades[i];
                if (f.graphic == null)
                {
                    fades.RemoveAt(i);
                    continue;
                }
                f.time += dt;
                float k = Mathf.Clamp01(f.time / f.duration);
                Color c = f.graphic.color;
                c.a = f.from * (1f - k) * (1f - k);
                f.graphic.color = c;
                if (k < 1f) continue;
                fades.RemoveAt(i);
                if (f.destroy) Destroy(f.graphic.gameObject);
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            UpdateTweens(dt);
            UpdateParticles(dt);
            UpdateFades(dt);
        }
    }
}
