using System.Collections;
using UnityEngine;

namespace Iracema
{
    /// <summary>
    /// Roteiro da Fase 2 — O Rio. Diferente da Mata (plataforma), aqui a Iracema desce o rio
    /// desviando de pedras, troncos e redemoinhos, e a história avança entre os trechos com os
    /// quadros do storyboard (17 a 25) e as falas do Documento de Narrativas.
    ///
    /// Trechos (cada um é um ponto de retorno ao cair):
    ///   0 Corredeiras  — canoa; a correnteza parte a canoa (17_5) e ela segue num tronco.
    ///   1 A Criatura   — Criatura do Rio (q19); depois a pausa na margem (21_1 a 21_3, lança melhorada).
    ///   2 Águas fundas — redemoinhos e peixes; o redemoinho gigante a leva ao Espírito do Rio (22 a 23_5).
    ///   3 O Jacaré     — Jacaré Gigante (q24); o templo atrás da cachoeira e o amuleto (24_1 a 24_3).
    ///   4 O Guardião   — Grande Espírito do Rio (24_4 a 24_6); depois o rio seca (24_7 a 25_2).
    /// </summary>
    public class RioDirector : MonoBehaviour
    {
        [Header("Cena")]
        public Canoa canoa;
        public RioFundo fundo;
        [Tooltip("Começo visto de cima (só desviar das pedras).")]
        public RioTopo topo;
        [Tooltip("Pai de tudo que é criado durante a fase (apagado ao recomeçar um trecho).")]
        public Transform world;

        [Header("Quadros do storyboard")]
        public Sprite[] abertura;      // 00, 17, 17_1, 17_2, 17_3, 17_4
        public Sprite[] canoaSeParte;  // 17_5
        public Sprite[] pausa;         // 21_1, 21_2, 21_3
        public Sprite[] fundoDoRio;    // 22, 22_1, 22_2, 23_1, 23_2, 23_3, 23_4, 23_5
        public Sprite[] templo;        // 24_1, 24_2, 24_3
        public Sprite[] guardiao;      // 24_4, 24_5, 24_6
        public Sprite[] final;         // 24_7, 25, 25_1, 25_2

        [Header("Sprites")]
        public Sprite pedra;
        public Sprite tronco;
        public Sprite seiva;
        public Sprite concha;
        public Sprite fruto;
        public Sprite faca;
        public Sprite tocha;
        public Sprite amuleto;
        public Sprite espuma;
        public Sprite[] redemoinho;

        [Header("Inimigos (modelos desligados na cena)")]
        public Peixe peixeModelo;
        public CriaturaDoRio criaturaModelo;
        public JacareGigante jacareModelo;
        public GrandeEspirito espiritoModelo;

        public string nextScene = SceneNames.Fase3;
        [Tooltip("Depois das corredeiras segue para a travessia a pé (Fase2_Travessia). Desligado = trechos de canoa antigos.")]
        public bool travessia = true;

        [Header("Teste")]
        [Tooltip("Começa direto neste trecho (0 a 4). Deixe 0 no jogo final.")]
        [Range(0, 4)] public int startAct;
        [Tooltip("Pula os quadros de história (só para testar a jogabilidade).")]
        public bool skipStory;

        static readonly Vector2 Start0 = new Vector2(-5.5f, -3.2f);

        int act;
        bool died;
        DialogueLine[] pending;
        RioEnemy boss;

        // =====================================================================================
        // Ciclo da fase

        void Awake()
        {
            Time.timeScale = 1f;
            GameInput.Enabled = true;
            Rio.Reset();
            RunState.BeginPhase(Start0);
            canoa.Place(Start0);
        }

        void Start()
        {
            RunState.Save(SceneNames.Fase2);
            SceneFader.FadeIn();
            AudioManager.PlaySceneMusic(SceneNames.Fase2);
            StartCoroutine(Run(startAct, false));
        }

