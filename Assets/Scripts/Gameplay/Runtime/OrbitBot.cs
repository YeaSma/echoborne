using UnityEngine;

namespace Echoborne.Gameplay
{
    // En yakın düşmanın çevresinde dönüp durmadan vuran bot: oyunu kolaylaştıran oyuncu davranışı.
    // Zorluk ölçümünde ve eğitimde rakip olarak kullanılır; oyuncuyu insanla aynı girişten sürer, kaçınma bilmez.
    [RequireComponent(typeof(ScriptedPlayerInput))]
    public class OrbitBot : MonoBehaviour
    {
        public float Gap = 1.3f;              // düşmanın gövdesiyle arasında bıraktığı uzaklık (m)
        [Range(0f, 1f)] public float Speed = 1f;
        public bool Clockwise;
        public bool Attacks = true;

        private ScriptedPlayerInput input;

        private void Awake() { input = GetComponent<ScriptedPlayerInput>(); }

        private void Update()
        {
            Damageable foe = Nearest();
            input.HasAim = foe != null;
            if (foe == null)
            {
                input.Move = Vector2.zero;
                return;
            }
            input.AimPoint = foe.transform.position;
            Vector3 to = foe.transform.position - transform.position;
            to.y = 0f;
            CharacterController body = foe.GetComponent<CharacterController>();
            float off = to.magnitude - Gap - (body != null ? body.radius : 0.5f);
            Vector3 ahead = to.normalized, side = Vector3.Cross(Vector3.up, ahead) * (Clockwise ? 1f : -1f);
            Vector3 way = (side + ahead * Mathf.Clamp(off * 2f, -3f, 3f)).normalized * Speed;
            input.Move = new Vector2(way.x, way.z);
            if (Attacks && off < 0.6f)
                input.PressAttack();
        }

        private Damageable Nearest()
        {
            Damageable best = null;
            float bestD = float.MaxValue;
            foreach (Damageable d in Damageable.All)
            {
                if (d.IsDead || d.Team == Team.Player)
                    continue;
                float dd = (d.transform.position - transform.position).sqrMagnitude;
                if (dd < bestD) { bestD = dd; best = d; }
            }
            return best;
        }
    }
}
