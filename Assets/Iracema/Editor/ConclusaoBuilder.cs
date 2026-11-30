using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Iracema.EditorTools
{
    /// <summary>
    /// Menu "Iracema > Gerar Conclusão": a cena final (quadros 56 a 60 do storyboard, pasta "Conclusao"
    /// do Drive). Parte de uma cópia da Introducao (mesmos quadros com narração e o mesmo estilo) e
    /// troca as artes; termina na frase final do romance e volta ao menu. A Fase 5 já leva até ela.
    /// </summary>
    public static class ConclusaoBuilder
    {
        const string IntroPath = "Assets/Iracema/Scenes/Introducao.unity";
        const string ScenePath = "Assets/Iracema/Scenes/Conclusao.unity";
        const string Art = "Assets/Iracema/Art/Conclusao";

        [MenuItem("Iracema/Gerar Conclusão", priority = 6)]
        public static void BuildMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Build();
            EditorUtility.DisplayDialog("Iracema", "Conclusão gerada! Aperte Play na cena Conclusao.", "OK");
        }

        public static void Build()
        {
            ConfigureArt();
            if (File.Exists(ScenePath)) AssetDatabase.DeleteAsset(ScenePath);
            AssetDatabase.CopyAsset(IntroPath, ScenePath);
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            IntroCutscene cut = null;
            foreach (var root in scene.GetRootGameObjects())
                if (cut == null) cut = root.GetComponentInChildren<IntroCutscene>(true);
            if (cut == null)
            {
                Debug.LogError("[Iracema] A Introducao não tem IntroCutscene: não dá para montar a conclusão.");
                return;
            }

            // Os quadros já trazem o texto desenhado: a legenda fica vazia neles.
            cut.panels = new[]
            {
                Panel("q56_lagoa_volta_ao_normal", "q56", ""),
                Panel("q57_portal_sobre_a_agua", "q57", ""),
                Panel("q58_lagoa_vira_acervo", "q58", ""),
                Panel("q59_diante_da_pintura", "q59", ""),
                Panel("q60_contando_a_historia", "q60", ""),
                new IntroPanel { text = "FIM\n\n“Tudo passa sobre a terra.”\nJosé de Alencar, Iracema (1865)", hold = 6f },
            };
            cut.nextScene = SceneNames.MainMenu;
            // começa na calma da lagoa; na volta ao acervo o tema da jornada toca de novo
            cut.ambienceTrack = Music.Fase5;
            cut.ambienceFadeOutArt = "-";
            cut.portalTrack = Music.Portal;
            cut.musicStartArt = "q58";
            cut.musicTrack = Music.Intro;
            EditorUtility.SetDirty(cut);

            EditorSceneManager.SaveScene(scene);
            Fase1Builder.AddToBuild(ScenePath);
        }

        static IntroPanel Panel(string file, string art, string text) => new IntroPanel
        {
            image = AssetDatabase.LoadAssetAtPath<Sprite>($"{Art}/{file}.jpg"),
            art = art,
            text = text,
            hold = 5f,
        };

        static void ConfigureArt()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            foreach (var path in Directory.GetFiles(Art, "*.jpg"))
            {
                if (!(AssetImporter.GetAtPath(path.Replace('\\', '/')) is TextureImporter imp)) continue;
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.filterMode = FilterMode.Bilinear;
                imp.mipmapEnabled = false;
                imp.maxTextureSize = 2048;
                imp.textureCompression = TextureImporterCompression.CompressedHQ;
                imp.SaveAndReimport();
            }
        }
    }
}
