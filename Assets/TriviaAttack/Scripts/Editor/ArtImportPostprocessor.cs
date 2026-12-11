using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace TriviaAttack
{
    /// <summary>
    /// Applies the pixel-art import settings to every texture under Assets/TriviaAttack/Art
    /// (Sprite, Point filter, no compression, PPU 64, no mipmaps) and grid-slices strips and sheets.
    /// Art/Studio (the Unggois Corporation logo, which may be a photo) is filtered smoothly, with mipmaps.
    /// These rules are the source of truth: hand edits in the Inspector or Sprite Editor are overwritten
    /// on reimport. After changing a rule, bump Version so Unity reimports the art.
    /// </summary>
    public class ArtImportPostprocessor : AssetPostprocessor
    {
        const string ArtFolder = "Assets/TriviaAttack/Art";
        const int PixelsPerUnit = 64;
        const uint Version = 2;

        public override uint GetVersion() => Version;

        [MenuItem("Tools/TriviaAttack/Reimport Art")]
        static void ReimportArt() =>
            AssetDatabase.ImportAsset(ArtFolder, ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(ArtFolder + "/")) return;

            // Strips, sheets and VFX animations are one row of frames: square, or N wide ones for a name ending in
            // _<N>f (vfx_ink_splat_8f.png: 8 frames). Everything else, including the character atlases (use the strips
            // instead) and 9-sliced VFX, is imported as a single sprite.
            var border = NineSliceBorder(assetPath);
            bool sliced = assetPath.Contains("/strips/") || assetPath.EndsWith("_sheet.png") ||
                          (assetPath.Contains("/VFX/") && border == Vector4.zero);
            // Characters stand on their feet; the Mega Pencil grows from its eraser end; the rest pivot from the center.
            var alignment = assetPath.Contains("/Characters/") ? SpriteAlignment.BottomCenter
                : assetPath.EndsWith("/VFX/vfx_mega_pencil.png") ? SpriteAlignment.LeftCenter
                : SpriteAlignment.Center;
            var pivot = alignment == SpriteAlignment.BottomCenter ? new Vector2(0.5f, 0f)
                : alignment == SpriteAlignment.LeftCenter ? new Vector2(0f, 0.5f)
                : new Vector2(0.5f, 0.5f);

            bool photo = assetPath.Contains("/Studio/");

            var importer = (TextureImporter)assetImporter;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.textureType = TextureImporterType.Sprite;
            settings.spriteMode = (int)(sliced ? SpriteImportMode.Multiple : SpriteImportMode.Single);
            settings.spritePixelsPerUnit = PixelsPerUnit;
            settings.filterMode = photo ? FilterMode.Trilinear : FilterMode.Point;
            settings.mipmapEnabled = photo;
            settings.wrapMode = TextureWrapMode.Clamp;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteAlignment = (int)alignment;
            settings.spritePivot = pivot;
            settings.spriteBorder = border;
            importer.SetTextureSettings(settings);
            importer.textureCompression = TextureImporterCompression.Uncompressed;

            // Must run after SetTextureSettings: the data provider reads the sprite mode when created.
            if (sliced) SliceRow(importer, alignment, pivot);
        }

        /// <summary>9-slice borders (left, bottom, right, top) for Image Type or Draw Mode: Sliced.</summary>
        static Vector4 NineSliceBorder(string path)
        {
            if (path.Contains("/UI/Buttons/")) return new Vector4(6, 6, 6, 6);
            if (path.Contains("/UI/Panels/")) return new Vector4(8, 8, 8, 8);
            if (path.EndsWith("/UI/Bars/bar_frame.png")) return new Vector4(2, 2, 2, 2);
            if (path.EndsWith("/UI/Tutorial/highlight_frame.png")) return new Vector4(5, 5, 5, 5);
            // Eraser end and tip stay fixed; the yellow shaft stretches.
            if (path.EndsWith("/VFX/vfx_mega_pencil.png")) return new Vector4(8, 0, 11, 0);
            return Vector4.zero;
        }

        /// <summary>
        /// Cuts a one-row strip into frames named name_0, name_1, ...: square ones, or FrameCount wide ones when the
        /// name says how many. Sprites that already exist keep their IDs so scene, prefab and SpriteAnimator references
        /// survive a reslice.
        /// </summary>
        void SliceRow(TextureImporter importer, SpriteAlignment alignment, Vector2 pivot)
        {
            var size = ReadPngSize(assetPath);
            string baseName = Path.GetFileNameWithoutExtension(assetPath);
            int frames = FrameCount(baseName);
            int cell = frames > 0 && size.x % frames == 0 ? size.x / frames : size.y;
            if (size.y == 0 || cell == 0 || size.x % cell != 0)
            {
                Debug.LogWarning($"ArtImportPostprocessor: {assetPath} is {size.x}x{size.y}, not a row of square frames " +
                                 "(or of the _<N>f count its name gives). Left unsliced.", importer);
                return;
            }

            var factory = new SpriteDataProviderFactories();
            factory.Init();
            var provider = factory.GetSpriteEditorDataProviderFromObject(importer);
            provider.InitSpriteEditorDataProvider();

            var existingIds = new Dictionary<string, GUID>();
            foreach (var r in provider.GetSpriteRects()) existingIds[r.name] = r.spriteID;

            var rects = new SpriteRect[size.x / cell];
            var pairs = new List<SpriteNameFileIdPair>(rects.Length);
            for (int i = 0; i < rects.Length; i++)
            {
                string spriteName = $"{baseName}_{i}";
                rects[i] = new SpriteRect
                {
                    name = spriteName,
                    spriteID = existingIds.TryGetValue(spriteName, out var id) ? id : GUID.Generate(),
                    rect = new Rect(i * cell, 0, cell, size.y),
                    alignment = alignment,
                    pivot = pivot,
                };
                pairs.Add(new SpriteNameFileIdPair(spriteName, rects[i].spriteID));
            }
            provider.SetSpriteRects(rects);
            provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(pairs);
            provider.Apply();
        }

        /// <summary>The N of a name ending in _&lt;N&gt;f (a strip of N frames that aren't square), else 0.</summary>
        static int FrameCount(string baseName)
        {
            var match = Regex.Match(baseName, @"_(\d+)f$");
            return match.Success ? int.Parse(match.Groups[1].Value) : 0;
        }

        /// <summary>Width and height from the PNG header; the texture isn't loaded yet during preprocess.</summary>
        static Vector2Int ReadPngSize(string path)
        {
            var header = new byte[24];
            using (var stream = File.OpenRead(path))
                if (stream.Read(header, 0, header.Length) < header.Length) return Vector2Int.zero;
            return new Vector2Int(ReadInt32BigEndian(header, 16), ReadInt32BigEndian(header, 20));
        }

        static int ReadInt32BigEndian(byte[] b, int i) => b[i] << 24 | b[i + 1] << 16 | b[i + 2] << 8 | b[i + 3];
    }
}
