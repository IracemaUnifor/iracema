using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Iracema.EditorTools
{
    /// <summary>
    /// Garante no Animator da Iracema (Player.controller) os estados novos: Dash_Iracema e o combo da
    /// lança (Combo2_Iracema = cabo em arco para cima, Combo3_Iracema = lança para baixo).
    /// Roda sozinho quando o Unity abre/recompila (só cria o que faltar) e também pelo menu
    /// "Iracema > Atualizar animações da Iracema".
    /// </summary>
    [InitializeOnLoad]
    public static class IracemaAnimacoes
    {
        const string Sprites = "Assets/Sprites/Iracema";
        const string Anims = "Assets/Sprites/Animations";
        const string ControllerPath = Anims + "/Player.controller";

        static IracemaAnimacoes()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                Atualizar(false);
            };
        }

        [MenuItem("Iracema/Atualizar animações da Iracema", priority = 20)]
        static void Menu() => Atualizar(true);

        static void Atualizar(bool log)
        {
            var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (ac == null) return;
            ConfigurarQuadros("combo2_");
            ConfigurarQuadros("combo3_");
            bool mudou = false;
            mudou |= Estado(ac, "Combo2_Iracema", "combo2_", new[] { 70f, 60f, 60f, 90f }, false);
            mudou |= Estado(ac, "Combo3_Iracema", "combo3_", new[] { 80f, 90f, 70f, 110f, 120f }, false);
            if (!Tem(ac, "Dash_Iracema")) { Fase1Builder.EnsureDashState(); mudou = true; }
            if (mudou) AssetDatabase.SaveAssets();
            if (log || mudou) Debug.Log("[Iracema] Animações da Iracema atualizadas (dash e combo da lança).");
        }

        static bool Tem(AnimatorController ac, string nome)
        {
            foreach (var st in ac.layers[0].stateMachine.states)
                if (st.state.name == nome) return true;
            return false;
        }

        /// <summary>Mesmo padrão dos outros quadros normalizados: 360×240, 100 px/u, pivô nos pés (0,5; 0,05).</summary>
        static void ConfigurarQuadros(string prefixo)
        {
            foreach (var guid in AssetDatabase.FindAssets(prefixo + " t:Texture2D", new[] { Sprites }))
            {
                string p = AssetDatabase.GUIDToAssetPath(guid);
                if (!System.IO.Path.GetFileName(p).StartsWith(prefixo)) continue;
                if (!(AssetImporter.GetAtPath(p) is TextureImporter imp)) continue;
                var s = new TextureImporterSettings();
                imp.ReadTextureSettings(s);
                if (imp.textureType == TextureImporterType.Sprite && imp.spriteImportMode == SpriteImportMode.Single
                    && Mathf.Approximately(imp.spritePixelsPerUnit, 100f) && imp.filterMode == FilterMode.Point
                    && s.spriteAlignment == (int)SpriteAlignment.Custom && Mathf.Approximately(s.spritePivot.y, 0.05f))
                    continue;
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.spritePixelsPerUnit = 100f;
                imp.filterMode = FilterMode.Point;
                imp.mipmapEnabled = false;
                imp.alphaIsTransparency = true;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.ReadTextureSettings(s);
                s.spriteAlignment = (int)SpriteAlignment.Custom;
                s.spritePivot = new Vector2(0.5f, 0.05f);
                s.spriteMeshType = SpriteMeshType.FullRect;
                imp.SetTextureSettings(s);
                imp.SaveAndReimport();
            }
        }

        /// <summary>Cria o clipe (cada quadro com a sua duração em ms) e o estado, se ainda não existirem.</summary>
        static bool Estado(AnimatorController ac, string nome, string prefixo, float[] ms, bool loop)
        {
            if (Tem(ac, nome)) return false;
            string path = $"{Anims}/{nome}.anim";
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (clip == null)
            {
                clip = new AnimationClip { frameRate = 60f, name = nome };
                var keys = new List<ObjectReferenceKeyframe>();
                float t = 0f;
                Sprite last = null;
                for (int i = 0; i < ms.Length; i++)
                {
                    var sp = Quadro($"{prefixo}{i:00}");
                    if (sp == null) { Debug.LogError($"[Iracema] Quadro não encontrado: {prefixo}{i:00}"); return false; }
                    keys.Add(new ObjectReferenceKeyframe { time = t, value = sp });
                    t += ms[i] / 1000f;
                    last = sp;
                }
                keys.Add(new ObjectReferenceKeyframe { time = t, value = last }); // segura o último quadro
                AnimationUtility.SetObjectReferenceCurve(clip,
                    EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), keys.ToArray());
                var settings = AnimationUtility.GetAnimationClipSettings(clip);
                settings.loopTime = loop;
                AnimationUtility.SetAnimationClipSettings(clip, settings);
                AssetDatabase.CreateAsset(clip, path);
            }
            ac.AddMotion(clip, 0);
            return true;
        }

        static Sprite Quadro(string nome)
        {
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath($"{Sprites}/{nome}.png"))
                if (o is Sprite s) return s;
            return null;
        }
    }
}