        void Update()
        {
            if (died)
            {
                if (SceneFader.IsBusy) return;
                if (MenuInput.Confirm) Retry();
                else if (MenuInput.Back)
                {
                    GameInput.Enabled = false;
                    SceneFader.LoadScene(SceneNames.MainMenu);
                }
                return;
            }
            if (canoa.IsDead)
            {
                died = true;
                StopAllCoroutines();
                StartCoroutine(SlowDown(0f, 1.2f));
                EndBoss();
                Hud.ShowDeath(true);
            }
        }

        void Retry()
        {
            died = false;
            Hud.ShowDeath(false);
            ClearWorld();
            RunState.RestoreHealth();
            canoa.Respawn(Start0);
            GameInput.Enabled = false; // o mesmo Enter não abre a pausa
            StartCoroutine(Run(act, true));
        }

        IEnumerator Run(int from, bool retry)
        {
            yield return null;
            GameInput.Enabled = true;
            for (act = from; act <= 4; act++)
            {
                bool again = retry && act == from;
                if (act == 0 && travessia)
                {
                    // depois da canoa, a travessia a pé é uma fase de plataforma (Fase2_Travessia)
                    yield return Corredeiras(again);
                    GameInput.Enabled = false;
                    RunState.Save(SceneNames.Fase2b);
                    SceneFader.LoadScene(SceneNames.Fase2b, 1f);
                    yield break;
                }
                switch (act)
                {
                    case 0: yield return Corredeiras(again); break;
                    case 1: yield return ACriatura(again); break;
                    case 2: yield return AguasFundas(again); break;
                    case 3: yield return OJacare(again); break;
                    case 4: yield return OGuardiao(again); break;
                }
                RunState.Save(SceneNames.Fase2);
            }
            yield return Final();
        }

        // =====================================================================================
        // Trechos

        IEnumerator Corredeiras(bool again)
        {
            canoa.SetRaft(false);
            if (!again) yield return Historia(abertura);
            if (!again) Hud.ShowTitle("FASE 2 — O RIO", "Entre pedras e corredeiras, Iracema precisa atravessar o rio.", 2.8f);

            // corredeiras vistas de cima: só desviar (sem combate)
            fundo.gameObject.SetActive(false);
            canoa.gameObject.SetActive(false);
            yield return topo.Play();
            fundo.gameObject.SetActive(true);
            fundo.Show(1, 0f);
            canoa.gameObject.SetActive(true);
            canoa.Place(Start0);
            AudioManager.Play(Sfx.Break);
            ClearWorld();
            yield return Historia(canoaSeParte);
            if (travessia) yield break;
            canoa.SetRaft(true);
            yield return Fala(new DialogueLine("Iracema", "Este tronco é instável... a correnteza o leva sem parar. " +
                                                         "Não há tempo para hesitar."));
        }

