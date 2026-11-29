using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Iracema.EditorTools
{
    /// <summary>
    /// Menu "Iracema > Gerar Fase 3 (Sertão)": a travessia do sertão (quadros 26 a 34 do storyboard).
    /// Usa a Iracema, o HUD e as peças da Fase 1 (<see cref="Fase1Builder"/>) com um tileset de terra
    /// seca (Art/Fase3/Tiles), a arte do sertão (Assets/Sprites/Fases/sertao_sprites_unity) e os fundos
    /// pintados do sertão (Art/Fase3/Fundos).
    ///   A. O planalto e a travessia (x -6–46): cactos, rajadas de vento quente, terreno irregular (q26–27).
    ///   B. Os bichos do sertão (x 46–80): cascavéis e carcarás que atacam sem aviso (q28).
    ///   C. Os pilares (x 80–106): colunas de pedra sobre buracos, pedra que desmorona (q29).
    ///   D. A gruta e a rota alta (x 106–152): fruto escondido do sol e corações no alto (q30–31).
    ///   E. O anoitecer e o Espírito do Sertão, com a cascavel (x 152–189, q32–33).
    ///   F. O cheiro de sal: saída para as dunas e o litoral (x 189–214, q34).
    /// Falas e narração: Documento de Narrativas (seções 6 e 9).
    /// </summary>
    public static class Fase3Builder
    {
        const string ScenePath = "Assets/Iracema/Scenes/Fase3_Sertao.unity";
        const string Sertao = "Assets/Sprites/Fases/sertao_sprites_unity";
        const string Art3 = "Assets/Iracema/Art/Fase3";
        const string Tiles3 = Art3 + "/Tiles";
        const string Art2 = "Assets/Iracema/Art/Fase2";
        const string Lagoa = "Assets/Sprites/Fases/lagoa_sprites_unity";
        const float LevelEnd = 214f;

        const string Narrador = "";
        static Transform level, models;
        static Light2D globalLight;
        static EnemyBase cascavelModel;
        static readonly Color Longe = new Color(0.82f, 0.74f, 0.74f);
        static readonly Color Carcara = new Color(0.55f, 0.4f, 0.3f);
        static readonly Color CascavelCor = new Color(1f, 0.82f, 0.6f);

        [MenuItem("Iracema/Gerar Fase 3 (Sertão)", priority = 3)]
        public static void BuildMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (!EditorUtility.DisplayDialog("Iracema", "A cena Fase3_Sertao será recriada do zero. Continuar?", "Gerar", "Cancelar"))
                return;
            Build();
            EditorUtility.DisplayDialog("Iracema", "Fase 3 gerada! Aperte Play na Fase3_Sertao.", "OK");
        }

        /// <summary>Também usado em linha de comando: -executeMethod Iracema.EditorTools.Fase3Builder.Build</summary>
        public static void Build()
        {
            Fase1Builder.ConfigureArt();
            Fase2Builder.ConfigureArt();
            ConfigureArt();
            Fase1Builder.EnsureDashState();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            level = new GameObject("Fase3 Sertao").transform;
            Fase1Builder.Begin(level);
            Fase1Builder.TileRoot = Tiles3; // chão, plataformas e paredes de terra seca

            var player = Fase1Builder.CreatePlayer();
            var combat = Fase1Builder.SetupPlayer(player);
            var cam = Fase1Builder.CreateCamera();
            Fase1Builder.SetupCamera(cam, player.transform);
            cam.GetComponent<CameraFollow>().bounds = new Rect(-6f, -4f, LevelEnd + 6f, 22f);
            cam.backgroundColor = new Color(0.95f, 0.55f, 0.3f);

            var backdrop = new GameObject("Cenario (fundo pintado)").AddComponent<SpriteRenderer>();
            backdrop.transform.SetParent(cam.transform, false);
            backdrop.sprite = Fundo("sertao_01");
            backdrop.sortingOrder = -300;
            backdrop.gameObject.AddComponent<Cenario>();

            var spawn = new GameObject("Inicio").transform;
            spawn.SetParent(level);
            spawn.position = new Vector3(0.5f, 2.6f, 0f);

            var fx = new GameObject("Efeitos").AddComponent<Efeitos>();
            fx.transform.SetParent(level);
            fx.respingo = new[] { Sp2("Gerados/respingo_00"), Sp2("Gerados/respingo_01"), Sp2("Gerados/respingo_02"), Sp2("Gerados/respingo_03") };
            fx.brilho = Sp2("Gerados/brilho");
            fx.ondaChoque = Sp2("Gerados/onda_choque");
            fx.sombra = Sp2("Gerados/sombra");

            // luz do fim de tarde (o anoitecer, antes do Espírito, esfria esta luz)
            globalLight = new GameObject("Luz Global (sol da tarde)").AddComponent<Light2D>();
            globalLight.transform.SetParent(level);
            globalLight.lightType = Light2D.LightType.Global;
            globalLight.intensity = 1f;
            globalLight.color = new Color(1f, 0.93f, 0.85f);

            models = new GameObject("Modelos (desligados)").transform;
            models.SetParent(level);
            cascavelModel = Cascavel(0f, 0f, 1.5f, models);
            cascavelModel.gameObject.SetActive(false);

            Fase1Builder.Kill(-6f, LevelEnd, -4.5f);
            BuildPlanalto();
            BuildBichos();
            BuildPilares();
            BuildGruta();
            BuildEspirito();
            BuildSaida();
            Fase1Builder.TileRoot = "Assets/Iracema/Art/Fase1/Tiles";

            Fase1Builder.BuildSharedUI(level, out _, out _);

            var ctrl = new GameObject("PhaseController").AddComponent<PhaseController>();
            ctrl.transform.SetParent(level);
            ctrl.player = combat;
            ctrl.spawnPoint = spawn;
            ctrl.sceneName = SceneNames.Fase3;
            ctrl.musicName = Music.Fase3;
            ctrl.title = "FASE 3 — O SERTÃO";
            ctrl.subtitle = "O calor do sertão é intenso, mas a esperança corre nas veias de seu povo, como um rio que nunca seca.";
            ctrl.seivaSprite = Fase1Builder.Sp("Gerados/seiva");
            ctrl.conchaSprite = Fase1Builder.Sp("Gerados/concha");

            foreach (var cp in level.GetComponentsInChildren<Checkpoint>(true)) cp.sceneToSave = SceneNames.Fase3;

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
            files.AddRange(Directory.GetFiles(Sertao, "*.png", SearchOption.AllDirectories));
            files.AddRange(Directory.GetFiles(Art3, "*.png", SearchOption.AllDirectories));
            foreach (var path in files)
            {
                string p = path.Replace('\\', '/');
                if (!(AssetImporter.GetAtPath(p) is TextureImporter imp)) continue;
                bool tile = p.StartsWith(Tiles3);
                bool gerado = p.Contains("/Gerados/");
                bool fundo = p.Contains("/Fundos/") || p.Contains("06_fundos");
                bool center = tile || gerado || fundo;
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.spritePixelsPerUnit = gerado ? 32 : fundo ? 400 : 100;
                if (fundo) imp.maxTextureSize = 4096;
                imp.mipmapEnabled = false;
                imp.alphaIsTransparency = true;
                imp.filterMode = fundo ? FilterMode.Bilinear : FilterMode.Point;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.wrapMode = tile ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                var s = new TextureImporterSettings();
                imp.ReadTextureSettings(s);
                s.spriteMeshType = SpriteMeshType.FullRect;
                s.spriteAlignment = (int)(center ? SpriteAlignment.Center : SpriteAlignment.BottomCenter);
                imp.SetTextureSettings(s);
                imp.SaveAndReimport();
            }
        }

        /// <summary>Sprite do sertão pelo número do recorte (sprite_NNN.png, em qualquer subpasta).</summary>
        static Sprite S(int n)
        {
            var files = Directory.GetFiles(Sertao, $"sprite_{n:000}.png", SearchOption.AllDirectories);
            var s = files.Length > 0 ? AssetDatabase.LoadAssetAtPath<Sprite>(files[0].Replace('\\', '/')) : null;
            if (s == null) Debug.LogError($"[Iracema] Sprite do sertão não encontrado: sprite_{n:000}");
            return s;
        }

        static Sprite A3(string rel)
        {
            var s = AssetDatabase.LoadAssetAtPath<Sprite>($"{Art3}/{rel}.png");
            if (s == null) Debug.LogError($"[Iracema] Sprite não encontrado: {Art3}/{rel}.png");
            return s;
        }

        static Sprite Fundo(string name) => A3("Fundos/" + name);
        static Sprite T3(string name) => AssetDatabase.LoadAssetAtPath<Sprite>($"{Tiles3}/{name}.png");

        static Sprite Sp2(string rel)
        {
            var s = AssetDatabase.LoadAssetAtPath<Sprite>($"{Art2}/{rel}.png");
            if (s == null) Debug.LogError($"[Iracema] Sprite não encontrado: {Art2}/{rel}.png");
            return s;
        }

        static Sprite L(int n)
        {
            var files = Directory.GetFiles(Lagoa, $"asset_{n:000}.png", SearchOption.AllDirectories);
            return files.Length > 0 ? AssetDatabase.LoadAssetAtPath<Sprite>(files[0].Replace('\\', '/')) : null;
        }

        // =====================================================================================
        // A. O planalto e a travessia (quadros 26 e 27)

        static void BuildPlanalto()
        {
            // começo no alto do planalto, olhando o sertão (q26)
            Fase1Builder.Ground(-6f, 9f, 2.5f);
            Decor(50, -3.5f, 2.5f, -20, 1.6f, Longe);
            Decor(26, 6.5f, 2.5f, -6, 1f);
            Decor(42, 2.5f, 2.5f, 5, 1f);
            Story(3.5f, 2.5f, "O silencio", new[]
            {
                new DialogueLine(Narrador, "Depois da água, o silêncio. O sertão não tem pressa e não tem sombra."),
            });
            Fase1Builder.Hint(-6f, 8f, "O SERTÃO É SECO E QUENTE. OS CACTOS MACHUCAM: PULE POR CIMA DELES.");
            Subarma(Subweapon.Tocha, 5.2f, 2.5f, "TOCHA! CAI EM ARCO E O FOGO QUEIMA NO CHÃO (2 SEIVA).  TAB OU 1 2 3: TROCAR");

            Fase1Builder.Ground(9f, 13f, 1.2f);
            Fase1Builder.Ground(13f, 24f, 0f);
            Cacto(28, 16.5f, 0f);
            Jarro(77, 19f, 0f, 3);
            Decor(33, 14f, 0f, -6, 1f);
            Decor(58, 22.5f, 0f, -20, 1.5f, Longe);
            CheckpointAt(21f, 0f);
            Story(23f, 0f, "O peso", new[]
            {
                new DialogueLine("Iracema", "Cada passo pesa mais que o anterior. Mas a lagoa não vai vir até mim."),
            });

            // terreno irregular com rajadas de vento quente contra (q27)
            Trecho(24f, Fundo("sertao_02"), "A TRAVESSIA", "Terra rachada e vento quente.");
            Fase1Builder.Ground(24f, 28f, 0.8f);
            Fase1Builder.Ground(28f, 31f, 1.8f);
            Fase1Builder.Ground(33.6f, 38f, 0.6f);
            Fase1Builder.Ground(38f, 46f, 0f);
            Fase1Builder.Hint(29f, 31f, "RAJADA DE VENTO QUENTE! ESPERE A CALMARIA OU CORRA PARA PULAR.", always: true);
            Vento(25f, 45f, -0.5f, 7f, new Vector2(-2.4f, 0f), 0f);
            Decor(41, 26f, 0.8f, 5, 1f);
            Cacto(30, 36.6f, 0.6f);
            Decor(56, 40f, 0f, -20, 1.6f, Longe);
            Cascavel(43f, 0f, 1.5f);
            Pick("Gerados/seiva", 44.5f, 1f, PickupKind.Seiva, 2);
        }

        // =====================================================================================
        // B. Os bichos do sertão (quadro 28)

        static void BuildBichos()
        {
            Trecho(46f, Fundo("sertao_03"), "OS BICHOS DO SERTÃO", "Tudo aqui aprendeu a esperar.");
            Fase1Builder.Ground(46f, 80f, 0f);
            CheckpointAt(48.5f, 0f);
            Subarma(Subweapon.Arco, 52f, 0f, "ARCO E FLECHA!  K OU L: ATIRAR (GASTA 1 SEIVA). BOM CONTRA OS CARCARÁS.");
            Story(50f, 0f, "Os bichos", new[]
            {
                new DialogueLine("Iracema", "Aqui até os bichos aprenderam a esperar. E a atacar sem aviso."),
            });

            // cascavel em cima da pedra e carcará rondando (q28)
            Bloco(55f, 58f, 0f, 1.6f);
            Cascavel(56.5f, 1.6f, 0.6f);
            CarcaraAt(60f, 4.6f);
            Decor(86, 53f, 0f, -6, 0.9f);
            Cacto(26, 63f, 0f);

            Bloco(66f, 69.5f, 0f, 1.3f);
            Fase1Builder.Platform(68.5f, 71.5f, 2.9f);
            Coracao(70f, 3.6f);
            Jarro(73, 67.5f, 1.3f, 3);
            Cascavel(74.5f, 0f, 1.6f);
            CarcaraAt(73f, 5f);
            Decor(31, 77.5f, 0f, -6, 1f);
            Decor(54, 64f, 0f, -20, 1.2f, Longe);
        }

        // =====================================================================================
        // C. Os pilares (quadro 29)

        static void BuildPilares()
        {
            Trecho(80f, Fundo("sertao_04"), "OS PILARES", "Colunas de pedra sobre o vazio.");
            Fase1Builder.Ground(80f, 83f, 0f);
            CheckpointAt(81.5f, 0f);
            Fase1Builder.Hint(80f, 84f, "PILARES! SEGURE O PULO PARA IR MAIS ALTO, OU CORRA (TOQUE DUPLO) PARA IR MAIS LONGE.", always: true);
            Fase1Builder.Ground(85f, 87f, 1.2f);
            Fase1Builder.Ground(89.2f, 91f, 2.2f);
            Fase1Builder.Ground(93.5f, 95f, 1.4f);
            Queda(96.3f, 1.7f);
            Fase1Builder.Ground(97.5f, 99.2f, 2.4f);
            Fase1Builder.Ground(101.5f, 103.5f, 1.6f);
            CarcaraAt(95f, 5.2f);
            Pick("Gerados/seiva", 90.1f, 3f, PickupKind.Seiva, 2);
            Decor(37, 98.3f, 2.4f, -6, 1f);
            Decor(56, 86f, 1.2f, -20, 1.4f, Longe);
        }

        // =====================================================================================
        // D. A gruta e a rota alta (quadros 30 e 31)

        static void BuildGruta()
        {
            Fase1Builder.Ground(106f, 152f, 0f);
            Trecho(106f, Fundo("sertao_05"), "A GRUTA", "A terra ainda guarda sombra para quem procura.");
            CheckpointAt(108f, 0f);

            // mesa de pedra: por baixo, a gruta com o fruto; por cima, a rota dos corações
            Bloco(118f, 134f, 2.4f, 4.6f);
            var sombra = Fase1Builder.Spr("Sombra da gruta", Fase1Builder.Sp("Gerados/branco"), new Vector2(126f, 1.2f), -2);
            var sr = sombra.GetComponent<SpriteRenderer>();
            sr.color = new Color(0.1f, 0.04f, 0.07f, 0.68f);
            sombra.transform.localScale = new Vector3(16f / sr.sprite.bounds.size.x, 2.4f / sr.sprite.bounds.size.y, 1f);
            Fase1Builder.Hint(112f, 117f, "A ROTA DE CIMA TEM CORAÇÕES. E POR BAIXO DA PEDRA... SOMBRA.");
            Fase1Builder.Platform(114.5f, 117f, 2.3f);
            Cascavel(121.5f, 0f, 1f);
            Story(125.5f, 0f, "O fruto", new[]
            {
                new DialogueLine("Iracema", "Um fruto, escondido do sol. A terra ainda guarda presentes para quem procura."),
            });
            Pick("Gerados/caju", 127.5f, 0.6f, PickupKind.Fruto, 3);
            Jarro(71, 131f, 0f, 4);
            Subarma(Subweapon.Faca, 129.3f, 0f, "FACA DE PEDRA! CURTA E FORTE (2 SEIVA).  TAB OU 1 2 3: TROCAR DE ARMA");

            // rota alta: corações e "sementes" de Seiva sobre as pedras (q31)
            Coracao(121f, 5.3f);
            Coracao(126f, 5.3f);
            Coracao(131f, 5.3f);
            Fase1Builder.Platform(136.5f, 138.5f, 4.3f);
            Fase1Builder.Platform(141f, 143f, 4.8f);
            Fase1Builder.Platform(145.5f, 147.5f, 4.1f);
            Coracao(137.5f, 5f);
            Pick("Gerados/seiva", 142f, 5.6f, PickupKind.Seiva, 3);
            Coracao(146.5f, 4.8f);
            Cascavel(141.5f, 0f, 2f);
            Decor(85, 149f, 0f, -6, 1f);
            Decor(50, 139f, 0f, -20, 1.4f, Longe);
        }

        // =====================================================================================
        // E. O anoitecer e o Espírito do Sertão (quadros 32 e 33)

        static void BuildEspirito()
        {
            CheckpointAt(154f, 0f);
            var noite = Fase1Builder.Zone<Anoitecer>("Anoitecer", 156f, -6f, 1f, 20f);
            noite.globalLight = globalLight;
            noite.cenario = Fundo("sertao_06");
            noite.cenarioTint = new Color(0.42f, 0.38f, 0.66f);
            noite.lightColor = new Color(0.6f, 0.58f, 0.9f);
            noite.lightIntensity = 0.75f;
            Story(158.5f, 0f, "O vento ganha rosto", new[]
            {
                new DialogueLine(Narrador, "Quando a noite caiu, o vento quente ganhou rosto."),
            });
            Decor(57, 160f, 0f, -6, 1f);

            var gateA = Fase1Builder.Wall(162f, 163f, 0f, 11f);
            var gateB = Fase1Builder.Wall(188f, 189f, 0f, 11f);
            gateA.name = "Portao Oeste";
            gateB.name = "Portao Leste";
            Fase1Builder.Platform(166.5f, 169.5f, 2f);
            Fase1Builder.Platform(181.5f, 184.5f, 2f);
            Fase1Builder.Platform(174f, 177f, 3.6f);
            Decor(26, 172f, 0f, -8, 1f, new Color(0.7f, 0.7f, 0.85f));
            Decor(64, 165f, 0f, -4, 1f); // tochas da arena
            Decor(64, 186f, 0f, -4, 1f);
            Luz(new Vector3(165f, 1.3f, 0f), new Color(1f, 0.6f, 0.3f), 3.5f, 1.1f);
            Luz(new Vector3(186f, 1.3f, 0f), new Color(1f, 0.6f, 0.3f), 3.5f, 1.1f);

            var espirito = Fase1Builder.Enemy<EspiritoDoSertao>("Espírito do Sertão", 183.5f, 0f, "Gerados/seiva", 1.35f,
                new Vector2(1.3f, 2.6f), 1, new Vector2(0.9f, 2.2f));
            espirito.body.sprite = A3("Inimigos/espirito_do_sertao");
            espirito.artFacesRight = true;
            espirito.maxHealth = 45;
            espirito.hitPush = 0f;
            espirito.seivaDrop = 6;
            espirito.conchasDrop = 200;
            espirito.projectileSprite = A3("Gerados/brasa");
            espirito.poeira = A3("Gerados/poeira");
            espirito.minionTemplate = cascavelModel;
            espirito.minX = 163.5f;
            espirito.maxX = 187.5f;
            espirito.groundY = 0f;
            var rb = espirito.GetComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.gravityScale = 0f;
            espirito.glow = Fase1Builder.Spr("Brilho", Sp2("Gerados/brilho"), new Vector2(183.5f, 1.5f), 9, 6f, espirito.transform)
                .GetComponent<SpriteRenderer>();
            espirito.glow.color = new Color(1f, 0.5f, 0.2f, 0.35f);

            var arena = Fase1Builder.Zone<BossArena>("Arena: Espirito do Sertao", 171f, 0f, 10f, 8f);
            var back = new GameObject("Retorno na arena").transform;
            back.SetParent(arena.transform);
            back.position = new Vector3(165f, 0.1f, 0f);
            arena.respawnPoint = back;
            arena.boss = espirito;
            arena.gates = new[] { gateA, gateB };
            arena.cameraBounds = new Rect(161.5f, -3f, 28f, 14f);
            arena.before = new[]
            {
                new DialogueLine("Espírito do Sertão", "Longe da sua gente, você ergueu uma cabana perto do mar. Por um tempo, houve alegria."),
                new DialogueLine("Espírito do Sertão", "Mas o guerreiro branco olhava o horizonte com saudade da terra dele. E partia para a guerra ao lado de Poti, e você ficava."),
                new DialogueLine("Espírito do Sertão", "Sozinha, como agora. Este calor é o que sobrou da sua espera."),
                new DialogueLine("Iracema", "Você não é bicho. Você é o que eu carrego por dentro."),
                new DialogueLine("Iracema", "E mesmo assim eu sigo. A espera não me venceu lá, não vai me vencer aqui."),
            };
            arena.after = null;
            arena.sceneToSave = SceneNames.Fase3;
            arena.musicAfter = Music.Fase3;
            arena.victoryHint = "AS BRASAS SE APAGAM. SIGA PARA O LESTE.";
        }

        // =====================================================================================
        // F. O cheiro de sal (quadro 34)

        static void BuildSaida()
        {
            Fase1Builder.Ground(152f, LevelEnd, 0f);
            // o dia volta clareando o caminho até as dunas
            var dia = Fase1Builder.Zone<Anoitecer>("Amanhecer", 192f, -6f, 1f, 20f);
            dia.globalLight = globalLight;
            dia.cenario = Fundo("litoral_01");
            dia.cenarioTint = Color.white;
            dia.lightColor = new Color(1f, 0.97f, 0.92f);
            dia.lightIntensity = 1f;
            dia.skyColor = new Color(0.55f, 0.75f, 0.95f);
            dia.duration = 2.5f;
            Story(196f, 0f, "O cheiro de sal", new[]
            {
                new DialogueLine(Narrador, "O vento mudou de cheiro. Sal. O mar estava perto, e com ele, a última parte do caminho."),
            });
            Decor(46, 194f, 0f, -6, 1f);
            Decor(61, 200f, 0f, 5, 1f);
            var exit = Fase1Builder.Zone<LevelExit>("Saida", 206f, 0f, 2f, 6f);
            exit.nextScene = SceneNames.Fase4;
            exit.currentScene = SceneNames.Fase3;
            exit.title = "O SERTÃO FICOU PARA TRÁS";
            exit.subtitle = "À frente, as dunas e o mar.";
            Fase1Builder.Wall(LevelEnd - 2f, LevelEnd, 0f, 12f);
        }

        // =====================================================================================
        // Peças

        static void Decor(int n, float x, float y, int order, float scale, Color? tint = null)
        {
            var go = Fase1Builder.Spr("Decor " + n, S(n), new Vector2(x, y), order, scale);
            if (tint.HasValue) go.GetComponent<SpriteRenderer>().color = tint.Value;
        }

        static void Luz(Vector3 at, Color color, float radius, float intensity)
        {
            var l = new GameObject("Luz").AddComponent<Light2D>();
            l.transform.SetParent(level);
            l.transform.position = at;
            l.lightType = Light2D.LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.pointLightOuterRadius = radius;
            l.pointLightInnerRadius = radius * 0.2f;
        }

        /// <summary>Checkpoint com a tocha do sertão (a da mata destoava da terra seca).</summary>
        static void CheckpointAt(float x, float ground)
        {
            var cp = Fase1Builder.Zone<Checkpoint>("Checkpoint", x, ground, 1.5f, 5f);
            var p = new GameObject("Retorno").transform;
            p.SetParent(cp.transform);
            p.position = new Vector3(x, ground + 0.1f, 0f);
            cp.respawnPoint = p;
            Decor(64, x - 1.2f, ground, -4, 1f);
        }

        /// <summary>Bloco de pedra de <paramref name="bottom"/> até <paramref name="top"/> (mesa com gruta por baixo, pedra baixa).</summary>
        static void Bloco(float x0, float x1, float bottom, float top)
        {
            var go = new GameObject($"Bloco {x0:0}-{x1:0}") { layer = Layers.Ground };
            go.transform.SetParent(level);
            go.transform.position = new Vector3((x0 + x1) / 2f, (top + bottom) / 2f, 0f);
            go.AddComponent<BoxCollider2D>().size = new Vector2(x1 - x0, top - bottom);
            var topo = T3("chao_topo");
            float topH = topo.bounds.size.y;
            Fase1Builder.Tiled("Superficie", topo, new Vector2((x0 + x1) / 2f, top + 0.25f - topH / 2f), new Vector2(x1 - x0, topH), 0, go.transform);
            float fillTop = top + 0.25f - topH + 0.02f;
            if (fillTop > bottom)
                Fase1Builder.Tiled("Terra", T3("chao_terra"), new Vector2((x0 + x1) / 2f, (fillTop + bottom) / 2f),
                                   new Vector2(x1 - x0, fillTop - bottom), -1, go.transform);
            var be = T3("chao_borda_esq");
            var bd = T3("chao_borda_dir");
            float w = be.bounds.size.x;
            Fase1Builder.Spr("Quina esq", be, new Vector2(x0 + w / 2f, top + 0.25f - be.bounds.size.y / 2f), 1, 1f, go.transform);
            Fase1Builder.Spr("Quina dir", bd, new Vector2(x1 - w / 2f, top + 0.25f - bd.bounds.size.y / 2f), 1, 1f, go.transform);
        }

        /// <summary>Cacto: encostar machuca.</summary>
        static void Cacto(int n, float x, float ground)
        {
            var sp = S(n);
            var go = new GameObject("Cacto") { layer = Layers.EnemyAttack };
            go.transform.SetParent(level);
            go.transform.position = new Vector3(x, ground, 0f);
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            float h = sp != null ? sp.bounds.size.y : 1.2f;
            col.size = new Vector2(0.45f, h * 0.8f);
            col.offset = new Vector2(0f, h * 0.4f);
            go.AddComponent<Hazard>().damage = 1;
            Fase1Builder.Spr("Visual", sp, new Vector2(x, ground), 6, 1f, go.transform);
        }

        /// <summary>Jarro/barril que quebra com a lança e solta Seiva.</summary>
        static void Jarro(int n, float x, float y, int seiva)
        {
            var go = new GameObject("Quebravel " + n) { layer = Layers.Enemy };
            go.transform.SetParent(level);
            go.transform.position = new Vector3(x, y, 0f);
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(0.7f, 0.7f);
            col.offset = new Vector2(0f, 0.35f);
            var vis = Fase1Builder.Spr("Visual", S(n), new Vector2(x, y), 4, 0.9f, go.transform);
            var b = go.AddComponent<global::Iracema.Breakable>();
            b.seiva = seiva;
            b.body = vis.GetComponent<SpriteRenderer>();
        }

        static void Pick(string sprite, float x, float y, PickupKind kind, int amount) =>
            Fase1Builder.Pick(sprite, x, y, kind, amount, 1f);

        /// <summary>Baú do sertão com uma subarma em cima (quem começa pela Fase 3 também recebe as armas).</summary>
        static void Subarma(Subweapon w, float x, float ground, string message)
        {
            Decor(99, x, ground, -4, 1f);
            string sprite = w == Subweapon.Arco ? "Gerados/arco" : w == Subweapon.Faca ? "Gerados/faca" : "Gerados/tocha";
            var p = Fase1Builder.Pick(sprite, x, ground + 1.15f, PickupKind.Subarma, 1, 1f);
            p.subweapon = w;
            p.message = message;
        }

        /// <summary>Coração: um coração a mais na barra de vida (soma aos 5 do começo) e cura 1.</summary>
        static void Coracao(float x, float y) => Fase1Builder.Pick("Gerados/coracao", x, y, PickupKind.Coracao, 1, 1f);

        /// <summary>Pedra solta que desmorona pouco depois de pisada e volta depois.</summary>
        static void Queda(float x, float top)
        {
            var go = new GameObject($"Pedra solta {x:0}") { layer = Layers.Ground };
            go.transform.SetParent(level);
            go.transform.position = new Vector3(x, top - 0.12f, 0f);
            go.AddComponent<BoxCollider2D>().size = new Vector2(1.1f, 0.24f);
            go.AddComponent<Rigidbody2D>();
            var vis = Fase1Builder.Spr("Visual", S(15), new Vector2(x, top - 0.45f), 2, 1f, go.transform);
            go.AddComponent<PlataformaQueda>().visual = vis.transform;
        }

        static void Vento(float x0, float x1, float y0, float height, Vector2 push, float delay)
        {
            var v = Fase1Builder.Zone<VentoQuente>("Vento quente", (x0 + x1) / 2f, y0, x1 - x0, height);
            v.push = push;
            v.startDelay = delay;
            v.streak = A3("Gerados/vento");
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
            z.saveScene = SceneNames.Fase3;
        }

        /// <summary>Cascavel: a cobra da mata com as cores da caatinga (bote rápido, um pouco mais resistente).</summary>
        static Cobra Cascavel(float x, float y, float range, Transform parent = null)
        {
            var c = Fase1Builder.Enemy<Cobra>("Cascavel", x, y, "Inimigos/cobra_00", 0.55f,
                                             new Vector2(0.9f, 1f), 1, new Vector2(0.55f, 0.66f), parent);
            c.frames = Fase1Builder.Frames("Inimigos/cobra", 8);
            c.tint = CascavelCor;
            c.maxHealth = 3;
            c.patrolRange = range;
            c.strikeSpeed = 10.5f;
            c.alertTime = 0.35f;
            c.seivaDrop = 1;
            c.conchasDrop = 15;
            if (range <= 0f) c.patrolSpeed = 0f;
            return c;
        }

        /// <summary>Carcará: ronda no alto e mergulha quando a Iracema passa embaixo.
        /// PROVISÓRIO: usa os quadros da garça da lagoa pintados de marrom até ter a arte própria.</summary>
        static void CarcaraAt(float x, float y)
        {
            var n = Fase1Builder.Enemy<Nadador>("Carcara", x, y, "Gerados/seiva", 1f, new Vector2(0.7f, 0.4f), 1, new Vector2(0.6f, 0.34f));
            n.body.sprite = L(179);
            n.tint = Carcara;
            n.artFacesRight = true;
            n.hitPush = 0f;
            var rb = n.GetComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.gravityScale = 0f;
            var hitBody = n.GetComponent<BoxCollider2D>();
            hitBody.offset = Vector2.zero;
            hitBody.size = new Vector2(1.05f, 0.9f);
            foreach (var h in n.GetComponentsInChildren<Hazard>()) h.GetComponent<BoxCollider2D>().offset = Vector2.zero;
            n.range = 2.5f;
            n.speed = 2.2f;
            n.waveAmplitude = 0.4f;
            n.swoop = true;
            n.swoopRange = 5.5f;
            n.anim = new[] { L(178), L(179), L(180) };
            n.maxHealth = 1;
            n.seivaDrop = 1;
            n.conchasDrop = 10;
        }
    }
}
