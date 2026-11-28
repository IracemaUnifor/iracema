using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Iracema.EditorTools
{
    /// <summary>
    /// Menu "Iracema > Gerar Fase 5 (Lagoa)": a chegada à Lagoa de Messejana, à noite.
    /// Usa a Iracema, o HUD e as peças da Fase 1 (<see cref="Fase1Builder"/>) com o tileset noturno
    /// (Art/Fase5/Tiles) e a arte da lagoa (Assets/Sprites/Fases/lagoa_sprites_unity).
    ///   A. A margem (x 0–58): poças com vitórias-régias, cobras, garças em rasante, piranhas.
    ///   B. O trapiche (x 58–120): píeres sobre a água, tábuas podres que afundam, jatos d'água,
    ///      vitória-régia que vai e volta e um vão longo (correr + dash).
    ///   C. A ilha dos vaga-lumes (x 120–150): cobras cuspideiras, garças e a lembrança de Moacir.
    ///   D. O coração da lagoa (x 150–177): Espírito da Lagoa (chefe final) e o fim da jornada.
    /// As falas são PROVISÓRIAS (escritas a partir do romance): troquem pelas do Documento de Narrativas.
    /// </summary>
    public static class Fase5Builder
    {
        const string ScenePath = "Assets/Iracema/Scenes/Fase5_Lagoa.unity";
        const string Lagoa = "Assets/Sprites/Fases/lagoa_sprites_unity";
        const string Tiles5 = "Assets/Iracema/Art/Fase5/Tiles";
        const string Art2 = "Assets/Iracema/Art/Fase2";
        const float WaterTop = -0.6f;
        const float LevelEnd = 191f;

        static Transform level;
        static Jato jatoModel;
        static readonly Color Noite = new Color(0.78f, 0.84f, 1f);

        [MenuItem("Iracema/Gerar Fase 5 (Lagoa)", priority = 5)]
        public static void BuildMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (!EditorUtility.DisplayDialog("Iracema", "A cena Fase5_Lagoa será recriada do zero. Continuar?", "Gerar", "Cancelar"))
                return;
            Build();
            EditorUtility.DisplayDialog("Iracema", "Fase 5 gerada! Aperte Play na Fase5_Lagoa.", "OK");
        }

        /// <summary>Também usado em linha de comando: -executeMethod Iracema.EditorTools.Fase5Builder.Build</summary>
        public static void Build()
        {
            Fase1Builder.ConfigureArt();
            Fase2Builder.ConfigureArt();
            ConfigureArt();
            Fase1Builder.EnsureDashState();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            level = new GameObject("Fase5 Lagoa").transform;
            Fase1Builder.Begin(level);
            Fase1Builder.TileRoot = Tiles5; // chão, plataformas e paredes com o tileset noturno

            var player = Fase1Builder.CreatePlayer();
            var combat = Fase1Builder.SetupPlayer(player);
            var cam = Fase1Builder.CreateCamera();
            Fase1Builder.SetupCamera(cam, player.transform);
            cam.GetComponent<CameraFollow>().bounds = new Rect(-6f, -4f, LevelEnd + 6f, 22f);
            cam.backgroundColor = new Color(0.03f, 0.04f, 0.12f);

            var backdrop = new GameObject("Cenario (fundo pintado)").AddComponent<SpriteRenderer>();
            backdrop.transform.SetParent(cam.transform, false);
            backdrop.sprite = Fundo(4);
            backdrop.sortingOrder = -300;
            backdrop.gameObject.AddComponent<Cenario>();

            var spawn = new GameObject("Inicio").transform;
            spawn.SetParent(level);
            spawn.position = new Vector3(1f, 0.1f, 0f);

            var fx = new GameObject("Efeitos").AddComponent<Efeitos>();
            fx.transform.SetParent(level);
            fx.respingo = new[] { Sp2("Gerados/respingo_00"), Sp2("Gerados/respingo_01"), Sp2("Gerados/respingo_02"), Sp2("Gerados/respingo_03") };
            fx.brilho = Sp2("Gerados/brilho");
            fx.ondaChoque = Sp2("Gerados/onda_choque");
            fx.sombra = Sp2("Gerados/sombra");
            var models = new GameObject("Modelos (desligados)").transform;
            models.SetParent(level);
            jatoModel = Jato(0f, 0f, 0f, models);
            jatoModel.gameObject.SetActive(false);

            Fase1Builder.Kill(-6f, LevelEnd, -4.5f);
            BuildMargem();
            BuildTrapiche();
            BuildIlha();
            BuildCoracao();
            Fase1Builder.TileRoot = "Assets/Iracema/Art/Fase1/Tiles";

            Fase1Builder.BuildSharedUI(level, out _, out _);

            var ctrl = new GameObject("PhaseController").AddComponent<PhaseController>();
            ctrl.transform.SetParent(level);
            ctrl.player = combat;
            ctrl.spawnPoint = spawn;
            ctrl.sceneName = SceneNames.Fase5;
            ctrl.musicName = Music.Fase5;
            ctrl.title = "FASE 5 — A LAGOA";
            ctrl.subtitle = "Nas águas calmas da lagoa, a noite guarda seus mistérios.";
            ctrl.seivaSprite = Fase1Builder.Sp("Gerados/seiva");
            ctrl.conchaSprite = Fase1Builder.Sp("Gerados/concha");

            // noite de lua: luz global azulada e fraca; tochas e lanternas acendem luzes próprias
            var light = new GameObject("Luz Global (luar)").AddComponent<Light2D>();
            light.transform.SetParent(level);
            light.lightType = Light2D.LightType.Global;
            light.intensity = 0.8f;
            light.color = new Color(0.72f, 0.8f, 1f);
            foreach (var cp in level.GetComponentsInChildren<Checkpoint>(true))
            {
                cp.sceneToSave = SceneNames.Fase5;
                Luz(cp.transform.position + new Vector3(-1.2f, 0.9f, 0f), new Color(1f, 0.7f, 0.35f), 3.5f, 1.2f);
            }

            Layers.Setup();
            EditorSceneManager.SaveScene(scene, ScenePath);
            Fase1Builder.AddToBuild(ScenePath);
        }

        // =====================================================================================
        // Importação da arte da lagoa

        static void ConfigureArt()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var files = new List<string>();
            files.AddRange(Directory.GetFiles(Lagoa, "*.png", SearchOption.AllDirectories));
            files.AddRange(Directory.GetFiles(Tiles5, "*.png", SearchOption.AllDirectories));
            foreach (var path in files)
            {
                string p = path.Replace('\\', '/');
                if (p.Contains("00_pranchas")) continue;
                if (!(AssetImporter.GetAtPath(p) is TextureImporter imp)) continue;
                bool tile = p.StartsWith(Tiles5);
                bool center = tile || p.Contains("06_fundos") || p.Contains("01_tiles_agua");
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                // fundos pintados: versão 4× maior com filtro suave (antes ficavam bem pixelados na tela cheia)
                bool fundo = p.Contains("06_fundos");
                imp.spritePixelsPerUnit = fundo ? 400 : 100;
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

        /// <summary>Sprite da lagoa pelo número do recorte (asset_NNN.png, em qualquer subpasta).</summary>
        static Sprite L(int n)
        {
            var files = Directory.GetFiles(Lagoa, $"asset_{n:000}.png", SearchOption.AllDirectories);
            var s = files.Length > 0 ? AssetDatabase.LoadAssetAtPath<Sprite>(files[0].Replace('\\', '/')) : null;
            if (s == null) Debug.LogError($"[Iracema] Sprite da lagoa não encontrado: asset_{n:000}");
            return s;
        }

        static Sprite Fundo(int n) => AssetDatabase.LoadAssetAtPath<Sprite>($"{Lagoa}/06_fundos_parallax/fundo_parallax_{n:00}.png");
        static Sprite T5(string name) => AssetDatabase.LoadAssetAtPath<Sprite>($"{Tiles5}/{name}.png");

        static Sprite Sp2(string rel)
        {
            var s = AssetDatabase.LoadAssetAtPath<Sprite>($"{Art2}/{rel}.png");
            if (s == null) Debug.LogError($"[Iracema] Sprite não encontrado: {Art2}/{rel}.png");
            return s;
        }

        // =====================================================================================
        // A. A margem

        static void BuildMargem()
        {
            Fase1Builder.Ground(-6f, 14f, 0f);
            Decor(82, -3f, 0f, -20, 1.4f);
            Decor(75, 4.5f, 0f, 5, 1f);
            Decor(136, 7f, 0f, -6, 1f);
            Decor(217, 11.5f, 0f, 5, 1f);
            Fase1Builder.Hint(-6f, 7f, "A LAGOA ESTÁ PERTO.  SHIFT (OU RT/B): DASH — NADA TE ATINGE DURANTE ELE. SEGURE PARA CONTINUAR CORRENDO.");
            Fase1Builder.Cobra(10f, 0f, 1.5f);

            Agua(14f, 19f);
            Vitoria(16.5f, WaterTop + 0.15f, 0.35f, 2.2f);
            Fase1Builder.Ground(19f, 30f, 0.6f);
            Breakable(236, 22f, 0.6f, 3, 1.5f, true);
            Decor(137, 24.5f, 0.6f, -6, 1f);
            Garca(26f, 4.2f);
            Fase1Builder.CheckpointAt(28f, 0.6f);

            Fase1Builder.Ground(30f, 36f, 1.8f);
            Fase1Builder.Platform(33f, 36f, 3.8f);
            Concha(34.5f, 4.6f, 30);
            Decor(134, 31.5f, 1.8f, -6, 1.2f);

            Agua(36f, 44f);
            Vitoria(38.5f, WaterTop + 0.15f, 0.35f, 2.6f);
            Vitoria(41.5f, WaterTop + 0.15f, 0.35f, 2.2f);
            Piranha(40f, 4.6f, 0f);
            Fase1Builder.Hint(35f, 38f, "VITÓRIAS-RÉGIAS AGUENTAM O PESO. CUIDADO COM O QUE PULA DA ÁGUA!", always: true);

            Fase1Builder.Ground(44f, 58f, 0f);
            Decor(82, 46f, 0f, -20, 1.4f);
            Fase1Builder.Cobra(50f, 0f, 0f, spitter: true);
            Garca(53.5f, 4.5f);
            Fase1Builder.Pick("Gerados/caju", 56f, 0.9f, PickupKind.Fruto, 2, 1f);
            Decor(75, 57.5f, 0f, 5, 1f);
        }

        // =====================================================================================
        // B. O trapiche

        static void BuildTrapiche()
        {
            Trecho(58f, Fundo(3), Noite, "O TRAPICHE", "Velhas tábuas sobre a água escura.");
            Agua(58f, 120f);
            Pier(58f, 66f, 0.4f);
            Queda(67.6f, 0.4f);
            Queda(69.9f, 0.6f);
            Pier(72f, 78f, 0.8f);
            Garca(75f, 4.6f);
            Jato(79.5f, WaterTop, 0f);
            Vitoria(81f, 0.3f, 2f, 3f);
            Jato(82.6f, WaterTop, 1.2f);
            Pier(84f, 92f, 1f);
            Fase1Builder.CheckpointAt(86f, 1f);
            Breakable(224, 90.5f, 1f, 4, 1.3f, false);

            // vitória-régia que vai e volta por cima das piranhas
            VitoriaLado(93.2f, 0.6f, 3.4f, 4f);
            Piranha(94.5f, 4.4f, 0f);
            Piranha(96.5f, 5f, 0.5f);
            Pier(98f, 104f, 0.6f);
            Garca(101f, 4.4f);
            // vão longo: correndo (toque duplo) e/ou com dash no ar; a tábua do meio afunda
            Fase1Builder.Hint(101f, 104f, "VÃO LONGO! CORRA (TOQUE DUPLO) E DÊ O DASH NO MEIO DO PULO.", always: true);
            Queda(106.4f, 0.2f);
            Pier(109.5f, 120f, 0.4f);
            Concha(114f, 1.4f, 50);
        }

        // =====================================================================================
        // C. A ilha dos vaga-lumes

        static void BuildIlha()
        {
            Trecho(120f, Fundo(2), Noite, "A ILHA DOS VAGA-LUMES", "Luzes pequenas dançam sobre o capim.");
            Ambiente("Vaga-lumes", Sp2("Gerados/vagalume"), 118f, 152f, 4f, new Vector2(-0.3f, -0.2f), new Vector2(0.3f, 0.3f),
                     new Color(0.85f, 1f, 0.5f, 0.9f), new Vector2(0.5f, 6f));
            Fase1Builder.Ground(120f, 132f, 0.4f);
            Decor(121, 121.5f, 0.4f, -20, 1.2f);
            Decor(137, 124f, 0.4f, -6, 1f);
            Fase1Builder.Cobra(125f, 0.4f, 1.5f);
            Story(127f, 0.4f, "A lembrança", null, new[]
            {
                new DialogueLine("Iracema", "Martim partiu com Poti para a guerra. Fiquei à beira do mar, esperando."),
                new DialogueLine("Iracema", "Sozinha, dei à luz Moacir, o filho do meu sofrimento. É por ele que sigo."),
            }, null);
            Garca(130f, 5f);
            Fase1Builder.Ground(132f, 138f, 2f);
            Fase1Builder.Platform(134.5f, 137.5f, 4f);
            Breakable(236, 136f, 4f, 3, 1.5f, true);
            Fase1Builder.Cobra(133.5f, 2f, 0f, spitter: true);

            Agua(138f, 141f);
            Vitoria(139.5f, WaterTop + 0.15f, 0.3f, 2.4f);
            Fase1Builder.Ground(141f, 150f, 0.4f);
            Fase1Builder.CheckpointAt(145f, 0.4f);
            Fase1Builder.Pick("Gerados/caju", 147.5f, 1.3f, PickupKind.Fruto, 3, 1f);
            Decor(82, 149f, 0.4f, -20, 1.2f);
        }

        // =====================================================================================
        // D. O coração da lagoa: Espírito da Lagoa

        static void BuildCoracao()
        {
            Trecho(150f, Fundo(1), Color.white, "O CORAÇÃO DA LAGOA", "A lua se deita sobre as águas de Messejana.");
            Fase1Builder.Ground(150f, 191f, 0.4f);
            Fase1Builder.Wall(190f, 191f, 0.4f, 12f);
            var gateA = Fase1Builder.Wall(151f, 152f, 0.4f, 11f);
            var gateB = Fase1Builder.Wall(176f, 177f, 0.4f, 11f);
            gateA.name = "Portao Oeste";
            gateB.name = "Portao Leste";
            Fase1Builder.Platform(156f, 159f, 2.7f);
            Fase1Builder.Platform(168f, 171f, 2.7f);
            Fase1Builder.Platform(162f, 165f, 4.7f);
            Decor(167, 154f, 0.4f, -6, 0.9f);
            Decor(164, 174f, 0.4f, -6, 0.9f);

            var espirito = Chefe("Espírito da Lagoa", 171f, 5f, 3f, new Color(0.85f, 0.9f, 1f), 60,
                                 new Vector2(2.2f, 1.4f), new Vector2(2f, 1.2f), 2);
            espirito.jatoTemplate = jatoModel;
            espirito.minX = 153f;
            espirito.maxX = 175.5f;
            espirito.flyY = 5f;
            espirito.groundY = 0.4f;
            espirito.glow = Fase1Builder.Spr("Brilho", Sp2("Gerados/brilho"), new Vector2(171f, 5.6f), 9, 7f, espirito.transform)
                .GetComponent<SpriteRenderer>();
            espirito.halfLines = new[]
            {
                new DialogueLine("Espírito da Lagoa", "A saudade pesa mais que a água, Iracema... e mesmo assim tu não afundas."),
            };
            Arena(espirito, 164f, 0.4f, 20f, new Rect(150.5f, -3f, 27f, 14f), gateA, gateB,
                new[]
                {
                    new DialogueLine("Espírito da Lagoa", "Chegaste, filha de Araquém. Estas águas conhecem teu nome desde antes de nasceres."),
                    new DialogueLine("Espírito da Lagoa", "Deixaste a taba, o pai e o irmão. Seguiste o estrangeiro e o perdeste para a guerra."),
                    new DialogueLine("Iracema", "Carrego tudo o que vivi. A mata, o rio, o sertão e o mar me trouxeram até aqui."),
                    new DialogueLine("Espírito da Lagoa", "Então mostra que ainda tens força, virgem dos lábios de mel."),
                },
                new[]
                {
                    new DialogueLine("Espírito da Lagoa", "Descansa. A lagoa guardará tua história e o nome do teu filho."),
                    new DialogueLine("Iracema", "Que estas águas lembrem de mim... e de Moacir."),
                },
                "AS ÁGUAS SE ACALMAM. SIGA ATÉ A MARGEM.");

            Decor(160, 182f, WaterTop, 6, 0.9f);
            Story(181f, 0.4f, "Fim da jornada", null, new[]
            {
                new DialogueLine("Iracema", "Cheguei. As águas estão calmas, como um coração que enfim descansa."),
            }, null);
            var exit = Fase1Builder.Zone<LevelExit>("Saida", 186f, 0.4f, 2f, 6f);
            exit.nextScene = SceneNames.Conclusao;
            exit.currentScene = SceneNames.Fase5;
            exit.title = "FIM DA JORNADA";
            exit.subtitle = "Às margens da Lagoa de Messejana, a lenda de Iracema se completa.";
        }

        // =====================================================================================
        // Peças

        static void Decor(int n, float x, float y, int order, float scale)
        {
            var go = Fase1Builder.Spr("Decor " + n, L(n), new Vector2(x, y), order, scale);
            go.GetComponent<SpriteRenderer>().color = Noite;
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

        /// <summary>Superfície da lagoa entre x0 e x1 (cair na água custa vida e volta à tocha).</summary>
        static void Agua(float x0, float x1)
        {
            var top = T5("agua_superficie");
            float h = top != null ? top.bounds.size.y : 0.38f;
            var sr = Fase1Builder.Tiled("Agua", top, new Vector2((x0 + x1) / 2f, WaterTop - h / 2f), new Vector2(x1 - x0, h), 8, level);
            sr.color = new Color(1f, 1f, 1f, 0.95f);
            // água funda: uma cor sólida esticada (antes eram milhares de ladrilhos de 0,32 m num Tiled)
            var deep = T5("agua_fundo");
            if (deep != null)
            {
                var fundo = Fase1Builder.Spr("Agua funda", deep, new Vector2((x0 + x1) / 2f, (WaterTop - h + -8f) / 2f), 8);
                fundo.transform.localScale = new Vector3((x1 - x0) / deep.bounds.size.x, (WaterTop - h + 8f) / deep.bounds.size.y, 1f);
                fundo.GetComponent<SpriteRenderer>().color = new Color(1f, 1f, 1f, 0.97f);
            }
            var z = Fase1Builder.Zone<AguaZone>("Agua (cair custa vida)", (x0 + x1) / 2f, WaterTop - 2.6f, x1 - x0, 2f);
            z.damage = 2;
        }

        /// <summary>Píer de mão única com estacas descendo até a água.</summary>
        static void Pier(float x0, float x1, float top)
        {
            Fase1Builder.Platform(x0, x1, top);
            for (float x = x0 + 0.6f; x < x1 - 0.3f; x += 2.4f)
            {
                var post = Fase1Builder.Spr("Estaca", L(193), new Vector2(x, WaterTop - 0.4f), 1, 1f);
                post.GetComponent<SpriteRenderer>().color = Noite;
                post.transform.localScale = new Vector3(1f, Mathf.Max(0.4f, (top - WaterTop + 0.4f) / 0.63f), 1f);
            }
        }

        /// <summary>Tábua podre: afunda pouco depois de pisada e volta depois.</summary>
        static void Queda(float x, float top)
        {
            var go = new GameObject($"Tabua podre {x:0}") { layer = Layers.Ground };
            go.transform.SetParent(level);
            go.transform.position = new Vector3(x, top - 0.12f, 0f);
            go.AddComponent<BoxCollider2D>().size = new Vector2(1.25f, 0.24f);
            go.AddComponent<Rigidbody2D>();
            var vis = Fase1Builder.Spr("Visual", L(200), new Vector2(x, top - 0.33f), 2, 0.66f, go.transform);
            vis.GetComponent<SpriteRenderer>().color = new Color(0.75f, 0.72f, 0.8f);
            go.AddComponent<PlataformaQueda>().visual = vis.transform;
        }

        /// <summary>Vitória-régia que boia e sobe/desce <paramref name="rise"/>.</summary>
        static void Vitoria(float x, float top, float rise, float period)
        {
            var go = new GameObject($"Vitoria-regia {x:0}") { layer = Layers.Ground };
            go.transform.SetParent(level);
            go.transform.position = new Vector3(x, top - 0.12f, 0f);
            var box = go.AddComponent<BoxCollider2D>();
            box.size = new Vector2(1.5f, 0.24f);
            box.usedByEffector = true; // mão única: sobe por baixo e pelas bordas sem enganchar nem bater a cabeça
            var eff = go.AddComponent<PlatformEffector2D>();
            eff.useOneWay = true;
            eff.surfaceArc = 160f;
            go.AddComponent<Rigidbody2D>();
            // desenho com pivô embaixo (0,75 m de altura): a superfície da folha fica no topo do colisor
            var vis = Fase1Builder.Spr("Visual", L(165), new Vector2(x, top - 0.6f), 9, 2.6f, go.transform);
            vis.GetComponent<SpriteRenderer>().color = Noite;
            var m = go.AddComponent<PlataformaMovel>();
            m.travel = new Vector2(0f, rise);
            m.period = period;
        }

        static void VitoriaLado(float x, float top, float travel, float period)
        {
            Vitoria(x, top, 0f, period);
            var m = level.GetChild(level.childCount - 1).GetComponent<PlataformaMovel>();
            m.travel = new Vector2(travel, 0f);
        }

        static void Breakable(int n, float x, float y, int seiva, float scale, bool light)
        {
            var go = new GameObject("Quebravel " + n) { layer = Layers.Enemy };
            go.transform.SetParent(level);
            go.transform.position = new Vector3(x, y, 0f);
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(0.6f, 0.7f);
            col.offset = new Vector2(0f, 0.35f);
            var vis = Fase1Builder.Spr("Visual", L(n), new Vector2(x, y), 4, scale, go.transform);
            var b = go.AddComponent<global::Iracema.Breakable>();
            b.seiva = seiva;
            b.body = vis.GetComponent<SpriteRenderer>();
            if (light) Luz(new Vector3(x, y + 0.4f, 0f), new Color(1f, 0.8f, 0.4f), 2.5f, 1f);
        }

        static void Concha(float x, float y, int amount)
        {
            var go = Fase1Builder.Spr("Concha", L(238), new Vector2(x, y - 0.24f), 15, 1.3f);
            go.layer = Layers.Pickup;
            var p = go.AddComponent<Pickup>();
            p.kind = PickupKind.Concha;
            p.amount = amount;
        }

        /// <summary>Garça: voa de um lado para o outro e mergulha quando a Iracema passa embaixo.</summary>
        static void Garca(float x, float y)
        {
            var n = Mob<Nadador>("Garca", x, y, L(179), 1f, Color.white, new Vector2(0.7f, 0.4f), 1);
            n.range = 2.5f;
            n.speed = 2f;
            n.waveAmplitude = 0.4f;
            n.swoop = true;
            n.swoopRange = 5f;
            n.anim = new[] { L(178), L(179), L(180) };
            n.maxHealth = 1;
            n.seivaDrop = 1;
            n.conchasDrop = 10;
        }

        /// <summary>Piranha da lagoa: salta da água alto.</summary>
        static void Piranha(float x, float height, float delay)
        {
            var n = Mob<Nadador>("Piranha", x, WaterTop - 0.5f, L(185), 0.75f, Color.white, new Vector2(0.55f, 0.35f), 1);
            n.jumper = true;
            n.waterY = WaterTop;
            n.jumpHeight = height;
            n.airTime = 1.45f;
            n.restTime = new Vector2(0.9f + delay, 1.9f + delay);
            n.drift = 2f;
            n.maxHealth = 1;
            n.seivaDrop = 1;
            n.conchasDrop = 10;
        }

        static Jato Jato(float x, float y, float delay, Transform parent = null)
        {
            var go = new GameObject("Jato d'agua") { layer = Layers.EnemyAttack };
            go.transform.SetParent(parent != null ? parent : level);
            go.transform.position = new Vector3(x, y, 0f);
            var j = go.AddComponent<Jato>();
            j.startDelay = delay;
            j.height = 5f;
            j.bubble = Sp2("Gerados/bolha");
            var col = Fase1Builder.Tiled("Coluna", Sp2("Gerados/jato_coluna"), new Vector2(x, y), new Vector2(1.1f, 0.1f), 12, go.transform, 2f);
            col.color = new Color(0.8f, 0.9f, 1f, 0.9f);
            j.column = col;
            j.crest = Fase1Builder.Spr("Crista", Sp2("Gerados/jato_topo"), new Vector2(x, y), 13, 2.2f, go.transform).GetComponent<SpriteRenderer>();
            var box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(0.8f, 0.1f);
            j.hurtBox = box;
            go.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
            go.AddComponent<Hazard>().damage = 1;
            return j;
        }

        static void Ambiente(string name, Sprite sprite, float x0, float x1, float rate, Vector2 vMin, Vector2 vMax, Color color, Vector2 heights)
        {
            var a = new GameObject("Ambiente: " + name).AddComponent<Ambiente>();
            a.transform.SetParent(level);
            a.sprite = sprite;
            a.fromX = x0;
            a.toX = x1;
            a.perSecond = rate;
            a.velocityMin = vMin;
            a.velocityMax = vMax;
            a.color = color;
            a.heightRange = heights;
        }

        static void Trecho(float x, Sprite cenario, Color tint, string title, string subtitle)
        {
            var z = Fase1Builder.Zone<TrechoZone>("Trecho " + title, x, -6f, 1f, 20f);
            z.cenario = cenario;
            z.tint = tint;
            z.title = title;
            z.subtitle = subtitle;
        }

        static void Story(float x, float ground, string name, Sprite[] quadros, DialogueLine[] lines, string hint)
        {
            var z = Fase1Builder.Zone<StoryZone>("Historia: " + name, x, ground - 1f, 1.5f, 10f);
            z.quadros = quadros;
            z.lines = lines;
            z.hint = hint;
            z.saveScene = SceneNames.Fase5;
        }

        /// <summary>Inimigo pequeno (sprite centralizado, corpo cinemático) — mesmo molde da Fase 2.</summary>
        static T Mob<T>(string name, float x, float y, Sprite sprite, float scale, Color tint, Vector2 size, int damage)
            where T : EnemyBase
        {
            var e = Fase1Builder.Enemy<T>(name, x, y, "Gerados/seiva", scale, size, damage, size * 0.85f);
            e.body.sprite = sprite;
            e.tint = tint;
            e.artFacesRight = true;
            e.hitPush = 0f;
            var rb = e.GetComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.gravityScale = 0f;
            // Área para ACERTAR o bicho bem maior que o desenho (mín. 0,9 m): os pequenos eram difíceis de atingir.
            // O contato que machuca a Iracema (Hazard) continua do tamanho do corpo.
            var hitBody = e.GetComponent<BoxCollider2D>();
            hitBody.offset = Vector2.zero;
            hitBody.size = Vector2.Max(size * 1.5f, new Vector2(0.9f, 0.9f));
            foreach (var h in e.GetComponentsInChildren<Hazard>()) h.GetComponent<BoxCollider2D>().offset = Vector2.zero;
            return e;
        }

        /// <summary>Espírito da Lagoa: usa o comportamento do Grande Espírito do Rio (voo, rasante, gêiseres).</summary>
        static GrandeEspiritoChefe Chefe(string name, float x, float y, float scale, Color tint, int health, Vector2 body,
                                         Vector2 contact, int damage)
        {
            var e = Fase1Builder.Enemy<GrandeEspiritoChefe>(name, x, y, "Gerados/seiva", scale, body, damage, contact);
            e.body.sprite = L(179); // uma garça branca enorme, feita de luar
            e.tint = tint;
            e.artFacesRight = true;
            e.maxHealth = health;
            e.hitPush = 0f;
            e.seivaDrop = 8;
            e.conchasDrop = 300;
            e.projectileSprite = Sp2("Gerados/orbe_00");
            var rb = e.GetComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.gravityScale = 0f;
            return e;
        }

        static void Arena(EnemyBase boss, float x, float ground, float width, Rect camera, GameObject gateA, GameObject gateB,
                          DialogueLine[] before, DialogueLine[] after, string victoryHint)
        {
            var arena = Fase1Builder.Zone<BossArena>("Arena: " + boss.name, x, ground, width, 8f);
            var back = new GameObject("Retorno na arena").transform;
            back.SetParent(arena.transform);
            back.position = new Vector3(x - width / 2f + 1f, ground + 0.1f, 0f);
            arena.respawnPoint = back;
            arena.boss = boss;
            arena.gates = new[] { gateA, gateB };
            arena.cameraBounds = camera;
            arena.before = before;
            arena.after = after;
            arena.sceneToSave = SceneNames.Fase5;
            arena.musicAfter = Music.Fase5;
            arena.victoryHint = victoryHint;
        }
    }
}
