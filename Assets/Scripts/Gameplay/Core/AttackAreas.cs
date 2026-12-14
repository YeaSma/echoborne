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

        // önünde from…to arası uzanan şerit: lav hüzmesi
        public static bool Strip(Vector2 position, Vector2 forward, float from, float to, float halfWidth, Vector2 target)
        {
            float f = forward.Length();
            if (f < 1e-4f)
                return false;
            Vector2 d = target - position;
            float along = Vector2.Dot(d, forward) / f;
            float side = Math.Abs(d.X * forward.Y - d.Y * forward.X) / f;
            return along >= from && along <= to && side <= halfWidth;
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
