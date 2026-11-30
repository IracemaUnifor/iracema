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
        [Tooltip("Inventário: um espaço por subarma, a partir do Arco (Arco, Faca, Tocha...). Teclas 1, 2, 3.")]
        public Image[] slotFrames;
        public Image[] slotIcons;
        public Text[] slotNames;
        public Text subweaponName;
        public Color slotSelected = new Color32(255, 211, 107, 255);

        [Header("Dica")]
        public CanvasGroup hintGroup;
        public Text hintText;

        [Header("Cartela")]
        public CanvasGroup titleGroup;
        public Text titleText;
        public Text subtitleText;

        [Header("Vida e morte")]
        [Tooltip("Tela vermelha rápida ao levar dano.")]
        public Image damageFlash;
        [Tooltip("Tela de morte (\"IRACEMA CAIU\" + Enter/Esc).")]
        public CanvasGroup deathGroup;
        [Tooltip("Com esta vida ou menos, os corações piscam.")]
        public int lowHealth = 3;

        [Header("Vilã")]
        public CanvasGroup bossGroup;
        public Text bossName;
        public Image bossFill;

        static Hud instance;
        static Sprite amuletoIcon;
        EnemyBase boss;
        Coroutine hintRoutine, titleRoutine;
        string currentHint;
        Subweapon shownWeapon;

        void Awake()
        {
            EnsureSlots(4);
            instance = this;
            if (hintGroup != null) hintGroup.alpha = 0f;
            if (deathGroup != null) deathGroup.alpha = 0f;
            if (damageFlash != null) damageFlash.color = Color.clear;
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
            // vida baixa: os corações cheios piscam
            if (hearts != null && RunState.Health > 0 && RunState.Health <= lowHealth)
            {
                float a = Mathf.Repeat(Time.unscaledTime, 0.6f) < 0.3f ? 1f : 0.35f;
                for (int i = 0; i < hearts.Length && i < RunState.Health; i++)
                    if (hearts[i] != null) hearts[i].color = new Color(1f, 1f, 1f, a);
            }
            if (boss != null && bossFill != null)
                bossFill.fillAmount = Mathf.MoveTowards(bossFill.fillAmount,
                    Mathf.Clamp01(boss.Health / (float)boss.maxHealth), Time.deltaTime);
        }

        /// <summary>
        /// As cenas montadas antes do amuleto têm três espaços (arco, faca, tocha): cria o quarto
        /// (amuleto, tecla 4) copiando o último e alarga o painel do inventário.
        /// </summary>
        void EnsureSlots(int count)
        {
            if (slotFrames == null || slotFrames.Length < 2 || slotFrames.Length >= count) return;
            int have = slotFrames.Length;
            var lastFrame = slotFrames[have - 1];
            var panel = lastFrame.transform.parent as RectTransform;
            float step = lastFrame.rectTransform.anchoredPosition.x - slotFrames[have - 2].rectTransform.anchoredPosition.x;
            var frames = new System.Collections.Generic.List<Image>(slotFrames);
            var icons = new System.Collections.Generic.List<Image>(slotIcons ?? new Image[0]);
            var names = new System.Collections.Generic.List<Text>(slotNames ?? new Text[0]);
            var lastKey = panel != null ? panel.Find($"EspacoTecla{have}") : null;
            string[] labels = { "", "ARCO", "FACA", "TOCHA", "AMULETO" };

            for (int n = have; n < count; n++)
            {
                var shift = new Vector2(step * (n - have + 1), 0f);
                T Copy<T>(T src, string name) where T : Component
                {
                    var c = Instantiate(src, src.transform.parent);
                    c.name = name;
                    ((RectTransform)c.transform).anchoredPosition += shift;
                    return c;
                }
                frames.Add(Copy(lastFrame, $"Espaco{n + 1}"));
                if (icons.Count == have) icons.Add(Copy(slotIcons[have - 1], $"EspacoIcone{n + 1}"));
                if (names.Count == have)
                {
                    var t = Copy(slotNames[have - 1], $"EspacoNome{n + 1}");
                    t.text = n + 1 < labels.Length ? labels[n + 1] : "";
                    names.Add(t);
                }
                if (lastKey != null)
                {
                    var k = Copy(lastKey.GetComponent<Text>(), $"EspacoTecla{n + 1}");
                    k.text = (n + 1).ToString();
                }
            }
            slotFrames = frames.ToArray();
            slotIcons = icons.ToArray();
            slotNames = names.ToArray();

            // painel mais largo, sem mexer na borda esquerda
            if (panel != null)
            {
                float extra = step * (count - have);
                panel.sizeDelta += new Vector2(extra, 0f);
                panel.anchoredPosition += new Vector2(extra / 2f, 0f);
                foreach (RectTransform child in panel) child.anchoredPosition -= new Vector2(extra / 2f, 0f);
                var title = panel.Find("InventarioTitulo");
                if (title != null && title.GetComponent<Text>() != null)
                {
                    title.GetComponent<Text>().text = "ARMAS · TAB / 1 2 3 4";
                    ((RectTransform)title).sizeDelta += new Vector2(extra, 0f);
                }
            }
        }

        /// <summary>Corações extras pegos na fase: cria mais ícones na barra, seguindo a fileira.</summary>
        void EnsureHearts()
        {
            if (hearts == null || hearts.Length == 0 || hearts.Length >= RunState.MaxHealth) return;
            var list = new System.Collections.Generic.List<Image>(hearts);
            var last = hearts[hearts.Length - 1];
            if (last == null) return;
            float step = hearts.Length > 1 && hearts[hearts.Length - 2] != null
                ? last.rectTransform.anchoredPosition.x - hearts[hearts.Length - 2].rectTransform.anchoredPosition.x
                : last.rectTransform.sizeDelta.x + 2f;
            while (list.Count < RunState.MaxHealth)
            {
                var img = Instantiate(last, last.transform.parent);
                img.name = $"Coracao{list.Count + 1}";
                img.rectTransform.anchoredPosition = last.rectTransform.anchoredPosition + new Vector2(step * (list.Count - hearts.Length + 1), 0f);
                list.Add(img);
            }
            hearts = list.ToArray();
        }

        void Refresh()
        {
            EnsureHearts();
            if (hearts != null)
                for (int i = 0; i < hearts.Length; i++)
                    if (hearts[i] != null)
                    {
                        // as cenas já montadas têm mais corações que a vida máxima: os de sobra somem
                        hearts[i].enabled = i < RunState.MaxHealth;
                        hearts[i].sprite = i < RunState.Health ? heartFull : heartEmpty;
                        hearts[i].color = Color.white;
                    }
            if (seivaText != null) seivaText.text = RunState.Seiva.ToString("00");
            if (conchasText != null) conchasText.text = RunState.Conchas.ToString("00000");
            if (subweaponIcon != null)
            {
                var s = WeaponSprite(RunState.Equipped);
                subweaponIcon.sprite = s;
                subweaponIcon.enabled = s != null;
            }
            if (subweaponCost != null)
                subweaponCost.text = RunState.Equipped == Subweapon.Nenhuma ? "SEM ARMA" : "-" + RunState.Cost(RunState.Equipped) + " SEIVA";
            if (subweaponName != null)
                subweaponName.text = RunState.Equipped == Subweapon.Nenhuma ? "" : RunState.Equipped.ToString().ToUpperInvariant();

            for (int i = 0; slotIcons != null && i < slotIcons.Length; i++)
            {
                var w = (Subweapon)(i + 1);
                bool owned = RunState.Has(w), on = owned && RunState.Equipped == w;
                if (slotIcons[i] != null)
                {
                    slotIcons[i].sprite = WeaponSprite(w);
                    slotIcons[i].enabled = owned && slotIcons[i].sprite != null;
                    slotIcons[i].color = on ? Color.white : new Color(1f, 1f, 1f, 0.45f);
                }
                if (slotFrames != null && i < slotFrames.Length && slotFrames[i] != null)
                    slotFrames[i].color = on ? slotSelected : new Color(1f, 1f, 1f, owned ? 0.7f : 0.3f);
                if (slotNames != null && i < slotNames.Length && slotNames[i] != null)
                    slotNames[i].color = on ? slotSelected : new Color(1f, 1f, 1f, owned ? 0.85f : 0.3f);
            }

            if (RunState.Equipped != shownWeapon)
            {
                shownWeapon = RunState.Equipped;
                if (subweaponIcon != null && isActiveAndEnabled) StartCoroutine(Pop(subweaponIcon.rectTransform));
            }
        }

        Sprite WeaponSprite(Subweapon w)
        {
            int i = (int)w;
            var s = subweaponSprites != null && i < subweaponSprites.Length ? subweaponSprites[i] : null;
            // cenas montadas antes do amuleto não têm o ícone dele no HUD
            if (s == null && w == Subweapon.Amuleto)
            {
                if (amuletoIcon == null) amuletoIcon = Resources.Load<Sprite>("Iracema/Icones/amuleto");
                s = amuletoIcon;
            }
            return s;
        }

        /// <summary>O ícone "salta" ao trocar de subarma.</summary>
        IEnumerator Pop(RectTransform rt)
        {
            for (float t = 0f; t < 0.2f; t += Time.unscaledDeltaTime)
            {
                rt.localScale = Vector3.one * Mathf.Lerp(1.45f, 1f, t / 0.2f);
                yield return null;
            }
            rt.localScale = Vector3.one;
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

        public static void FlashDamage()
        {
            if (instance == null || instance.damageFlash == null) return;
            instance.StartCoroutine(instance.Flash());
        }

        IEnumerator Flash()
        {
            for (float t = 0f; t < 0.3f; t += Time.unscaledDeltaTime)
            {
                damageFlash.color = new Color(0.8f, 0f, 0f, 0.35f * (1f - t / 0.3f));
                yield return null;
            }
            damageFlash.color = Color.clear;
        }

        public static void ShowDeath(bool show)
        {
            if (instance == null || instance.deathGroup == null) return;
            instance.StartCoroutine(instance.Fade(instance.deathGroup, show ? 1f : 0f, show ? 0.5f : 0.3f));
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
