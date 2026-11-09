using UnityEngine;

namespace Iracema
{
    /// <summary>
    /// Save em PlayerPrefs: última fase alcançada e o progresso da jornada
    /// (Seiva, conchas e subarmas coletadas).
    /// </summary>
    public static class SaveSystem
    {
        const string KeyScene = "iracema.save.cena";
        const string KeySeiva = "iracema.save.seiva";
        const string KeyConchas = "iracema.save.conchas";
        const string KeySubarmas = "iracema.save.subarmas";

        public static bool HasSave => PlayerPrefs.HasKey(KeyScene);

        public static string SavedScene => PlayerPrefs.GetString(KeyScene, SceneNames.Fase1);

        public static void Save(string sceneName)
        {
            PlayerPrefs.SetString(KeyScene, sceneName);
            PlayerPrefs.Save();
        }

        /// <summary>Grava a fase e o progresso atual (chamado em checkpoints e no fim da fase).</summary>
        public static void SaveProgress(string sceneName, int seiva, int conchas, string subarmas)
        {
            PlayerPrefs.SetString(KeyScene, sceneName);
            PlayerPrefs.SetInt(KeySeiva, seiva);
            PlayerPrefs.SetInt(KeyConchas, conchas);
            PlayerPrefs.SetString(KeySubarmas, subarmas ?? "");
            PlayerPrefs.Save();
        }

        public static int SavedSeiva => PlayerPrefs.GetInt(KeySeiva, 0);
        public static int SavedConchas => PlayerPrefs.GetInt(KeyConchas, 0);
        /// <summary>Subarmas separadas por vírgula, da base para o topo da pilha.</summary>
        public static string SavedSubarmas => PlayerPrefs.GetString(KeySubarmas, "");

        public static void DeleteSave()
        {
            PlayerPrefs.DeleteKey(KeyScene);
            PlayerPrefs.DeleteKey(KeySeiva);
            PlayerPrefs.DeleteKey(KeyConchas);
            PlayerPrefs.DeleteKey(KeySubarmas);
            PlayerPrefs.Save();
        }
    }
}
