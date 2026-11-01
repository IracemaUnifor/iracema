using UnityEngine;

namespace Iracema
{
    /// <summary>
    /// Save mínimo: guarda a última fase alcançada. Será expandido quando as fases existirem
    /// (vida, Seiva, subarma, conchas...).
    /// </summary>
    public static class SaveSystem
    {
        const string KeyScene = "iracema.save.cena";

        public static bool HasSave => PlayerPrefs.HasKey(KeyScene);

        public static string SavedScene => PlayerPrefs.GetString(KeyScene, SceneNames.Fase1);

        public static void Save(string sceneName)
        {
            PlayerPrefs.SetString(KeyScene, sceneName);
            PlayerPrefs.Save();
        }

        public static void DeleteSave()
        {
            PlayerPrefs.DeleteKey(KeyScene);
            PlayerPrefs.Save();
        }
    }
}
