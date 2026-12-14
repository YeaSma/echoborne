using System.Collections.Generic;

namespace Echoborne.AI
{
    // Ödül: oyuncuya vurabilmek (Emre, 2026-12-14). Isabet hasarla orantılı artı, ıska küçük eksi, boşa giden aksiyon daha küçük eksi.
    public static class GolemReward
    {
        public const float PerDamage = 0.1f;    // 14 hasarlık vuruş +1,4
        public const float Miss = -0.15f;       // saldırı kapandı, hiç değmedi (-0,3 atılan bota karşı golemi pasifleştiriyordu)
        public const float Wasted = -0.1f;      // yuva boş, bekleme dolmadı ya da başka saldırı sürüyor

        public static float Hit(float damage) { return damage * PerDamage; }
    }

    public enum DecisionKind
    {
        Move,          // yürüme, durma ya da (saldırı sürerken) nişan kaydırma
        Wasted,        // seçilen saldırı başlamadı
        AttackStarted  // saldırı başladı; geçişi saldırı kapanınca yazılır
    }

    public interface IExperienceSink
    {
        void Remember(float[] state, int action, float reward, float[] nextState, bool done);
    }

    // Bir golemin karar geçişlerini kurar. Saldırının sonucu ~1–5 sn sonra gelir ve o arada yeni kararlar alınır:
    //  - Yürüme ve boşa giden aksiyonun geçişi sonraki kararda yazılır (s, a, r, s').
    //  - Saldırının geçişi, s' sonraki kararda öğrenilip saldırı da kapanınca yazılır; ödülü o saldırının isabetleri ya da ıska.
    //  - Kovalayan lav akarken nişan kaydıran kararlar, akış sırasındaki isabetlerin ödülünü alır (yönlendirmeyi öğrensin).
    // DQN sırasız örnekler: geçişlerin belleğe giriş sırası önemli değil.
    public class GolemTransitions
    {
        private sealed class PendingAttack
        {
            public float[] State;
            public int Action;
            public float Reward;
            public int Hits;
            public float[] Next;
            public bool Closed;
        }

        private readonly IExperienceSink sink;
        private readonly Dictionary<int, PendingAttack> pending = new Dictionary<int, PendingAttack>();
        private readonly List<int> scratch = new List<int>();

        private float[] openState;
        private int openAction;
        private float openReward;
        private int openLeads = -1;   // açık karar bu saldırının nişanını kaydırıyorsa onun numarası
        private bool dead;

        public int Written { get; private set; }

        public GolemTransitions(IExperienceSink sink) { this.sink = sink; }

        // leadsCast: karar kovalayan saldırının nişanını yönlendiriyorsa o saldırının numarası, yoksa -1
        public void Decide(float[] state, int action, DecisionKind kind, int castNumber = -1, int leadsCast = -1)
        {
            if (dead)
                return;
            CloseOpen(state, false);
            scratch.Clear();
            foreach (var kv in pending)
                if (kv.Value.Next == null)
                {
                    kv.Value.Next = state;
                    if (kv.Value.Closed)
                        scratch.Add(kv.Key);
                }
            Flush(false);

            if (kind == DecisionKind.AttackStarted)
            {
                pending[castNumber] = new PendingAttack { State = state, Action = action };
                return;
            }
            openState = state;
            openAction = action;
            openReward = kind == DecisionKind.Wasted ? GolemReward.Wasted : 0f;
            openLeads = leadsCast;
        }

        // saldırı oyuncuya değdi
        public void Landed(int castNumber, float damage)
        {
            if (dead)
                return;
            float r = GolemReward.Hit(damage);
            PendingAttack p;
            bool known = pending.TryGetValue(castNumber, out p);
            if (known)
                p.Hits++;
            if (openState != null && openLeads == castNumber)
                openReward += r;       // nişanı o an yönlendiren karar ödüllenir
            else if (known)
                p.Reward += r;
        }

        // saldırının hareketi bitti ve son mermisi düştü
        public void Closed(int castNumber)
        {
            PendingAttack p;
            if (dead || !pending.TryGetValue(castNumber, out p))
                return;
            p.Closed = true;
            if (p.Hits == 0)
                p.Reward += GolemReward.Miss;
            if (p.Next != null)
            {
                scratch.Clear();
                scratch.Add(castNumber);
                Flush(false);
            }
        }

        // golem öldü: açık kalan her şey son durumla, bitiş olarak yazılır; sonra gelen haberler yok sayılır
        public void Die(float[] finalState)
        {
            if (dead)
                return;
            CloseOpen(finalState, true);
            scratch.Clear();
            foreach (var kv in pending)
            {
                if (kv.Value.Next == null)
                    kv.Value.Next = finalState;
                if (!kv.Value.Closed && kv.Value.Hits == 0)
                    kv.Value.Reward += GolemReward.Miss;
                scratch.Add(kv.Key);
            }
            Flush(true);
            dead = true;
        }

        public int PendingCount { get { return pending.Count; } }

        private void CloseOpen(float[] next, bool done)
        {
            if (openState == null)
                return;
            Write(openState, openAction, openReward, next, done);
            openState = null;
            openLeads = -1;
        }

        private void Flush(bool done)
        {
            for (int i = 0; i < scratch.Count; i++)
            {
                PendingAttack p = pending[scratch[i]];
                pending.Remove(scratch[i]);
                Write(p.State, p.Action, p.Reward, p.Next, done);
            }
            scratch.Clear();
        }

        private void Write(float[] s, int a, float r, float[] s2, bool done)
        {
            sink.Remember(s, a, r, s2, done);
            Written++;
        }
    }
}
