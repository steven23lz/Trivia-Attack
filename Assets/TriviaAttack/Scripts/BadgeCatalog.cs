using System;
using TMPro;
using UnityEngine;

namespace TriviaAttack
{
    /// <summary>
    /// The Honours badges' icons by id, and the font and panel the badge pop-up uses. It lives in Resources
    /// (Resources/BadgeCatalog.asset, made by GameDataBuilder), so code in any scene can find it.
    /// </summary>
    public class BadgeCatalog : ScriptableObject
    {
        public string[] ids;
        public Sprite[] icons;
        public TMP_FontAsset displayFont;
        public Sprite panel;

        static BadgeCatalog instance;
        public static BadgeCatalog Instance => instance ? instance : instance = Resources.Load<BadgeCatalog>("BadgeCatalog");

        public Sprite Icon(string id)
        {
            int i = ids == null ? -1 : Array.IndexOf(ids, id);
            return i >= 0 && i < icons.Length ? icons[i] : null;
        }
    }
}
