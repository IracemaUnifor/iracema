using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Iracema.EditorTools
{
    /// <summary>
    /// Menu "Iracema > Gerar Fase 4 (Litoral)": dunas, vento e o Fantasma das Dunas (quadros 35 a 43).
    /// Usa a Iracema, o HUD e as peças da Fase 1 (<see cref="Fase1Builder"/>) com o tileset de areia
    /// (Art/Fase4/Tiles), a arte do litoral (Assets/Sprites/Fases/litoral_sprites_unity) e os fundos
    /// do pôr do sol (Art/Fase4/Fundos). A luz vai do dia à noite, como pede o Storyboard.
    ///   A. As dunas (x -6–45, q35): areia em degraus, coqueiros, caranguejos.
    ///   B. O vento (x 45–95, q36–37): rajadas contra a Iracema, areia que cede, gaivotas.
    ///   C. As vozes (x 95–125, q38 e q40): o primeiro fantasma, o amuleto e o corredor da onda de areia.
    ///   D. O cais (x 125–163, q41): tábuas sobre o mar, vento e gaivotas.
    ///   E. A noite (x 163–186, q42): o céu escurece; só a tocha e os fantasmas iluminam.
    ///   F. Arena (x 186–211, q38–39): Fantasma das Dunas e o coro.
    ///   G. A última duna (x 211–232, q43): a lagoa ao longe e a saída para a Fase 5.
    /// Falas e narração: Documento de Narrativas (seções 7 e 9). Os fantasmas usam arte PROVISÓRIA
    /// (Art/Fase4/Inimigos, gerada para o protótipo): troquem pela arte final quando existir.
    /// </summary>
    public static class Fase4Builder
    {
        const string ScenePath = "Assets/Iracema/Scenes/Fase4_Litoral.unity";
        const string Litoral = "Assets/Sprites/Fases/litoral_sprites_unity";
        const string Lagoa = "Assets/Sprites/Fases/lagoa_sprites_unity";
        const string Art4 = "Assets/Iracema/Art/Fase4";
        const string Tiles4 = Art4 + "/Tiles";
        const string Art2 = "Assets/Iracema/Art/Fase2";
        const string Art3 = "Assets/Iracema/Art/Fase3";
        const float LevelEnd = 232f;
        const float WaterTop = -0.6f;

        const string Narrador = "";
        const string FantasmaNome = "Fantasma das Dunas";
        static Transform level;
        static Light2D globalLight;
        static global::Iracema.Fantasma fantasmaModel;
        static OndaDeAreia ondaModel;
        static readonly Color Longe = new Color(0.85f, 0.8f, 0.85f);
        static readonly Color Ciano = new Color(0.55f, 0.95f, 1f);
        static readonly Color Gaivota = new Color(0.92f, 0.94f, 1f);

        [MenuItem("Iracema/Gerar Fase 4 (Litoral)", priority = 4)]
        public static void BuildMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (!EditorUtility.DisplayDialog("Iracema", "A cena Fase4_Litoral será recriada do zero. Continuar?", "Gerar", "Cancelar"))
                return;
            Build();
            EditorUtility.DisplayDialog("Iracema", "Fase 4 gerada! Aperte Play na Fase4_Litoral.", "OK");
        }

        /// <summary>Também usado em linha de comando: -executeMethod Iracema.EditorTools.Fase4Builder.Build</summary>
        public static void Build()
        {
            Fase1Builder.ConfigureArt();
            Fase2Builder.ConfigureArt();
            ConfigureArt();
            Fase1Builder.EnsureDashState();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            level = new GameObject("Fase4 Litoral").transform;
            Fase1Builder.Begin(level);
            Fase1Builder.TileRoot = Tiles4; // chão de areia, plataformas de madeira e rocha da costa

            var player = Fase1Builder.CreatePlayer();
            var combat = Fase1Builder.SetupPlayer(player);
            var cam = Fase1Builder.CreateCamera();
            Fase1Builder.SetupCamera(cam, player.transform);
            cam.GetComponent<CameraFollow>().bounds = new Rect(-6f, -4f, LevelEnd + 6f, 22f);
            cam.backgroundColor = new Color(0.55f, 0.75f, 0.95f);

            var backdrop = new GameObject("Cenario (fundo pintado)").AddComponent<SpriteRenderer>();
            backdrop.transform.SetParent(cam.transform, false);
            backdrop.sprite = A3("Fundos/litoral_01");
            backdrop.sortingOrder = -300;
            backdrop.gameObject.AddComponent<Cenario>();

            var spawn = new GameObject("Inicio").transform;
            spawn.SetParent(level);
            spawn.position = new Vector3(0.5f, 0.1f, 0f);

            var fx = new GameObject("Efeitos").AddComponent<Efeitos>();
            fx.transform.SetParent(level);
            fx.respingo = new[] { Sp2("Gerados/respingo_00"), Sp2("Gerados/respingo_01"), Sp2("Gerados/respingo_02"), Sp2("Gerados/respingo_03") };
            fx.brilho = Sp2("Gerados/brilho");
            fx.ondaChoque = Sp2("Gerados/onda_choque");
            fx.sombra = Sp2("Gerados/sombra");

            // sol da praia; a noite (q42) esfria e apaga esta luz
            globalLight = new GameObject("Luz Global (sol)").AddComponent<Light2D>();
            globalLight.transform.SetParent(level);
            globalLight.lightType = Light2D.LightType.Global;
            globalLight.intensity = 1f;
            globalLight.color = new Color(1f, 0.97f, 0.92f);

            var models = new GameObject("Modelos (desligados)").transform;
            models.SetParent(level);
            fantasmaModel = FantasmaAt(0f, 0f, models);
            fantasmaModel.wakeRange = 30f; // lacaio do chefe: sai da areia na hora
            fantasmaModel.gameObject.SetActive(false);
            ondaModel = Onda(0f, 1f, 0f, 0f, models);
            ondaModel.gameObject.SetActive(false);

            Fase1Builder.Kill(-6f, LevelEnd, -4.5f);
            BuildDunas();
            BuildVento();
            BuildVozes();
            BuildCais();
            BuildNoite();
            BuildArena();
            BuildUltimaDuna();
            Fase1Builder.TileRoot = "Assets/Iracema/Art/Fase1/Tiles";

            var hud = Fase1Builder.BuildSharedUI(level, out _, out _);
            var icons = hud.subweaponSprites;
            if (icons != null && icons.Length > (int)Subweapon.Amuleto)
                icons[(int)Subweapon.Amuleto] = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Iracema/Resources/Iracema/Icones/amuleto.png");

            var ctrl = new GameObject("PhaseController").AddComponent<PhaseController>();
            ctrl.transform.SetParent(level);
            ctrl.player = combat;
            ctrl.spawnPoint = spawn;
            ctrl.sceneName = SceneNames.Fase4;
            ctrl.musicName = Music.Fase4;
            ctrl.title = "FASE 4 — O LITORAL";
            ctrl.subtitle = "As dunas mudam de lugar a cada noite. Aqui, nem o chão é fiel.";
            ctrl.seivaSprite = Fase1Builder.Sp("Gerados/seiva");
            ctrl.conchaSprite = Fase1Builder.Sp("Gerados/concha");

            foreach (var cp in level.GetComponentsInChildren<Checkpoint>(true)) cp.sceneToSave = SceneNames.Fase4;

            Layers.Setup();
            EditorSceneManager.SaveScene(scene, ScenePath);
            Fase1Builder.AddToBuild(ScenePath);
        }

        // =====================================================================================
        // Importação da arte

        static void ConfigureArt()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var files = new List<string>();
            files.AddRange(Directory.GetFiles(Litoral, "*.png", SearchOption.AllDirectories));
            files.AddRange(Directory.GetFiles(Art4, "*.png", SearchOption.AllDirectories));
            foreach (var path in files)
            {
                string p = path.Replace('\\', '/');
                if (p.Contains("00_pranchas")) continue;
                if (!(AssetImporter.GetAtPath(p) is TextureImporter imp)) continue;
                bool tile = p.StartsWith(Tiles4);
                bool fundo = p.Contains("/Fundos/") || p.Contains("06_fundos");
                bool inimigo = p.Contains("/Inimigos/");
                bool chefe = p.EndsWith("fantasma_das_dunas.png");
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                // fundos: versão 4× maior com filtro suave (como os da lagoa); fantasmas: 50 px/m
                imp.spritePixelsPerUnit = fundo ? 400 : inimigo ? 50 : 100;
                if (fundo) imp.maxTextureSize = 4096;
                imp.mipmapEnabled = false;
                imp.alphaIsTransparency = true;
                imp.filterMode = fundo ? FilterMode.Bilinear : FilterMode.Point;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.wrapMode = tile ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                var s = new TextureImporterSettings();
                imp.ReadTextureSettings(s);
                s.spriteMeshType = SpriteMeshType.FullRect;
                bool center = tile || fundo || (inimigo && !chefe);
                s.spriteAlignment = (int)(center ? SpriteAlignment.Center : SpriteAlignment.BottomCenter);
                imp.SetTextureSettings(s);
                imp.SaveAndReimport();
            }
        }

        /// <summary>Recorte do pacote do litoral: pasta (ex.: "03_vegetacao") e número (sprite_NNN.png).</summary>
        static Sprite Lit(string folder, int n)
        {
            var s = AssetDatabase.LoadAssetAtPath<Sprite>($"{Litoral}/{folder}/sprite_{n:000}.png");
            if (s == null) Debug.LogError($"[Iracema] Sprite do litoral não encontrado: {folder}/sprite_{n:000}");
            return s;
        }

        static Sprite Veg(int n) => Lit("03_vegetacao", n);
        static Sprite Obj(int n) => Lit("04_objetos_cenario", n);
        static Sprite Ter(int n) => Lit("01_terreno", n);

        static Sprite Load(string path)
        {
            var s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (s == null) Debug.LogError($"[Iracema] Sprite não encontrado: {path}");
            return s;
        }

        static Sprite A4(string rel) => Load($"{Art4}/{rel}.png");
        static Sprite A3(string rel) => Load($"{Art3}/{rel}.png");
        static Sprite Sp2(string rel) => Load($"{Art2}/{rel}.png");
        static Sprite Fundo(int n) => A4($"Fundos/fundo_{n:00}");
        static Sprite L(int n)
        {
            var files = Directory.GetFiles(Lagoa, $"asset_{n:000}.png", SearchOption.AllDirectories);
            return files.Length > 0 ? Load(files[0].Replace('\\', '/')) : null;
        }
        static Sprite Poeira => A3("Gerados/poeira");

        // =====================================================================================
        // A. As dunas (quadro 35)

        static void BuildDunas()
        {
            Fase1Builder.Ground(-6f, 10f, 0f);
            Decor(Veg(1), -3.5f, 0f, -6, 1f);
            Decor(Veg(44), 2.5f, 0f, 5, 1f);
            Decor(Ter(9), 6f, 0f, -20, 1.6f, Longe);
            Decor(Veg(13), 8f, 0f, -6, 1f);
            Fase1Builder.Hint(-6f, 8f, "O LITORAL. O VENTO DO MAR SOPRA FORTE E A AREIA NÃO PARA QUIETA.");

            // dunas em degraus
            Fase1Builder.Ground(10f, 16f, 1f);
            Fase1Builder.Ground(16f, 22f, 2f);
            Coco(19f, 2f, 3);
            Decor(Veg(17), 14f, 1f, 5, 1f);
            Fase1Builder.Ground(22f, 30f, 0.8f);
            Caranguejo(26.5f, 0.8f, 1.5f);
            Decor(Veg(2), 24f, 0.8f, -6, 1f);
            Decor(Veg(26), 29f, 0.8f, 4, 0.8f);

            // primeiro vão entre dunas
            Fase1Builder.Ground(32.6f, 45f, 0f);
            Pick("Gerados/seiva", 31.3f, 1.6f, PickupKind.Seiva, 2);
            CheckpointAt(34.5f, 0f);
            Caranguejo(40f, 0f, 2f);
            Decor(Veg(3), 37f, 0f, -6, 1f);
            Decor(Veg(34), 42f, 0f, 4, 0.8f);
            Decor(Ter(9), 40f, 0f, -20, 1.4f, Longe);
        }

        // =====================================================================================
        // B. O vento (quadros 36 e 37)

        static void BuildVento()
        {
            Trecho(45f, Fundo(1), "O VENTO", "A areia sopra contra ela.");
            Fase1Builder.Ground(45f, 58f, 0f);
            Vento(46f, 94f, -0.5f, 8f, new Vector2(-2.6f, 0f), 0f);
            Fase1Builder.Hint(46f, 50f, "RAJADAS DE VENTO! ELE SEGURA SEUS PASSOS E ENCURTA O PULO. ESPERE A CALMARIA.", always: true);
            Decor(Veg(11), 50f, 0f, 5, 1f);
            Decor(Veg(1), 54f, 0f, -6, 1f);

            // vãos entre dunas: com a rajada o pulo fica curto
            Fase1Builder.Ground(60.4f, 64f, 0.8f);
            Fase1Builder.Ground(66.4f, 70f, 1.4f);
            Coco(68f, 1.4f, 2);
            Fase1Builder.Hint(69f, 71f, "AREIA SOLTA! ELA CEDE LOGO DEPOIS DE PISADA.", always: true);
            Queda(71.6f, 1.6f);
            Queda(73.4f, 1.6f);
            Fase1Builder.Ground(75f, 80f, 0.6f);
            GaivotaAt(77f, 4.6f);
            Decor(Veg(45), 77.5f, 0.6f, 5, 1f);

            Fase1Builder.Ground(80f, 95f, 0f);
            CheckpointAt(82f, 0f);
            GaivotaAt(88f, 5f);
            Caranguejo(91f, 0f, 1.5f);
            Pick("Gerados/seiva", 86f, 1f, PickupKind.Seiva, 2);
            Decor(Veg(13), 85f, 0f, -6, 1f);
            Decor(Veg(27), 93f, 0f, 4, 0.8f);
        }

        // =====================================================================================
        // C. As vozes e o amuleto (quadros 38 e 40)

        static void BuildVozes()
        {
            Trecho(95f, Fundo(2), "AS VOZES", "Entre as dunas, algo chama seu nome.");
            Fase1Builder.Ground(95f, 125f, 0f);
            CheckpointAt(96.5f, 0f);
            Story(99f, 0f, "As vozes", new[]
            {
                new DialogueLine(Narrador, "Entre as areias, vozes que não eram do vento chamavam seu nome."),
                new DialogueLine(FantasmaNome, "Foi entre areias como estas que nasceu seu filho, enquanto o pai estava longe."),
            });
            FantasmaAt(103.5f, 0f);
            FantasmaAt(107.5f, 0f);
            Decor(Veg(37), 105f, 0f, 4, 0.8f);

            // o amuleto (q40): baú, Seiva para usá-lo e a fala da Iracema
            Subarma(Subweapon.Amuleto, 110f, 0f,
                    "AMULETO SAGRADO! K OU L: NADA TE TOCA POR UM INSTANTE (5 SEIVA).  TECLA 4: EQUIPAR");
            Pick("Gerados/seiva", 111.6f, 0.8f, PickupKind.Seiva, 5);
            Story(112.5f, 0f, "O amuleto", new[]
            {
                new DialogueLine("Iracema", "Que o amuleto me deixe passar como a água passa entre as pedras."),
            });

            // corredor baixo: a onda de areia não dá para pular
            Fase1Builder.Hint(113f, 115f, "A AREIA VARRE O CORREDOR! EQUIPE O AMULETO (4) E USE (K) OU ATRAVESSE COM O DASH.", always: true);
            Fase1Builder.Wall(115f, 124f, 1.9f, 5f).name = "Teto do corredor";
            Onda(124f, 114.5f, 0f, 0.5f);
            Decor(Veg(42), 120f, 0f, 4, 0.8f);
        }

        // =====================================================================================
        // D. O cais (quadro 41)

        static void BuildCais()
        {
            Trecho(125f, Fundo(3), "O CAIS", "Tábuas velhas sobre o mar.");
            Fase1Builder.Ground(125f, 129f, 0f);
            CheckpointAt(126.5f, 0f);
            Fase1Builder.Hint(127f, 130f, "O CAIS! CAIR NO MAR CUSTA 2 DE VIDA. AS TÁBUAS ESCURAS AFUNDAM.", always: true);

            Agua(129f, 163f);
            Pier(129.5f, 134f, 0.6f);
            Pier(136.6f, 140f, 0.9f);
            TabuaPodre(141.8f, 1f);
            Pier(143.6f, 147f, 1.2f);
            Coco(145.3f, 1.2f, 3);
            Barco(149.3f, 0.5f, 3.2f, 5f);
            Pier(153.8f, 157f, 0.9f);
            Pier(159f, 163f, 0.6f);
            Vento(130f, 160f, -0.6f, 8f, new Vector2(-1.8f, 0f), 1f);
            GaivotaAt(138f, 4.4f);
            GaivotaAt(151f, 5f);
            FantasmaAt(158.5f, 0.6f);
            Decor(Obj(1), 131.5f, 0.6f, -4, 0.9f);   // rede de pesca
            Decor(Obj(11), 155f, 0.9f, 5, 0.7f);     // remo
        }

        // =====================================================================================
        // E. A noite (quadro 42)

        static void BuildNoite()
        {
            Fase1Builder.Ground(163f, 170f, 0f);
            var noite = Fase1Builder.Zone<Anoitecer>("Anoitecer", 165f, -6f, 1f, 20f);
            noite.globalLight = globalLight;
            noite.cenario = Fundo(4);
            noite.cenarioTint = new Color(0.38f, 0.38f, 0.62f);
            noite.lightColor = new Color(0.5f, 0.55f, 0.9f);
            noite.lightIntensity = 0.6f;
            noite.skyColor = new Color(0.05f, 0.05f, 0.14f);
            Subarma(Subweapon.Tocha, 167.5f, 0f, "TOCHA! CAI EM ARCO E O FOGO QUEIMA NO CHÃO (2 SEIVA).  TAB OU 1 2 3: TROCAR");
            Pick("Gerados/seiva", 169f, 0.8f, PickupKind.Seiva, 3);

            Fase1Builder.Ground(170f, 175f, 0.9f);
            FantasmaAt(173f, 0.9f);
            Decor(Veg(2), 171f, 0.9f, -6, 1f, new Color(0.6f, 0.6f, 0.8f));
            Fase1Builder.Ground(175f, 183f, 0f);
            FantasmaAt(178.5f, 0f);
            Tocha(176f, 0f);
            Fruto(181f, 0.5f, 3);
            Decor(Veg(16), 180f, 0f, 5, 1f, new Color(0.6f, 0.6f, 0.8f));
        }

        // =====================================================================================
        // F. Arena: o Fantasma das Dunas (quadros 38 e 39)

        static void BuildArena()
        {
            Fase1Builder.Ground(183f, 211f, 0f);
            CheckpointAt(184f, 0f);
            var gateA = Fase1Builder.Wall(186f, 187f, 0f, 11f);
            var gateB = Fase1Builder.Wall(210f, 211f, 0f, 11f);
            gateA.name = "Portao Oeste";
            gateB.name = "Portao Leste";
            Fase1Builder.Platform(190.5f, 193.5f, 2f);
            Fase1Builder.Platform(203.5f, 206.5f, 2f);
            Fase1Builder.Platform(197f, 200f, 3.6f);
            Tocha(188.5f, 0f);
            Tocha(208.5f, 0f);
            Decor(Veg(1), 198.5f, 0f, -8, 1.1f, new Color(0.45f, 0.45f, 0.7f));

            var chefe = Fase1Builder.Enemy<FantasmaDasDunas>(FantasmaNome, 205f, 0f, "Gerados/seiva", 0.95f,
                new Vector2(1.3f, 2.6f), 1, new Vector2(0.9f, 2.2f));
            chefe.body.sprite = A4("Inimigos/fantasma_das_dunas");
            chefe.artFacesRight = false;
            chefe.maxHealth = 50;
            chefe.hitPush = 0f;
            chefe.seivaDrop = 6;
            chefe.conchasDrop = 200;
            chefe.projectileSprite = Poeira;
            chefe.poeira = Poeira;
            chefe.minionTemplate = fantasmaModel;
            chefe.ondaTemplate = ondaModel;
            chefe.minX = 187.5f;
            chefe.maxX = 209.5f;
            chefe.groundY = 0f;
            chefe.flyY = 2.2f;
            var rb = chefe.GetComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.gravityScale = 0f;
            chefe.glow = Fase1Builder.Spr("Brilho", Sp2("Gerados/brilho"), new Vector2(205f, 1.6f), 9, 5f, chefe.transform)
                .GetComponent<SpriteRenderer>();
            chefe.glow.color = new Color(Ciano.r, Ciano.g, Ciano.b, 0.3f);
            LuzEm(chefe.transform, new Vector2(0f, 1.6f), Ciano, 4f, 0.9f);
            chefe.halfLines = new[]
            {
                new DialogueLine("Fantasmas, em coro", "A tristeza tirou sua força, dia após dia..."),
                new DialogueLine("Iracema", "Moacir... meu filho é a parte de mim que vai atravessar o mar."),
            };

            var arena = Fase1Builder.Zone<BossArena>("Arena: Fantasma das Dunas", 196f, 0f, 10f, 8f);
            var back = new GameObject("Retorno na arena").transform;
            back.SetParent(arena.transform);
            back.position = new Vector3(189f, 0.1f, 0f);
            arena.respawnPoint = back;
            arena.boss = chefe;
            arena.gates = new[] { gateA, gateB };
            arena.cameraBounds = new Rect(185.5f, -3f, 26f, 14f);
            arena.before = new[]
            {
                new DialogueLine(FantasmaNome, "Você o chamou Moacir, o filho do sofrimento. E quem veio vê-lo primeiro foi Caubi, seu irmão, que não guardou rancor."),
            };
            arena.after = null;
            arena.sceneToSave = SceneNames.Fase4;
            arena.musicAfter = Music.Fase4;
            arena.victoryHint = "OS FANTASMAS SE DESFAZEM EM AREIA. SUBA A ÚLTIMA DUNA.";
        }

        // =====================================================================================
        // G. A última duna (quadro 43)

        static void BuildUltimaDuna()
        {
            // do alto da duna, a lagoa sob a lua
            var lagoa = Fase1Builder.Zone<Anoitecer>("A lagoa ao longe", 213f, -6f, 1f, 20f);
            lagoa.globalLight = globalLight;
            lagoa.cenario = Load($"{Lagoa}/06_fundos_parallax/fundo_parallax_01.png");
            lagoa.cenarioTint = Color.white;
            lagoa.lightColor = new Color(0.72f, 0.8f, 1f);
            lagoa.lightIntensity = 0.8f;
            lagoa.skyColor = new Color(0.03f, 0.04f, 0.12f);
            lagoa.duration = 2.5f;

            Fase1Builder.Ground(211f, 214f, 0f);
            Fase1Builder.Ground(214f, 217f, 1.2f);
            Fase1Builder.Ground(217f, 220f, 2.4f);
            Fase1Builder.Ground(220f, LevelEnd, 3.4f);
            Decor(Veg(45), 215.5f, 1.2f, 5, 1f, new Color(0.7f, 0.75f, 0.95f));
            Story(223f, 3.4f, "A lagoa", new[]
            {
                new DialogueLine("Iracema", "Lá está. A lagoa. Tão calma que parece esperar por mim."),
            });
            var exit = Fase1Builder.Zone<LevelExit>("Saida", 227f, 3.4f, 2f, 6f);
            exit.nextScene = SceneNames.Fase5;
            exit.currentScene = SceneNames.Fase4;
            exit.title = "O LITORAL FICOU PARA TRÁS";
            exit.subtitle = "Lá embaixo, a Lagoa de Messejana.";
            Fase1Builder.Wall(LevelEnd - 2f, LevelEnd, 3.4f, 12f);
        }

        // =====================================================================================
        // Peças

        static void Decor(Sprite sprite, float x, float y, int order, float scale, Color? tint = null)
        {
            var go = Fase1Builder.Spr("Decor " + (sprite != null ? sprite.name : "?"), sprite, new Vector2(x, y), order, scale);
            if (tint.HasValue) go.GetComponent<SpriteRenderer>().color = tint.Value;
        }

        static Light2D LuzEm(Transform parent, Vector2 local, Color color, float radius, float intensity)
        {
            var l = new GameObject("Luz").AddComponent<Light2D>();
            l.transform.SetParent(parent, false);
            l.transform.localPosition = local;
            l.lightType = Light2D.LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.pointLightOuterRadius = radius;
            l.pointLightInnerRadius = radius * 0.2f;
            return l;
        }

        /// <summary>Tocha acesa na areia, com luz própria (ilumina a noite do q42).</summary>
        static void Tocha(float x, float ground)
        {
            Decor(Obj(13), x, ground, -4, 1f);
            LuzEm(level, new Vector2(x, ground + 0.9f), new Color(1f, 0.65f, 0.3f), 3.5f, 1.1f);
        }

        /// <summary>Checkpoint com a tocha do litoral.</summary>
        static void CheckpointAt(float x, float ground)
        {
            var cp = Fase1Builder.Zone<Checkpoint>("Checkpoint", x, ground, 1.5f, 5f);
            var p = new GameObject("Retorno").transform;
            p.SetParent(cp.transform);
            p.position = new Vector3(x, ground + 0.1f, 0f);
            cp.respawnPoint = p;
            Tocha(x - 1.2f, ground);
        }

        /// <summary>Coco no chão: quebra com a lança e solta Seiva.</summary>
        static void Coco(float x, float y, int seiva)
        {
            var go = new GameObject("Quebravel coco") { layer = Layers.Enemy };
            go.transform.SetParent(level);
            go.transform.position = new Vector3(x, y, 0f);
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(0.7f, 0.6f);
            col.offset = new Vector2(0f, 0.3f);
            var vis = Fase1Builder.Spr("Visual", Obj(21), new Vector2(x, y), 4, 1f, go.transform);
            var b = go.AddComponent<global::Iracema.Breakable>();
            b.seiva = seiva;
            b.body = vis.GetComponent<SpriteRenderer>();
        }

        static void Pick(string sprite, float x, float y, PickupKind kind, int amount) =>
            Fase1Builder.Pick(sprite, x, y, kind, amount, 1f);

        /// <summary>Abacaxi: fruto que cura (o caju da mata, aqui na praia).</summary>
        static void Fruto(float x, float y, int amount)
        {
            var go = Fase1Builder.Spr("Fruto", Obj(14), new Vector2(x, y - 0.3f), 15, 0.8f);
            go.layer = Layers.Pickup;
            var p = go.AddComponent<Pickup>();
            p.kind = PickupKind.Fruto;
            p.amount = amount;
        }

        /// <summary>Baú com uma subarma em cima (quem começa pela Fase 4 também recebe a arma; repetida vira Seiva).</summary>
        static void Subarma(Subweapon w, float x, float ground, string message)
        {
            Decor(Obj(16), x, ground, -4, 0.8f);
            Pickup p;
            if (w == Subweapon.Amuleto)
            {
                var sp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Iracema/Resources/Iracema/Icones/amuleto.png");
                var go = Fase1Builder.Spr("Subarma", sp, new Vector2(x, ground + 1.3f), 15, 1f);
                if (sp != null) go.transform.localScale = Vector3.one * (0.6f / sp.bounds.size.y);
                go.layer = Layers.Pickup;
                p = go.AddComponent<Pickup>();
                p.kind = PickupKind.Subarma;
                p.amount = 1;
            }
            else
            {
                string sprite = w == Subweapon.Arco ? "Gerados/arco" : w == Subweapon.Faca ? "Gerados/faca" : "Gerados/tocha";
                p = Fase1Builder.Pick(sprite, x, ground + 1.15f, PickupKind.Subarma, 1, 1f);
            }
            p.subweapon = w;
            p.message = message;
        }

        /// <summary>Areia solta sobre o vão: cede pouco depois de pisada e volta depois.</summary>
        static void Queda(float x, float top)
        {
            var go = new GameObject($"Areia solta {x:0}") { layer = Layers.Ground };
            go.transform.SetParent(level);
            go.transform.position = new Vector3(x, top - 0.12f, 0f);
            go.AddComponent<BoxCollider2D>().size = new Vector2(1.1f, 0.24f);
            go.AddComponent<Rigidbody2D>();
            var sp = Ter(13);
            float h = sp != null ? sp.bounds.size.y : 0.58f;
            var vis = Fase1Builder.Spr("Visual", sp, new Vector2(x, top - h + 0.08f), 2, 1.1f / Mathf.Max(0.1f, sp != null ? sp.bounds.size.x : 1f), go.transform);
            go.AddComponent<PlataformaQueda>().visual = vis.transform;
        }

        /// <summary>Tábua podre do cais: afunda pouco depois de pisada e volta depois.</summary>
        static void TabuaPodre(float x, float top)
        {
            var go = new GameObject($"Tabua podre {x:0}") { layer = Layers.Ground };
            go.transform.SetParent(level);
            go.transform.position = new Vector3(x, top - 0.12f, 0f);
            go.AddComponent<BoxCollider2D>().size = new Vector2(1.25f, 0.24f);
            go.AddComponent<Rigidbody2D>();
            var vis = Fase1Builder.Tiled("Visual", Load($"{Tiles4}/plataforma.png"), new Vector2(x, top - 0.1f),
                                         new Vector2(1.25f, 0.3f), 2, go.transform);
            vis.color = new Color(0.55f, 0.45f, 0.4f);
            go.AddComponent<PlataformaQueda>().visual = vis.transform;
        }

        static void Vento(float x0, float x1, float y0, float height, Vector2 push, float delay)
        {
            var v = Fase1Builder.Zone<VentoQuente>("Vento do mar", (x0 + x1) / 2f, y0, x1 - x0, height);
            v.push = push;
            v.startDelay = delay;
            v.streak = A3("Gerados/vento");
            v.color = new Color(1f, 0.93f, 0.78f, 0.6f);
        }

        /// <summary>Mar entre x0 e x1 (cair na água custa vida e volta à tocha). Água da lagoa num tom de mar.</summary>
        static void Agua(float x0, float x1)
        {
            var top = Load("Assets/Iracema/Art/Fase5/Tiles/agua_superficie.png");
            float h = top != null ? top.bounds.size.y : 0.38f;
            var sr = Fase1Builder.Tiled("Mar", top, new Vector2((x0 + x1) / 2f, WaterTop - h / 2f), new Vector2(x1 - x0, h), 8, level);
            sr.color = new Color(0.75f, 1f, 1f, 0.95f);
            var deep = Load("Assets/Iracema/Art/Fase5/Tiles/agua_fundo.png");
            if (deep != null)
            {
                var fundo = Fase1Builder.Spr("Mar fundo", deep, new Vector2((x0 + x1) / 2f, (WaterTop - h + -8f) / 2f), 8);
                fundo.transform.localScale = new Vector3((x1 - x0) / deep.bounds.size.x, (WaterTop - h + 8f) / deep.bounds.size.y, 1f);
                fundo.GetComponent<SpriteRenderer>().color = new Color(0.7f, 1f, 1f, 0.97f);
            }
            var z = Fase1Builder.Zone<AguaZone>("Mar (cair custa vida)", (x0 + x1) / 2f, WaterTop - 2.6f, x1 - x0, 2f);
            z.damage = 2;
        }

        /// <summary>Cais de mão única com estacas descendo até a água.</summary>
        static void Pier(float x0, float x1, float top)
        {
            Fase1Builder.Platform(x0, x1, top);
            for (float x = x0 + 0.6f; x < x1 - 0.3f; x += 2.4f)
            {
                var post = Fase1Builder.Spr("Estaca", L(193), new Vector2(x, WaterTop - 0.4f), 1, 1f);
                post.transform.localScale = new Vector3(1f, Mathf.Max(0.4f, (top - WaterTop + 0.4f) / 0.63f), 1f);
            }
        }

        /// <summary>Barco que vai e volta sobre o mar (plataforma móvel de mão única).</summary>
        static void Barco(float x, float top, float travel, float period)
        {
            var go = new GameObject($"Barco {x:0}") { layer = Layers.Ground };
            go.transform.SetParent(level);
            go.transform.position = new Vector3(x, top - 0.12f, 0f);
            var box = go.AddComponent<BoxCollider2D>();
            box.size = new Vector2(1.5f, 0.24f);
            box.usedByEffector = true;
            var eff = go.AddComponent<PlatformEffector2D>();
            eff.useOneWay = true;
            eff.surfaceArc = 160f;
            go.AddComponent<Rigidbody2D>();
            Fase1Builder.Spr("Visual", Obj(8), new Vector2(x, top - 0.62f), 9, 1f, go.transform);
            var m = go.AddComponent<PlataformaMovel>();
            m.travel = new Vector2(travel, 0f);
            m.period = period;
        }

        static void Trecho(float x, Sprite cenario, string title, string subtitle)
        {
            var z = Fase1Builder.Zone<TrechoZone>("Trecho " + title, x, -6f, 1f, 20f);
            z.cenario = cenario;
            z.tint = Color.white;
            z.title = title;
            z.subtitle = subtitle;
        }

        static void Story(float x, float ground, string name, DialogueLine[] lines)
        {
            var z = Fase1Builder.Zone<StoryZone>("Historia: " + name, x, ground - 1f, 1.5f, 10f);
            z.lines = lines;
            z.saveScene = SceneNames.Fase4;
        }

        /// <summary>Inimigo pequeno de corpo cinemático (voa e atravessa o cenário), como na Fase 5.</summary>
        static T Mob<T>(string name, float x, float y, Sprite sprite, float scale, Color tint, Vector2 size, int damage,
                        Transform parent = null) where T : EnemyBase
        {
            var e = Fase1Builder.Enemy<T>(name, x, y, "Gerados/seiva", scale, size, damage, size * 0.85f, parent);
            e.body.sprite = sprite;
            e.tint = tint;
            e.hitPush = 0f;
            var rb = e.GetComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.gravityScale = 0f;
            var hitBody = e.GetComponent<BoxCollider2D>();
            hitBody.offset = Vector2.zero;
            hitBody.size = Vector2.Max(size * 1.5f, new Vector2(0.9f, 0.9f));
            foreach (var h in e.GetComponentsInChildren<Hazard>()) h.GetComponent<BoxCollider2D>().offset = Vector2.zero;
            return e;
        }

        /// <summary>Fantasma comum escondido na areia em <paramref name="ground"/>.</summary>
        static global::Iracema.Fantasma FantasmaAt(float x, float ground, Transform parent = null)
        {
            var f0 = A4("Inimigos/fantasma_00");
            var f = Mob<global::Iracema.Fantasma>("Fantasma", x, ground + 0.6f, f0, 1.25f, Color.white,
                                                   new Vector2(0.6f, 0.8f), 1, parent);
            f.frames = new[] { f0, A4("Inimigos/fantasma_01"), A4("Inimigos/fantasma_02") };
            f.artFacesRight = false;
            f.maxHealth = 2;
            f.seivaDrop = 1;
            f.conchasDrop = 15;
            f.poeira = Poeira;
            var alert = Fase1Builder.Spr("Alerta !", Sp2("Gerados/alerta"), new Vector2(x, ground + 1.8f), 450, 1.6f, f.transform)
                .GetComponent<SpriteRenderer>();
            alert.enabled = false;
            f.alert = alert;
            var luz = LuzEm(f.transform, Vector2.zero, Ciano, 2.2f, 0.8f);
            luz.enabled = false;
            f.luz = luz;
            return f;
        }

        /// <summary>Gaivota: voa no vaivém e mergulha quando a Iracema passa embaixo (quadros da garça da lagoa, em cinza claro).</summary>
        static void GaivotaAt(float x, float y)
        {
            var n = Mob<Nadador>("Gaivota", x, y, L(179), 0.8f, Gaivota, new Vector2(0.6f, 0.35f), 1);
            n.artFacesRight = true;
            n.range = 2.5f;
            n.speed = 2.2f;
            n.waveAmplitude = 0.4f;
            n.swoop = true;
            n.swoopRange = 5f;
            n.anim = new[] { L(178), L(179), L(180) };
            n.maxHealth = 1;
            n.seivaDrop = 1;
            n.conchasDrop = 10;
        }

        /// <summary>Caranguejo: a cobra da mata com o desenho do caranguejo (anda de lado e dá o bote).</summary>
        static void Caranguejo(float x, float y, float range)
        {
            var c = Fase1Builder.Enemy<Cobra>("Caranguejo", x, y, "Inimigos/cobra_00", 0.7f,
                                             new Vector2(0.9f, 0.6f), 1, new Vector2(0.6f, 0.45f));
            c.body.sprite = Obj(23);
            c.maxHealth = 2;
            c.patrolRange = range;
            c.seivaDrop = 1;
            c.conchasDrop = 10;
            if (range <= 0f) c.patrolSpeed = 0f;
        }

        /// <summary>Onda de areia que varre de <paramref name="fromX"/> a <paramref name="toX"/> e recomeça.</summary>
        static OndaDeAreia Onda(float fromX, float toX, float ground, float delay, Transform parent = null)
        {
            var go = new GameObject("Onda de areia") { layer = Layers.EnemyAttack };
            go.transform.SetParent(parent != null ? parent : level);
            go.transform.position = new Vector3(fromX, ground, 0f);
            var box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(1.1f, 1.3f);
            box.offset = new Vector2(0f, 0.65f);
            go.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
            go.AddComponent<Hazard>().damage = 1;
            var o = go.AddComponent<OndaDeAreia>();
            o.fromX = fromX;
            o.toX = toX;
            o.groundY = ground;
            o.startDelay = delay;
            o.rest = 0.9f;
            o.poeira = Poeira;
            var sp = Sp2("Gerados/onda_choque");
            var vis = Fase1Builder.Spr("Visual", sp, new Vector2(fromX, ground + 0.7f), 12, 1f, go.transform);
            if (sp != null) vis.transform.localScale = new Vector3(1.8f / sp.bounds.size.x, 1.5f / sp.bounds.size.y, 1f);
            var sr = vis.GetComponent<SpriteRenderer>();
            sr.color = new Color(1f, 0.92f, 0.75f, 0.95f);
            o.visual = sr;
            return o;
        }
    }
}
