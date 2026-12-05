using System.IO;
using UnityEditor;
using UnityEngine;

namespace ShokuPan.EditorTools
{
    /// <summary>
    /// Ajusta la importación de las imágenes que caen en Assets/ShokuPan/Art la primera vez que
    /// entran al proyecto: pixel art a 16 px por unidad y sin filtro; interfaz con bordes suaves.
    /// Después manda el .meta, así que cualquier ajuste hecho a mano se respeta.
    /// </summary>
    public class ArtImportSettings : AssetPostprocessor
    {
        const string Root = "Assets/ShokuPan/Art/";

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Root)) return;
            var importer = (TextureImporter)assetImporter;
            if (!importer.importSettingsMissing) return;

            bool ui = assetPath.Contains("/UI/");
            string name = Path.GetFileNameWithoutExtension(assetPath);

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = ui ? 100f : 16f;
            importer.filterMode = ui ? FilterMode.Bilinear : FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.wrapMode = TextureWrapMode.Clamp;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;   // necesario para dibujar pisos en mosaico
            settings.spriteExtrude = 0;
            settings.spriteGenerateFallbackPhysicsShape = false;
            // Los personajes (y sus cuadros de caminata) se apoyan en los pies; lo demás va por su centro.
            bool character = name.StartsWith("baker") || name.StartsWith("customer") || name.StartsWith("kid_")
                             || (name.StartsWith("grandma_") && name != "grandma_face");
            settings.spriteAlignment = (int)(character ? SpriteAlignment.BottomCenter : SpriteAlignment.Center);

            if (name == "panel") settings.spriteBorder = new Vector4(12f, 12f, 12f, 12f);
            else if (name == "bubble") settings.spriteBorder = new Vector4(9f, 9f, 9f, 9f);
            else if (name == "dialog") settings.spriteBorder = new Vector4(4f, 4f, 4f, 4f);   // ventana de diálogo en 9 partes

            importer.SetTextureSettings(settings);
        }
    }
}
