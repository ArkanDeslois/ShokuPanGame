using System;
using System.IO;
using ShokuPan.Core;
using UnityEngine;

namespace ShokuPan.Game
{
    /// <summary>Guardado local en JSON. El GDD pide guardar al terminar cada cierre.</summary>
    public static class SaveStore
    {
        [Serializable]
        public class SaveFile
        {
            public SaveState current;
            /// <summary>Estado al abrir la tienda del último cierre: a donde se vuelve si se pierde el día.</summary>
            public SaveState night;
        }

        public static string Path
        {
            get { return System.IO.Path.Combine(Application.persistentDataPath, "shokupan-save.json"); }
        }

        public static SaveFile Load()
        {
            try
            {
                if (!File.Exists(Path)) return null;
                SaveFile file = JsonUtility.FromJson<SaveFile>(File.ReadAllText(Path));
                if (file == null || file.current == null || file.current.day < 1) return null;
                if (file.night == null) file.night = file.current.Clone();
                return file;
            }
            catch (Exception e)
            {
                Debug.LogWarning("No se pudo leer el guardado; se empieza una partida nueva. " + e.Message);
                return null;
            }
        }

        public static void Save(SaveState current, SaveState night)
        {
            try
            {
                var file = new SaveFile { current = current, night = night };
                string temp = Path + ".tmp";
                File.WriteAllText(temp, JsonUtility.ToJson(file));
                if (File.Exists(Path)) File.Delete(Path);
                File.Move(temp, Path);
            }
            catch (Exception e)
            {
                Debug.LogWarning("No se pudo guardar la partida. " + e.Message);
            }
        }

        public static void Delete()
        {
            try
            {
                if (File.Exists(Path)) File.Delete(Path);
            }
            catch (Exception e)
            {
                Debug.LogWarning("No se pudo borrar el guardado. " + e.Message);
            }
        }
    }
}