        IEnumerator ACriatura(bool again)
        {
            canoa.SetRaft(true);
            fundo.Show(1, again ? 0.3f : 1.5f);
            yield return SpeedTo(5f, 1.5f);
            Hud.ShowTitle("A CRIATURA DO RIO", "A água se agita como se tivesse vontade própria.", 2.2f);
            for (int i = 0; i < 5; i++)
            {
                Pedra(Rio.Lane(Random.Range(0, 4)));
                if (i == 2) Coletavel(PickupKind.Seiva, Rio.Lane(Random.Range(0, 4)), 2);
                yield return Wait(1.4f);
            }
            fundo.Show(2);
            yield return SpeedTo(3.5f, 1.5f);

            var criatura = Spawn(criaturaModelo, "Criatura do Rio");
            yield return Wait(1.5f);
            if (!again)
                yield return Fala(new DialogueLine("Iracema", "Essa criatura é diferente de tudo que já vi... " +
                                                             "É como se o próprio rio tivesse forma de bicho. Preciso ser rápida e certeira!"));
            OnFirstHit(criatura,
                new DialogueLine("Criatura do Rio", "Você trouxe o estrangeiro para a cabana do seu pai. Araquém o recebeu como hóspede, e o hóspede é sagrado."),
                new DialogueLine("Criatura do Rio", "Mas Irapuã, o chefe dos guerreiros tabajaras, também queria você. E o ciúme dele afiou as lanças da sua aldeia."),
                new DialogueLine("Iracema", "Eu nunca pertenci a Irapuã. Nem a ninguém que quisesse me ter à força."),
                new DialogueLine("Criatura do Rio", "Ainda assim, por sua causa, o sangue começou a ferver nas tabas."));

            float t = 0f;
            while (!criatura.IsDead)
            {
                t += Rio.Dt;
                if (t > 5f)
                {
                    t = 0f;
                    if (Random.value < 0.6f) Pedra(Rio.Lane(Random.Range(0, 4)));
                    else Coletavel(PickupKind.Seiva, Rio.Lane(Random.Range(0, 4)), 2);
                }
                yield return Wait(0f);
            }
            EndBoss();
            RunState.AddConchas(150);
            Hud.ShowHint("A criatura mergulha e desaparece na correnteza.", 3f);
            yield return Wait(2.5f);
            yield return Fala(new DialogueLine("Iracema", "É uma luta dura... mas eu não vou desistir. O rio me ensinou que a força " +
                                                         "da água também é vida, e que eu preciso ser tão forte quanto ele."));

            // a pausa na margem (21_1 a 21_3): descanso, saudade e a lança melhorada
            yield return SpeedTo(0f, 1.5f);
            ClearWorld();
            yield return Historia(pausa);
            RunState.RestoreHealth();
            RunState.AddSeiva(10);
            canoa.spearDamage = 2;
            Hud.ShowHint("LANÇA MELHORADA: cada arremesso fere em dobro.", 4f);
        }

        IEnumerator AguasFundas(bool again)
        {
            canoa.SetRaft(true);
            canoa.spearDamage = 2;
            fundo.Show(2, again ? 0.3f : 1.5f);
            yield return SpeedTo(5.5f, 1.5f);
            Hud.ShowTitle("ÁGUAS FUNDAS", "O rio fica escuro. Algo puxa a água para baixo.", 2.2f);
            yield return Wait(2f);

            Redemoinho(Rio.Lane(1), 1.6f, false);
            if (!again) Hud.ShowHint("Redemoinho! Reme para longe do centro.", 4f);
            yield return Wait(3f);

            for (int i = 0; i < 12; i++)
            {
                switch (i % 4)
                {
                    case 0: Redemoinho(Rio.Lane(Random.Range(0, 4)), Random.Range(1.4f, 2f), false); break;
                    case 1: Cardume(Random.Range(2, 4)); break;
                    case 2: Pedra(Rio.Lane(Random.Range(0, 4))); Pedra(Rio.Lane(Random.Range(0, 4))); break;
                    case 3: Coletavel(PickupKind.Seiva, Rio.Lane(Random.Range(0, 4)), 2); break;
                }
                if (i == 5 && !RunState.Has(Subweapon.Faca))
                    Coletavel(PickupKind.Subarma, Rio.Lane(Random.Range(1, 3)), 1, Subweapon.Faca,
                        "FACA DE PEDERNEIRA: K arremessa três facas em leque (2 Seiva).");
                if (i == 6) fundo.Show(3);
                if (i == 8) Coletavel(PickupKind.Fruto, Rio.Lane(Random.Range(0, 4)), 2);
                yield return Wait(1.6f);
            }

            // o redemoinho gigante (quadro 22)
            yield return Wait(2f);
            Hud.ShowHint("A água inteira começa a girar...", 3f);
            var gigante = Redemoinho(Rio.Bounds.center.y, 6f, true);
            for (float t = 0f; t < 7f && !gigante.Swallowed; t += Rio.Dt) yield return null;
            yield return SpeedTo(0f, 0.5f);
            ClearWorld();
            yield return Historia(fundoDoRio);
            if (!RunState.Has(Subweapon.Tocha)) RunState.Collect(Subweapon.Tocha);
            RunState.Heal(3);
            Hud.ShowHint("TOCHA: K lança fogo em arco que atravessa os inimigos (2 Seiva).", 4f);
        }

