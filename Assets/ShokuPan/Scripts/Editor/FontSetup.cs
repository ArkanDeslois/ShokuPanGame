using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace ShokuPan.EditorTools
{
    /// <summary>
    /// Crea el asset de TextMeshPro de monogram (fuente pixel CC0) y lo deja como fuente de todo el juego.
    /// SDF a 64 puntos: con una fuente de 16 px por em cada píxel de la fuente ocupa 4 del atlas, así
    /// que se ve nítida en cualquier tamaño y admite contorno.
    /// </summary>
    public static class FontSetup
    {
        public const string FontPath = "Assets/ShokuPan/Art/Fonts/monogram-extended.ttf";
        public const string FontAssetPath = "Assets/ShokuPan/Art/Fonts/Monogram SDF.asset";

        /// <summary>ASCII imprimible, español y los símbolos que usa la interfaz.</summary>
        static string Characters
        {
            get
            {
                var chars = new System.Text.StringBuilder();
                for (char c = ' '; c <= '~'; c++) chars.Append(c);
                chars.Append("¡¿ÁÉÍÓÚÜÑáéíóúüñ×·…•«»°");
                return chars.ToString();
            }
        }

        public static TMP_FontAsset Ensure()
        {
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
            if (existing != null) return existing;

            var font = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
            if (font == null)
            {
                Debug.LogWarning("[ShokuPan] No está la fuente " + FontPath + "; se queda la de TextMeshPro.");
                return null;
            }

            TMP_FontAsset asset = TMP_FontAsset.CreateFontAsset(font, 64, 8, GlyphRenderMode.SDFAA, 512, 512,
                                                                AtlasPopulationMode.Dynamic, false);
            if (asset == null)
            {
                Debug.LogWarning("[ShokuPan] TextMeshPro no pudo leer " + FontPath + ".");
                return null;
            }

            asset.name = "Monogram SDF";
            AssetDatabase.CreateAsset(asset, FontAssetPath);

            Texture2D atlas = asset.atlasTextures[0];
            atlas.name = "Monogram Atlas";
            AssetDatabase.AddObjectToAsset(atlas, asset);
            asset.material.name = "Monogram Material";
            AssetDatabase.AddObjectToAsset(asset.material, asset);

            string missing;
            asset.TryAddCharacters(Characters, out missing);
            if (!string.IsNullOrEmpty(missing)) Debug.LogWarning("[ShokuPan] monogram no tiene: " + missing);

            // Con todo el texto del juego ya en el atlas, no hace falta el archivo de la fuente en el build.
            asset.atlasPopulationMode = AtlasPopulationMode.Static;

            Material outline = new Material(asset.material);
            outline.name = "Monogram Contorno";
            outline.EnableKeyword(ShaderUtilities.Keyword_Outline);
            outline.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.22f);
            outline.SetColor(ShaderUtilities.ID_OutlineColor, new Color32(0x3B, 0x24, 0x16, 0xFF));
            outline.SetFloat(ShaderUtilities.ID_FaceDilate, 0.1f);
            AssetDatabase.AddObjectToAsset(outline, asset);

            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            Debug.Log("[ShokuPan] Fuente creada: " + FontAssetPath);
            return asset;
        }

        /// <summary>El material con contorno guardado dentro del asset de la fuente.</summary>
        public static Material OutlineMaterial(TMP_FontAsset asset)
        {
            if (asset == null) return null;
            foreach (Object sub in AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(asset)))
            {
                var material = sub as Material;
                if (material != null && material.name == "Monogram Contorno") return material;
            }
            return null;
        }

        /// <summary>Los textos nuevos de TextMeshPro (también los que se crean en juego) usan esta fuente.</summary>
        public static void MakeDefault(TMP_FontAsset asset)
        {
            if (asset == null || TMP_Settings.instance == null) return;
            if (TMP_Settings.defaultFontAsset == asset) return;
            TMP_Settings.defaultFontAsset = asset;
            EditorUtility.SetDirty(TMP_Settings.instance);
            AssetDatabase.SaveAssets();
        }
    }
}
