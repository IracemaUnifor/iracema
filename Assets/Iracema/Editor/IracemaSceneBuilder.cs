using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Iracema.EditorTools
{
    /// <summary>
    /// Menu "Iracema > Gerar Telas Iniciais": configura os sprites e cria as cenas
    /// Titulo, MenuPrincipal, Introducao e Fase1_Mata, já ligadas e na lista do build.
    /// Pode ser rodado de novo a qualquer momento (recria as cenas).
    /// </summary>
    public static class IracemaSceneBuilder
    {
        const string Root = "Assets/Iracema";
        const string ArtUI = Root + "/Art/UI";
        const string ArtIntro = Root + "/Art/Intro";
        const string ScenesDir = Root + "/Scenes";
        const string FontPath = Root + "/Fonts/PixelifySans-SemiBold.ttf";

        // A arte de referência tem 1024x572; o "palco" da UI tem 1024x576 (16:9).
        const float StageW = 1024f, StageH = 576f, ArtH = 572f;

        static readonly Color Cream = new Color32(235, 217, 180, 255);
        static readonly Color Gold = new Color32(255, 211, 107, 255);

        // Bordas para 9-slice (esquerda, baixo, direita, cima) em pixels do sprite.
        static readonly Dictionary<string, Vector4> Borders = new Dictionary<string, Vector4>
        {
            { "btn_normal", new Vector4(36, 8, 36, 8) },
            { "btn_selected", new Vector4(36, 8, 36, 8) },
            { "row_normal", new Vector4(20, 8, 20, 8) },
            { "row_selected", new Vector4(20, 8, 20, 8) },
            { "panel", new Vector4(18, 18, 18, 18) },
        };

        static Font font;

        // -----------------------------------------------------------------------------------
        [UnityEditor.MenuItem("Iracema/Gerar Telas Iniciais", priority = 0)]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            if (File.Exists(ScenePath(SceneNames.Title)) &&
                !EditorUtility.DisplayDialog("Iracema", "As cenas das telas iniciais já existem e serão recriadas " +
                                                        "(mudanças feitas à mão nelas serão perdidas). Continuar?",
                                             "Recriar", "Cancelar"))
                return;

            missingSprites.Clear();
            ConfigureImporters();
            font = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
            if (font == null) Debug.LogWarning("[Iracema] Fonte não encontrada em " + FontPath);
            Directory.CreateDirectory(ScenesDir);

            BuildTitle();
            BuildMainMenu();
            BuildIntro();
            // A Fase 1 jogável é montada por "Iracema > Gerar Fase 1 (Mata)"; aqui só cria a provisória se faltar.
            if (!File.Exists(ScenePath(SceneNames.Fase1))) BuildPhase1();
            if (!File.Exists(ScenePath(SceneNames.Fase2))) BuildPhase2();
            AddScenesToBuild();

            EditorSceneManager.OpenScene(ScenePath(SceneNames.Title));
            if (missingSprites.Count > 0)
                EditorUtility.DisplayDialog("Iracema", "As cenas foram criadas, mas " + missingSprites.Count +
                    " imagem(ns) não carregaram (as telas vão aparecer brancas).\n\nVeja os detalhes em vermelho no Console.", "OK");
            else
                EditorUtility.DisplayDialog("Iracema", "Telas iniciais criadas!\n\nCena aberta: Titulo.\nAperte Play para testar.", "OK");
        }

        [UnityEditor.MenuItem("Iracema/Apagar Save (teste)", priority = 20)]
        public static void DeleteSave()
        {
            SaveSystem.DeleteSave();
            Debug.Log("[Iracema] Save apagado.");
        }

        // -----------------------------------------------------------------------------------
        // Importação

        static void ConfigureImporters()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            var files = new List<string>();
            foreach (var folder in new[] { ArtUI, ArtIntro })
            {
                if (!Directory.Exists(folder)) continue;
                foreach (var f in Directory.GetFiles(folder))
                {
                    string ext = Path.GetExtension(f).ToLowerInvariant();
                    if (ext == ".png" || ext == ".jpg" || ext == ".jpeg") files.Add(f.Replace('\\', '/'));
                }
            }

            foreach (string path in files)
            {
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null)
                {
                    Debug.LogError($"[Iracema] Unity não reconheceu {path} como textura.");
                    continue;
                }

                string file = Path.GetFileNameWithoutExtension(path);
                bool painting = file.StartsWith("bg_") || path.StartsWith(ArtIntro);

                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 100;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.filterMode = painting ? FilterMode.Bilinear : FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.maxTextureSize = 4096;
                importer.spriteBorder = Borders.TryGetValue(file, out var b) ? b : Vector4.zero;
                EditorUtility.SetDirty(importer);
                importer.SaveAndReimport();
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
            }

            if (AssetImporter.GetAtPath(FontPath) is TrueTypeFontImporter fontImporter)
            {
                fontImporter.fontRenderingMode = FontRenderingMode.HintedRaster;
                fontImporter.SaveAndReimport();
            }
            AssetDatabase.SaveAssets();
        }

        static readonly List<string> missingSprites = new List<string>();

        static Sprite Sp(string name)
        {
            string path = $"{ArtUI}/{name}.png";
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null)
                foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(path))
                    if (obj is Sprite s) { sprite = s; break; }

            if (sprite == null && !missingSprites.Contains(name))
            {
                missingSprites.Add(name);
                var imp = AssetImporter.GetAtPath(path);
                string info = imp == null ? "arquivo não encontrado pelo Unity"
                    : imp is TextureImporter ti ? $"Texture Type = {ti.textureType}, Sprite Mode = {ti.spriteImportMode}"
                    : $"importador = {imp.GetType().Name}";
                Debug.LogError($"[Iracema] Não consegui carregar o sprite {path} ({info}).");
            }
            return sprite;
        }

        // -----------------------------------------------------------------------------------
        // Cenas

        static void BuildTitle()
        {
            NewScene(out var stage);

            var bg = NewImage("Fundo", stage, Sp("bg_menu"));
            Stretch(bg.rectTransform);

            var copyright = NewImage("Copyright", stage, Sp("copyright"));
            PlaceArtRect(copyright.rectTransform, 455, 538, 575, 572);

            var press = NewImage("PressStart", stage, Sp("press_start"));
            PlaceArtRect(press.rectTransform, 345, 426, 680, 466);
            press.gameObject.AddComponent<CanvasGroup>();
            var blink = press.gameObject.AddComponent<BlinkGraphic>();

            var screen = new GameObject("TitleScreen").AddComponent<TitleScreen>();
            screen.pressStart = blink;

            SaveScene(SceneNames.Title);
        }

        static void BuildMainMenu()
        {
            NewScene(out var stage);

            var bg = NewImage("Fundo", stage, Sp("bg_menu"));
            Stretch(bg.rectTransform);

            var screen = new GameObject("MainMenuScreen").AddComponent<MainMenuScreen>();
            screen.background = bg;
            screen.menuBackground = Sp("bg_menu");
            screen.optionsBackground = Sp("bg_opcoes");

            // ---- Menu principal (layout da referência 2.jpeg)
            var main = NewUI("MenuPrincipal", stage);
            Stretch(main);
            var mainList = main.gameObject.AddComponent<MenuList>();
            screen.mainGroup = main.gameObject;
            screen.mainList = mainList;

            var newGame = NewButton(main, mainList, "NovoJogo", "NOVO JOGO", 37);
            var load = NewButton(main, mainList, "CarregarJogo", "CARREGAR JOGO", -7);
            var options = NewButton(main, mainList, "Opcoes", "OPÇÕES", -51);
            var quit = NewButton(main, mainList, "Sair", "SAIR", -95);
            screen.loadButton = load;

            UnityEventTools.AddPersistentListener(newGame.onConfirm, screen.NewGame);
            UnityEventTools.AddPersistentListener(load.onConfirm, screen.LoadGame);
            UnityEventTools.AddPersistentListener(options.onConfirm, screen.OpenOptions);
            UnityEventTools.AddPersistentListener(quit.onConfirm, screen.Quit);
            UnityEventTools.AddPersistentListener(mainList.onBack, screen.BackToTitle);

            // ---- Opções (layout da referência 2.1.jpg; a placa "OPÇÕES" está no fundo bg_opcoes)
            var opt = NewUI("Opcoes", stage);
            Stretch(opt);
            var optList = opt.gameObject.AddComponent<MenuList>();
            var optScreen = opt.gameObject.AddComponent<OptionsScreen>();
            optScreen.list = optList;
            screen.options = optScreen;

            const float rowX = 108f, rowW = 470f;
            optScreen.musicVolume = NewSliderRow(opt, optList, "VolumeMusica", "VOLUME DA MÚSICA", rowX, ArtY(244), rowW);
            optScreen.sfxVolume = NewSliderRow(opt, optList, "VolumeEfeitos", "VOLUME DOS EFEITOS", rowX, ArtY(290), rowW);
            optScreen.fullscreen = NewToggleRow(opt, optList, "TelaCheia", "TELA CHEIA", rowX, ArtY(332), rowW);
            optScreen.subtitles = NewToggleRow(opt, optList, "Legendas", "LEGENDAS", rowX, ArtY(375), rowW);
            var back = NewRowButton(opt, optList, "Voltar", "VOLTAR", -2f, ArtY(418), 250f);

            UnityEventTools.AddPersistentListener<int>(optScreen.musicVolume.onChanged, optScreen.SetMusicVolume);
            UnityEventTools.AddPersistentListener<int>(optScreen.sfxVolume.onChanged, optScreen.SetSfxVolume);
            UnityEventTools.AddPersistentListener<bool>(optScreen.fullscreen.onChanged, optScreen.SetFullscreen);
            UnityEventTools.AddPersistentListener<bool>(optScreen.subtitles.onChanged, optScreen.SetSubtitles);
            UnityEventTools.AddPersistentListener(back.onConfirm, optScreen.Close);
            UnityEventTools.AddPersistentListener(optList.onBack, optScreen.Close);

            opt.gameObject.SetActive(false);
            SaveScene(SceneNames.MainMenu);
        }

        static void BuildIntro()
        {
            NewScene(out var stage);

            var content = NewUI("Conteudo", stage);
            Stretch(content);
            var group = content.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;

            // Arte em cima (16:9) e narração embaixo, sem cobrir a imagem.
            var picture = NewImage("Quadro", content, null);
            var prt = picture.rectTransform;
            prt.anchorMin = prt.anchorMax = prt.pivot = new Vector2(0.5f, 1f);
            prt.anchoredPosition = new Vector2(0, -10);
            prt.sizeDelta = new Vector2(832, 468);
            picture.preserveAspect = true;
            picture.enabled = false;

            var box = NewImage("Narracao", content, Sp("panel"), sliced: true);
            Place(box.rectTransform, 0, -240, 920, 84);
            var caption = NewText("Texto", box.transform, "", 16, TextAnchor.MiddleCenter, Cream);
            Stretch(caption.rectTransform, 24, 7);
            caption.horizontalOverflow = HorizontalWrapMode.Wrap;
            caption.lineSpacing = 1.05f;
            caption.supportRichText = true;

            var hint = NewText("Dica", stage, "ESPAÇO: AVANÇA\nESC: PULA", 10, TextAnchor.UpperRight, Cream);
            hint.color = new Color(Cream.r, Cream.g, Cream.b, 0.6f);
            hint.rectTransform.anchorMin = hint.rectTransform.anchorMax = hint.rectTransform.pivot = new Vector2(1, 1);
            hint.rectTransform.anchoredPosition = new Vector2(-10, -14); // na margem lateral, fora da arte
            hint.rectTransform.sizeDelta = new Vector2(90, 40);

            var cutscene = new GameObject("IntroCutscene").AddComponent<IntroCutscene>();
            cutscene.picture = picture;
            cutscene.content = group;
            cutscene.caption = caption;

            // Narração dos quadros 1 a 6 (Storyboard / Documento de Narrativas — Prólogo).
            // As artes ficam em Resources/Iracema/Intro/quadro_N.png e são carregadas pelo nome;
            // painéis seguidos com a mesma arte trocam só o texto.
            var script = new (string art, string text)[]
            {
                ("quadro_1", "Fortaleza, Dezembro de 2026"),
                ("quadro_1", "Yara atravessa o campus da Unifor a caminho do acervo de arte. Na agenda, um trabalho sobre cultura e memória. Para ela, só mais uma tarefa da semana."),
                ("quadro_2", "No pescoço, leva o pingente que herdou da avó, um artefato passado de geração em geração"),
                ("quadro_2", "Sua avó sempre contou que seus antepassados eram os Tabajaras, um povo indígena do Ceará. Ela nunca levou isso muito a sério."),
                ("quadro_3", "“Uma obra preserva mais do que tinta”, diz a mediadora ao grupo. “Preserva também os olhares que passaram por ela.”"),
                ("quadro_3", "Yara já não presta atenção. No centro do salão, uma pintura de Iracema prende o seu olhar."),
                ("quadro_4", "Iracema, de lança em punho, no meio da mata. Atrás dela, uma trilha some entre as árvores."),
                ("quadro_4", "Yara poderia jurar que, por um instante, a mulher da pintura virou o rosto em sua direção."),
                ("quadro_5", "O murmúrio do salão desaparece. O pingente esquenta contra a pele, e a tinta começa a se mover."),
                ("quadro_5", "Sem saber bem por quê, Yara estende a mão e toca a tela."),
                ("quadro_5b", "A mata transborda da moldura e invade a sala. Yara sente o próprio corpo mudar de forma."),
                ("quadro_6", "Cheiro de terra molhada. Onde havia paredes, agora há mata fechada e, mais adiante, a fumaça de uma aldeia."),
                ("quadro_6", "Para este lugar, ela é Iracema. Para si mesma, ainda é Yara."),
                ("quadro_6", "Se existe um caminho de volta, ele segue as águas."),
            };
            cutscene.panels = new IntroPanel[script.Length];
            for (int i = 0; i < script.Length; i++)
                cutscene.panels[i] = new IntroPanel { art = script[i].art, text = script[i].text, hold = 3.5f };

            SaveScene(SceneNames.Intro);
        }

        static void BuildPhase1() => BuildPhasePlaceholder(SceneNames.Fase1, "FASE 1 — A MATA",
            "Da aldeia, Iracema parte em busca de seu destino. A floresta é seu lar, " +
            "mas também esconde perigos e segredos ancestrais.", 3f);

        /// <summary>Menu "Iracema > Gerar Fase 2 (provisória)": cartela da Fase 2 até a fase jogável existir.</summary>
        [UnityEditor.MenuItem("Iracema/Gerar Fase 2 (provisória)", priority = 2)]
        public static void BuildPhase2()
        {
            font = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
            BuildPhasePlaceholder(SceneNames.Fase2, "FASE 2 — O RIO",
                "Além da mata, o rio corre em direção ao mar. Iracema segue o caminho das águas...", 9999f);
            AddScenesToBuild();
        }

        static void BuildPhasePlaceholder(string sceneName, string titleText, string bodyText, float cardSeconds)
        {
            NewScene(out var stage);

            var box = NewImage("Cartela", stage, Sp("panel"), sliced: true);
            Place(box.rectTransform, 0, 0, 760, 300);

            var title = NewText("Titulo", box.transform, titleText, 34, TextAnchor.UpperCenter, Gold);
            Stretch(title.rectTransform, 30, 36);

            var body = NewText("Texto", box.transform, bodyText, 18, TextAnchor.MiddleCenter, Cream);
            Stretch(body.rectTransform, 50, 40);
            body.horizontalOverflow = HorizontalWrapMode.Wrap;
            body.lineSpacing = 1.2f;

            var note = NewText("Nota", box.transform, "PROTÓTIPO: A FASE JOGÁVEL ENTRA AQUI\nESC: VOLTAR AO MENU",
                16, TextAnchor.LowerCenter, Cream);
            note.color = new Color(Cream.r, Cream.g, Cream.b, 0.6f);
            note.lineSpacing = 1.3f;
            Stretch(note.rectTransform, 30, 30);

            var ph = new GameObject("PhasePlaceholder").AddComponent<PhasePlaceholder>();
            ph.saveAs = sceneName;
            ph.cartelaSeconds = cardSeconds;
            SaveScene(sceneName);
        }

        // -----------------------------------------------------------------------------------
        // Itens de menu

        static MenuEntry NewButton(Transform parent, MenuList list, string name, string label, float y)
        {
            var img = NewImage(name, parent, Sp("btn_normal"), sliced: true);
            img.raycastTarget = true;
            Place(img.rectTransform, 0, y, 290, 36);

            var item = img.gameObject.AddComponent<MenuEntry>();
            item.background = img;
            item.normalSprite = Sp("btn_normal");
            item.selectedSprite = Sp("btn_selected");
            item.label = NewText("Texto", img.transform, label, 20, TextAnchor.MiddleCenter, Cream);
            Stretch(item.label.rectTransform);
            item.label.rectTransform.anchoredPosition = new Vector2(0, -1);
            Register(list, item);
            return item;
        }

        static T NewRow<T>(Transform parent, MenuList list, string name, string label, float x, float y, float w,
                           TextAnchor labelAnchor) where T : MenuEntry
        {
            var img = NewImage(name, parent, Sp("row_normal"), sliced: true);
            img.raycastTarget = true;
            Place(img.rectTransform, x, y, w, 34);

            var item = img.gameObject.AddComponent<T>();
            item.background = img;
            item.normalSprite = Sp("row_normal");
            item.selectedSprite = Sp("row_selected");
            item.label = NewText("Texto", img.transform, label, 17, labelAnchor, Cream);
            Stretch(item.label.rectTransform, 24, 0);
            item.label.rectTransform.anchoredPosition = new Vector2(0, -1);

            // marcador ◆ à esquerda da linha
            var marker = NewImage("Marcador", img.transform, Sp("marker"));
            marker.rectTransform.anchorMin = marker.rectTransform.anchorMax = new Vector2(0, 0.5f);
            marker.rectTransform.sizeDelta = new Vector2(18, 18);
            marker.rectTransform.anchoredPosition = new Vector2(-16, 0);
            marker.gameObject.AddComponent<UIBob>();
            marker.gameObject.SetActive(false);
            item.marker = marker.gameObject;

            Register(list, item);
            return item;
        }

        static MenuEntry NewRowButton(Transform parent, MenuList list, string name, string label, float x, float y, float w) =>
            NewRow<MenuEntry>(parent, list, name, label, x, y, w, TextAnchor.MiddleCenter);

        // Área de valor à direita da linha: ◀ [valor] ▶ centrada em valueX (relativo ao centro da linha).
        const float ValueX = 120f, ValueHalf = 66f;

        static void AddArrows(MenuEntry item)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                var arrow = NewImage(side < 0 ? "SetaEsquerda" : "SetaDireita", item.transform,
                                     Sp(side < 0 ? "arrow_left" : "arrow_right"));
                arrow.raycastTarget = true;
                Place(arrow.rectTransform, ValueX + side * ValueHalf, 0, 12, 18);
                var click = arrow.gameObject.AddComponent<MenuArrow>();
                click.item = item;
                click.direction = side;
            }
        }

        static MenuSlider NewSliderRow(Transform parent, MenuList list, string name, string label, float x, float y, float w)
        {
            var item = NewRow<MenuSlider>(parent, list, name, label, x, y, w, TextAnchor.MiddleLeft);
            AddArrows(item);

            const int count = GameSettings.VolumeSteps;
            const float segW = 8f, gap = 3f;
            float total = count * segW + (count - 1) * gap;
            item.segments = new Image[count];
            for (int i = 0; i < count; i++)
            {
                var seg = NewImage($"Segmento{i + 1}", item.transform, Sp("seg_off"));
                Place(seg.rectTransform, ValueX - total / 2f + segW / 2f + i * (segW + gap), 0, segW, 16);
                item.segments[i] = seg;
            }
            item.segmentOn = Sp("seg_on");
            item.segmentOff = Sp("seg_off");
            item.value = 8;
            return item;
        }

        static MenuToggle NewToggleRow(Transform parent, MenuList list, string name, string label, float x, float y, float w)
        {
            var item = NewRow<MenuToggle>(parent, list, name, label, x, y, w, TextAnchor.MiddleLeft);
            AddArrows(item);
            item.valueText = NewText("Valor", item.transform, "SIM", 17, TextAnchor.MiddleCenter, Cream);
            Place(item.valueText.rectTransform, ValueX, -1, 110, 30);
            return item;
        }

        static void Register(MenuList list, MenuEntry item)
        {
            item.owner = list;
            list.items.Add(item);
        }

        // -----------------------------------------------------------------------------------
        // Utilitários de cena e UI

        static string ScenePath(string sceneName) => $"{ScenesDir}/{sceneName}.unity";

        static void NewScene(out RectTransform stage)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            camGo.transform.position = new Vector3(0, 0, -10);
            camGo.AddComponent<AudioListener>();

            var esGo = new GameObject("EventSystem");
            var es = esGo.AddComponent<EventSystem>();
            es.sendNavigationEvents = false; // a navegação por teclado é feita pelo MenuList