        IEnumerator OJacare(bool again)
        {
            canoa.SetRaft(true);
            canoa.spearDamage = 2;
            fundo.Show(4, again ? 0.3f : 1.5f);
            yield return SpeedTo(5f, 1.5f);
            Hud.ShowTitle("O JACARÉ GIGANTE", "O trecho mais difícil do rio.", 2.2f);
            for (int i = 0; i < 4; i++)
            {
                Pedra(Rio.Lane(Random.Range(0, 4)));
                Coletavel(PickupKind.Seiva, Rio.Lane(Random.Range(0, 4)), 1);
                yield return Wait(1.3f);
            }

            var jacare = Spawn(jacareModelo, "Jacaré Gigante");
            yield return Wait(1.2f);
            if (!again)
                yield return Fala(new DialogueLine("Iracema", "O jacaré gigante surgiu do nada! Preciso ser rápida e acertar o momento certo."));
            Hud.ShowHint("Ele morde quem fica para trás. Acerte quando ele surgir à frente com a boca aberta!", 4.5f);
            OnFirstHit(jacare,
                new DialogueLine("Jacaré Gigante", "Guardiã da jurema... o segredo que era só de Tupã, você deu ao estrangeiro numa noite de sonho."),
                new DialogueLine("Jacaré Gigante", "Depois fugiu com ele e com Poti, o pitiguara, pela mata escura, deixando para trás o pai, o irmão e a sua taba."),
                new DialogueLine("Iracema", "Eu sei o que fiz. Não preciso que um bicho do rio me lembre."),
                new DialogueLine("Jacaré Gigante", "Precisa, sim. Quem esquece o que deixou para trás se afoga no meio do caminho."));

            float t = 0f;
            int n = 0;
            while (!jacare.IsDead)
            {
                t += Rio.Dt;
                if (t > 3.4f)
                {
                    t = 0f;
                    n++;
                    if (n == 3) fundo.Show(5);
                    if (n % 3 == 0) Coletavel(PickupKind.Fruto, Rio.Lane(Random.Range(0, 4)), 1);
                    else if (n % 2 == 0) Coletavel(PickupKind.Seiva, Rio.Lane(Random.Range(0, 4)), 2);
                    else Pedra(Rio.Lane(Random.Range(0, 4)));
                }
                yield return Wait(0f);
            }
            EndBoss();
            RunState.AddConchas(250);
            Hud.ShowHint("O jacaré afunda. Atrás da cachoeira, os símbolos do templo começam a brilhar.", 3.5f);
            yield return Wait(3f);
            yield return SpeedTo(0f, 1.5f);
            ClearWorld();
            yield return Historia(templo);
            RunState.Collect(Subweapon.Amuleto);
            Hud.ShowHint("AMULETO SAGRADO: K deixa Iracema intangível por alguns instantes (5 Seiva).", 5f);
        }

        IEnumerator OGuardiao(bool again)
        {
            canoa.SetRaft(true);
            canoa.spearDamage = 2;
            if (!RunState.Has(Subweapon.Amuleto)) RunState.Collect(Subweapon.Amuleto);
            fundo.Show(6, again ? 0.3f : 1.5f);
            if (!again) yield return Historia(guardiao);
            RunState.AddSeiva(again ? 6 : 0);
            yield return SpeedTo(3f, 1.5f);

            var espirito = Spawn(espiritoModelo, "Grande Espírito do Rio");
            yield return Wait(2.2f);
            if (!again)
                yield return Fala(
                    new DialogueLine("Grande Espírito", "Os tabajaras vieram atrás de vocês, com Irapuã à frente. E os pitiguaras de Poti estavam à espera."),
                    new DialogueLine("Grande Espírito", "Você viu seu povo cair na guerra, Iracema. E estava do outro lado."),
                    new DialogueLine("Iracema", "Eu chorei por cada um deles. Mas não posso desfazer o que o coração escolheu."));
            bool halfTalk = false;
            float t = 0f;
            while (!espirito.IsDead)
            {
                if (!halfTalk && espirito.Health <= espirito.maxHealth / 2)
                {
                    halfTalk = true;
                    yield return Fala(new DialogueLine("Grande Espírito", "Então carregue os dois: o amor e o luto. Só assim as águas deixam passar."));
                }
                t += Rio.Dt;
                if (t > 7f)
                {
                    t = 0f;
                    Coletavel(Random.value < 0.5f ? PickupKind.Seiva : PickupKind.Fruto, Rio.Lane(Random.Range(0, 4)), 2);
                }
                yield return Wait(0f);
            }
            EndBoss();
            RunState.AddConchas(500);
            yield return SpeedTo(0f, 2f);
            ClearWorld();
        }

