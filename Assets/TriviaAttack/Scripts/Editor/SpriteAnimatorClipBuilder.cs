using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace TriviaAttack
{
    /// <summary>
    /// Builds SpriteAnimator clips from a character's _animations.json (strip, fps, loop) using the strip
    /// sprites sliced by ArtImportPostprocessor, so frames never have to be dragged in by hand.
    /// Right-click a SpriteAnimator or an EnemyData > Build Clips From Animation JSON, or call Build from editor code.
    /// </summary>
    public static class SpriteAnimatorClipBuilder
    {
        [Serializable]
        class AnimationSheet
        {
            public AnimationEntry[] animations;
        }

        [Serializable]
        class AnimationEntry
        {
            public string name;
            public string strip;
            public int frames;
            public float fps;
            public bool loop;
        }

        [MenuItem("CONTEXT/SpriteAnimator/Build Clips From Animation JSON...")]
        static void BuildFromContextMenu(MenuCommand command)
        {
            string picked = EditorUtility.OpenFilePanel("Character animations JSON", "Assets/TriviaAttack/Art/Characters", "json");
            if (string.IsNullOrEmpty(picked)) return;
            string jsonPath = FileUtil.GetProjectRelativePath(picked);
            if (string.IsNullOrEmpty(jsonPath))
            {
                Debug.LogError($"SpriteAnimatorClipBuilder: {picked} is not inside this project.");
                return;
            }
            Build((SpriteAnimator)command.context, jsonPath);
        }

        [MenuItem("CONTEXT/EnemyData/Build Clips From Animation JSON")]
        static void BuildEnemyFromContextMenu(MenuCommand command) => Build((EnemyData)command.context);

        /// <summary>Replaces the animator's clips with one clip per animation listed in the JSON.</summary>
        public static void Build(SpriteAnimator animator, string jsonPath)
        {
            var clips = LoadClips(jsonPath, animator);
            if (clips == null) return;

            Undo.RecordObject(animator, "Build Sprite Animator Clips");
            animator.clips = clips;
            animator.startClip = RestClip(clips, animator.startClip);
            EditorUtility.SetDirty(animator);

            // Show the resting pose in the Scene view.
            var renderer = animator.GetComponent<SpriteRenderer>();
            Undo.RecordObject(renderer, "Build Sprite Animator Clips");
            renderer.sprite = clips.First(c => c.name == animator.startClip).frames.FirstOrDefault();
        }

        /// <summary>Replaces the enemy's clips with one clip per animation in its animationsJson.</summary>
        public static void Build(EnemyData enemy)
        {
            if (enemy.animationsJson == null)
            {
                Debug.LogError($"SpriteAnimatorClipBuilder: {enemy.name} has no animationsJson.", enemy);
                return;
            }
            var clips = LoadClips(AssetDatabase.GetAssetPath(enemy.animationsJson), enemy);
            if (clips == null) return;

            Undo.RecordObject(enemy, "Build Enemy Clips");
            enemy.clips = clips;
            enemy.startClip = RestClip(clips, enemy.startClip);
            EditorUtility.SetDirty(enemy);
        }

        /// <summary>One clip per animation in the JSON, or null (with an error) if it lists none.</summary>
        static List<SpriteAnimator.Clip> LoadClips(string jsonPath, UnityEngine.Object context)
        {
            var sheet = JsonUtility.FromJson<AnimationSheet>(File.ReadAllText(jsonPath));
            if (sheet?.animations == null || sheet.animations.Length == 0)
            {
                Debug.LogError($"SpriteAnimatorClipBuilder: no animations found in {jsonPath}.", context);
                return null;
            }
            string folder = Path.GetDirectoryName(jsonPath).Replace('\\', '/');
            bool isEnemy = Path.GetFileName(jsonPath).StartsWith("enemy_");

            var clips = new List<SpriteAnimator.Clip>();
            foreach (var entry in sheet.animations)
            {
                var frames = AssetDatabase.LoadAllAssetsAtPath($"{folder}/{entry.strip}")
                    .OfType<Sprite>()
                    .OrderBy(FrameIndex)
                    .ToArray();
                if (frames.Length != entry.frames)
                    Debug.LogWarning($"SpriteAnimatorClipBuilder: {entry.strip} should have {entry.frames} frames but has {frames.Length}.", context);

                clips.Add(new SpriteAnimator.Clip
                {
                    name = entry.name,
                    frames = frames,
                    fps = entry.fps,
                    loop = entry.loop,
                    eventFrame = EventFrame(entry.name, isEnemy),
                });
            }
            return clips;
        }

        /// <summary>startClip if the clips have it; otherwise the first clip (flying enemies have "fly", not "idle").</summary>
        static string RestClip(List<SpriteAnimator.Clip> clips, string startClip) =>
            clips.Any(c => c.name == startClip) ? startClip : clips[0].name;

        /// <summary>The frame where the hit lands or the spell fires, from the art pack README.</summary>
        static int EventFrame(string animation, bool isEnemy) => animation switch
        {
            "attack" => isEnemy ? 2 : 3,
            "cast" => 3,
            _ => -1,
        };

        static int FrameIndex(Sprite sprite) => int.Parse(sprite.name.Substring(sprite.name.LastIndexOf('_') + 1));
    }
}
