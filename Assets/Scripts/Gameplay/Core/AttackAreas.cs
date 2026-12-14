using System;
using System.Numerics;

namespace Echoborne.Gameplay
{
    // Daire dışındaki saldırı alanları (daire: SlamArea). Yerdeki işaret aynı ölçülerle çizilir.
    public static class AttackAreas
    {
        // önündeki daire dilimi: kol savurma. halfAngle: ortadan iki yana (derece)
        public static bool Sector(Vector2 position, Vector2 forward, float radius, float halfAngle, Vector2 target)
        {
            Vector2 to = target - position;
            float d = to.Length();
            if (d > radius)
                return false;
            float f = forward.Length();
            if (d < 1e-4f || f < 1e-4f)
                return true;
            float cos = Vector2.Dot(to, forward) / (d * f);
            return cos >= (float)Math.Cos(Math.Min(180f, halfAngle) * Math.PI / 180.0);
        }
    }

    // Hedefi kovalayan nokta (boss'un göz lavı): her adımda hedefe en çok step kadar yaklaşır, atandan near…far uzakta kalır.
    public static class ChasePath
    {
        public static Vector2 Step(Vector2 at, Vector2 target, Vector2 origin, float near, float far, float step)
        {
            Vector2 goal = Ring(target, origin, near, far, at), to = goal - at;
            float d = to.Length();
            return Ring(d <= step ? goal : at + to * (step / d), origin, near, far, goal);
        }

        // origin çevresindeki halkada p'ye en yakın nokta; p tam ortadaysa aside yönünde
        private static Vector2 Ring(Vector2 p, Vector2 origin, float near, float far, Vector2 aside)
        {
            Vector2 d = p - origin;
            float r = d.Length();
            if (r < 1e-4f)
            {
                d = aside - origin;
                r = d.Length();
                if (r < 1e-4f)
                    return origin + new Vector2(0f, -near);
                return origin + d * (near / r);
            }
            return r < near ? origin + d * (near / r) : r > far ? origin + d * (far / r) : p;
        }
    }

    // Fırlatılan lav topunun yolu: düz gider gibi ilerler, apex kadar yükselip iner.
    public static class LobPath
    {
        public static Vector3 At(Vector3 from, Vector3 to, float apex, float t)
        {
            t = Math.Max(0f, Math.Min(1f, t));
            Vector3 p = Vector3.Lerp(from, to, t);
            p.Y += apex * 4f * t * (1f - t);
            return p;
        }
    }
}
