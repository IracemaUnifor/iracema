using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Iracema.EditorTools
{
    /// <summary>
    /// Menu "Iracema > Gerar Fase 2 (Rio)": monta a cena Fase2_Rio (descida do rio de canoa) seguindo
    /// os quadros 17 a 25 do storyboard. A cena inteira é recriada; o roteiro fica em <see cref="RioDirector"/>.
    /// Arte em Assets/Iracema/Art/Fase2 (do Drive: quadros da pasta "Fase 2" e os fundos de
    /// "Iracema_Fundos_Sequenciais_Unity/02_O_Rio"); pedras, troncos e coletáveis vêm da Fase 1.
    /// </summary>
    public static class Fase2Builder
    {
        const string ScenePath = "Assets/Iracema/Scenes/Fase2_Rio.unity";
        const string Art = "Assets/Iracema/Art/Fase2";
        const string Art1 = "Assets/Iracema/Art/Fase1";
        const string IracemaSprites = "Assets/Sprites/Iracema";
        const string FontPath = "Assets/Iracema/Fonts/PixelifySans-SemiBold.ttf";

        static readonly Color Cream = new Color32(235, 217, 180, 255);

        [MenuItem("Iracema/Gerar Fase 2 (Rio)", priority = 2)]
        public static void BuildMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (!EditorUtility.DisplayDialog("Iracema",
                    "A cena Fase2_Rio será recriada do zero (a cartela provisória sai). Continuar?", "Gerar", "Cancelar"))
                return;
            Build();
            EditorUtility.DisplayDialog("Iracema", "Fase 2 gerada!\n\nAperte Play na Fase2_Rio, " +
                                                   "ou jogue a Fase 1 até o fim.", "OK");
        }

        /// <summary>Também usado em linha de comando: -executeMethod Iracema.EditorTools.Fase2Builder.Build</summary>
        public static void Build()
        {
            ConfigureArt();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject("Fase2").transform;

            var cam = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
            cam.gameObject.AddComponent<AudioListener>();
            cam.orthographic = true;
            cam.orthographicSize = 5.4f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.transform.position = new Vector3(0f, 0f, -10f);

            var light = new GameObject("Luz Global").AddComponent<Light2D>();
            light.transform.SetParent(root);
            light.lightType = Light2D.LightType.Global;
            light.intensity = 1f;

            var world = new GameObject("Mundo").transform;
            world.SetParent(root);

            var fundo = BuildBackground(root);
            var canoa = BuildCanoa(root, world);
            var models = new GameObject("Modelos (desligados)").transform;
            models.SetParent(root);

            var hud = Fase1Builder.BuildSharedUI(root, out _, out _);
            AdaptHud(hud);
            BuildStoryOverlay(hud.transform);

            var dir = new GameObject("RioDirector").AddComponent<RioDirector>();
            dir.transform.SetParent(root);
            dir.canoa = canoa;
            dir.fundo = fundo;
            dir.world = world;
            dir.topo = BuildTopo(root);

            dir.abertura = Q("q00_titulo", "q17_chegada_ao_rio", "q17_1_margem_observa_a_correnteza",
                             "q17_2_memoria_da_aldeia", "q17_3_encontra_a_canoa", "q17_4_canoa_nas_corredeiras");
            dir.canoaSeParte = Q("q17_5_a_canoa_se_parte");
            dir.pausa = Q("q21_1_pausa_para_descansar", "q21_2_saudade_na_fogueira", "q21_3_lanca_melhorada");
            dir.fundoDoRio = Q("q22_o_redemoinho", "q22_1_aguas_profundas", "q22_2_ela_emerge_cansada",
                               "q23_1_o_ser_das_aguas", "q23_2_o_espirito_fala_1", "q23_3_o_espirito_fala_2",
                               "q23_4_o_espirito_fala_3", "q23_5_tocha");
            dir.templo = Q("q24_1_entrada_do_templo_escondido", "q24_2_amuleto_sagrado", "q24_3_o_amuleto_aquece");
            dir.guardiao = Q("q24_4_criaturas_brilhantes", "q24_5_guardiao_se_revela", "q24_6_grande_espirito_do_rio");
            dir.final = Q("q24_7_o_espirito_se_desfaz", "q25_passagem_pelo_rio", "q25_1_o_rio_seca", "q25_2_chegada_ao_sertao");

            dir.pedra = Sp("Gerados/pedra_cima_01");
            dir.tronco = Sp1("Elementos/fallen_log");
            dir.seiva = Sp1("Gerados/seiva");
            dir.concha = Sp1("Gerados/concha");
            dir.fruto = Sp1("Gerados/caju");
            dir.faca = Sp1("Gerados/faca");
            dir.tocha = Sp1("Gerados/tocha");
            dir.amuleto = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Iracema/Resources/Iracema/Icones/amuleto.png");
            dir.espuma = Sp("Gerados/espuma");
            dir.redemoinho = Frames("Gerados/redemoinho", 4);

            var orbs = Frames("Gerados/orbe", 2);
            dir.peixeModelo = BuildPeixe(models);
            dir.criaturaModelo = BuildCriatura(models, world, orbs);
            dir.jacareModelo = BuildJacare(models);
            dir.espiritoModelo = BuildEspirito(models, world, orbs);

            Layers.Setup();
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddToBuild();
        }

        // =====================================================================================
        // Arte

        internal static void ConfigureArt()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            foreach (var path in Directory.GetFiles(Art, "*.png", SearchOption.AllDirectories))
            {
                string p = path.Replace('\\', '/');
                if (!(AssetImporter.GetAtPath(p) is TextureImporter imp)) continue;
                string folder = Path.GetFileName(Path.GetDirectoryName(p));
                bool painting = folder == "Quadros" || folder == "Fundos";
                bool generated = folder == "Gerados";

                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.spritePixelsPerUnit = generated ? 32 : 100;
                imp.mipmapEnabled = false;
                imp.alphaIsTransparency = true;
                imp.filterMode = painting ? FilterMode.Bilinear : FilterMode.Point;
                imp.textureCompression = painting ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Uncompressed;
                imp.maxTextureSize = 2048;
                imp.wrapMode = TextureWrapMode.Clamp;
                var s = new TextureImporterSettings();
                imp.ReadTextureSettings(s);
                s.spriteMeshType = SpriteMeshType.FullRect;
                s.spriteAlignment = (int)(folder == "Inimigos" ? SpriteAlignment.BottomCenter : SpriteAlignment.Center);
                imp.SetTextureSettings(s);
                imp.SaveAndReimport();
            }
        }

        static Sprite Load(string path)
        {
            var s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (s == null)
                foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path))
                    if (o is Sprite sp) { s = sp; break; }
            if (s == null) Debug.LogError($"[Iracema] Sprite não encontrado: {path}");
            return s;
        }

        static Sprite Sp(string rel) => Load($"{Art}/{rel}.png");
        static Sprite Sp1(string rel) => Load($"{Art1}/{rel}.png");
        static Sprite Ira(string name) => Load($"{IracemaSprites}/{name}.png");

        static Sprite[] Frames(string prefix, int count)
        {
            var list = new Sprite[count];
            for (int i = 0; i < count; i++) list[i] = Sp($"{prefix}_{i:00}");
            return list;
        }

        static Sprite[] Q(params string[] names)
        {
            var list = new Sprite[names.Length];
            for (int i = 0; i < names.Length; i++) list[i] = Sp("Quadros/" + names[i]);
            return list;
        }

        // =====================================================================================
        // Cenário e canoa

        static RioFundo BuildBackground(Transform root)
        {
            var go = new GameObject("Fundo (trechos do rio)");
            go.transform.SetParent(root);
            var fundo = go.AddComponent<RioFundo>();
            SpriteRenderer Layer(string name, int order)
            {
                var sr = new GameObject(name).AddComponent<SpriteRenderer>();
                sr.transform.SetParent(go.transform, false);
                sr.sortingOrder = order;
                return sr;
            }
            fundo.back = Layer("Trecho anterior", -201);
            fundo.front = Layer("Trecho atual", -200);
            fundo.trechos = new Sprite[7];
            for (int i = 0; i < 7; i++) fundo.trechos[i] = Sp($"Fundos/trecho_{i + 1:00}");
            fundo.foam = Sp("Gerados/espuma");

            // véu de água sobre a faixa navegável: deixa claro por onde a canoa anda
            var veil = Layer("Agua (faixa navegavel)", -150);
            veil.sprite = Sp1("Gerados/branco");
            veil.drawMode = SpriteDrawMode.Sliced;
            veil.size = new Vector2(30f, 4.6f);
            veil.transform.position = new Vector3(0f, -3.15f, 0f);
            veil.color = new Color(0.1f, 0.38f, 0.66f, 0.38f);
            var edge = Layer("Agua (borda)", -149);
            edge.sprite = veil.sprite;
            edge.drawMode = SpriteDrawMode.Sliced;
            edge.size = new Vector2(30f, 0.08f);
            edge.transform.position = new Vector3(0f, -0.86f, 0f);
            edge.color = new Color(0.85f, 0.95f, 1f, 0.55f);
            return fundo;
        }

        /// <summary>Corredeiras vistas de cima: água, duas margens e a canoa apontando rio abaixo.</summary>
        static RioTopo BuildTopo(Transform root)
        {
            var go = new GameObject("Rio visto de cima");
            go.transform.SetParent(root);
            var topo = go.AddComponent<RioTopo>();
            var white = Sp1("Gerados/branco");
            void Rect(string name, float x, float w, Color c, int order)
            {
                var sr = Child(go.transform, name, white, new Vector2(x, 0f), 1f);
                sr.drawMode = SpriteDrawMode.Sliced;
                sr.size = new Vector2(w, 12f);
                sr.color = c;
                sr.sortingOrder = order;
            }
            Rect("Agua", 0f, 30f, new Color32(32, 96, 150, 255), -50);
            Rect("Agua clara", 0f, 7.5f, new Color32(44, 122, 176, 255), -49);
            foreach (var side in new[] { -1f, 1f })
            {
                Rect("Margem", side * 8.3f, 6.2f, new Color32(46, 92, 40, 255), 30);
                Rect("Barranco", side * 5.35f, 0.3f, new Color32(120, 86, 52, 255), 31);
                Rect("Mata", side * 9.6f, 3f, new Color32(28, 64, 30, 255), 32);
            }
            var things = new GameObject("Coisas no rio").transform;
            things.SetParent(go.transform);
            topo.things = things;
            topo.canoa = Child(go.transform, "Canoa (de cima)", Sp("Gerados/canoa_cima"), new Vector2(0f, -3.6f), 1f);
            topo.canoa.sortingOrder = 20;
            topo.pedras = Frames("Gerados/pedra_cima", 3);
            topo.moitas = Frames("Gerados/moita", 3);
            topo.tronco = Sp("Gerados/tronco_cima");
            topo.seiva = Sp1("Gerados/seiva");
            topo.espuma = Sp("Gerados/espuma");
            go.SetActive(false);
            return topo;
        }

        static Canoa BuildCanoa(Transform root, Transform world)
        {
            var go = new GameObject("Canoa (Iracema)");
            go.transform.SetParent(root);
            go.transform.position = new Vector3(-5.5f, -3.2f, 0f);
            var c = go.AddComponent<Canoa>();

            c.boat = Child(go.transform, "Barco", Sp("Gerados/canoa"), Vector2.zero, 1.15f);
            c.iracema = Child(go.transform, "Iracema", Ira("idle_00"), new Vector2(-0.15f, -0.05f), 0.95f);
            c.shield = Child(go.transform, "Brilho do amuleto", Sp("Gerados/brilho"), new Vector2(0f, 0.75f), 2.2f);
            c.shield.enabled = false;

            c.canoaSprite = Sp("Gerados/canoa");
            c.jangadaSprite = Sp("Gerados/jangada");
            c.idleFrames = new Sprite[8];
            for (int i = 0; i < 8; i++) c.idleFrames[i] = Ira($"idle_{i:00}");
            c.throwFrames = new Sprite[6];
            for (int i = 0; i < 6; i++) c.throwFrames[i] = Ira($"attack_spear_{i:00}");
            c.hurtFrame = Ira("hit_damage_01");

            c.spearSprite = Sp("Gerados/lanca");
            c.arrowSprite = Sp1("Gerados/flecha");
            c.knifeSprite = Sp1("Gerados/faca");
            c.torchSprite = Sp1("Gerados/tocha");
            c.projectiles = world;
            return c;
        }

        static SpriteRenderer Child(Transform parent, string name, Sprite sprite, Vector2 pos, float scale)
        {
            var sr = new GameObject(name).AddComponent<SpriteRenderer>();
            sr.transform.SetParent(parent, false);
            sr.transform.localPosition = pos;
            sr.transform.localScale = Vector3.one * scale;
            sr.sprite = sprite;
            return sr;
        }

        // =====================================================================================
        // Inimigos (modelos desligados; o RioDirector cria cópias)

        static T Enemy<T>(Transform models, string name, Sprite sprite, float scale, Color tint, int health,
                          Vector2 hitHalf, Vector2 hitOffset) where T : RioEnemy
        {
            var go = new GameObject(name);
            go.SetActive(false);
            go.transform.SetParent(models);
            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.gravityScale = 0f;
            var e = go.AddComponent<T>();
            e.body = Child(go.transform, "Corpo", sprite, Vector2.zero, scale);
            e.tint = tint;
            e.artFacesRight = true;
            e.maxHealth = health;
            e.seivaDrop = 0;
            e.conchasDrop = 0;
            e.hitPush = 0f;
            e.hitHalfSize = hitHalf;
            e.hitOffset = hitOffset;
            return e;
        }

        static RioHazard Contact(RioEnemy e, Vector2 half, Vector2 offset, int damage)
        {
            var go = new GameObject("Contato");
            go.transform.SetParent(e.transform, false);
            var h = go.AddComponent<RioHazard>();
            h.halfSize = half;
            h.offset = offset;
            h.damage = damage;
            e.contact = h;
            return h;
        }

        static void Alert(RioEnemy e, float height)
        {
            e.alert = Child(e.transform, "Alerta !", Sp("Gerados/alerta"), new Vector2(0f, height), 1.6f);
            e.alert.enabled = false;
        }

        static Peixe BuildPeixe(Transform models)
        {
            var p = Enemy<Peixe>(models, "Peixe", Sp("Elementos/peixe"), 1.3f, Color.white, 1,
                                 new Vector2(0.45f, 0.35f), Vector2.zero);
            return p;
        }

        static CriaturaDoRio BuildCriatura(Transform models, Transform world, Sprite[] orbs)
        {
            var c = Enemy<CriaturaDoRio>(models, "Criatura do Rio", Sp("Inimigos/criatura_do_rio"), 1.5f,
                                         new Color(0.75f, 0.95f, 1f), 10, new Vector2(1.4f, 0.65f), new Vector2(0f, 0.85f));
            Contact(c, new Vector2(1.3f, 0.3f), new Vector2(0f, 0.2f), 1);
            Alert(c, 2.4f);
            c.orbFrames = orbs;
            c.projectiles = world;
            return c;
        }

        static JacareGigante BuildJacare(Transform models)
        {
            var j = Enemy<JacareGigante>(models, "Jacaré Gigante", Sp("Inimigos/criatura_do_rio"), 2.2f,
                                         new Color(0.72f, 0.88f, 0.55f), 14, new Vector2(2f, 0.75f), new Vector2(0f, 1f));
            Contact(j, new Vector2(2f, 0.3f), new Vector2(0f, 0.2f), 1);
            Alert(j, 3f);
            j.ripple = Child(j.transform, "Borbulhas", Sp("Gerados/redemoinho_00"), new Vector2(0f, 0.05f), 3f);
            j.ripple.color = new Color(1f, 1f, 1f, 0.75f);
            j.ripple.enabled = false;
            return j;
        }

        static GrandeEspirito BuildEspirito(Transform models, Transform world, Sprite[] orbs)
        {
            var g = Enemy<GrandeEspirito>(models, "Grande Espírito do Rio", Sp("Inimigos/criatura_do_rio"), 3.2f,
                                          new Color(0.55f, 0.95f, 1f), 26, new Vector2(2.7f, 1.4f), new Vector2(0f, 1.8f));
            Contact(g, new Vector2(2.4f, 0.3f), new Vector2(0f, 0.2f), 2);
            Alert(g, 4.4f);
            g.glow = Child(g.transform, "Brilho", Sp("Gerados/brilho"), new Vector2(0f, 1.8f), 8f);
            g.orbFrames = orbs;
            g.whirlFrames = Frames("Gerados/redemoinho", 4);
            g.projectiles = world;
            return g;
        }

        // =====================================================================================
        // Interface

        /// <summary>O HUD vem da Fase 1; aqui só mudam os textos de ajuda e entra o ícone do amuleto.</summary>
        static void AdaptHud(Hud hud)
        {
            var icons = hud.subweaponSprites;
            if (icons != null && icons.Length > (int)Subweapon.Amuleto) icons[(int)Subweapon.Amuleto] = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Iracema/Resources/Iracema/Icones/amuleto.png");

            void SetText(string path, string text)
            {
                var t = hud.transform.Find(path);
                if (t != null && t.GetComponent<Text>() != null) t.GetComponent<Text>().text = text;
                else Debug.LogWarning($"[Iracema] Texto do HUD não encontrado: {path}");
            }
            SetText("Palco/Morte/Ajuda", "ENTER: TENTAR DE NOVO ESTE TRECHO DO RIO        ESC: MENU");
            SetText("Palco/Pausa/Controles", "CONDUZIR: ↑ ↓ ← → / W A S D    LANÇA: J / C / ESPAÇO / Z");
            SetText("Palco/Pausa/Controles2", "SUBARMA: K / L    TROCAR ARMA: TAB / 1 2 3");
        }

        internal static void BuildStoryOverlay(Transform canvas)
        {
            var font = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
            var stage = canvas.Find("Palco");
            var white = Sp1("Gerados/branco");

            var back = NewImage("Historia", stage, white);
            back.color = Color.black;
            Place(back.rectTransform, 0, 0, 2400, 1400);
            var story = back.gameObject.AddComponent<HistoriaRio>();
            story.group = back.gameObject.AddComponent<CanvasGroup>();

            story.picture = NewImage("Quadro", back.transform, null);
            story.picture.preserveAspect = true;
            Place(story.picture.rectTransform, 0, 8, 1000, 540);

            var prompt = new GameObject("Avancar", typeof(RectTransform)) { layer = 5 }.AddComponent<Text>();
            prompt.transform.SetParent(back.transform, false);
            prompt.font = font;
            prompt.text = "ENTER ▶     ESC: PULAR";
            prompt.fontSize = 16;
            prompt.alignment = TextAnchor.MiddleRight;
            prompt.color = Cream;
            prompt.raycastTarget = false;
            prompt.horizontalOverflow = HorizontalWrapMode.Overflow;
            Place(prompt.rectTransform, 300, -272, 380, 26);
            prompt.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.9f);
            story.prompt = prompt;

            back.transform.SetAsLastSibling(); // por cima do HUD, do diálogo e da tela de morte
        }

        static Image NewImage(string name, Transform parent, Sprite sprite)
        {
            var go = new GameObject(name, typeof(RectTransform)) { layer = 5 };
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.raycastTarget = false;
            return img;
        }

        static void Place(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
        }

        static void AddToBuild()
        {
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (list.Exists(s => s.path == ScenePath)) return;
            list.Add(new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