#if ENABLE_INPUT_SYSTEM
            var module = esGo.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            module.AssignDefaultActions();
#else
            esGo.AddComponent<StandaloneInputModule>();
#endif

            var canvasGo = new GameObject("Canvas", typeof(RectTransform)) { layer = 5 };
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(StageW, StageH);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand; // 16:9 sempre inteiro na tela
            canvasGo.AddComponent<GraphicRaycaster>();

            // "Palco" 1024x576 centralizado: toda a UI fica aqui dentro, alinhada à arte.
            stage = NewUI("Palco", canvasGo.transform);
            Place(stage, 0, 0, StageW, StageH);
        }

        static void SaveScene(string sceneName)
        {
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), ScenePath(sceneName));
        }

        static void AddScenesToBuild()
        {
            string[] order = { SceneNames.Title, SceneNames.MainMenu, SceneNames.Intro, SceneNames.Fase1, SceneNames.Fase2 };
            var result = new List<EditorBuildSettingsScene>();
            var ours = new HashSet<string>();
            foreach (var n in order)
            {
                result.Add(new EditorBuildSettingsScene(ScenePath(n), true));
                ours.Add(ScenePath(n));
            }
            foreach (var s in EditorBuildSettings.scenes)
                if (!ours.Contains(s.path)) result.Add(s);
            EditorBuildSettings.scenes = result.ToArray();
        }

        static RectTransform NewUI(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform)) { layer = 5 };
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        static void Place(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
        }

        static void Stretch(RectTransform rt, float padX = 0, float padY = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(padX, padY);
            rt.offsetMax = new Vector2(-padX, -padY);
        }

        /// <summary>Converte y em pixels da arte (topo = 0) para y do palco (centro = 0).</summary>
        static float ArtY(float y) => (ArtH / 2f - y) * (StageH / ArtH);

        /// <summary>Posiciona exatamente sobre um retângulo da arte de referência (pixels, topo-esquerda).</summary>
        static void PlaceArtRect(RectTransform rt, float x0, float y0, float x1, float y1)
        {
            Place(rt, (x0 + x1) / 2f - StageW / 2f, ArtY((y0 + y1) / 2f), x1 - x0, (y1 - y0) * (StageH / ArtH));
        }

        static Image NewImage(string name, Transform parent, Sprite sprite, bool sliced = false)
        {
            var img = NewUI(name, parent).gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            img.raycastTarget = false;
            return img;
        }

        static Text NewText(string name, Transform parent, string text, int size, TextAnchor anchor, Color color)
        {
            var t = NewUI(name, parent).gameObject.AddComponent<Text>();
            if (font != null) t.font = font;
            t.text = text;
            t.fontSize = size;
            t.alignment = anchor;
            t.color = color;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            var shadow = t.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0, 0, 0, 0.85f);
            shadow.effectDistance = new Vector2(2, -2);
            return t;
        }
    }
}
