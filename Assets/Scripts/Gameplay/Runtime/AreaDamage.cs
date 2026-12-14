using System;
using UnityEngine;
using NVector2 = System.Numerics.Vector2;

namespace Echoborne.Gameplay
{
    // Yerdeki bir alanın içindeki oyunculara hasar. Vuran golem bu arada ölmüş olabilir (havadaki top yine düşer).
    public static class AreaDamage
    {
        // isabet cast'in hanesine yazılır
        public static int Apply(AttackCast cast, float damage, Func<NVector2, bool> inside)
        {
            int hits = 0;
            var all = Damageable.All;
            for (int i = all.Count - 1; i >= 0; i--)
            {
                Damageable d = all[i];
                if (d == null || d.IsDead || d.Team != Team.Player)
                    continue;
                Vector3 p = d.transform.position;
                if (!inside(new NVector2(p.x, p.z)))
                    continue;
                float dealt = d.TakeDamage(damage, cast.By != null ? cast.By.transform.position : p);
                if (dealt > 0f)
                {
                    hits++;
                    cast.AddHit(dealt);
                }
            }
            return hits;
        }
    }
}
