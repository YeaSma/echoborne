using System.Numerics;

namespace Echoborne.Gameplay
{
    // Golemin yere vuruşu bir alan saldırısıdır: yumruğun indiği nokta (golemin önünde) merkezli
    // bir dairenin içindeki herkes hasar alır. Yürüyerek kaçmak zor, atılmayla (hasarsız) kaçılır.
    public static class SlamArea
    {
        public static Vector2 Center(Vector2 position, Vector2 forward, float offset)
        {
            float len = forward.Length();
            if (len < 1e-5f)
                return position;
            return position + forward / len * offset;
        }

        public static bool Hits(Vector2 position, Vector2 forward, float offset, float radius, Vector2 target)
        {
            return Vector2.DistanceSquared(Center(position, forward, offset), target) <= radius * radius;
        }
    }
}
