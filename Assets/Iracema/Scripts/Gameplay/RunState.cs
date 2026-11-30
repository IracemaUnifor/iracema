using System;
using System.Collections.Generic;
using UnityEngine;

namespace Iracema
{
    public enum Subweapon { Nenhuma, Arco, Faca, Tocha, Amuleto }

    /// <summary>
    /// Estado da jornada durante uma fase: vida, Seiva, conchas e a pilha de subarmas.
    /// A subarma equipada é sempre o topo da pilha (a última coletada), como no GDD:
    /// "trocar de subarma ocorre ao coletar o item correspondente". O inventário
    /// (<see cref="Select"/>/<see cref="Cycle"/>) troca levando a escolhida para o topo.
    /// </summary>
    public static class RunState
    {
        /// <summary>Vida com que toda fase começa: depende da dificuldade (8, 6 ou 5 corações).</summary>
        public static int BaseMaxHealth => Dificuldade.CoracoesIniciais;
        /// <summary>Máximo de corações extras que dá para juntar numa fase (5 + 5 = 10).</summary>
        public const int MaxExtraHearts = 5;
        /// <summary>Corações extras pegos ao longo da fase: somam aos 5 do começo.</summary>
        public static int ExtraHearts { get; private set; }
        public static int MaxHealth => BaseMaxHealth + ExtraHearts;
        public const int MaxSeiva = 99;

        public static int Health { get; private set; } = MaxHealth;
        public static int Seiva { get; private set; }
        public static int Conchas { get; private set; }

        static readonly Stack<Subweapon> subweapons = new Stack<Subweapon>();

        /// <summary>Último ponto de retorno (checkpoint) alcançado na fase.</summary>
        public static Vector2 Checkpoint;

        public static event Action Changed;

        public static Subweapon Equipped => subweapons.Count > 0 ? subweapons.Peek() : Subweapon.Nenhuma;
        public static bool Has(Subweapon w) => subweapons.Contains(w);

        /// <summary>Custo em Seiva de cada subarma (GDD: o uso consome Seiva).</summary>
        public static int Cost(Subweapon w) => w switch
        {
            Subweapon.Arco => 1,
            Subweapon.Faca => 2,
            Subweapon.Tocha => 2,
            Subweapon.Amuleto => 5,
            _ => 0,
        };

        /// <summary>Começa a fase com vida cheia e o progresso salvo.</summary>
        public static void BeginPhase(Vector2 spawn)
        {
            ExtraHearts = 0;
            Health = MaxHealth;
            Seiva = SaveSystem.SavedSeiva;
            Conchas = SaveSystem.SavedConchas;
            subweapons.Clear();
            foreach (var s in SaveSystem.SavedSubarmas.Split(','))
                if (Enum.TryParse(s, out Subweapon w) && w != Subweapon.Nenhuma) subweapons.Push(w);
            Checkpoint = spawn;
            Changed?.Invoke();
        }

        public static void Save(string sceneName)
        {
            var list = new List<Subweapon>(subweapons);
            list.Reverse(); // base -> topo
            SaveSystem.SaveProgress(sceneName, Seiva, Conchas, string.Join(",", list));
        }

        public static void Damage(int amount)
        {
            Health = Mathf.Max(0, Health - amount);
            Changed?.Invoke();
        }

        public static void Heal(int amount)
        {
            Health = Mathf.Min(MaxHealth, Health + amount);
            Changed?.Invoke();
        }

        /// <summary>Coração coletável: um coração a mais na barra (até <see cref="MaxExtraHearts"/>) e cura.
        /// Com a barra já no máximo, só cura.</summary>
        public static void AddHeart(int amount = 1)
        {
            ExtraHearts = Mathf.Min(MaxExtraHearts, ExtraHearts + amount);
            Health = Mathf.Min(MaxHealth, Health + amount);
            Changed?.Invoke();
        }

        public static void RestoreHealth()
        {
            Health = MaxHealth;
            Changed?.Invoke();
        }

        /// <summary>Volta a Seiva para a gravada no último save (tocha/checkpoint ou pausa).</summary>
        public static void RestoreSeivaFromSave()
        {
            Seiva = Mathf.Clamp(SaveSystem.SavedSeiva, 0, MaxSeiva);
            Changed?.Invoke();
        }

        public static void AddSeiva(int amount)
        {
            Seiva = Mathf.Clamp(Seiva + amount, 0, MaxSeiva);
            Changed?.Invoke();
        }

        public static bool SpendSeiva(int amount)
        {
            if (Seiva < amount) return false;
            Seiva -= amount;
            Changed?.Invoke();
            return true;
        }

        public static void AddConchas(int amount)
        {
            Conchas = Mathf.Min(99999, Conchas + amount);
            Changed?.Invoke();
        }

        /// <summary>Empilha a subarma coletada; se já estava na pilha, ela volta para o topo.</summary>
        public static void Collect(Subweapon w)
        {
            if (w == Subweapon.Nenhuma) return;
            MoveToTop(w);
            Changed?.Invoke();
        }

        /// <summary>Inventário: equipa uma subarma que já está na pilha (ela sobe para o topo).</summary>
        public static bool Select(Subweapon w)
        {
            if (w == Equipped || !subweapons.Contains(w)) return false;
            MoveToTop(w);
            Changed?.Invoke();
            return true;
        }

        /// <summary>Equipa a próxima (dir = 1) ou a anterior (dir = -1) subarma que a Iracema tem, na ordem do enum.</summary>
        public static bool Cycle(int dir)
        {
            int n = Enum.GetValues(typeof(Subweapon)).Length;
            int i = (int)Equipped;
            for (int step = 1; step < n; step++)
            {
                var w = (Subweapon)(((i + dir * step) % n + n) % n);
                if (w != Subweapon.Nenhuma && subweapons.Contains(w)) return Select(w);
            }
            return false;
        }

        static void MoveToTop(Subweapon w)
        {
            if (subweapons.Contains(w))
            {
                var keep = new List<Subweapon>(subweapons); // topo -> base
                keep.Remove(w);
                keep.Reverse();
                subweapons.Clear();
                foreach (var k in keep) subweapons.Push(k);
            }
            subweapons.Push(w);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            ExtraHearts = 0;
            Health = MaxHealth;
            Seiva = 0;
            Conchas = 0;
            subweapons.Clear();
            Changed = null;
        }
    }
}
