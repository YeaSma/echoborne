using System;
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

    // Yürümeye yön veren potansiyel tabanlı şekillendirme (Ng ve ark. 1999; Lab'daki rakip ajanla aynı yöntem; Emre, 2026-12-14: "başla").
    // Φ(s) = −k × (hazır saldırıların menziline en kısa uzaklık). Geçiş ödülüne γΦ(s') − Φ(s) eklenir: en iyi politikayı
    // değiştirmez, yalnız "hazır saldırının menziline gir" yönünü erken öğretir. Bota karşı "bekle, oyuncu gelir" alışkanlığı
    // insan oyuncuda golemi uzakta bırakıyordu.
    public static class GolemShaping
    {
        public const float PerMetre = 0.1f;
        public const float Cap = 15f;
        public const float ReadyBelow = 0.02f;   // bekleme süresi bunun altındaysa saldırı hazır sayılır

        public static float Potential(in GolemSenses s)
        {
            float d = GolemObservation.Distance(s);
            float best = float.MaxValue;
            for (int k = 0; k < s.SlotsUsed && k < GolemLayout.SlotCount; k++)
            {
                if (s.SlotMin == null || s.SlotMax == null || s.SlotCooldown == null || float.IsNaN(s.SlotMin[k]))
                    continue;
                bool ready = s.SlotCooldown[k] <= ReadyBelow || (k == 0 && s.CanChain);
                if (!ready)
                    continue;
                best = Math.Min(best, GolemObservation.Outside(GolemObservation.SlotRange(s, k, d), s.SlotMin[k], s.SlotMax[k]));
            }
            return best == float.MaxValue ? 0f : -PerMetre * Math.Min(best, Cap);
        }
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
    //  - Her geçişe şekillendirme eklenir: γΦ(s') − Φ(s); bitişte Φ(s') = 0.
    // DQN sırasız örnekler: geçişlerin belleğe giriş sırası önemli değil.
    public class GolemTransitions
    {
        private sealed class PendingAttack
        {
            public float[] State;
            public float Potential;
            public int Action;
            public float Reward;
            public int Hits;
            public float[] Next;
            public float NextPotential;
            public bool Closed;
        }

        private readonly IExperienceSink sink;
        private readonly float gamma;
        private readonly Dictionary<int, PendingAttack> pending = new Dictionary<int, PendingAttack>();
        private readonly List<int> scratch = new List<int>();

        private float[] openState;
        private float openPotential;
        private int openAction;
        private float openReward;
        private int openLeads = -1;   // açık karar bu saldırının nişanını kaydırıyorsa onun numarası
        private bool dead;

        public int Written { get; private set; }

        public GolemTransitions(IExperienceSink sink, float gamma = 0.97f)
        {
            this.sink = sink;
            this.gamma = gamma;
        }

        // potential: bu durumun Φ'si (GolemShaping.Potential); leadsCast: karar kovalayan saldırının nişanını yönlendiriyorsa o saldırının numarası
        public void Decide(float[] state, int action, DecisionKind kind, int castNumber = -1, int leadsCast = -1, float potential = 0f)
        {
            if (dead)
                return;
            CloseOpen(state, potential, false);
            scratch.Clear();
            foreach (var kv in pending)
                if (kv.Value.Next == null)
                {
                    kv.Value.Next = state;
                    kv.Value.NextPotential = potential;
                    if (kv.Value.Closed)
                        scratch.Add(kv.Key);
                }
            Flush(false);

            if (kind == DecisionKind.AttackStarted)
            {
                pending[castNumber] = new PendingAttack { State = state, Potential = potential, Action = action };
                return;
            }
            openState = state;
            openPotential = potential;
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
            CloseOpen(finalState, 0f, true);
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

        private void CloseOpen(float[] next, float nextPotential, bool done)
        {
            if (openState == null)
                return;
            Write(openState, openAction, openReward + Shape(openPotential, nextPotential, done), next, done);
            openState = null;
            openLeads = -1;
        }

        private void Flush(bool done)
        {
            for (int i = 0; i < scratch.Count; i++)
            {
                PendingAttack p = pending[scratch[i]];
                pending.Remove(scratch[i]);
                Write(p.State, p.Action, p.Reward + Shape(p.Potential, p.NextPotential, done), p.Next, done);
            }
            scratch.Clear();
        }

        private float Shape(float phi, float nextPhi, bool done)
        {
            return (done ? 0f : gamma * nextPhi) - phi;
        }

        private void Write(float[] s, int a, float r, float[] s2, bool done)
        {
            sink.Remember(s, a, r, s2, done);
            Written++;
        }
    }
}
