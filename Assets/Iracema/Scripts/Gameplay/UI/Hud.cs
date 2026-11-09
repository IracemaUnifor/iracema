using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Iracema
{
    /// <summary>
    /// HUD minimalista (GDD): vida, Seiva, subarma equipada e conchas no topo; dicas e
    /// cartela de título no centro; barra de vida da vilã embaixo.
    /// </summary>
    public class Hud : MonoBehaviour
    {
        [Header("Topo")]
        public Image[] hearts;
        public Sprite heartFull, heartEmpty;
        public Text seivaText;
        public Text conchasText;
        public Image subweaponIcon;
        [Tooltip("Ícone de cada subarma, na ordem do enum Subweapon (Nenhuma, Arco, Faca, Tocha, Amuleto).")]
        public Sprite[] subweaponSprites;
        public Text subweaponCost;

        [Header("Dica")]
        public CanvasGroup hintGroup;
        public Text hintText;

        [Header("Cartela")]
        public CanvasGroup titleGroup;
        public Text titleText;
        public Text subtitleText;

        [Header("Vilã")]
        public CanvasGroup bossGroup;
        public Text bossName;
        public Image bossFill;

        static Hud instance;
        EnemyBase boss;
        Coroutine hintRoutine, titleRoutine;
        string currentHint;

        void Awake()
        {
            instance = this;
            if (hintGroup != null) hintGroup.alpha = 0f;
            if (titleGroup != null) titleGroup.alpha = 0f;
            if (bossGroup != null) bossGroup.alpha = 0f;
        }

        void OnEnable()
        {
            RunState.Changed += Refresh;
            Refresh();
        }

        void OnDisable() => RunState.Changed -= Refresh;

        void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        void Update()
        {
            if (boss != null && bossFill != null)
                bossFill.fillAmount = Mathf.MoveTowards(bossFill.fillAmount,
                    Mathf.Clamp01(boss.Health / (float)boss.maxHealth), Time.deltaTime);
        }

        void Refresh()
        {
            if (hearts != null)
                for (int i = 0; i < hearts.Length; i++)
                    if (hearts[i] != null) hearts[i].sprite = i < RunState.Health ? heartFull : heartEmpty;
            if (seivaText != null) seivaText.text = RunState.Seiva.ToString("00");
            if (conchasText != null) conchasText.text = RunState.Conchas.ToString("00000");
            if (subweaponIcon != null)
            {
                int i = (int)RunState.Equipped;
                var s = subweaponSprites != null && i < subweaponSprites.Length ? subweaponSprites[i] : null;
                subweaponIcon.sprite = s;
                subweaponIcon.enabled = s != null;
            }
            if (subweaponCost != null)
                subweaponCost.text = RunState.Equipped == Subweapon.Nenhuma ? "—" : "-" + RunState.Cost(RunState.Equipped);
        }

        // ---------------------------------------------------------------- API estática

        /// <summary>Mostra uma dica. Com duração 0 ela fica até <see cref="HideHint"/>.</summary>
        public static void ShowHint(string text, float duration)
        {
            if (instance == null || instance.hintText == null) return;
            if (instance.hintRoutine != null) instance.StopCoroutine(instance.hintRoutine);
            instance.currentHint = text;
            instance.hintText.text = text;
            instance.hintRoutine = instance.StartCoroutine(instance.HintRoutine(duration));
        }

        public static void HideHint(string text = null)
        {
            if (instance == null || (text != null && instance.currentHint != text)) return;
            if (instance.hintRoutine != null) instance.StopCoroutine(instance.hintRoutine);
            instance.hintRoutine = instance.StartCoroutine(instance.Fade(instance.hintGroup, 0f, 0.25f));
            instance.currentHint = null;
        }

        IEnumerator HintRoutine(float duration)
        {
            yield return Fade(hintGroup, 1f, 0.2f);
            if (duration <= 0f) yield break;
            yield return new WaitForSeconds(duration);
            yield return Fade(hintGroup, 0f, 0.3f);
            currentHint = null;
        }

        public static void ShowTitle(string title, string subtitle, float duration)
        {
            if (instance == null || instance.titleGroup == null) return;
            if (instance.titleRoutine != null) instance.StopCoroutine(instance.titleRoutine);
            instance.titleText.text = title;
            instance.subtitleText.text = subtitle;
            instance.titleRoutine = instance.StartCoroutine(instance.TitleRoutine(duration));
        }

        IEnumerator TitleRoutine(float duration)
        {
            yield return Fade(titleGroup, 1f, 0.6f);
            yield return new WaitForSeconds(duration);
            yield return Fade(titleGroup, 0f, 0.8f);
        }

        public static void ShowBoss(EnemyBase enemy)
        {
            if (instance == null) return;
            instance.boss = enemy;
            if (instance.bossName != null)
                instance.bossName.text = enemy is Onca o ? o.displayName : enemy.name.ToUpperInvariant();
            if (instance.bossFill != null) instance.bossFill.fillAmount = 0f;
            instance.StartCoroutine(instance.Fade(instance.bossGroup, 1f, 0.4f));
        }

        public static void HideBoss()
        {
            if (instance == null) return;
            instance.boss = null;
            instance.StartCoroutine(instance.Fade(instance.bossGroup, 0f, 0.6f));
        }

        IEnumerator Fade(CanvasGroup g, float to, float duration)
        {
            if (g == null) yield break;
            float from = g.alpha;
            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                g.alpha = Mathf.Lerp(from, to, t / duration);
                yield return null;
            }
            g.alpha = to;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => instance = null;
    }
}
