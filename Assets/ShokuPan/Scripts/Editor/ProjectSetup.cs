using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ShokuPan.EditorTools
{
    /// <summary>
    /// Deja el proyecto como pide el GDD: Unity con el renderizador 2D (luces para el cambio de fase),
    /// pantalla vertical y el Input System nuevo. Se puede volver a correr sin romper nada.
    /// </summary>
    public static class ProjectSetup
    {
        public const string SettingsFolder = "Assets/ShokuPan/Settings";
        const string RendererPath = SettingsFolder + "/ShokuPan_Renderer2D.asset";
        const string PipelinePath = SettingsFolder + "/ShokuPan_URP.asset";

        [MenuItem("ShokuPan/Configurar proyecto")]
        public static void Run()
        {
            SetupPlayer();
            SetupRenderPipeline();
            AssetDatabase.SaveAssets();
        }

        static void SetupPlayer()
        {
            PlayerSettings.productName = "ShokuPan";
            PlayerSettings.companyName = "ShokuPan";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            SetActiveInputHandler(1);
        }

        /// <summary>0 = Input Manager viejo, 1 = Input System nuevo, 2 = ambos. Se aplica al reiniciar el editor.</summary>
        static void SetActiveInputHandler(int value)
        {
            Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (assets == null || assets.Length == 0) return;

            var settings = new SerializedObject(assets[0]);
            SerializedProperty handler = settings.FindProperty("activeInputHandler");
            if (handler == null || handler.intValue == value) return;

            handler.intValue = value;
            settings.ApplyModifiedPropertiesWithoutUndo();
            Debug.Log("[ShokuPan] Input System nuevo activado; se aplica al reiniciar el editor.");
        }

        static void SetupRenderPipeline()
        {
            if (!AssetDatabase.IsValidFolder(SettingsFolder)) AssetDatabase.CreateFolder("Assets/ShokuPan", "Settings");

            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            if (pipeline == null)
            {
                var rendererData = ScriptableObject.CreateInstance<Renderer2DData>();
                AssetDatabase.CreateAsset(rendererData, RendererPath);
                ResourceReloader.ReloadAllNullIn(rendererData, UniversalRenderPipelineAsset.packagePath);

                var postProcess = AssetDatabase.LoadAssetAtPath<PostProcessData>(
                    UniversalRenderPipelineAsset.packagePath + "/Runtime/Data/PostProcessData.asset");
                var serialized = new SerializedObject(rendererData);
                SerializedProperty property = serialized.FindProperty("m_PostProcessData");
                if (property != null && postProcess != null)
                {
                    property.objectReferenceValue = postProcess;
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                }
                EditorUtility.SetDirty(rendererData);

                pipeline = UniversalRenderPipelineAsset.Create(rendererData);
                pipeline.supportsHDR = false;
                pipeline.msaaSampleCount = 1;
                AssetDatabase.CreateAsset(pipeline, PipelinePath);
                Debug.Log("[ShokuPan] URP con renderizador 2D creado en " + PipelinePath);
            }

            GraphicsSettings.defaultRenderPipeline = pipeline;

            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = pipeline;
            }
            QualitySettings.SetQualityLevel(current, false);
        }
    }
}