        IEnumerator Final()
        {
            yield return Wait(1f);
            yield return Historia(final);
            GameInput.Enabled = false;
            bool hasNext = Application.CanStreamedLevelBeLoaded(nextScene);
            if (hasNext) RunState.Save(nextScene);
            else RunState.Save(SceneNames.Fase2);
            SceneFader.LoadScene(hasNext ? nextScene : SceneNames.MainMenu, 1f);
        }

        // =====================================================================================
        // Ajudantes de roteiro

        /// <summary>Espera em tempo de jogo (parado durante falas) e abre as falas pendentes.</summary>
        IEnumerator Wait(float seconds)
        {
            float t = 0f;
            do
            {
                if (pending != null)
                {
                    var lines = pending;
                    pending = null;
                    yield return Fala(lines);
                }
                t += Rio.Dt;
                yield return null;
            } while (t < seconds);
        }

        IEnumerator Fala(params DialogueLine[] lines)
        {
            Rio.Frozen = true;
            GameInput.Enabled = false;
            yield return DialogueBox.Play(lines);
            GameInput.Enabled = true;
            Rio.Frozen = false;
        }

        IEnumerator Historia(Sprite[] quadros)
        {
            if (skipStory) yield break;
            Rio.Frozen = true;
            yield return HistoriaRio.Play(quadros);
            Rio.Frozen = false;
        }

        IEnumerator SpeedTo(float target, float seconds)
        {
            float from = Rio.Speed;
            for (float t = 0f; t < seconds; t += Rio.Dt)
            {
                Rio.Speed = Mathf.Lerp(from, target, t / seconds);
                yield return null;
            }
            Rio.Speed = target;
        }

        IEnumerator SlowDown(float target, float seconds)
        {
            float from = Rio.Speed;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                Rio.Speed = Mathf.Lerp(from, target, t / seconds);
                yield return null;
            }
            Rio.Speed = target;
        }

        /// <summary>No primeiro golpe o vilão para e conta um capítulo da história (GDD/Narrativas).</summary>
        void OnFirstHit(RioEnemy enemy, params DialogueLine[] lines)
        {
            void Handler(EnemyBase e)
            {
                e.Damaged -= Handler;
                if (!e.IsDead) pending = lines;
            }
            enemy.Damaged += Handler;
        }

        void ClearWorld()
        {
            for (int i = world.childCount - 1; i >= 0; i--) Destroy(world.GetChild(i).gameObject);
            boss = null;
            pending = null;
            Rio.Frozen = false;
        }

        T Spawn<T>(T model, string name) where T : RioEnemy
        {
            var e = Instantiate(model, world);
            e.name = name;
            e.gameObject.SetActive(true);
            boss = e;
            Hud.ShowBoss(e);
            AudioManager.PlayMusic(Music.Boss, 1f, keepCurrentIfMissing: true);
            return e;
        }

        static void EndBoss()
        {
            Hud.HideBoss();
            AudioManager.ResumeSceneMusic();
        }

        // =====================================================================================
        // Coisas que descem o rio

        GameObject Thing(string name, Sprite sprite, Vector2 pos, float scale, float drift = 1f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(world, false);
            go.transform.position = pos;
            var art = new GameObject("Arte");
            art.transform.SetParent(go.transform, false);
            art.transform.localScale = Vector3.one * scale;
            var sr = art.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = Rio.SortFor(pos.y);
            go.AddComponent<RioDrift>().factor = drift;
            return go;
        }

