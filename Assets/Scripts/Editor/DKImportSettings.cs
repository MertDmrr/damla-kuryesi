using UnityEditor;
using UnityEngine;

namespace DamlaKuryesi.EditorTools
{
    /// <summary>
    /// Assets/Art altındaki görsellerin içe aktarma ayarlarını otomatik yapar
    /// (sprite tipi, piksel/birim, 9-dilim kenarları, döşeme modları).
    /// </summary>
    public class DKImportSettings : AssetPostprocessor
    {
        // Görselin adına göre büyüklüğü
        static float PixelsPerUnit(string file)
        {
            string n = System.IO.Path.GetFileNameWithoutExtension(file);
            if (n == "water_blob" || n == "splash_drop" || n == "dust")
                return 64f;
            if (n.StartsWith("truck_") || n.StartsWith("tank_") || n == "wheel" || n == "coin" || n == "fuel_can")
                return 200f;
            if (n.StartsWith("billboard"))
                return 160f;
            if (n == "finish_arch" || n == "record_flag")
                return 120f;
            if (n == "cloud")
                return 100f;
            return 110f; // depot, customer_*, dekorlar
        }

        // Uzatılırken bozulmayacak köşe payı
        static Vector4 Border(string n)
        {
            switch (n)
            {
                case "panel":
                case "panel_glass":
                case "panel_header":
                    return new Vector4(40, 40, 40, 40);
                case "btn_blue":
                case "btn_orange":
                case "btn_green":
                case "btn_red":
                case "btn_white":
                case "btn_gray":
                    return new Vector4(44, 46, 44, 46);
                case "bar_bg":
                case "bar_fill":
                    return new Vector4(15, 15, 15, 15);
            }
            return Vector4.zero;
        }

        /// <summary>Sesler: belleğe açılarak yüklenir ve sahneyle birlikte önceden yüklenir (müzik ilk çalışta gecikmesin).</summary>
        void OnPreprocessAudio()
        {
            string p = assetPath.Replace('\\', '/');
            if (!p.StartsWith("Assets/Audio/"))
                return;
            var ai = (AudioImporter)assetImporter;
            var s = ai.defaultSampleSettings;
            s.loadType = AudioClipLoadType.DecompressOnLoad;
            s.preloadAudioData = true;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = p.StartsWith("Assets/Audio/Music/") ? 0.7f : 1f;
            ai.defaultSampleSettings = s;
            ai.loadInBackground = false;
        }

        // Projeye eklenen görsellerin ayarları
        void OnPreprocessTexture()
        {
            string p = assetPath.Replace('\\', '/');
            bool en = p.StartsWith("Assets/Resources/EN/"); // İngilizce tabelalar asıllarıyla aynı ayarı alır
            if (!en && !p.StartsWith("Assets/Art/"))
                return;
            var ti = (TextureImporter)assetImporter;
            string n = System.IO.Path.GetFileNameWithoutExtension(p);

            if (p.StartsWith("Assets/Art/Textures/"))
            {
                ti.textureType = TextureImporterType.Default;
                ti.wrapModeU = TextureWrapMode.Repeat;
                ti.wrapModeV = n == "ground_edge" ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
                ti.mipmapEnabled = true;
                ti.alphaIsTransparency = true;
                ti.filterMode = FilterMode.Bilinear;
                return;
            }

            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.filterMode = FilterMode.Bilinear;
            ti.wrapMode = TextureWrapMode.Clamp;

            var settings = new TextureImporterSettings();
            ti.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Center;
            settings.spriteMeshType = SpriteMeshType.Tight;

            TextureImporterCompression compression = TextureImporterCompression.Uncompressed;
            int maxSize = 4096;
            if (p.StartsWith("Assets/Art/Sprites/UI/") || en && (n.StartsWith("pedal") || n == "menu_truck" || n == "title_logo"))
            {
                settings.spritePixelsPerUnit = 100f;
                settings.spriteBorder = Border(n);
                settings.spriteMeshType = SpriteMeshType.FullRect;
            }
            else if (p.StartsWith("Assets/Art/Sprites/Backgrounds/"))
            {
                settings.spritePixelsPerUnit = 64f;
                settings.spriteMeshType = SpriteMeshType.FullRect;
                compression = TextureImporterCompression.Compressed;
                maxSize = 2048;
            }
            else
            {
                settings.spritePixelsPerUnit = PixelsPerUnit(p);
            }
            ti.SetTextureSettings(settings);
            ti.textureCompression = compression;
            ti.maxTextureSize = maxSize;
        }
    }
}
