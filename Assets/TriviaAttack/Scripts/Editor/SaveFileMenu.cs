using UnityEditor;

namespace TriviaAttack
{
    /// <summary>Tools > TriviaAttack menu items for the save file, handy while testing progression.</summary>
    public static class SaveFileMenu
    {
        [MenuItem("Tools/TriviaAttack/Delete Save File")]
        static void DeleteSave()
        {
            if (!EditorUtility.DisplayDialog("Delete save file?",
                    $"{SaveSystem.FilePath}\n\nStars, coins, power-ups and asked questions will be reset.", "Delete", "Cancel"))
                return;
            SaveSystem.Delete();
        }

        [MenuItem("Tools/TriviaAttack/Show Save File")]
        static void ShowSave() => EditorUtility.RevealInFinder(SaveSystem.FilePath);
    }
}
