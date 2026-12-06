using System;

namespace TriviaAttack
{
    /// <summary>One multiple-choice question, as stored in StreamingAssets/Questions/&lt;subject&gt;.json.</summary>
    [Serializable]
    public class Question
    {
        public string id;
        /// <summary>"easy", "medium" or "hard"; sets the base damage.</summary>
        public string difficulty;
        public string question;
        public string[] choices;
        /// <summary>Index into choices of the correct answer.</summary>
        public int answer;
        public string hint;
        public string explanation;
        /// <summary>Optional branch or area, e.g. "Zoology" or "Philippine History"; shown beside the difficulty.</summary>
        public string topic;
        /// <summary>The file it came from, e.g. "math". Set when loading; not stored in the JSON.</summary>
        [NonSerialized] public string subject;
    }

    /// <summary>The contents of one StreamingAssets/Questions/&lt;subject&gt;.json file.</summary>
    [Serializable]
    public class QuestionFile
    {
        public string subject;
        public Question[] questions;
    }
}
