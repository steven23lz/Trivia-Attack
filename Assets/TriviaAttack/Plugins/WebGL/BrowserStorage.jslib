// Web builds keep Application.persistentDataPath in the browser's IndexedDB. Writes land in memory first; this
// copies them to IndexedDB so the save survives closing the tab (SaveSystem calls it after each save or delete).
mergeInto(LibraryManager.library, {
  TriviaAttack_SyncFiles: function () {
    FS.syncfs(false, function (err) {
      if (err) console.warn("Trivia Attack: saving to browser storage failed", err);
    });
  }
});
