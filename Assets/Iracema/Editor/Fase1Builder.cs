using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Iracema.EditorTools
{
    /// <summary>
    /// Menu "Iracema > Gerar Fase 1 (Mata)": monta a fase jogável na cena Fase1_Mata seguindo os
    /// quadros 7 a 16 do storyboard. Reaproveita a Iracema que já está na cena (IracemaController,
    /// Animator e colisor do time) e recria todo o resto (cenário, inimigos, HUD).
    /// </summary>
    public static class Fase1Builder
    {
        const string ScenePath = "Assets/Iracema/Scenes/Fase1_Mata.unity";
        const string Art = "Assets/Iracema/Art/Fase1";
        const string IracemaSprites = "Assets/Sprites/Iracema";
        const string PlayerControllerPath = "Assets/Sprites/Animations/Player.controller";
        const string BowClipPath = "Assets/Sprites/Animations/Arco_Iracema.anim";
        const string FontPath = "Assets/Iracema/Fonts/PixelifySans-SemiBold.ttf";
        const string PanelPath = "Assets/Iracema/Art/UI/panel.png";

        static readonly Color Cream = new Color32(235, 217, 180, 255);
        static readonly Color Gold = new Color32(255, 211, 107, 255);

        static Font font;
        static Transform level;

        [MenuItem("Iracema/Gerar Fase 1 (Mata)", priority = 1)]
        public static void BuildMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (!EditorUtility.DisplayDialog("Iracema",
                    "A cena Fase1_Mata será remontada: a Iracema (Player) e a câmera são mantidas, " +
                    "o resto é recriado. Continuar?", "Gerar", "Cancelar"))
                return;
            Build();
            EditorUtility.DisplayDialog("Iracema", "Fase 1 gerada!\n\nAbra a cena Titulo e aperte Play, " +
                                                   "ou aperte Play direto na Fase1_Mata.", "OK");
        }

        /// <summary>Também usado em linha de comando: -executeMethod Iracema.EditorTools.Fase1Builder.Build</summary>
        public static void Build()
        {
            ConfigureLayers();
            ConfigureArt();
            FixIracemaPivots();
            EnsureBowState();
            EnsureDashState();
            font = AssetDatabase.LoadAssetAtPath<Font>(FontPath);

            var scene = File.Exists(ScenePath)
                ? EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single)
                : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Mantém só a Iracema, a câmera e o EventSystem que o time já montou.
            IracemaController player = null;
            Camera cam = null;
            foreach (var root in scene.GetRootGameObjects())
            {
                if (player == null && root.GetComponent<IracemaController>() != null) { player = root.GetComponent<IracemaController>(); continue; }
                if (cam == null && root.GetComponent<Camera>() != null) { cam = root.GetComponent<Camera>(); continue; }
                if (root.GetComponent<UnityEngine.EventSystems.EventSystem>() != null) continue;
                Object.DestroyImmediate(root);
            }

            level = new GameObject("Fase1").transform;
            grounds.Clear();
            TileRoot = Art + "/Tiles";
            if (player == null) player = CreatePlayer();
            if (cam == null) cam = CreateCamera();

            var combat = SetupPlayer(player);
            BuildLevel(out var spawn);
            var hud = BuildUI(out var dialogue, out var pause);
            SetupCamera(cam, player.transform);

            var ctrl = new GameObject("PhaseController").AddComponent<PhaseController>();
            ctrl.transform.SetParent(level);
            ctrl.player = combat;
            ctrl.spawnPoint = spawn;
            ctrl.seivaSprite = Sp("Gerados/seiva");
            ctrl.conchaSprite = Sp("Gerados/concha");

            var lightGo = new GameObject("Luz Global");
            lightGo.transform.SetParent(level);
            var light = lightGo.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Global;
            light.intensity = 1f;
            light.color = new Color(0.95f, 1f, 0.92f);

            Layers.Setup(); // grava a matriz de colisão em Physics2D Settings
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddToBuild();
        }

        // =====================================================================================
        // Configuração de assets

        static void ConfigureLayers()
        {
            var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = tagManager.FindProperty("layers");
            for (int i = 0; i < Layers.Names.Length; i++)
                layers.GetArrayElementAtIndex(Layers.Ground + i).stringValue = Layers.Names[i];
            tagManager.ApplyModifiedProperties();
        }

        internal static void ConfigureArt()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            foreach (var path in Directory.GetFiles(Art, "*.png", SearchOption.AllDirectories))
            {
                string p = path.Replace('\\', '/');
                if (!(AssetImporter.GetAtPath(p) is TextureImporter imp)) continue;
                string folder = Path.GetFileName(Path.GetDirectoryName(p));
                bool generated = folder == "Gerados";
                bool tiled = folder == "Tiles" || folder == "Fundos" || generated;
                bool bottom = folder == "Inimigos" || folder == "Vegetacao" || folder == "Elementos"
                              || folder == "Detalhes" || folder == "Itens";

                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                // fundos (parallax): versão 4× maior com filtro suave; antes ficavam bem pixelados ampliados 4,6×
                bool fundo = folder == "Fundos";
                imp.spritePixelsPerUnit = generated ? 32 : fundo ? 400 : 100;
                if (fundo) imp.maxTextureSize = 4096;
                imp.mipmapEnabled = false;
                imp.alphaIsTransparency = true;
                imp.filterMode = fundo ? FilterMode.Bilinear : FilterMode.Point;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.wrapMode = tiled ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                var s = new TextureImporterSettings();
                imp.ReadTextureSettings(s);
                s.spriteMeshType = SpriteMeshType.FullRect;
                s.spriteAlignment = (int)(bottom ? SpriteAlignment.BottomCenter : SpriteAlignment.Center);
                imp.SetTextureSettings(s);
                imp.SaveAndReimport();
            }
        }

        /// <summary>
        /// Os quadros de dano, morte e arco vieram com pivô no centro (os de andar/pular estão nos pés):
        /// sem isso a Iracema "afunda" no chão nessas animações. Só mexe se ainda estiver no centro.
        /// </summary>
        static void FixIracemaPivots()
        {
            var factory = new SpriteDataProviderFactories();
            factory.Init();
            foreach (var prefix in new[] { "hit_damage_", "death_", "attack_bow_" })
            foreach (var path in Directory.GetFiles(IracemaSprites, prefix + "*.png"))
            {
                var imp = AssetImporter.GetAtPath(path.Replace('\\', '/')) as TextureImporter;
                if (imp == null) continue;
                var dp = factory.GetSpriteEditorDataProviderFromObject(imp);
                if (dp == null) continue;
                dp.InitSpriteEditorDataProvider();
                var rects = dp.GetSpriteRects();
                bool changed = false;
                foreach (var r in rects)
                {
                    if (r.alignment != SpriteAlignment.Center) continue;
                    r.alignment = SpriteAlignment.BottomCenter;
                    r.pivot = new Vector2(0.5f, 0f);
                    changed = true;
                }
                if (!changed) continue;
                dp.SetSpriteRects(rects);
                dp.Apply();
                imp.SaveAndReimport();
            }
        }

        static Sprite IracemaFrame(string name)
        {
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath($"{IracemaSprites}/{name}.png"))
                if (o is Sprite s) return s;
            return null;
        }

        /// <summary>Acrescenta o estado "Arco_Iracema" (quadros attack_bow) ao Animator do time, se faltar.</summary>
        static void EnsureBowState()
        {
            var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(PlayerControllerPath);
            if (ac == null) return;
            foreach (var st in ac.layers[0].stateMachine.states)
                if (st.state.name == "Arco_Iracema") return;

            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(BowClipPath);
            if (clip == null)
            {
                clip = new AnimationClip { frameRate = 16f, name = "Arco_Iracema" };
                var keys = new List<ObjectReferenceKeyframe>();
                for (int i = 0; i < 8; i++)
                {
                    var s = IracemaFrame($"attack_bow_{i:00}");
                    if (s != null) keys.Add(new ObjectReferenceKeyframe { time = keys.Count / 16f, value = s });
                }
                AnimationUtility.SetObjectReferenceCurve(clip,
                    EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), keys.ToArray());
                var settings = AnimationUtility.GetAnimationClipSettings(clip);
                settings.loopTime = false;
                AnimationUtility.SetAnimationClipSettings(clip, settings);
                AssetDatabase.CreateAsset(clip, BowClipPath);
            }
            ac.AddMotion(clip, 0);
            AssetDatabase.SaveAssets();
        }

        /// <summary>Acrescenta o estado "Dash_Iracema" (inclinada da corrida com lança, em loop) ao Animator.</summary>
        internal static void EnsureDashState()
        {
            var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(PlayerControllerPath);
            if (ac == null) return;
            foreach (var st in ac.layers[0].stateMachine.states)
                if (st.state.name == "Dash_Iracema") return;
            const string path = "Assets/Sprites/Animations/Dash_Iracema.anim";
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (clip == null)
            {
                clip = new AnimationClip { frameRate = 14f, name = "Dash_Iracema" };
                var keys = new List<ObjectReferenceKeyframe>();
                foreach (var n in new[] { "run_lanca_03", "run_lanca_07", "run_lanca_03" })
                {
                    var sp = IracemaFrame(n);
                    if (sp != null) keys.Add(new ObjectReferenceKeyframe { time = keys.Count / 14f, value = sp });
                }
                AnimationUtility.SetObjectReferenceCurve(clip,
                    EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), keys.ToArray());
                var settings = AnimationUtility.GetAnimationClipSettings(clip);
                settings.loopTime = true;
                AnimationUtility.SetAnimationClipSettings(clip, settings);
                AssetDatabase.CreateAsset(clip, path);
            }
            ac.AddMotion(clip, 0);
            AssetDatabase.SaveAssets();
        }

        internal static Sprite[] Frames(string prefix, int count)
        {
            var list = new Sprite[count];
            for (int i = 0; i < count; i++) list[i] = Sp($"{prefix}_{i:00}");
            return list;
        }

        internal static Sprite Sp(string rel)
        {
            var s = AssetDatabase.LoadAssetAtPath<Sprite>($"{Art}/{rel}.png");
            if (s == null) Debug.LogError($"[Iracema] Sprite não encontrado: {Art}/{rel}.png");
            return s;
        }

        // =====================================================================================
        // Iracema e câmera

        /// <summary>Só usado se a cena não tiver a Iracema: recria a mesma montagem do time.</summary>
        internal static IracemaController CreatePlayer()
        {
            var go = new GameObject("Player");
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = IracemaFrame("idle_00");
            sr.sortingOrder = 10;
            var animator = go.AddComponent<Animator>();
            animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(PlayerControllerPath);
            var rb = go.AddComponent<Rigidbody2D>();
            rb.gravityScale = 3f;
            var col = go.AddComponent<CapsuleCollider2D>();
            col.size = new Vector2(0.45f, 1.615f);
            col.offset = new Vector2(0f, 0.8075f);
            return go.AddComponent<IracemaController>();
        }

        internal static IracemaCombat SetupPlayer(IracemaController player)
        {
            var go = player.gameObject;
            go.layer = Layers.Player;
            var rb = go.GetComponent<Rigidbody2D>();
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            var sr = go.GetComponent<SpriteRenderer>();
            if (sr != null) sr.sortingOrder = 20;
            var combat = go.GetComponent<IracemaCombat>();
            if (combat == null) combat = go.AddComponent<IracemaCombat>();
            combat.arrowSprite = Sp("Gerados/flecha");
            combat.knifeSprite = Sp("Gerados/faca");
            combat.torchSprite = Sp("Gerados/tocha");
            combat.fireFrames = Frames("Gerados/fogo", 2);
            combat.torchToss = new Vector2(2.4f, 3.4f);
            // golpe de lança mais alto: pega cobras e bichos baixos (antes só acertava de 0,75 a 1,45 m do chão)
            combat.spearBox = new Vector2(1.8f, 1.3f);
            combat.spearForward = 1f;
            combat.spearHeight = 0.95f;
            combat.crouchSpearHeight = 0.5f;
            return combat;
        }

        internal static Camera CreateCamera()
        {
            var go = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = go.AddComponent<Camera>();
            go.AddComponent<AudioListener>();
            go.transform.position = new Vector3(0, 0, -10);
            return cam;
        }

        internal static void SetupCamera(Camera cam, Transform target)
        {
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.05f, 0.1f, 0.08f);
            var follow = cam.GetComponent<CameraFollow>();
            if (follow == null) follow = cam.gameObject.AddComponent<CameraFollow>();
            follow.target = target;
            follow.bounds = new Rect(-6f, -3f, LevelEnd + 6f, 17f);
            cam.transform.position = new Vector3(target.position.x, target.position.y + 1.6f, -10f);
        }

        // =====================================================================================
        // Fase (quadros 7 a 16). Pulo da Iracema: ~2 m de altura e ~2,6 m de distância.

        /// <summary>Fim da fase em x (parede final). Usado pela câmera e pela zona de queda.</summary>
        const float LevelEnd = 153f;

        // Pulo andando: ~2 m de altura e ~2,6 m de distância. Segurando o pulo: ~2,9 m de altura.
        // Correndo (toque duplo): ~4,5 m de distância. O percurso usa essas três medidas de propósito.
        static void BuildLevel(out Transform spawn)
        {
            Backgrounds();

            spawn = new GameObject("Inicio").transform;
            spawn.SetParent(level);
            spawn.position = new Vector3(2f, 0.1f, 0f);
            Kill(-6f, LevelEnd + 2f, -4.5f);

            // ===================== COMEÇO — entrada da mata: andar, pular, lança, pulo alto
            Ground(-6f, 14f, 0f);
            Decor("Elementos/signpost", 5f, 0f, -5, 1.2f);
            Tree("tree_large_01", -2f, 0f); Tree("tree_large_03", 9f, 0f);
            Decor("Vegetacao/bush_01", 12f, 0f, -6, 1f);
            Hint(-6f, 9f, "← → OU A D: ANDAR    ESPAÇO OU Z: PULAR    ↓ OU S: AGACHAR");
            Hint(9f, 14f, "PULE O BURACO!");

            Ground(16.5f, 23f, 0f);
            Ground(23f, 37f, 1.2f);
            Decor("Elementos/fallen_log", 19.5f, 0f, -5, 1f);
            Decor("Detalhes/mushrooms", 21.5f, 0f, 5, 1f);
            CheckpointAt(24.5f, 1.2f);
            Hint(24f, 28f, "J OU C: GOLPE DE LANÇA");
            Cobra(30.5f, 1.2f, 1.5f);
            Cobra(34.8f, 1.2f, 1.2f);
            Tree("tree_large_04", 27f, 1.2f);

            // paredão: só sobe segurando o pulo
            Ground(37f, 49f, 3.5f);
            Hint(35.5f, 37.5f, "PAREDÃO! SEGURE O PULO PARA SUBIR MAIS ALTO", always: true);
            Hint(38f, 42f, "QUEBRE FOGUEIRAS COM A LANÇA PARA COLETAR SEIVA");
            Breakable("Itens/campfire", 40.5f, 3.5f, 3, 1.3f);
            Breakable("Itens/campfire", 43.5f, 3.5f, 3, 1.3f);
            Tree("tree_large_02", 45f, 3.5f);
            Decor("Itens/treasure_chest", 47.3f, 3.5f, -4, 1.4f);
            var bow = Pick("Gerados/arco", 47.3f, 4.8f, PickupKind.Subarma, 1, 2.5f);
            bow.subweapon = Subweapon.Arco;
            bow.message = "ARCO E FLECHA!  K OU L: ATIRAR (GASTA 1 SEIVA)";

            // ===================== MEIO — arco, corrida, espinhos, faca e subida
            Ground(49f, 66.5f, 0f);
            CheckpointAt(50.5f, 0f);
            Hint(50f, 54f, "A COBRA NO ALTO CUSPE VENENO: ACERTE-A COM O ARCO (K)");
            Platform(54.5f, 56.5f, 1.4f);
            Ground(57f, 61f, 2.8f);
            Cobra(59.5f, 2.8f, 0f, spitter: true);
            Tree("tree_large_04", 63f, 0f);

            // buraco largo: só passa correndo
            // 3 m: andando passa segurando o pulo; correndo passa com folga
            Hint(61.5f, 66.5f, "BURACO LARGO! SEGURE O PULO, OU CORRA E USE O DASH (SHIFT)", always: true);
            Ground(69.5f, 92f, 0f);
            CheckpointAt(71.5f, 0f);
            Thorns(74f, 77f, 0f);
            Platform(73.5f, 77.5f, 1.6f);
            var knife = Pick("Gerados/faca", 75.5f, 2.5f, PickupKind.Subarma, 1, 2.5f);
            knife.subweapon = Subweapon.Faca;
            knife.message = "FACA DE PEDRA! CURTA E FORTE (2 SEIVA).  TAB OU 1 2 3: TROCAR DE ARMA";
            Cobra(80f, 0f, 1.8f);
            Thorns(83f, 86f, 0f);
            Platform(82.5f, 86.5f, 1.7f);
            Pick("Gerados/caju", 84.5f, 2.4f, PickupKind.Fruto, 2, 2f);
            Cobra(89f, 0f, 1.5f);
            Tree("tree_large_01", 79f, 0f); Tree("tree_large_03", 90f, 0f);
            Decor("Vegetacao/plants_row_01", 81f, 0f, 25, 1f);

            // subida: degraus, cobra no alto e conchas que pedem o pulo alto
            Ground(92f, 96f, 1.5f);
            Ground(96f, 104f, 3f);
            Cobra(100.5f, 3f, 1.5f);
            Platform(98f, 101f, 5.2f);
            Pick("Gerados/concha", 99.5f, 5.9f, PickupKind.Concha, 50, 2f);
            Breakable("Detalhes/flowers", 103f, 3f, 3, 1.3f);

            // ===================== FIM — preparo e chefe: a Onça da Mata
            Ground(104f, 135f, 0f);
            CheckpointAt(106f, 0f);
            Pick("Gerados/caju", 104.8f, 1f, PickupKind.Fruto, 3, 2f);
            Breakable("Detalhes/flowers", 107.5f, 0f, 4, 1.3f);
            Decor("Itens/treasure_chest", 110f, 0f, -4, 1.4f);
            var torch = Pick("Gerados/tocha", 110f, 1.3f, PickupKind.Subarma, 1, 2.5f);
            torch.subweapon = Subweapon.Tocha;
            torch.message = "TOCHA! CAI EM ARCO E O FOGO QUEIMA NO CHÃO (2 SEIVA).  TAB OU 1 2 3: TROCAR";
            BuildArena(112f - 173f); // arena de x = 112 a 134

            // saída da mata, visão do rio -> Fase 2
            Ground(135f, LevelEnd - 2f, 0f);
            Wall(LevelEnd - 2f, LevelEnd, 0f, 10f);
            Decor("Detalhes/waterfall", 149f, 0f, -8, 2f);
            Decor("Detalhes/water_edge", 145f, 0f, -6, 2f);
            Tree("tree_large_02", 138f, 0f);
            var exit = Zone<LevelExit>("Saida", 143f, 0f, 2f, 6f);
            exit.nextScene = SceneNames.Fase2;
        }

        /// <summary>Arena da Onça. <paramref name="o"/> desloca tudo em x (a arena foi desenhada a partir de x = 173).</summary>
        static void BuildArena(float o)
        {
            float X(float x) => x + o;
            var root = new GameObject("Arena da Onca").transform;
            root.SetParent(level);

            var gateA = Wall(X(173f), X(174f), 0f, 9f);
            var gateB = Wall(X(194f), X(195f), 0f, 9f);
            gateA.name = "Portao Oeste";
            gateB.name = "Portao Leste";

            Platform(X(176.5f), X(180f), 1.6f);
            Platform(X(182.5f), X(187.5f), 3.2f);
            Platform(X(190f), X(193.5f), 1.6f);
            Tree("tree_large_04", X(184.5f), 0f);

            // Grafo de navegação usado pela onça (A*): nós no chão e nas plataformas.
            var graph = new GameObject("Grafo da Arena").AddComponent<LevelGraph>();
            graph.transform.SetParent(root);
            int g0 = graph.AddNode(new Vector2(X(175f), 0f)), g1 = graph.AddNode(new Vector2(X(178f), 0f)),
                g2 = graph.AddNode(new Vector2(X(181f), 0f)), g3 = graph.AddNode(new Vector2(X(184.5f), 0f)),
                g4 = graph.AddNode(new Vector2(X(188f), 0f)), g5 = graph.AddNode(new Vector2(X(191.5f), 0f)),
                g6 = graph.AddNode(new Vector2(X(193.3f), 0f));
            int l0 = graph.AddNode(new Vector2(X(177.2f), 1.6f)), l1 = graph.AddNode(new Vector2(X(179.3f), 1.6f));
            int c0 = graph.AddNode(new Vector2(X(183.3f), 3.2f)), c1 = graph.AddNode(new Vector2(X(186.7f), 3.2f));
            int r0 = graph.AddNode(new Vector2(X(190.7f), 1.6f)), r1 = graph.AddNode(new Vector2(X(192.8f), 1.6f));
            graph.Link(g0, g1, false); graph.Link(g1, g2, false); graph.Link(g2, g3, false);
            graph.Link(g3, g4, false); graph.Link(g4, g5, false); graph.Link(g5, g6, false);
            graph.Link(l0, l1, false); graph.Link(c0, c1, false); graph.Link(r0, r1, false);
            graph.Link(g1, l0, true); graph.Link(g2, l1, true); graph.Link(l1, c0, true);
            graph.Link(g3, c0, true); graph.Link(g4, c1, true); graph.Link(c1, r0, true);
            graph.Link(g4, r0, true); graph.Link(g5, r1, true);

            // Onça
            var onca = Enemy<Onca>("Onca da Mata", X(189f), 0f, "Inimigos/onca_04", 1.3f,
                                   new Vector2(2f, 1.15f), 2, new Vector2(1.8f, 0.9f), root);
            onca.frames = Frames("Inimigos/onca", 8);
            onca.graph = graph;
            onca.maxHealth = 35;
            onca.hitPush = 0.6f;
            onca.seivaDrop = 5;
            onca.conchasDrop = 100;
            onca.GetComponent<Rigidbody2D>().gravityScale = 3f;

            var arena = Zone<BossArena>("Gatilho da Arena", X(184f), 0f, 14f, 8f);
            arena.transform.SetParent(root);
            arena.boss = onca;
            arena.gates = new[] { gateA, gateB };
            arena.cameraBounds = new Rect(X(173f), -3f, 22f, 14f);
            arena.before = new[]
            {
                new DialogueLine("Onça da Mata", "Filha de Araquém, guardiã do segredo da jurema... por que deixas a sombra da tua mata?"),
                new DialogueLine("Iracema", "Sigo o caminho das águas. Não me detenhas."),
                new DialogueLine("Onça da Mata", "Eu vi o dia em que o guerreiro branco surgiu entre as árvores. Tua flecha voou e feriu o rosto dele."),
                new DialogueLine("Onça da Mata", "E tu quebraste a flecha da paz diante do estrangeiro. Desde então, teu destino deixou de ser só teu."),
                new DialogueLine("Iracema", "O que fiz, fiz de coração aberto. Não vou fugir dessa lembrança."),
                new DialogueLine("Onça da Mata", "Então mostra tua força, virgem tabajara!"),
            };
            arena.after = new[]
            {
                new DialogueLine("Onça da Mata", "Tua lança é firme... mas o caminho é longo. O rio guarda outras memórias."),
                new DialogueLine("Iracema", "Aceito o que fui. Sigo adiante."),
            };
        }

        // ---------------------------------------------------------------- peças

        internal static GameObject Spr(string name, Sprite sprite, Vector2 pos, int order, float scale = 1f, Transform parent = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent != null ? parent : level);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(scale, scale, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = order;
            return go;
        }

        internal static SpriteRenderer Tiled(string name, Sprite sprite, Vector2 center, Vector2 size, int order, Transform parent,
                                    float scale = 1f)
        {
            var go = Spr(name, sprite, center, order, scale, parent);
            var sr = go.GetComponent<SpriteRenderer>();
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.tileMode = SpriteTileMode.Continuous;
            sr.size = size / scale;
            return sr;
        }

        /// <summary>Bloco de chão de x0 a x1 com a superfície em <paramref name="top"/>.</summary>
        internal static void Ground(float x0, float x1, float top)
        {
            var go = new GameObject($"Chao {x0:0}-{x1:0}") { layer = Layers.Ground };
            go.transform.SetParent(level);
            float w = x1 - x0, bottom = -8f;
            go.transform.position = new Vector3((x0 + x1) / 2f, (top + bottom) / 2f, 0f);
            var col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(w, top - bottom);

            const float topH = 1.29f;
            Tiled("Superficie", TSp("chao_topo"), new Vector2((x0 + x1) / 2f, top + 0.25f - topH / 2f),
                  new Vector2(w, topH), 0, go.transform);
            float fillTop = top + 0.25f - topH + 0.02f;
            Tiled("Terra", TSp("chao_terra"), new Vector2((x0 + x1) / 2f, (fillTop + bottom) / 2f),
                  new Vector2(w, fillTop - bottom), -1, go.transform);

            // Bordas: quina de grama arredondada + lateral de pedra com contorno. Onde dois blocos
            // se encostam, a borda do mais baixo some (fica escondida pelo degrau) e, na mesma
            // altura, as duas somem (o chão continua sem emenda).
            var seg = new GroundSeg { x0 = x0, x1 = x1, top = top };
            seg.left = Edge(go.transform, x0, top, fillTop, bottom, true);
            seg.right = Edge(go.transform, x1, top, fillTop, bottom, false);
            foreach (var g in grounds)
            {
                if (Mathf.Abs(g.x1 - x0) < 0.05f) Join(g, true, seg, false);
                if (Mathf.Abs(g.x0 - x1) < 0.05f) Join(seg, true, g, false);
            }
            grounds.Add(seg);
        }

        class GroundSeg { public float x0, x1, top; public GameObject left, right; }
        static readonly List<GroundSeg> grounds = new List<GroundSeg>();

        /// <summary>Bloco <paramref name="a"/> (lado direito) encosta no bloco <paramref name="b"/> (lado esquerdo).</summary>
        static void Join(GroundSeg a, bool aRight, GroundSeg b, bool bLeftUnused)
        {
            if (a.top <= b.top + 0.01f && a.right != null) Object.DestroyImmediate(a.right);
            if (b.top <= a.top + 0.01f && b.left != null) Object.DestroyImmediate(b.left);
        }

        static Sprite SpOpt(string rel) => AssetDatabase.LoadAssetAtPath<Sprite>($"{Art}/{rel}.png");

        /// <summary>Pasta do tileset usado por Ground/Platform/Wall (a Fase 5 troca pelo da lagoa).</summary>
        internal static string TileRoot = Art + "/Tiles";
        static Sprite TSpOpt(string name) => AssetDatabase.LoadAssetAtPath<Sprite>($"{TileRoot}/{name}.png");
        static Sprite TSp(string name)
        {
            var s = TSpOpt(name);
            if (s == null) Debug.LogError($"[Iracema] Tile não encontrado: {TileRoot}/{name}.png");
            return s;
        }

        static GameObject Edge(Transform parent, float x, float top, float fillTop, float bottom, bool left)
        {
            var cap = TSpOpt(left ? "chao_borda_esq" : "chao_borda_dir");
            var side = TSpOpt(left ? "terra_borda_esq" : "terra_borda_dir");
            if (cap == null || side == null) return null;
            var root = new GameObject(left ? "Borda esquerda" : "Borda direita");
            root.transform.SetParent(parent);
            float w = cap.bounds.size.x, cx = left ? x + w / 2f : x - w / 2f;
            Tiled("Lateral", side, new Vector2(cx, (fillTop + bottom) / 2f), new Vector2(w, fillTop - bottom), 1, root.transform);
            Spr("Quina", cap, new Vector2(cx, top + 0.25f - cap.bounds.size.y / 2f), 1, 1f, root.transform);
            return root;
        }

        internal static GameObject Wall(float x0, float x1, float bottom, float height)
        {
            var go = new GameObject("Parede") { layer = Layers.Ground };
            go.transform.SetParent(level);
            go.transform.position = new Vector3((x0 + x1) / 2f, bottom + height / 2f, 0f);
            go.AddComponent<BoxCollider2D>().size = new Vector2(x1 - x0, height);
            Tiled("Rocha", TSpOpt("parede_rocha") ?? TSp("chao_terra"), go.transform.position,
                  new Vector2(x1 - x0, height), 1, go.transform);
            return go;
        }

        /// <summary>Plataforma de mão única (dá para subir por baixo).</summary>
        internal static void Platform(float x0, float x1, float top)
        {
            var go = new GameObject($"Plataforma {x0:0}") { layer = Layers.Ground };
            go.transform.SetParent(level);
            go.transform.position = new Vector3((x0 + x1) / 2f, top - 0.15f, 0f);
            var col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(x1 - x0, 0.3f);
            col.usedByEffector = true;
            var eff = go.AddComponent<PlatformEffector2D>();
            eff.useOneWay = true;
            eff.surfaceArc = 160f;
            const float h = 0.69f;
            Tiled("Visual", TSp("plataforma"), new Vector2((x0 + x1) / 2f, top + 0.12f - h / 2f),
                  new Vector2(x1 - x0, h), 2, go.transform);
            // pontas arredondadas (sem elas a plataforma terminava num corte reto)
            var pe = TSpOpt("plataforma_esq");
            var pd = TSpOpt("plataforma_dir");
            if (pe != null && pd != null)
            {
                float cw = pe.bounds.size.x, cy = top + 0.12f - pe.bounds.size.y / 2f;
                Spr("Ponta esquerda", pe, new Vector2(x0 + cw / 2f, cy), 3, 1f, go.transform);
                Spr("Ponta direita", pd, new Vector2(x1 - cw / 2f, cy), 3, 1f, go.transform);
            }
        }

        internal static void Thorns(float x0, float x1, float y)
        {
            var go = new GameObject("Espinhos") { layer = Layers.EnemyAttack };
            go.transform.SetParent(level);
            go.transform.position = new Vector3((x0 + x1) / 2f, y + 0.35f, 0f);
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(x1 - x0 - 0.2f, 0.5f);
            go.AddComponent<Hazard>().damage = 1;
            Tiled("Visual", Sp("Gerados/espinhos"), go.transform.position, new Vector2(x1 - x0, 0.75f), 6, go.transform, 2f);
        }

        internal static void Kill(float x0, float x1, float y)
        {
            var z = Zone<KillZone>("Buraco", (x0 + x1) / 2f, y - 1f, x1 - x0, 2f);
            z.damage = 2;
        }

        internal static T Zone<T>(string name, float x, float y, float w, float h) where T : Component
        {
            var go = new GameObject(name) { layer = Layers.Trigger };
            go.transform.SetParent(level);
            go.transform.position = new Vector3(x, y + h / 2f, 0f);
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(w, h);
            return go.AddComponent<T>();
        }

        /// <param name="always">Falso = só na primeira passagem. Verdadeiro para desafios: volta a aparecer depois de cair.</param>
        internal static void Hint(float x0, float x1, string text, bool always = false)
        {
            var z = Zone<HintZone>("Dica", (x0 + x1) / 2f, -1f, x1 - x0, 12f);
            z.text = text;
            z.once = !always;
        }

        internal static void CheckpointAt(float x, float ground)
        {
            var cp = Zone<Checkpoint>("Checkpoint", x, ground, 1.5f, 5f);
            var p = new GameObject("Retorno").transform;
            p.SetParent(cp.transform);
            p.position = new Vector3(x, ground + 0.1f, 0f);
            cp.respawnPoint = p;
            Decor("Elementos/torch", x - 1.2f, ground, -4, 1.5f);
        }

        internal static void Decor(string sprite, float x, float y, int order, float scale)
        {
            Spr(Path.GetFileName(sprite), Sp(sprite), new Vector2(x, y), order, scale);
        }

        internal static void Tree(string sprite, float x, float y)
        {
            var go = Spr(sprite, Sp("Vegetacao/" + sprite), new Vector2(x, y - 0.2f), -20, 1.6f);
            go.GetComponent<SpriteRenderer>().color = new Color(0.8f, 0.88f, 0.8f);
        }

        internal static Pickup Pick(string sprite, float x, float y, PickupKind kind, int amount, float scale)
        {
            // itens pequenos gerados (32 px/unidade) ficam proporcionais à Iracema (~1,6 m):
            // Seiva/fruto/concha ~0,35-0,45 m e subarmas ~0,6 m, independente da escala pedida
            if (sprite.StartsWith("Gerados/")) scale = kind == PickupKind.Subarma ? Pickup.SubweaponScale : Pickup.ItemScale;
            var go = Spr(kind.ToString(), Sp(sprite), new Vector2(x, y), 15, scale);
            go.layer = Layers.Pickup;
            var p = go.AddComponent<Pickup>();
            p.kind = kind;
            p.amount = amount;
            return p;
        }

        internal static void Breakable(string sprite, float x, float y, int seiva, float scale)
        {
            var go = new GameObject("Quebravel " + Path.GetFileName(sprite)) { layer = Layers.Enemy };
            go.transform.SetParent(level);
            go.transform.position = new Vector3(x, y, 0f);
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(0.9f, 0.9f);
            col.offset = new Vector2(0f, 0.45f);
            var vis = Spr("Visual", Sp(sprite), new Vector2(x, y), 4, scale, go.transform);
            var b = go.AddComponent<Breakable>();
            b.seiva = seiva;
            b.body = vis.GetComponent<SpriteRenderer>();
        }

        internal static T Enemy<T>(string name, float x, float y, string sprite, float scale, Vector2 bodySize, int contactDamage,
                          Vector2 contactSize, Transform parent = null) where T : EnemyBase
        {
            var go = new GameObject(name) { layer = Layers.Enemy };
            go.transform.SetParent(parent != null ? parent : level);
            go.transform.position = new Vector3(x, y + 0.05f, 0f);
            var rb = go.AddComponent<Rigidbody2D>();
            rb.gravityScale = 3f;
            rb.freezeRotation = true;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            var col = go.AddComponent<BoxCollider2D>();
            col.size = bodySize;
            col.offset = new Vector2(0f, bodySize.y / 2f);

            var vis = Spr("Visual", Sp(sprite), new Vector2(x, y + 0.05f), 10, scale, go.transform);

            var hurt = new GameObject("Contato") { layer = Layers.EnemyAttack };
            hurt.transform.SetParent(go.transform, false);
            var hc = hurt.AddComponent<BoxCollider2D>();
            hc.isTrigger = true;
            hc.size = contactSize;
            hc.offset = new Vector2(0f, contactSize.y / 2f + 0.05f);
            hurt.AddComponent<Hazard>().damage = contactDamage;

            var e = go.AddComponent<T>();
            e.body = vis.GetComponent<SpriteRenderer>();
            return e;
        }

        internal static void Cobra(float x, float y, float range, bool spitter = false)
        {
            // escala 0,55: levantada a cobra tem ~0,85 m (antes 1,2 m, quase a altura da Iracema)
            var c = Enemy<Cobra>(spitter ? "Cobra Cuspideira" : "Cobra", x, y, "Inimigos/cobra_00", 0.55f,
                                 new Vector2(0.9f, 1f), 1, new Vector2(0.55f, 0.66f)); // corpo (alvo) maior que o contato
            c.frames = Frames("Inimigos/cobra", 8);
            c.maxHealth = 2;
            c.patrolRange = range;
            c.spitter = spitter;
            c.venomSprite = Sp("Gerados/veneno");
            c.seivaDrop = spitter ? 2 : 1;
            c.conchasDrop = spitter ? 30 : 10;
            if (range <= 0f) c.patrolSpeed = 0f;
        }

        static void Backgrounds()
        {
            var root = new GameObject("Fundo (parallax)").transform;
            root.SetParent(level);
            // Camadas emendáveis na horizontal (a borda direita de cada imagem continua na esquerda).
            // Só o céu é opaco; as matas têm o alto transparente, então as de trás aparecem.
            // A altura do Tiled é a da própria imagem, para não repetir na vertical.
            void Layer(string name, string sprite, float factor, int order, Color tint, float scale, float y)
            {
                var sp = Sp("Fundos/" + sprite);
                var sr = Tiled(name, sp, new Vector2(100f, y), new Vector2(300f, sp.bounds.size.y * scale),
                               order, root, scale);
                sr.color = tint;
                var p = sr.gameObject.AddComponent<Parallax>();
                p.factorX = factor;
                p.factorY = 0.9f;
            }
            Layer("Ceu", "ceu", 0.95f, -100, Color.white, 4.6f, 3.6f);
            Layer("Mata longe", "mata_longe", 0.82f, -90, new Color(0.55f, 0.68f, 0.72f), 3.4f, 2.4f);
            Layer("Mata perto", "mata_perto", 0.62f, -80, new Color(0.82f, 0.9f, 0.84f), 4.6f, 2.9f);
        }

        // =====================================================================================
        // Interface: HUD, dicas, cartela, vida da vilã, diálogo e pausa

        /// <summary>Fase 2: as peças desta classe passam a montar dentro de <paramref name="parent"/>.</summary>
        internal static void Begin(Transform parent)
        {
            level = parent;
            grounds.Clear();
            TileRoot = Art + "/Tiles";
            font = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
        }

        /// <summary>Usado pela Fase 2 (<see cref="Fase2Builder"/>): o mesmo HUD, diálogo e pausa da Mata.</summary>
        internal static Hud BuildSharedUI(Transform parent, out DialogueBox dialogue, out PauseMenu pause)
        {
            level = parent;
            font = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
            return BuildUI(out dialogue, out pause);
        }

        static Hud BuildUI(out DialogueBox dialogue, out PauseMenu pause)
        {
            var canvasGo = new GameObject("HUD", typeof(RectTransform)) { layer = 5 };
            canvasGo.transform.SetParent(level);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1024, 576);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            canvasGo.AddComponent<GraphicRaycaster>();
            var stage = UI("Palco", canvasGo.transform);
            Place(stage, 0, 0, 1024, 576);

            var hud = canvasGo.AddComponent<Hud>();
            var panel = AssetDatabase.LoadAssetAtPath<Sprite>(PanelPath);

            var white = AssetDatabase.LoadAssetAtPath<Sprite>($"{Art}/Gerados/branco.png");

            // ---- flash de dano (atrás de todo o resto do HUD)
            hud.damageFlash = Img("FlashDano", stage, white);
            Place(hud.damageFlash.rectTransform, 0, 0, 2400, 1400);
            hud.damageFlash.color = Color.clear;

            // ---- barra superior (letras e ícones grandes para ler sem esforço)
            var bar = Img("Barra", stage, panel, true);
            Place(bar.rectTransform, 0, 252, 1010, 58);
            bar.color = new Color(1, 1, 1, 0.92f);
            Txt("HP", stage, "VIDA", 20, TextAnchor.MiddleLeft, Gold, -458, 252, 80);
            hud.heartFull = Sp("Gerados/coracao");
            hud.heartEmpty = Sp("Gerados/coracao_vazio");
            hud.hearts = new Image[RunState.MaxHealth];
            for (int i = 0; i < hud.hearts.Length; i++)
            {
                hud.hearts[i] = Img($"Coracao{i + 1}", stage, hud.heartFull);
                Place(hud.hearts[i].rectTransform, -405 + i * 27, 252, 25, 22);
            }
            var seivaIcon = Img("SeivaIcone", stage, Sp("Gerados/seiva"));
            Place(seivaIcon.rectTransform, -125, 252, 18, 24);
            hud.seivaText = Txt("Seiva", stage, "00", 24, TextAnchor.MiddleLeft, new Color32(140, 235, 150, 255), -70, 252, 70);

            var frame = Img("Moldura", stage, panel, true);
            Place(frame.rectTransform, -8, 252, 50, 48);
            hud.subweaponIcon = Img("Subarma", stage, null);
            Place(hud.subweaponIcon.rectTransform, -8, 252, 36, 36);
            hud.subweaponSprites = new[] { null, Sp("Gerados/arco"), Sp("Gerados/faca"), Sp("Gerados/tocha"), null };
            hud.subweaponName = Txt("NomeSubarma", stage, "", 18, TextAnchor.MiddleLeft, Gold, 82, 262, 120);
            hud.subweaponCost = Txt("Custo", stage, "—", 16, TextAnchor.MiddleLeft, Cream, 82, 240, 120);

            Txt("ConchasRotulo", stage, "CONCHAS", 18, TextAnchor.MiddleLeft, Gold, 245, 252, 100);
            var shell = Img("ConchaIcone", stage, Sp("Gerados/concha"));
            Place(shell.rectTransform, 318, 252, 26, 24);
            hud.conchasText = Txt("Conchas", stage, "00000", 24, TextAnchor.MiddleLeft, Cream, 397, 252, 120);

            // ---- inventário: painel próprio com as três armas (teclas 1, 2, 3; Tab troca)
            var inv = Img("Inventario", stage, panel, true);
            Place(inv.rectTransform, -398, 168, 214, 122);
            inv.color = new Color(1, 1, 1, 0.92f);
            Txt("InventarioTitulo", inv.transform, "ARMAS · TAB / 1 2 3", 16, TextAnchor.MiddleCenter, Gold, 0, 44, 210);
            hud.slotFrames = new Image[3];
            hud.slotIcons = new Image[3];
            hud.slotNames = new Text[3];
            string[] names = { "ARCO", "FACA", "TOCHA" };
            for (int i = 0; i < 3; i++)
            {
                float sx = -65 + i * 65;
                hud.slotFrames[i] = Img($"Espaco{i + 1}", inv.transform, panel, true);
                Place(hud.slotFrames[i].rectTransform, sx, 6, 54, 54);
                hud.slotIcons[i] = Img($"EspacoIcone{i + 1}", inv.transform, null);
                Place(hud.slotIcons[i].rectTransform, sx, 6, 36, 36);
                Txt($"EspacoTecla{i + 1}", inv.transform, (i + 1).ToString(), 16, TextAnchor.MiddleCenter, Cream, sx - 18, 24, 18);
                hud.slotNames[i] = Txt($"EspacoNome{i + 1}", inv.transform, names[i], 16, TextAnchor.MiddleCenter, Cream, sx, -40, 64);
            }

            // ---- tela de morte
            var death = Img("Morte", stage, white);
            Place(death.rectTransform, 0, 0, 2400, 1400);
            death.color = new Color(0.12f, 0f, 0f, 0.78f);
            hud.deathGroup = death.gameObject.AddComponent<CanvasGroup>();
            Txt("Titulo", death.transform, "IRACEMA CAIU", 52, TextAnchor.MiddleCenter, new Color32(235, 90, 70, 255), 0, 40, 700);
            Txt("Ajuda", death.transform, "ENTER: TENTAR DE NOVO NA ÚLTIMA TOCHA ACESA        ESC: MENU",
                20, TextAnchor.MiddleCenter, Cream, 0, -30, 900);

            // ---- dica
            var hint = Img("Dica", stage, panel, true);
            Place(hint.rectTransform, 0, -150, 900, 54);
            hud.hintGroup = hint.gameObject.AddComponent<CanvasGroup>();
            hud.hintText = Txt("Texto", hint.transform, "", 19, TextAnchor.MiddleCenter, Cream, 0, 0, 880);

            // ---- cartela de título
            var title = Img("Cartela", stage, panel, true);
            Place(title.rectTransform, 0, 20, 720, 140); // abaixo do painel de armas
            hud.titleGroup = title.gameObject.AddComponent<CanvasGroup>();
            hud.titleText = Txt("Titulo", title.transform, "", 34, TextAnchor.MiddleCenter, Gold, 0, 22, 700);
            hud.subtitleText = Txt("Subtitulo", title.transform, "", 19, TextAnchor.MiddleCenter, Cream, 0, -28, 680);
            hud.subtitleText.horizontalOverflow = HorizontalWrapMode.Wrap;
            hud.subtitleText.rectTransform.sizeDelta = new Vector2(660, 50);

            // ---- vida da vilã
            var boss = UI("Vila", stage);
            Place(boss, 0, -240, 520, 50);
            hud.bossGroup = boss.gameObject.AddComponent<CanvasGroup>();
            hud.bossName = Txt("Nome", boss, "", 20, TextAnchor.MiddleCenter, new Color32(235, 120, 90, 255), 0, 14, 500);
            var back = Img("Fundo", boss, AssetDatabase.LoadAssetAtPath<Sprite>($"{Art}/Gerados/branco.png"));
            back.color = new Color(0, 0, 0, 0.7f);
            Place(back.rectTransform, 0, -10, 504, 16);
            hud.bossFill = Img("Vida", boss, back.sprite);
            hud.bossFill.color = new Color32(200, 50, 40, 255);
            hud.bossFill.type = Image.Type.Filled;
            hud.bossFill.fillMethod = Image.FillMethod.Horizontal;
            Place(hud.bossFill.rectTransform, 0, -10, 500, 12);

            // ---- diálogo
            var dlg = Img("Dialogo", stage, panel, true);
            Place(dlg.rectTransform, 0, -195, 900, 150);
            dialogue = dlg.gameObject.AddComponent<DialogueBox>();
            dialogue.group = dlg.gameObject.AddComponent<CanvasGroup>();
            dialogue.speakerText = Txt("Quem", dlg.transform, "", 20, TextAnchor.UpperLeft, Gold, 0, 48, 840);
            dialogue.bodyText = Txt("Fala", dlg.transform, "", 20, TextAnchor.UpperLeft, Cream, 0, -14, 840);
            dialogue.bodyText.horizontalOverflow = HorizontalWrapMode.Wrap;
            dialogue.bodyText.rectTransform.sizeDelta = new Vector2(840, 90);
            dialogue.bodyText.lineSpacing = 1.2f;
            dialogue.bodyText.supportRichText = true;
            dialogue.promptText = Txt("Avancar", dlg.transform, "ENTER ▶", 16, TextAnchor.LowerRight, Cream, 0, -56, 840);

            // ---- pausa
            var pauseImg = Img("Pausa", stage, AssetDatabase.LoadAssetAtPath<Sprite>($"{Art}/Gerados/branco.png"));
            pauseImg.color = new Color(0, 0, 0, 0.65f);
            Place(pauseImg.rectTransform, 0, 0, 2400, 1400);
            pause = canvasGo.AddComponent<PauseMenu>();
            pause.group = pauseImg.gameObject.AddComponent<CanvasGroup>();
            Txt("Titulo", pauseImg.transform, "PAUSA", 40, TextAnchor.MiddleCenter, Gold, 0, 40, 400);
            Txt("Ajuda", pauseImg.transform, "ENTER / ESC: CONTINUAR      Q / BACKSPACE: SAIR PARA O MENU",
                19, TextAnchor.MiddleCenter, Cream, 0, -20, 900);
            Txt("Controles", pauseImg.transform,
                "ANDAR: ← → / A D (TOQUE DUPLO: CORRER)    PULAR: ESPAÇO / Z (SEGURE: MAIS ALTO)    AGACHAR: ↓ / S",
                16, TextAnchor.MiddleCenter, new Color(Cream.r, Cream.g, Cream.b, 0.85f), 0, -62, 1000);
            Txt("Controles2", pauseImg.transform,
                "LANÇA: J / C    SUBARMA: K / L    TROCAR ARMA: TAB / 1 2 3",
                16, TextAnchor.MiddleCenter, new Color(Cream.r, Cream.g, Cream.b, 0.85f), 0, -90, 1000);
            hud.deathGroup.transform.SetAsLastSibling(); // a tela de morte cobre dicas e diálogo
            return hud;
        }

        static RectTransform UI(string name, Transform parent)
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

        static Image Img(string name, Transform parent, Sprite sprite, bool sliced = false)
        {
            var img = UI(name, parent).gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            img.raycastTarget = false;
            img.preserveAspect = !sliced && sprite != null;
            return img;
        }

        static Text Txt(string name, Transform parent, string text, int size, TextAnchor anchor, Color color,
                        float x, float y, float w)
        {
            var t = UI(name, parent).gameObject.AddComponent<Text>();
            if (font != null) t.font = font;
            t.text = text;
            t.fontSize = size;
            t.alignment = anchor;
            t.color = color;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            Place(t.rectTransform, x, y, w, size + 10);
            var shadow = t.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0, 0, 0, 0.85f);
            shadow.effectDistance = new Vector2(2, -2);
            return t;
        }

        internal static void AddToBuild()
        {
            AddToBuild(ScenePath);
        }

        internal static void AddToBuild(string path)
        {
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (list.Exists(s => s.path == path)) return;
            list.Add(new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
