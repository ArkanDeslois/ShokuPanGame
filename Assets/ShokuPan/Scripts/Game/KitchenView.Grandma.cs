using ShokuPan.Core;
using UnityEngine;

namespace ShokuPan.Game
{
    // El tutorial de la abuela en la cocina: el panadero todavía es un niño, la abuela camina hasta el
    // mueble de cada paso, se vuelve hacia el niño y se mece mientras se escribe lo que dice.
    public partial class KitchenView
    {
        /// <summary>El niño es más bajo: carga las cosas a la altura de su cabeza (28 px).</summary>
        static readonly Vector3 KidCarryHeight = new Vector3(0f, 1.75f, 0f);

        /// <summary>A cuánto del centro del mueble se para la abuela, hacia el centro de la cocina.</summary>
        const float GrandmaGap = 2f;

        /// <summary>Un consejo nuevo tiene que durar esto antes de que la abuela lo diga (evita que tartamudee).</summary>
        const float GrandmaSettle = 0.25f;

        DialogueView dialogue;
        readonly Sprite[,] kidFrames = new Sprite[3, 3];
        readonly Sprite[,] grandmaFrames = new Sprite[3, 3];
        Transform grandmaRoot;
        SpriteRenderer grandmaSprite;
        SpriteRenderer grandmaShadow;
        Vector2 grandmaPos;
        Vector2 grandmaTarget;
        bool grandmaPlaced;
        bool kidShown;
        bool saying;
        AdviceKind sayingKind;
        AdviceKind nextKind;
        float nextKindTime;

        /// <summary>
        /// El tutorial, y también su cierre mientras aparece la historia: el niño crece y la abuela se
        /// va recién cuando empieza el día 1, detrás de la pantalla negra.
        /// </summary>
        bool GrandmaScene
        {
            get
            {
                return sim != null && (sim.InTutorial
                                       || (sim.Phase == Phase.Closing && sim.LastResult != null && sim.LastResult.tutorial));
            }
        }

        bool KidMode { get { return GrandmaScene && kidFrames[0, 0] != null; } }

        Vector3 CarryNow { get { return KidMode ? KidCarryHeight : CarryHeight; } }

        void LoadTutorialArt(string[] facings)
        {
            for (int v = 0; v < 3; v++)
            {
                for (int f = 0; f < 3; f++)
                {
                    kidFrames[v, f] = art.TryGet("kid_" + facings[v] + "_" + f);
                    grandmaFrames[v, f] = art.TryGet("grandma_" + facings[v] + "_" + f);
                }
            }
        }

        void BuildGrandma()
        {
            grandmaRoot = new GameObject("Abuela").transform;
            grandmaRoot.SetParent(dynamicRoot, false);
            grandmaShadow = NewSprite("Sombra", grandmaRoot, "shadow", OrderPlayer - 3, false);
            grandmaShadow.transform.localPosition = new Vector3(0f, 0.06f, 0f);
            grandmaSprite = NewSprite("Cuerpo", grandmaRoot, "baker", OrderPlayer - 2, true);
            grandmaSprite.sprite = grandmaFrames[0, 0];
            grandmaRoot.gameObject.SetActive(false);
        }

        /// <summary>La abuela dice el paso con sus palabras y va hasta el mueble donde se hace.</summary>
        void GrandmaAdvice(Advice advice, bool fresh)
        {
            if (fresh)
            {
                // Esperar a que el consejo se asiente: al pasar entre muebles puede cambiar un instante.
                if (!saying)
                {
                    saying = true;
                    sayingKind = advice.kind;
                    nextKind = advice.kind;
                }
                else if (advice.kind != sayingKind)
                {
                    if (advice.kind != nextKind)
                    {
                        nextKind = advice.kind;
                        nextKindTime = 0f;
                    }
                    nextKindTime += 0.1f;
                    if (nextKindTime >= GrandmaSettle) sayingKind = advice.kind;
                }
                else nextKind = sayingKind;

                if (advice.kind == sayingKind)
                {
                    int station = advice.station;
                    if (advice.kind == AdviceKind.WaitCustomers) station = sim.FindStation(StationType.Counter);
                    if (station >= 0 && station < layout.stations.Count && grandmaPlaced) grandmaTarget = GrandmaSpot(station);
                }
            }
            if (saying) dialogue.Say(Texts.Grandma(sayingKind));
        }

        void RefreshGrandma(float dt, float time)
        {
            bool show = GrandmaScene && grandmaFrames[0, 0] != null;
            if (grandmaRoot.gameObject.activeSelf != show) grandmaRoot.gameObject.SetActive(show);
            if (!show)
            {
                grandmaPlaced = false;
                saying = false;
                return;
            }

            Vector2 kid = new Vector2(sim.Player.pos.x, sim.Player.pos.y);
            if (!grandmaPlaced)
            {
                // Empieza al lado del niño, mirándolo.
                grandmaPos = ClampToFloor(kid + new Vector2(1.6f, 0.3f));
                grandmaTarget = grandmaPos;
                grandmaPlaced = true;
            }

            Vector2 step = grandmaTarget - grandmaPos;
            bool moving = step.sqrMagnitude > 0.0025f && !sim.IsPaused;
            if (moving) grandmaPos = Vector2.MoveTowards(grandmaPos, grandmaTarget, config.rules.playerSpeed * 0.8f * dt);
            grandmaRoot.position = new Vector3(grandmaPos.x, grandmaPos.y, 0f);

            // Mira hacia donde camina; quieta, mira al niño.
            Vector2 look = moving ? step : kid - grandmaPos;
            int view;
            bool flip = false;
            if (Mathf.Abs(look.x) > Mathf.Abs(look.y))
            {
                view = 2;
                flip = look.x > 0f;   // el perfil está dibujado mirando a la izquierda
            }
            else view = look.y > 0f ? 1 : 0;
            int frame = moving ? 1 + (int)(time * 6f) % 2 : 0;
            grandmaSprite.sprite = grandmaFrames[view, frame] ?? grandmaFrames[0, 0];
            grandmaSprite.flipX = flip;

            // Mientras se escribe lo que dice, se mece como si hablara.
            bool talking = !moving && dialogue != null && dialogue.IsTyping && !dialogue.ShowingStory;
            float bob = talking ? Mathf.Abs(Mathf.Sin(time * 14f)) * 0.06f : 0f;
            grandmaSprite.transform.localPosition = new Vector3(0f, bob, 0f);

            // Detrás del niño si está más arriba en la pantalla; delante si está más abajo.
            int order = grandmaPos.y > kid.y ? OrderPlayer - 2 : OrderPlayer + 9;
            grandmaSprite.sortingOrder = order;
            grandmaShadow.sortingOrder = order - 1;
        }

        /// <summary>Junto al mueble, corrida hacia el centro de la cocina para no taparlo ni tapar al niño.</summary>
        Vector2 GrandmaSpot(int station)
        {
            Vec2 zone = layout.stations[station].zone.Center;
            Vec2 room = layout.walkArea.Center;
            var center = new Vector2(zone.x, zone.y);
            Vector2 toRoom = new Vector2(room.x, room.y) - center;
            Vector2 spot = toRoom.sqrMagnitude > 0.01f ? center + toRoom.normalized * GrandmaGap : center + new Vector2(GrandmaGap, 0f);
            return ClampToFloor(spot);
        }

        Vector2 ClampToFloor(Vector2 p)
        {
            Vec2 c = layout.walkArea.Clamp(new Vec2(p.x, p.y));
            return new Vector2(c.x, c.y);
        }
    }
}
