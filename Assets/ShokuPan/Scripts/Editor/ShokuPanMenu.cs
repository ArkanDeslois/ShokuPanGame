using System;
using System.Collections.Generic;
using System.IO;
using ShokuPan.Core;
using ShokuPan.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ShokuPan.EditorTools
{
    /// <summary>Menú "ShokuPan" del editor.</summary>
    public static class ShokuPanMenu
    {
        [MenuItem("ShokuPan/Regenerar escena del prototipo")]
        static void Rebuild()
        {
            if (File.Exists(SceneBuilder.ScenePath) && !EditorUtility.DisplayDialog(
                    "Regenerar escena",
                    "Se va a generar de nuevo " + SceneBuilder.ScenePath + ".\n\n"
                    + "Los cambios hechos a mano en esa escena se pierden. Los datos de balance (GameData) no se tocan.",
                    "Regenerar", "Cancelar"))
                return;

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            SceneBuilder.Build();
            Debug.Log("[ShokuPan] Escena generada: " + SceneBuilder.ScenePath);
        }

        [MenuItem("ShokuPan/Simular balance con el bot")]
        static void Balance()
        {
            var data = AssetDatabase.LoadAssetAtPath<GameDataAsset>(SceneBuilder.DataPath);
            GameConfig config = data != null ? data.config : GameConfig.CreateDefault();
            KitchenLayout layout = KitchenLayout.CreateDefault();
            int days = Mathf.Max(5, config.LastDefinedDay);

            float[] delays = { 0f, 0.6f, 1.2f };
            string[] names = { "experto", "normal (0.6 s por decisión)", "novato (1.2 s por decisión)" };
            for (int i = 0; i < delays.Length; i++)
            {
                List<BalanceDayReport> reports = BalanceSimulator.Run(config, layout, days, 1000, delays[i]);
                Debug.Log("[ShokuPan] Balance con bot " + names[i] + "\n" + BalanceSimulator.Format(reports));
            }
        }

        [MenuItem("ShokuPan/Borrar guardado")]
        static void DeleteSave()
        {
            SaveStore.Delete();
            Debug.Log("[ShokuPan] Guardado borrado: " + SaveStore.Path);
        }

        [MenuItem("ShokuPan/Mostrar carpeta del guardado")]
        static void RevealSave()
        {
            EditorUtility.RevealInFinder(Application.persistentDataPath);
        }
    }

    /// <summary>
    /// Entradas para correr sin abrir el editor:
    /// Unity -batchmode -quit -projectPath . -executeMethod ShokuPan.EditorTools.Batch.BuildAll
    /// </summary>
    public static class Batch
    {
        public static void BuildAll()
        {
            try
            {
                SceneBuilder.Build();
                Debug.Log("[ShokuPan] OK: escena generada en " + SceneBuilder.ScenePath);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }
    }
}