        void Foam(Transform parent, float width)
        {
            if (espuma == null) return;
            var f = new GameObject("Espuma").AddComponent<SpriteRenderer>();
            f.transform.SetParent(parent, false);
            f.transform.localPosition = new Vector3(0f, 0.02f, 0f);
            f.transform.localScale = new Vector3(width, 3f, 1f);
            f.sprite = espuma;
            f.color = new Color(1f, 1f, 1f, 0.85f);
            f.sortingOrder = Rio.SortFor(parent.position.y) + 1;
        }

        RioHazard Pedra(float y, float scale = 1.7f)
        {
            var go = Thing("Pedra", pedra, new Vector2(11.5f + Random.Range(0f, 0.6f), y - 0.2f), scale);
            Foam(go.transform, scale * 3.2f);
            var h = go.AddComponent<RioHazard>();
            h.halfSize = new Vector2(0.42f * scale, 0.16f * scale);
            h.offset = new Vector2(0f, 0.2f);
            return h;
        }

        void Tronco(float y)
        {
            var go = Thing("Tronco", tronco, new Vector2(12f, y - 0.25f), 1.7f, 1.2f);
            go.transform.GetChild(0).localRotation = Quaternion.Euler(0f, 0f, Random.Range(-6f, 6f));
            var h = go.AddComponent<RioHazard>();
            h.halfSize = new Vector2(1f, 0.22f);
            h.offset = new Vector2(0f, 0.25f);
        }

        void Coletavel(PickupKind kind, float y, int amount, Subweapon sub = Subweapon.Nenhuma, string message = null)
        {
            if (kind == PickupKind.Concha) kind = PickupKind.Seiva; // as conchas saíram do jogo: viram Seiva
            var sprite = kind switch
            {
                PickupKind.Seiva => seiva,
                PickupKind.Concha => concha,
                PickupKind.Fruto => fruto,
                _ => sub == Subweapon.Faca ? faca : sub == Subweapon.Tocha ? tocha : amuleto,
            };
            var go = Thing(kind.ToString(), sprite, new Vector2(11.5f, y), kind == PickupKind.Subarma ? 2.6f : 2.4f);
            var p = go.AddComponent<RioPickup>();
            p.kind = kind;
            p.amount = kind == PickupKind.Concha ? 20 * amount : amount;
            p.subweapon = sub;
            p.message = message;
            p.visual = go.transform.GetChild(0);
        }

        void FilaDeConchas(float y)
        {
            for (int i = 0; i < 3; i++)
            {
                Coletavel(PickupKind.Concha, y, 1);
                world.GetChild(world.childCount - 1).position += Vector3.right * (i * 1.1f);
            }
        }

        Redemoinho Redemoinho(float y, float scale, bool gigante)
        {
            var go = new GameObject(gigante ? "Redemoinho gigante" : "Redemoinho");
            go.transform.SetParent(world, false);
            go.transform.position = new Vector3(gigante ? 13f : 11.5f, y, 0f);
            go.transform.localScale = Vector3.one * scale;
            go.AddComponent<SpriteRenderer>().sprite = redemoinho[0];
            var r = go.AddComponent<Redemoinho>();
            r.frames = redemoinho;
            if (gigante)
            {
                r.pullRadius = 14f;
                r.pullStrength = 7f;
                r.coreRadius = 1.4f;
                r.damage = 0;
                go.AddComponent<RioDrift>().factor = 0.6f;
            }
            else
            {
                r.pullRadius = 1.4f * scale;
                r.coreRadius = 0.28f * scale;
                go.AddComponent<RioDrift>().factor = 0.9f;
            }
            return r;
        }

        void Cardume(int count)
        {
            for (int i = 0; i < count; i++)
            {
                var f = Instantiate(peixeModelo, world);
                f.transform.position = new Vector3(Random.Range(0f, 6f) + i * 1.2f, Rio.Bounds.yMin - 0.8f, 0f);
                f.velocity = new Vector2(Random.Range(-4.5f, -2.5f), Random.Range(7.5f, 9f));
                f.gameObject.SetActive(true);
            }
        }
    }
}
