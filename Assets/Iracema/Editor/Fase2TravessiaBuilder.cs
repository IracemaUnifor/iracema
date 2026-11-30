using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Iracema.EditorTools
{
    /// <summary>
    /// Menu "Iracema > Gerar Fase 2 (Travessia)": a parte de plataforma da Fase 2, depois que a
    /// correnteza parte a canoa (quadro 17_5: "agora só resta atravessar a pé, de pedra em pedra").
    /// Usa a Iracema, o HUD e as peças da Fase 1 (<see cref="Fase1Builder"/>) em quatro partes:
    ///   A. Pedras do rio (x 0–135): pedras que caem, troncos boiando, piranhas; Criatura do Rio (q19).
    ///      O redemoinho (q22) leva ao fundo do rio.
    ///   B. Fundo do rio (x 195–272): nado, peixes e águas-vivas; o Espírito do Rio fala (q22_2 a 23_5).
    ///   C. Caverna (x 295–404): cobras, pedras que caem, Jacaré Gigante (q24); o amuleto (24_1 a 24_3).
    ///   D. Cachoeira (x 404–445): Grande Espírito do Rio (24_4 a 24_6); final (24_7 a 25_2).
    /// </summary>
    public static class Fase2TravessiaBuilder
    {
        const string ScenePath = "Assets/Iracema/Scenes/Fase2_Travessia.unity";
        const string Art = "Assets/Iracema/Art/Fase2";
        const float WaterTop = -1f;

        static Transform level;
        static Transform models;
        static Jato jatoModel;

        [MenuItem("Iracema/Gerar Fase 2 (Travessia)", priority = 3)]
        public static void BuildMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (!EditorUtility.DisplayDialog("Iracema", "A cena Fase2_Travessia será recriada do zero. Continuar?",
                    "Gerar", "Cancelar"))
                return;
            Build();
            EditorUtility.DisplayDialog("Iracema", "Travessia gerada! Aperte Play na Fase2_Travessia.", "OK");
        }

        /// <summary>Também usado em linha de comando: -executeMethod Iracema.EditorTools.Fase2TravessiaBuilder.Build</summary>
        public static void Build()
        {
            Fase2Builder.ConfigureArt();
            Fase1Builder.ConfigureArt(); // tiles novos da mata (bordas, parede, plataforma) usados aqui também
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            level = new GameObject("Fase2 Travessia").transform;
            Fase1Builder.Begin(level);

            var player = Fase1Builder.CreatePlayer();
            var combat = Fase1Builder.SetupPlayer(player);
            var cam = Fase1Builder.CreateCamera();
            Fase1Builder.SetupCamera(cam, player.transform);
            cam.GetComponent<CameraFollow>().bounds = new Rect(-6f, -4f, 452f, 22f);
            cam.backgroundColor = new Color(0.05f, 0.08f, 0.12f);

            var backdrop = new GameObject("Cenario (fundo pintado)").AddComponent<SpriteRenderer>();
            backdrop.transform.SetParent(cam.transform, false);
            backdrop.sprite = Sp("Fundos/trecho_01");
            backdrop.sortingOrder = -300;
            backdrop.gameObject.AddComponent<Cenario>();

            var spawn = new GameObject("Inicio").transform;
            spawn.SetParent(level);
            spawn.position = new Vector3(2f, 0.1f, 0f);

            var fx = new GameObject("Efeitos").AddComponent<Efeitos>();
            fx.transform.SetParent(level);
            fx.respingo = new[] { Sp("Gerados/respingo_00"), Sp("Gerados/respingo_01"), Sp("Gerados/respingo_02"), Sp("Gerados/respingo_03") };
            fx.brilho = Sp("Gerados/brilho");
            fx.ondaChoque = Sp("Gerados/onda_choque");
            fx.sombra = Sp("Gerados/sombra");
            models = new GameObject("Modelos (desligados)").transform;
            models.SetParent(level);
            jatoModel = Jato(0f, 0f, 0f, models);
            jatoModel.gameObject.SetActive(false);

            BuildPedras();
            BuildFundo();
            BuildCaverna();
            BuildCachoeira();

            var hud = Fase1Builder.BuildSharedUI(level, out _, out _);
            var icons = hud.subweaponSprites;
            if (icons != null && icons.Length > (int)Subweapon.Amuleto) icons[(int)Subweapon.Amuleto] = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Iracema/Resources/Iracema/Icones/amuleto.png");
            Fase2Builder.BuildStoryOverlay(hud.transform);

            var ctrl = new GameObject("PhaseController").AddComponent<PhaseController>();
            ctrl.transform.SetParent(level);
            ctrl.player = combat;
            ctrl.spawnPoint = spawn;
            ctrl.sceneName = SceneNames.Fase2b;
            ctrl.title = "DE PEDRA EM PEDRA";
            ctrl.subtitle = "A correnteza partiu a canoa. Agora só resta atravessar a pé.";
            ctrl.seivaSprite = Fase1Builder.Sp("Gerados/seiva");
            ctrl.conchaSprite = Fase1Builder.Sp("Gerados/concha");

            var light = new GameObject("Luz Global").AddComponent<Light2D>();
            light.transform.SetParent(level);
            light.lightType = Light2D.LightType.Global;
            light.intensity = 1f;

            foreach (var cp in level.GetComponentsInChildren<Checkpoint>(true)) cp.sceneToSave = SceneNames.Fase2b;

            Layers.Setup();
            EditorSceneManager.SaveScene(scene, ScenePath);
            Fase1Builder.AddToBuild(ScenePath);
        }

        // =====================================================================================
        // A. Pedras do rio

        static void BuildPedras()
        {
            Trecho(-6f, "Fundos/trecho_01", Color.white, null, null);
            AguaKill(-6f, 135f);
            Agua(-6f, 135f);
            Ambiente("Vaga-lumes", Sp("Gerados/vagalume"), -6f, 135f, 3f, new Vector2(-0.3f, -0.2f), new Vector2(0.3f, 0.3f),
                     new Color(1f, 0.95f, 0.6f, 0.9f), new Vector2(-1f, 4f));

            Fase1Builder.Ground(-6f, 10f, 0f);
            Fase1Builder.Tree("tree_large_01", -2f, 0f);
            Fase1Builder.Hint(-6f, 10f, "DE PEDRA EM PEDRA! A ÁGUA LEVA: CAIR NELA CUSTA VIDA.");

            Rocha(12f, 14.5f, 0.4f);
            Piranha(15.8f);
            Rocha(17f, 19f, 0.8f);
            Queda(21.5f, 23f, 1.2f);
            Fase1Builder.Hint(20f, 24f, "PEDRA SOLTA! ELA AFUNDA LOGO DEPOIS DE PISADA.", always: true);
            Piranha(24.4f);
            Rocha(25.5f, 28f, 0.6f);
            Tronco(29.5f, 0.3f, 4.5f);
            Fase1Builder.Hint(28f, 31f, "TRONCO BOIANDO: SUBA NELE... E CUIDADO COM OS JATOS D'ÁGUA!");
            Jato(32f, WaterTop, 0f);
            Jato(35.5f, WaterTop, 1.6f);
            Rocha(37f, 41f, 1f);
            Fase1Builder.CheckpointAt(38.5f, 1f);
            Fase1Builder.Breakable("Itens/crystal", 40.2f, 1f, 3, 1.2f);

            Trecho(42f, "Fundos/trecho_02", Color.white, "AS CORREDEIRAS", "A água é forte e traiçoeira.");
            Rocha(43f, 45f, 1.8f);
            Cardume(46.3f, 2);
            Chuva(43f, 60f, 1.7f, Sp("Gerados/pedra_cima_02"), 1.3f);
            Fase1Builder.Hint(42f, 46f, "O BARRANCO DESMORONA! FIQUE DE OLHO NAS SOMBRAS.", always: true);
            Queda(47.5f, 49f, 2.6f);
            Rocha(51.5f, 54f, 1.6f);
            Fase1Builder.Pick("Gerados/concha", 52.7f, 3.2f, PickupKind.Concha, 30, 2f);
            Cardume(55.2f, 3);
            Rocha(56.5f, 60f, 0.6f);
            Tronco(61.5f, 0.5f, 4f);
            Cardume(64f, 2);
            Jato(67.5f, WaterTop, 0.8f);
            // vitórias-régias que sobem e descem com a correnteza
            Vitoria(70.5f, -0.2f, 2.4f, 3.2f);
            Cardume(72.2f, 2);
            Vitoria(74f, 1.8f, -1.8f, 2.6f);
            Rocha(76f, 80f, 0.8f);
            Fase1Builder.CheckpointAt(77f, 0.8f);
            Fase1Builder.Pick("Gerados/caju", 79f, 1.6f, PickupKind.Fruto, 2, 2f);

            Trecho(80f, "Fundos/trecho_05", Color.white, null, null);
            Rocha(82f, 84f, 1.6f);
            Cardume(85f, 2);
            Queda(86f, 87.5f, 2.4f);
            Jato(88.4f, WaterTop, 0.5f);
            Cardume(88.4f, 2);
            Rocha(89.5f, 91.5f, 1.4f);
            Tronco(93f, 0.4f, 4.5f);
            Jato(95.5f, WaterTop, 0f);
            Jato(98f, WaterTop, 1.2f);
            Rocha(100f, 111f, 0.6f); // pedra contínua até a poça: sem vão debaixo do portão
            Fase1Builder.CheckpointAt(101.5f, 0.6f);
            Fase1Builder.Breakable("Itens/crystal", 104f, 0.6f, 4, 1.2f);

            // ---- arena da Criatura do Rio: uma poça entre duas pedras
            var gateA = Fase1Builder.Wall(104.5f, 105.5f, 0.6f, 9f);
            var gateB = Fase1Builder.Wall(126.5f, 127.5f, 0.6f, 9f);
            gateA.name = "Portao Oeste";
            gateB.name = "Portao Leste";
            Rocha(121f, 133f, 0.6f);
            Fase1Builder.Platform(114.5f, 117.5f, 2.2f);
            // plataformas rentes à água: daqui a lança e a flecha alcançam a criatura quando ela surge
            Fase1Builder.Platform(111f, 113.2f, -0.3f);
            Fase1Builder.Platform(118.8f, 121f, -0.3f);

            var criatura = Chefe<CriaturaDoRioChefe>("Criatura do Rio", 116f, WaterTop - 1.5f, 1.6f,
                new Color(0.72f, 0.92f, 1f), 22, new Vector2(2.8f, 1.6f), new Vector2(2.4f, 1.3f), 1, kinematic: true);
            criatura.waterY = WaterTop;
            criatura.lowPlatforms = new[] { 112.1f, 119.9f };
            criatura.jatoTemplate = jatoModel;
            var minion = Piranha(116f, 5.5f);
            minion.restTime = new Vector2(0.6f, 1.4f);
            minion.gameObject.SetActive(false);
            minion.transform.SetParent(models);
            criatura.minionTemplate = minion;
            criatura.leftX = 114.3f;
            criatura.rightX = 117.7f;
            // a zona começa 3 m depois do portão: ele fecha atrás da Iracema, não em cima dela
            Arena(criatura, 117f, 0.6f, 17f, new Rect(104f, -3f, 24f, 13f), gateA, gateB,
                new[]
                {
                    new DialogueLine("Iracema", "Essa criatura é diferente de tudo que já vi... É como se o próprio rio tivesse forma de bicho."),
                    new DialogueLine("Criatura do Rio", "Você trouxe o estrangeiro para a cabana do seu pai. Araquém o recebeu como hóspede, e o hóspede é sagrado."),
                    new DialogueLine("Criatura do Rio", "Mas Irapuã, o chefe dos guerreiros tabajaras, também queria você. E o ciúme dele afiou as lanças da sua aldeia."),
                    new DialogueLine("Iracema", "Eu nunca pertenci a Irapuã. Nem a ninguém que quisesse me ter à força."),
                },
                new[]
                {
                    new DialogueLine("Criatura do Rio", "Ainda assim, por sua causa, o sangue começou a ferver nas tabas."),
                    new DialogueLine("Iracema", "É uma luta dura... mas o rio me ensinou que a força da água também é vida."),
                },
                "A CRIATURA MERGULHA E DESAPARECE NA CORRENTEZA. SIGA EM FRENTE.");

            // ---- o redemoinho (q22) leva ao fundo do rio
            var whirl = Fase1Builder.Spr("Redemoinho", Sp("Gerados/redemoinho_00"), new Vector2(134f, WaterTop + 0.2f), 9, 6f);
            whirl.transform.localScale = new Vector3(6f, 3f, 1f);
            Story(132f, 0.6f, "Ao fundo do rio", Q("q22_o_redemoinho", "q22_1_aguas_profundas"),
                new Vector2(198f, 0.1f), Sp("Fundos/trecho_03"), new Color(0.3f, 0.5f, 0.85f), Subweapon.Nenhuma, 0,
                "EMBAIXO D'ÁGUA: ESPAÇO / Z DÁ BRAÇADAS (TAMBÉM NO MEIO DA ÁGUA)  ·  ↓ MERGULHA.");
        }

        // =====================================================================================
        // B. Fundo do rio

        static void BuildFundo()
        {
            var swim = Fase1Builder.Zone<SwimZone>("Fundo do rio (nado)", 233.5f, -6f, 79f, 20f);
            swim.name = "Fundo do rio (nado)";
            Fase1Builder.Wall(194f, 195f, -6f, 16f);
            Fase1Builder.Wall(272f, 273f, -6f, 16f);
            Fase1Builder.Wall(195f, 272f, 9f, 2f).name = "Superficie (teto)";

            Veu("Agua (fundo do rio)", 194f, 273f, new Color(0.08f, 0.32f, 0.62f, 0.38f));
            Rocha(195f, 214f, 0f);
            Rocha(214f, 221f, 1.6f);
            Rocha(221f, 240f, 0f);
            Rocha(231f, 233f, 3.8f);
            Fase1Builder.Thorns(231f, 233f, 3.8f);        // ouriços no alto da pedra: passar por cima, rente ao teto
            Fase1Builder.Wall(224f, 240f, 7f, 2f).name = "Teto baixo (tunel)";
            Rocha(240f, 256f, 0.6f);
            Rocha(256f, 272f, 0f);
            Fase1Builder.CheckpointAt(197.5f, 0f);
            Fase1Builder.CheckpointAt(241.5f, 0.6f);

            Ambiente("Bolhas", Sp("Gerados/bolha"), 195f, 272f, 7f, new Vector2(-0.1f, 0.8f), new Vector2(0.1f, 1.6f),
                     new Color(1f, 1f, 1f, 0.8f), new Vector2(-4f, 2f));
            Peixe(205f, 3f, 4f);
            AguaViva(209f, 5.5f);
            Corrente(211f, 221f, 1.6f, 7f, new Vector2(-3.2f, 0f));
            Poraque(217f, 4.2f, 2f);
            Peixe(226f, 2.2f, 3f);
            AguaViva(236f, 5.2f);
            Poraque(245f, 2.5f, 3f);
            Corrente(244f, 255f, 0.6f, 8f, new Vector2(0f, -2.2f));
            Peixe(248f, 5f, 4f);
            AguaViva(252f, 3f);
            Poraque(259f, 3.5f, 2.5f);
            Peixe(264f, 5f, 3f);
            Fase1Builder.Breakable("Itens/crystal", 218f, 1.6f, 4, 1.2f);
            Fase1Builder.Pick("Gerados/concha", 232f, 6.2f, PickupKind.Concha, 100, 2.2f);
            Fase1Builder.Breakable("Itens/crystal", 250f, 0.6f, 4, 1.2f);
            Fase1Builder.Pick("Gerados/caju", 258f, 2.5f, PickupKind.Fruto, 3, 2f);

            Story(267f, 0f, "Ela emerge", Q("q22_2_ela_emerge_cansada", "q23_1_o_ser_das_aguas", "q23_2_o_espirito_fala_1",
                    "q23_3_o_espirito_fala_2", "q23_4_o_espirito_fala_3", "q23_5_tocha"),
                new Vector2(298f, 0.1f), Sp("Fundos/trecho_06"), new Color(0.42f, 0.42f, 0.58f), Subweapon.Tocha, 3,
                "TOCHA! CAI EM ARCO E QUEIMA NO CHÃO (2 SEIVA).  A CAVERNA DO TEMPLO ESTÁ À FRENTE.");
        }

        // =====================================================================================
        // C. Caverna do templo

        static void BuildCaverna()
        {
            Fase1Builder.Kill(295f, 404f, -3f);
            Veu("Penumbra (caverna)", 294f, 404f, new Color(0.02f, 0.02f, 0.08f, 0.3f));
            Fase1Builder.Wall(294f, 295f, 0f, 12f);
            Rocha(295f, 330f, 0f);
            Fase1Builder.CheckpointAt(299f, 0f);
            Ambiente("Poeira", Sp("Gerados/vagalume"), 295f, 404f, 4f, new Vector2(-0.1f, -0.6f), new Vector2(0.1f, -0.2f),
                     new Color(0.85f, 0.8f, 0.7f, 0.5f), new Vector2(1f, 5f));
            Chuva(300f, 358f, 2.4f, Sp("Gerados/estalactite"), 1.8f);
            Fase1Builder.Hint(299f, 303f, "ESTALACTITES! A SOMBRA MOSTRA ONDE ELAS CAEM.", always: true);
            Morcego(306f, 4f);
            Fase1Builder.Cobra(312f, 0f, 2f);
            Morcego(318f, 4.5f);
            Fase1Builder.Cobra(322f, 0f, 0f, spitter: true);
            Fase1Builder.Breakable("Itens/crystal", 317f, 0f, 3, 1.2f);
            Rocha(330f, 336f, 1.4f);
            Fase1Builder.Platform(332f, 335f, 3.6f);
            Fase1Builder.Pick("Gerados/concha", 333.5f, 4.4f, PickupKind.Concha, 50, 2f);
            Rocha(336f, 360f, 0f);
            Fase1Builder.Cobra(345f, 0f, 2f);
            Morcego(340f, 4.2f);
            Morcego(349f, 5f);
            Fase1Builder.Cobra(354f, 0f, 1.5f, spitter: true);
            Morcego(365f, 4f);

            // vão com pedras que caem
            Fase1Builder.Hint(357f, 361f, "AS PEDRAS DO TEMPLO TAMBÉM CEDEM. NÃO PARE!", always: true);
            Queda(361.5f, 363f, 0.6f);
            Queda(364.5f, 366f, 1f);
            Queda(367.5f, 369f, 0.6f);
            Rocha(370.5f, 404f, 0f);
            Fase1Builder.CheckpointAt(372f, 0f);
            Fase1Builder.Pick("Gerados/caju", 373.5f, 1f, PickupKind.Fruto, 3, 2f);

            // ---- arena do Jacaré Gigante
            var gateA = Fase1Builder.Wall(374.5f, 375.5f, 0f, 9f);
            var gateB = Fase1Builder.Wall(394f, 395f, 0f, 9f);
            gateA.name = "Portao Oeste";
            gateB.name = "Portao Leste";
            Fase1Builder.Platform(378f, 381f, 2f);
            Fase1Builder.Platform(388f, 391f, 2f);
            var jacare = Chefe<JacareChefe>("Jacaré Gigante", 390f, 0f, 2f,
                new Color(0.7f, 0.85f, 0.55f), 40, new Vector2(3.6f, 1.4f), new Vector2(3.2f, 1.1f), 2, kinematic: false);
            jacare.minX = 375.5f;
            jacare.maxX = 394f;
            jacare.groundY = 0f;
            var tetoDoJacare = Chuva(375.5f, 394f, 999f, Sp("Gerados/estalactite"), 1.8f);
            tetoDoJacare.active = false; // só cai quando o jacaré bate na parede
            jacare.pedras = tetoDoJacare;
            Arena(jacare, 386f, 0f, 15f, new Rect(374f, -3f, 21f, 13f), gateA, gateB,
                new[]
                {
                    new DialogueLine("Iracema", "O jacaré gigante surgiu do nada! Preciso acertar o momento certo."),
                    new DialogueLine("Jacaré Gigante", "Guardiã da jurema... o segredo que era só de Tupã, você deu ao estrangeiro numa noite de sonho."),
                    new DialogueLine("Jacaré Gigante", "Depois fugiu com ele e com Poti, o pitiguara, pela mata escura, deixando para trás o pai, o irmão e a sua taba."),
                    new DialogueLine("Iracema", "Eu sei o que fiz. Não preciso que um bicho do rio me lembre."),
                },
                new[]
                {
                    new DialogueLine("Jacaré Gigante", "Precisa, sim. Quem esquece o que deixou para trás se afoga no meio do caminho."),
                },
                "O JACARÉ AFUNDA. ATRÁS DELE, OS SÍMBOLOS DO TEMPLO COMEÇAM A BRILHAR.");

            // ---- o amuleto (24_1 a 24_3)
            Fase1Builder.Decor("Itens/treasure_chest", 400f, 0f, -4, 1.4f);
            Story(399f, 0f, "Amuleto sagrado", Q("q24_1_entrada_do_templo_escondido", "q24_2_amuleto_sagrado", "q24_3_o_amuleto_aquece"),
                null, null, Color.white, Subweapon.Amuleto, 4,
                "AMULETO SAGRADO! COM ELE EQUIPADO, K TE DEIXA INTANGÍVEL POR UM INSTANTE (5 SEIVA).");
        }

        // =====================================================================================
        // D. Cachoeira: o Grande Espírito do Rio

        static void BuildCachoeira()
        {
            Rocha(404f, 446f, 0f);
            Fase1Builder.Wall(446f, 447f, 0f, 12f);
            Trecho(403.5f, "Fundos/trecho_07", new Color(0.75f, 0.85f, 1f), "O GUARDIÃO DO RIO", "Diante da cachoeira, as águas esperam.");
            Story(406f, 0f, "O guardião se revela", Q("q24_4_criaturas_brilhantes", "q24_5_guardiao_se_revela", "q24_6_grande_espirito_do_rio"),
                null, null, Color.white, Subweapon.Nenhuma, 0, null);
            Fase1Builder.CheckpointAt(407f, 0f);

            var gateA = Fase1Builder.Wall(408.5f, 409.5f, 0f, 11f);
            var gateB = Fase1Builder.Wall(433f, 434f, 0f, 11f);
            gateA.name = "Portao Oeste";
            gateB.name = "Portao Leste";
            Fase1Builder.Platform(413f, 416f, 2.2f);
            Fase1Builder.Platform(426f, 429f, 2.2f);
            Fase1Builder.Platform(419.5f, 422.5f, 4.2f);

            var espirito = Chefe<GrandeEspiritoChefe>("Grande Espírito do Rio", 428f, 4.5f, 2.6f,
                new Color(0.55f, 0.95f, 1f), 55, new Vector2(4.4f, 2.4f), new Vector2(3.8f, 2f), 2, kinematic: true);
            espirito.jatoTemplate = jatoModel;
            espirito.minX = 410f;
            espirito.maxX = 432.5f;
            espirito.flyY = 4.8f;
            espirito.groundY = 0f;
            espirito.glow = Fase1Builder.Spr("Brilho", Sp("Gerados/brilho"), new Vector2(428f, 5.7f), 9, 7f, espirito.transform)
                .GetComponent<SpriteRenderer>();
            espirito.halfLines = new[]
            {
                new DialogueLine("Grande Espírito", "Então carregue os dois: o amor e o luto. Só assim as águas deixam passar."),
            };
            Arena(espirito, 422.5f, 0f, 19f, new Rect(408f, -3f, 26f, 14f), gateA, gateB,
                new[]
                {
                    new DialogueLine("Grande Espírito", "Os tabajaras vieram atrás de vocês, com Irapuã à frente. E os pitiguaras de Poti estavam à espera."),
                    new DialogueLine("Grande Espírito", "Você viu seu povo cair na guerra, Iracema. E estava do outro lado."),
                    new DialogueLine("Iracema", "Eu chorei por cada um deles. Mas não posso desfazer o que o coração escolheu."),
                },
                new[]
                {
                    new DialogueLine("Iracema", "Minha lança, minha força e tudo o que vivi aqui me dão coragem para continuar."),
                },
                null);

            Story(437f, 0f, "Fim do rio", Q("q24_7_o_espirito_se_desfaz", "q25_passagem_pelo_rio", "q25_1_o_rio_seca", "q25_2_chegada_ao_sertao"),
                null, null, Color.white, Subweapon.Nenhuma, 0, null);
            var exit = Fase1Builder.Zone<LevelExit>("Saida", 441f, 0f, 2f, 6f);
            exit.nextScene = SceneNames.Fase3;
            exit.currentScene = SceneNames.Fase2b;
            exit.title = "FIM DA FASE 2";
            exit.subtitle = "O rio ficou para trás. À frente, o sertão e suas provações.";
        }

        // =====================================================================================
        // Peças

        static Sprite Sp(string rel)
        {
            var s = AssetDatabase.LoadAssetAtPath<Sprite>($"{Art}/{rel}.png");
            if (s == null) Debug.LogError($"[Iracema] Sprite não encontrado: {Art}/{rel}.png");
            return s;
        }

        static Sprite[] Q(params string[] names)
        {
            var list = new Sprite[names.Length];
            for (int i = 0; i < names.Length; i++) list[i] = Sp("Quadros/" + names[i]);
            return list;
        }

        /// <summary>Pedra do rio de x0 a x1 com o topo em <paramref name="top"/> (sólida, desce até o fundo).</summary>
        static void Rocha(float x0, float x1, float top)
        {
            var go = new GameObject($"Pedra {x0:0}-{x1:0}") { layer = Layers.Ground };
            go.transform.SetParent(level);
            float w = x1 - x0, bottom = -8f;
            go.transform.position = new Vector3((x0 + x1) / 2f, (top + bottom) / 2f, 0f);
            go.AddComponent<BoxCollider2D>().size = new Vector2(w, top - bottom);
            Fase1Builder.Tiled("Topo", Sp("Gerados/rocha_topo"), new Vector2((x0 + x1) / 2f, top - 0.375f), new Vector2(w, 0.75f), 1, go.transform, 2f);
            Fase1Builder.Tiled("Corpo", Sp("Gerados/rocha_corpo"), new Vector2((x0 + x1) / 2f, (top - 0.7f + bottom) / 2f),
                new Vector2(w, top - 0.7f - bottom), 0, go.transform, 2f);
        }

        static void Queda(float x0, float x1, float top)
        {
            var go = new GameObject($"Pedra solta {x0:0}") { layer = Layers.Ground };
            go.transform.SetParent(level);
            go.transform.position = new Vector3((x0 + x1) / 2f, top - 0.3f, 0f);
            go.AddComponent<BoxCollider2D>().size = new Vector2(x1 - x0, 0.6f);
            go.AddComponent<Rigidbody2D>();
            var vis = Fase1Builder.Tiled("Visual", Sp("Gerados/rocha_topo"), go.transform.position, new Vector2(x1 - x0, 0.75f), 2, go.transform, 2f);
            vis.color = new Color(0.85f, 0.72f, 0.6f);
            go.AddComponent<PlataformaQueda>().visual = vis.transform;
        }

        static void Tronco(float x, float top, float travel)
        {
            var go = new GameObject($"Tronco {x:0}") { layer = Layers.Ground };
            go.transform.SetParent(level);
            // o desenho (3 x 0,62) e o colisor têm o mesmo topo: os pés ficam em cima da casca
            go.transform.position = new Vector3(x, top - 0.3f, 0f);
            go.AddComponent<BoxCollider2D>().size = new Vector2(2.9f, 0.6f);
            go.AddComponent<Rigidbody2D>();
            Fase1Builder.Spr("Visual", Sp("Gerados/tronco_lado"), new Vector2(x, top - 0.31f), 3, 1f, go.transform);
            go.AddComponent<PlataformaMovel>().travel = new Vector2(travel, 0f);
        }

        static void Agua(float x0, float x1)
        {
            var sr = Fase1Builder.Tiled("Agua do rio", Sp("Gerados/agua_lado"), new Vector2((x0 + x1) / 2f, WaterTop - 2.25f),
                new Vector2(x1 - x0, 4.5f), 8, level, 3.6f);
            sr.color = new Color(1f, 1f, 1f, 0.9f);
        }

        /// <summary>Camada de cor por cima de tudo (menos o HUD): a água do fundo do rio, a penumbra da caverna.</summary>
        static void Veu(string name, float x0, float x1, Color color)
        {
            var sr = Fase1Builder.Spr(name, Fase1Builder.Sp("Gerados/branco"), new Vector2((x0 + x1) / 2f, 2f), 60)
                .GetComponent<SpriteRenderer>();
            sr.drawMode = SpriteDrawMode.Sliced;
            sr.size = new Vector2(x1 - x0, 24f);
            sr.color = color;
        }

        static void Trecho(float x, string sprite, Color tint, string title, string subtitle)
        {
            var z = Fase1Builder.Zone<TrechoZone>("Trecho " + Path.GetFileName(sprite), x, -6f, 1f, 20f);
            z.cenario = Sp(sprite);
            z.tint = tint;
            z.title = title;
            z.subtitle = subtitle;
        }

        static void Story(float x, float ground, string name, Sprite[] quadros, Vector2? teleport, Sprite cenario, Color tint,
                          Subweapon give, int heal, string hint)
        {
            var z = Fase1Builder.Zone<StoryZone>("Quadros: " + name, x, ground - 1f, 1.5f, 10f);
            z.quadros = quadros;
            z.cenario = cenario;
            z.cenarioTint = tint;
            z.give = give;
            z.heal = heal;
            z.hint = hint;
            if (teleport.HasValue)
            {
                var t = new GameObject("Destino").transform;
                t.SetParent(z.transform);
                t.position = teleport.Value;
                z.teleportTo = t;
            }
        }

        /// <summary>Piranha que salta da água bem alto (passa por cima das pedras).</summary>
        static Nadador Piranha(float x, float height = 5.4f, float delay = 0f)
        {
            var n = Mob<Nadador>("Piranha", x, WaterTop - 0.5f, Sp("Elementos/peixe"), 1.25f, new Color(1f, 0.6f, 0.55f),
                                 new Vector2(0.8f, 0.6f), 1);
            n.jumper = true;
            n.waterY = WaterTop;
            n.jumpHeight = height;
            n.airTime = 1.45f;
            n.restTime = new Vector2(0.9f + delay, 1.9f + delay);
            n.drift = 2.2f;
            n.maxHealth = 1;
            n.seivaDrop = 1;
            n.conchasDrop = 10;
            return n;
        }

        /// <summary>Cardume: piranhas lado a lado, cada uma num ritmo e numa altura.</summary>
        static void Cardume(float x, int count)
        {
            for (int i = 0; i < count; i++)
                Piranha(x + (i - (count - 1) / 2f) * 1.1f, 4.6f + i * 0.7f, i * 0.45f);
        }

        /// <summary>Jato d'água que sobe da superfície em <paramref name="x"/>; <paramref name="delay"/> desencontra os vizinhos.</summary>
        static Jato Jato(float x, float y, float delay, Transform parent = null)
        {
            var go = new GameObject("Jato d'agua") { layer = Layers.EnemyAttack };
            go.transform.SetParent(parent != null ? parent : level);
            go.transform.position = new Vector3(x, y, 0f);
            var j = go.AddComponent<Jato>();
            j.startDelay = delay;
            j.height = 5.2f;
            j.bubble = Sp("Gerados/bolha");
            var col = Fase1Builder.Tiled("Coluna", Sp("Gerados/jato_coluna"), new Vector2(x, y), new Vector2(1.1f, 0.1f), 12, go.transform, 2f);
            col.color = new Color(1f, 1f, 1f, 0.92f);
            j.column = col;
            j.crest = Fase1Builder.Spr("Crista", Sp("Gerados/jato_topo"), new Vector2(x, y), 13, 2.2f, go.transform).GetComponent<SpriteRenderer>();
            var box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(0.8f, 0.1f);
            j.hurtBox = box;
            go.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
            go.AddComponent<Hazard>().damage = 1;
            return j;
        }

        static ChuvaDePedras Chuva(float x0, float x1, float interval, Sprite rock, float scale)
        {
            var c = new GameObject($"Pedras caindo {x0:0}-{x1:0}").AddComponent<ChuvaDePedras>();
            c.transform.SetParent(level);
            c.fromX = x0;
            c.toX = x1;
            c.interval = interval;
            c.rock = rock;
            c.rockScale = scale;
            return c;
        }

        /// <summary>Vitória-régia que sobe e desce <paramref name="rise"/> unidades a partir de <paramref name="top"/>.</summary>
        static void Vitoria(float x, float top, float rise, float period)
        {
            var go = new GameObject($"Vitoria-regia {x:0}") { layer = Layers.Ground };
            go.transform.SetParent(level);
            go.transform.position = new Vector3(x, top - 0.15f, 0f);
            var box = go.AddComponent<BoxCollider2D>();
            box.size = new Vector2(2.6f, 0.3f);
            box.usedByEffector = true; // mão única: sobe por baixo e pelas bordas sem enganchar nem bater a cabeça
            var eff = go.AddComponent<PlatformEffector2D>();
            eff.useOneWay = true;
            eff.surfaceArc = 160f;
            go.AddComponent<Rigidbody2D>();
            // folha de 12 px (×1,8 a 32 px/u = 0,68 m) com o centro 0,3 abaixo do topo: a borda de cima fica onde os pés pisam
            Fase1Builder.Spr("Visual", Sp("Gerados/vitoria_regia"), new Vector2(x, top - 0.3f), 3, 1.8f, go.transform);
            var m = go.AddComponent<PlataformaMovel>();
            m.travel = new Vector2(0f, rise);
            m.period = period;
        }

        static void AguaKill(float x0, float x1)
        {
            var z = Fase1Builder.Zone<AguaZone>("Agua (cair custa vida)", (x0 + x1) / 2f, WaterTop - 3.5f, x1 - x0, 2.2f);
            z.damage = 2;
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

        static void Corrente(float x0, float x1, float y0, float y1, Vector2 push)
        {
            var go = new GameObject("Correnteza") { layer = Layers.Trigger };
            go.transform.SetParent(level);
            go.transform.position = new Vector3((x0 + x1) / 2f, (y0 + y1) / 2f, 0f);
            var box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(x1 - x0, y1 - y0);
            var c = go.AddComponent<Correnteza>();
            c.push = push;
            c.streak = Sp("Gerados/espuma");
        }

        static void Poraque(float x, float y, float range)
        {
            var e = Mob<Poraque>("Poraque", x, y, Sp("Gerados/poraque"), 2.2f, Color.white, new Vector2(1.3f, 0.4f), 1);
            e.range = range;
            e.maxHealth = 3;
            e.seivaDrop = 2;
            e.conchasDrop = 25;
            var shock = new GameObject("Choque") { layer = Layers.EnemyAttack };
            shock.transform.SetParent(e.transform, false);
            var circle = shock.AddComponent<CircleCollider2D>();
            circle.isTrigger = true;
            shock.AddComponent<Hazard>().damage = 1;
            e.shock = circle;
            e.aura = Fase1Builder.Spr("Aura", Sp("Gerados/brilho"), new Vector2(x, y), 9, 3f, e.transform).GetComponent<SpriteRenderer>();
        }

        static void Morcego(float x, float y)
        {
            var n = Mob<Nadador>("Morcego", x, y, Sp("Gerados/morcego_00"), 2f, Color.white, new Vector2(0.6f, 0.4f), 1);
            n.range = 2.5f;
            n.speed = 2.2f;
            n.waveAmplitude = 0.5f;
            n.swoop = true;
            n.swoopRange = 5.5f;
            n.anim = new[] { Sp("Gerados/morcego_00"), Sp("Gerados/morcego_01") };
            n.maxHealth = 1;
            n.seivaDrop = 1;
            n.conchasDrop = 10;
        }

        static void Peixe(float x, float y, float range)
        {
            var n = Mob<Nadador>("Peixe do fundo", x, y, Sp("Elementos/peixe"), 1.4f, new Color(0.8f, 0.95f, 1f),
                                 new Vector2(0.9f, 0.6f), 1);
            n.range = range;
            n.speed = 2.2f;
            n.maxHealth = 2;
            n.seivaDrop = 1;
            n.conchasDrop = 15;
        }

        static void AguaViva(float x, float y)
        {
            var n = Mob<Nadador>("Agua-viva", x, y, Sp("Gerados/agua_viva"), 2f, Color.white, new Vector2(0.6f, 0.8f), 1);
            n.range = 0.4f;
            n.speed = 0.5f;
            n.waveAmplitude = 1.4f;
            n.waveSpeed = 1.3f;
            n.maxHealth = 1;
            n.seivaDrop = 2;
            n.conchasDrop = 0;
        }

        /// <summary>Inimigo pequeno do rio (sprite centralizado, corpo cinemático).</summary>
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

        static T Chefe<T>(string name, float x, float y, float scale, Color tint, int health, Vector2 body, Vector2 contact,
                          int damage, bool kinematic) where T : ChefeDoRio
        {
            var e = Fase1Builder.Enemy<T>(name, x, y, "Gerados/seiva", scale, body, damage, contact);
            e.body.sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{Art}/Inimigos/criatura_do_rio.png");
            e.tint = tint;
            e.artFacesRight = true;
            e.maxHealth = health;
            e.hitPush = 0f;
            e.seivaDrop = 6;
            e.conchasDrop = 200;
            e.projectileSprite = Sp("Gerados/orbe_00");
            var rb = e.GetComponent<Rigidbody2D>();
            if (kinematic)
            {
                rb.bodyType = RigidbodyType2D.Kinematic;
                rb.gravityScale = 0f;
            }
            return e;
        }

        static void Arena(EnemyBase boss, float x, float ground, float width, Rect camera, GameObject gateA, GameObject gateB,
                          DialogueLine[] before, DialogueLine[] after, string victoryHint)
        {
            var arena = Fase1Builder.Zone<BossArena>("Arena: " + boss.name, x, ground, width, 8f);
            // quem cai na água durante a luta volta dentro da arena, não na tocha lá fora
            var back = new GameObject("Retorno na arena").transform;
            back.SetParent(arena.transform);
            back.position = new Vector3(x - width / 2f + 1f, ground + 0.1f, 0f);
            arena.respawnPoint = back;
            arena.boss = boss;
            arena.gates = new[] { gateA, gateB };
            arena.cameraBounds = camera;
            arena.before = before;
            arena.after = after;
            arena.sceneToSave = SceneNames.Fase2b;
            arena.victoryHint = victoryHint;
        }
    }
}
