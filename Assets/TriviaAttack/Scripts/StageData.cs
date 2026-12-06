using UnityEngine;

namespace TriviaAttack
{
    /// <summary>One stage: its background, which questions it asks, and the wave of enemies.</summary>
    [CreateAssetMenu(menuName = "TriviaAttack/Stage Data", fileName = "StageData")]
    public class StageData : ScriptableObject
    {
        public string displayName = "1-1";
        [Header("Background layers")]
        public Sprite sky;
        public Sprite far;
        public Sprite ground;
        [Header("Questions")]
        [Tooltip("Question files to draw from: StreamingAssets/Questions/<subject>.json.")]
        public string[] subjects = { "math", "english" };
        [Tooltip("Difficulties asked: easy, medium, hard. Empty asks all of them.")]
        public string[] difficulties = { "easy" };
        [Header("Enemies")]
        [Tooltip("Fought one after another.")]
        public EnemyData[] wave;
    }
}
