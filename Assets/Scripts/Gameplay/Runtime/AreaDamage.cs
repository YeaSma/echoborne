using System;
using UnityEngine;
using NVector2 = System.Numerics.Vector2;

namespace Echoborne.Gameplay
{
    // Yerdeki bir alanın içindeki oyunculara hasar. Vuran golem bu arada ölmüş olabilir (havadaki top yine düşer).
    public static class AreaDamage
    {
        public static int Apply(Golem source, float damage, Func<NVector2, bool> inside)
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
                if (d.TakeDamage(damage, source != null ? source.transform.position : p) > 0f)
                {
                    hits++;
                    if (source != null) source.CountHit();
                }
            }
            return hits;
        }
    }
}
