using System.Collections;
using UnityEngine;

namespace Iracema
{
    /// <summary>Vilã que luta numa <see cref="BossArena"/>.</summary>
    public interface IArenaBoss
    {
        void Activate();
        void ResetFight(Vector2 position);
    }

    /// <summary>
    /// Arena da vilã da fase. Ao entrar: fecha as passagens, trava a câmera, abre o diálogo em que
    /// a vilã conta um capítulo da história de Iracema e começa a luta. Ao vencer: diálogo final,
    /// libera a passagem e salva. Se a Iracema cair, a luta recomeça (sem repetir o diálogo).
    /// </summary>
    public class BossArena : PlayerZone
    {
        [Tooltip("Vilã da arena: precisa implementar IArenaBoss (Onça, Criatura do Rio, Jacaré, Espírito).")]
        public EnemyBase boss;
        [Tooltip("Paredes que fecham a arena durante a luta.")]
        public GameObject[] gates;
        [Tooltip("Limites da câmera durante a luta (x, y, largura, altura).")]
        public Rect cameraBounds;
        public DialogueLine[] before;
        public DialogueLine[] after;
        public string sceneToSave = SceneNames.Fase1;
        [Tooltip("Onde a Iracema volta se cair num buraco/na água durante a luta (dentro da arena). Vazio = última tocha.")]
        public Transform respawnPoint;
        [Tooltip("Reserva: depois da luta volta à faixa da cena; este nome só é usado se a cena não tiver uma.")]
        public string musicAfter = Music.Fase1;
        [TextArea] public string victoryHint = "A PASSAGEM ESTÁ LIVRE. SIGA PARA O LESTE.";

        bool fighting, introDone, won;
        Vector2 bossStart;

        void Start()
        {
            if (boss != null)
            {
                bossStart = boss.transform.position;
                boss.Defeated += _ => StartCoroutine(Victory());
            }
            SetGates(false);
            IracemaCombat.Died += OnPlayerDied;
        }

        void OnDestroy() => IracemaCombat.Died -= OnPlayerDied;

        void SetGates(bool on)
        {
            foreach (var g in gates) if (g != null) g.SetActive(on);
        }

        protected override void OnPlayerEnter(IracemaCombat p)
        {
            if (fighting || won || boss == null) return;
            StartCoroutine(Begin(p));
        }

        // Ao morrer, a Iracema renasce dentro da arena (respawnPoint) e o jogo não vê uma "entrada"
        // nova: sem isto a luta não recomeçava e a passagem ficava aberta.
        void OnTriggerStay2D(Collider2D other)
        {
            if (fighting || won || boss == null || !GameInput.Enabled) return;
            var p = other.GetComponentInParent<IracemaCombat>();
            if (p != null && !p.IsDead) StartCoroutine(Begin(p));
        }

        IEnumerator Begin(IracemaCombat p)
        {
            fighting = true;
            SetGates(true);
            if (respawnPoint != null) RunState.Checkpoint = respawnPoint.position;
            CameraFollow.SetBounds(cameraBounds);
            AudioManager.PlayMusic(Music.Boss, 1f, keepCurrentIfMissing: true);

            if (!introDone)
            {
                GameInput.Enabled = false;
                p.Freeze();
                yield return new WaitForSeconds(0.5f);
                p.FaceTowards(boss.transform.position.x);
                yield return DialogueBox.Play(before);
                introDone = true;
                GameInput.Enabled = true;
            }

            (boss as IArenaBoss)?.Activate();
            Hud.ShowBoss(boss);
        }

        IEnumerator Victory()
        {
            won = true;
            fighting = false;
            Hud.HideBoss();
            AudioManager.ResumeSceneMusic(musicAfter);
            var p = IracemaCombat.Instance;
            yield return new WaitForSeconds(1f);
            if (p != null && !p.IsDead)
            {
                GameInput.Enabled = false;
                p.Freeze();
                yield return DialogueBox.Play(after);
                GameInput.Enabled = true;
            }
            SetGates(false);
            CameraFollow.ResetBounds();
            RunState.Save(sceneToSave);
            if (!string.IsNullOrEmpty(victoryHint)) Hud.ShowHint(victoryHint, 4f);
        }

        void OnPlayerDied()
        {
            if (!fighting || won) return;
            fighting = false;
            (boss as IArenaBoss)?.ResetFight(bossStart);
            Hud.HideBoss();
            SetGates(false);
            CameraFollow.ResetBounds();
            AudioManager.ResumeSceneMusic(musicAfter);
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.magenta;
            Gizmos.DrawWireCube(cameraBounds.center, cameraBounds.size);
        }
    }
}
