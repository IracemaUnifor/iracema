using System.Collections;
using UnityEngine;

namespace Iracema
{
    /// <summary>
    /// Arena da vilã da fase. Ao entrar: fecha as passagens, trava a câmera, abre o diálogo em que
    /// a vilã conta um capítulo da história de Iracema e começa a luta. Ao vencer: diálogo final,
    /// libera a passagem e salva. Se a Iracema cair, a luta recomeça (sem repetir o diálogo).
    /// </summary>
    public class BossArena : PlayerZone
    {
        public Onca boss;
        [Tooltip("Paredes que fecham a arena durante a luta.")]
        public GameObject[] gates;
        [Tooltip("Limites da câmera durante a luta (x, y, largura, altura).")]
        public Rect cameraBounds;
        public DialogueLine[] before;
        public DialogueLine[] after;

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

        IEnumerator Begin(IracemaCombat p)
        {
            fighting = true;
            SetGates(true);
            CameraFollow.SetBounds(cameraBounds);
            AudioManager.PlayMusic(Music.Boss);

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

            boss.Activate();
            Hud.ShowBoss(boss);
        }

        IEnumerator Victory()
        {
            won = true;
            fighting = false;
            Hud.HideBoss();
            AudioManager.PlayMusic(Music.Fase1);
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
            RunState.Save(SceneNames.Fase1);
            Hud.ShowHint("A PASSAGEM ESTÁ LIVRE. SIGA PARA O LESTE.", 4f);
        }

        void OnPlayerDied()
        {
            if (!fighting || won) return;
            fighting = false;
            boss.ResetFight(bossStart);
            Hud.HideBoss();
            SetGates(false);
            CameraFollow.ResetBounds();
            AudioManager.PlayMusic(Music.Fase1);
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.magenta;
            Gizmos.DrawWireCube(cameraBounds.center, cameraBounds.size);
        }
    }
}
