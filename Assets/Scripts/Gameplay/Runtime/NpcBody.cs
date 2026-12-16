using UnityEngine;

namespace Echoborne.Gameplay
{
    // Köylünün hareketi: Bekle döner, sırası gelince Konus'a yumuşakça geçer. Ayaktaki, yaklaşan oyuncuya gövdesi ve
    // başıyla döner. Oturanda Konus yalnız belden yukarısını oynatır: klip kalçayı kaldırıyor, tabure boş kalırdı.
    public class NpcBody : MonoBehaviour
    {
        [SerializeField] private Animation anim;
        [SerializeField] private string speaker = "Demirci";
        [SerializeField] private bool seated;
        [SerializeField] private Transform spine;
        [SerializeField] private float upright;            // oturanın belini doğrultur: klipte yüzü masaya giriyordu
        [SerializeField] private Transform head;
        [SerializeField] private Transform turner;         // dönen görünüş
        [SerializeField] private Transform[] feet;         // ayak bilekleri
        [SerializeField] private float footPitch;          // oturuşta ayak ucunu kaldırır (derece): klipte topuk havada kalıyordu
        [SerializeField] private float noticeRange = 5f;
        [SerializeField] private float bodyTurn = 35f, headTurn = 40f;   // en çok (derece)

        private const float Blend = 0.35f;

        private AnimationState idle, talk;
        private Transform player;
        private float bodyYaw, headYaw, bodySpeed, headSpeed, rest;
        private bool talking;
        private Transform[] back;                          // Spine, Spine1, Spine2
        private Quaternion[] straight;
        private Quaternion[] pitched;                      // ayağa son yazılan dönüş

        public string Speaker { get { return speaker; } }
        public bool Talking { get { return talking; } }
        public bool Playing { get { return anim.isPlaying; } }
        public float IdleTime { get { return idle.normalizedTime; } }

        private void Awake()
        {
            idle = anim["Bekle"];
            talk = anim["Konus"];
            idle.wrapMode = talk.wrapMode = WrapMode.Loop;
            talk.layer = 1;
            if (seated)
                talk.AddMixingTransform(spine);
            // klip başlamadan bel dimdik durur
            back = new[] { spine, Child(spine), Child(Child(spine)) };
            straight = new Quaternion[back.Length];
            for (int i = 0; i < back.Length; i++)
                straight[i] = back[i].localRotation;
            anim.Play("Bekle");
            // hepsi aynı anda kıpırdamasın: farklı an, azıcık farklı hız
            idle.normalizedTime = Random.value;
            idle.speed = Random.Range(0.9f, 1.08f);
            rest = turner.localEulerAngles.y;
        }

        private static Transform Child(Transform bone)
        {
            foreach (Transform c in bone)
                if (c.name.Contains("Spine"))
                    return c;
            return bone;
        }

        private void Start()
        {
            PlayerController p = FindAnyObjectByType<PlayerController>();
            player = p != null ? p.transform : null;
        }

        private void Update()
        {
            bool want = DialogueBox.Speaker == speaker;
            if (want == talking)
                return;
            talking = want;
            if (want)
            {
                talk.time = talk.length * Random.Range(0.05f, 0.25f);
                anim.Blend("Konus", 1f, Blend);
            }
            else
                anim.Blend("Konus", 0f, Blend);
        }

        // klip kareyi yazdıktan sonra
        private void LateUpdate()
        {
            if (upright > 0f)
                for (int i = 0; i < back.Length; i++)
                    back[i].localRotation = Quaternion.Slerp(back[i].localRotation, straight[i], upright);
            if (footPitch != 0f && feet != null)
            {
                if (pitched == null)
                    pitched = new Quaternion[feet.Length];
                for (int i = 0; i < feet.Length; i++)
                {
                    if (feet[i].localRotation == pitched[i])
                        continue;   // klip bu kare yazmadı (oyun durmuş): ayak zaten döndürülmüş, üst üste binmesin
                    feet[i].Rotate(turner.right, -footPitch, Space.World);
                    pitched[i] = feet[i].localRotation;
                }
            }
            if (seated || player == null)
                return;
            Vector3 d = player.position - transform.position;
            float want = 0f;
            if (d.x * d.x + d.z * d.z < noticeRange * noticeRange)
                want = Mathf.DeltaAngle(transform.eulerAngles.y + rest, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg);
            if (Mathf.Abs(want) > 120f)
                want = 0f;   // arkasına geçene dönmez
            float body = Mathf.Clamp(want, -bodyTurn, bodyTurn);
            bodyYaw = Mathf.SmoothDamp(bodyYaw, body, ref bodySpeed, 0.5f);
            headYaw = Mathf.SmoothDamp(headYaw, Mathf.Clamp(want - bodyYaw, -headTurn, headTurn), ref headSpeed, 0.28f);
            turner.localRotation = Quaternion.Euler(0f, rest + bodyYaw, 0f);
            head.Rotate(Vector3.up, headYaw, Space.World);
        }
    }
}
