using ShokuPan.Core;
using UnityEngine;
#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace ShokuPan.Game
{
    public enum HapticKind
    {
        Light = 0,     // un toquecito: cobrar, un anillo pasivo en verde, una compra
        Medium = 1,    // aviso: algo se está quemando
        Heavy = 2,     // algo malo: se fue un cliente
        Success = 3,   // día superado, mejora nueva
        Warning = 4,   // se echó a perder
        Failure = 5    // día perdido
    }

    /// <summary>
    /// Vibración corta en los momentos clave, si el jugador no la apagó en los ajustes.
    /// Android: el vibrador del sistema (efectos predefinidos desde Android 10; antes, un pulso corto).
    /// iOS: los generadores de vibración de UIKit (Plugins/iOS/ShokuPanHaptics.mm).
    /// En el editor no vibra, pero cuenta las vibraciones para las pruebas.
    /// </summary>
    public static class Haptics
    {
        /// <summary>Dos vibraciones suaves seguidas se juntan en una.</summary>
        const float LightGap = 0.08f;

        public static int Count { get; private set; }
        public static HapticKind Last { get; private set; }
        static float lastTime = -10f;

        /// <summary>La vibración de un evento del juego, si tiene.</summary>
        public static void Play(GameEvent e, GameSim sim)
        {
            switch (e.type)
            {
                case GameEventType.CustomerServed: Play(HapticKind.Light); break;
                case GameEventType.RingSpoiling: Play(HapticKind.Medium); break;
                case GameEventType.ItemSpoiled: Play(HapticKind.Warning); break;
                case GameEventType.CustomerLost: Play(HapticKind.Heavy); break;
                case GameEventType.DayPassed: Play(HapticKind.Success); break;
                case GameEventType.DayFailed: Play(HapticKind.Failure); break;
                case GameEventType.RingReady:
                    // Solo las que se hacen solas (fermentadora, horno, plancha): avisan aunque no las mires.
                    if (sim != null && e.station >= 0 && e.station < sim.Stations.Count)
                    {
                        StationDef def = sim.Stations[e.station].def;
                        if (def != null && def.kind == StationKind.Passive) Play(HapticKind.Light);
                    }
                    break;
            }
        }

        public static void Play(HapticKind kind)
        {
            if (!GameSettings.Haptics) return;
            float now = Time.unscaledTime;
            if (kind == HapticKind.Light && now - lastTime < LightGap) return;
            lastTime = now;
            Count++;
            Last = kind;
            Vibrate(kind);
        }

        static void Vibrate(HapticKind kind)
        {
            if (Application.isEditor) return;
#if UNITY_IOS && !UNITY_EDITOR
            ShokuPanHaptic((int)kind);
#else
            if (Application.platform == RuntimePlatform.Android) Android.Vibrate(kind);
#endif
        }

#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")]
        static extern void ShokuPanHaptic(int kind);
#endif

        /// <summary>Vibrador de Android por JNI (se compila en todas las plataformas, corre solo en Android).</summary>
        static class Android
        {
            // VibrationEffect.EFFECT_*: CLICK 0, DOUBLE_CLICK 1, TICK 2, HEAVY_CLICK 5.
            const int EffectClick = 0;
            const int EffectDoubleClick = 1;
            const int EffectTick = 2;
            const int EffectHeavyClick = 5;

            static bool ready;
            static AndroidJavaObject vibrator;
            static int sdk;

            // Unity agrega el permiso VIBRATE al manifiesto solo si el código usa Handheld.Vibrate.
            // Esta referencia nunca vibra (neverTrue es siempre falso), pero mantiene el permiso.
            static bool neverTrue;

            public static void Vibrate(HapticKind kind)
            {
                if (!ready) Init();
                if (vibrator == null) return;
                try
                {
                    if (sdk >= 29) Predefined(Effect(kind));
                    else if (sdk >= 26) OneShot(Millis(kind), Amplitude(kind));
                    else vibrator.Call("vibrate", (long)Millis(kind));
                }
                catch (System.Exception e)
                {
                    Debug.LogWarning("[ShokuPan] No se pudo vibrar: " + e.Message);
                    vibrator = null;
                }
            }

            static void Init()
            {
                ready = true;
                if (neverTrue) Handheld.Vibrate();
                try
                {
                    using (var version = new AndroidJavaClass("android.os.Build$VERSION"))
                        sdk = version.GetStatic<int>("SDK_INT");
                    using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                    using (AndroidJavaObject activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                        vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                    if (vibrator != null && !vibrator.Call<bool>("hasVibrator")) vibrator = null;
                }
                catch (System.Exception e)
                {
                    Debug.LogWarning("[ShokuPan] Sin vibrador: " + e.Message);
                    vibrator = null;
                }
            }

            static void Predefined(int effect)
            {
                using (var effects = new AndroidJavaClass("android.os.VibrationEffect"))
                using (AndroidJavaObject vibration = effects.CallStatic<AndroidJavaObject>("createPredefined", effect))
                    vibrator.Call("vibrate", vibration);
            }

            static void OneShot(int millis, int amplitude)
            {
                using (var effects = new AndroidJavaClass("android.os.VibrationEffect"))
                using (AndroidJavaObject vibration = effects.CallStatic<AndroidJavaObject>("createOneShot", (long)millis, amplitude))
                    vibrator.Call("vibrate", vibration);
            }

            static int Effect(HapticKind kind)
            {
                switch (kind)
                {
                    case HapticKind.Light: return EffectTick;
                    case HapticKind.Medium: return EffectClick;
                    case HapticKind.Warning:
                    case HapticKind.Success: return EffectDoubleClick;
                    default: return EffectHeavyClick;
                }
            }

            static int Millis(HapticKind kind)
            {
                switch (kind)
                {
                    case HapticKind.Light: return 12;
                    case HapticKind.Medium: return 22;
                    case HapticKind.Warning:
                    case HapticKind.Success: return 35;
                    default: return 50;
                }
            }

            static int Amplitude(HapticKind kind)
            {
                switch (kind)
                {
                    case HapticKind.Light: return 60;
                    case HapticKind.Medium: return 120;
                    case HapticKind.Warning:
                    case HapticKind.Success: return 150;
                    default: return 220;
                }
            }
        }
    }
}
