using System.Collections.Generic;
using UnityEngine;
using NVector2 = System.Numerics.Vector2;

namespace Echoborne.Gameplay
{
    // Önden ve yukarıdan eğik bakan kamera. Düşman yokken oyuncuya, varken oyuncu ile
    // yakın düşmanların arasına bakar; açıklık büyüdükçe geri çekilir. Hepsi yumuşak geçer.
    [RequireComponent(typeof(Camera))]
    [DefaultExecutionOrder(-200)]   // sarsıntı, fareyle nişan okunmadan geri alınır
    public class CameraRig : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private float pitch = 40f;
        [SerializeField] private float fieldOfView = 40f;
        [SerializeField] private float focusHeight = 1f;
        [SerializeField] private float focusSmoothTime = 0.25f;
        [SerializeField] private float distanceSmoothTime = 0.45f;
        [SerializeField] private float moveLead = 0.12f; // yürüme yönüne hafif önden bakış
        [SerializeField] private CameraFramingSettings framing = CameraFramingSettings.Default;

        private readonly List<NVector2> enemyPositions = new List<NVector2>();
        private Vector3 focus;
        private Vector3 focusVelocity;
        private float distance;
        private float distanceVelocity;
        private PlayerController player;
        private float yaw, yawVelocity;
        private readonly ShakeModel shake = new ShakeModel(2.6f);
        private Vector3 shakeOffset;
        private bool shaken;

        private const float ShakeReach = 0.22f;                    // en ağır darbede kayma (m)
        public static float ShakeScale { get; set; } = 1f;         // ayar menüsü bağlanabilir; 0 = kapalı
        public Vector3 ShakeOffset { get { return shakeOffset; } }   // son çizilen karedeki kayma
        public void Shake(float trauma) { shake.Add(trauma); }

        public float Yaw { get; set; }        // yana dönüş (derece); yan duvardaki kapı açılırken görünsün diye
        public Transform Target { get { return target; } set { target = value; Snap(); } }

        // hedefi değiştirir, kamera yumuşakça kayar (Target ise anında oturur)
        public void Follow(Transform t)
        {
            target = t;
            player = t != null ? t.GetComponent<PlayerController>() : null;
        }
        public int EngagedCount { get; private set; }

        private void Start()
        {
            GetComponent<Camera>().fieldOfView = fieldOfView;
            if (target != null)
                player = target.GetComponent<PlayerController>();
            Snap();
        }

        private void Update()
        {
            if (shaken)
                transform.position -= shakeOffset;
            shaken = false;
        }

        private void LateUpdate()
        {
            if (target == null)
                return;
            if (Time.deltaTime <= 0f)
            {
                // oyun durdu: kamera yerinde kalır (SmoothDamp sıfır sürede hızı NaN yapar)
                transform.position += shakeOffset;
                shaken = true;
                return;
            }

            CameraFrame frame = ComputeFrame();
            EngagedCount = frame.EngagedCount;
            Vector3 lead = player != null ? player.PlanarVelocity * moveLead : Vector3.zero;
            Vector3 wantFocus = new Vector3(frame.Focus.X, target.position.y + focusHeight, frame.Focus.Y) + lead;

            focus = Vector3.SmoothDamp(focus, wantFocus, ref focusVelocity, focusSmoothTime);
            distance = Mathf.SmoothDamp(distance, frame.Distance, ref distanceVelocity, distanceSmoothTime);
            yaw = Mathf.SmoothDamp(yaw, Yaw, ref yawVelocity, 0.6f);
            Apply();

            shake.Tick(Time.deltaTime);
            float reach = shake.Strength * ShakeReach * ShakeScale, t = Time.time * 24f;
            shakeOffset = transform.right * ((Mathf.PerlinNoise(t, 0.3f) - 0.5f) * 2f * reach)
                + transform.up * ((Mathf.PerlinNoise(0.7f, t) - 0.5f) * 2f * reach);
            transform.position += shakeOffset;
            shaken = true;
        }

        private CameraFrame ComputeFrame()
        {
            enemyPositions.Clear();
            IReadOnlyList<Damageable> all = Damageable.All;
            for (int i = 0; i < all.Count; i++)
            {
                Damageable d = all[i];
                if (d.Team == Team.Enemy && !d.IsDead)
                    enemyPositions.Add(new NVector2(d.transform.position.x, d.transform.position.z));
            }
            NVector2 p = new NVector2(target.position.x, target.position.z);
            return CameraFraming.Compute(p, enemyPositions, framing);
        }

        private void Snap()
        {
            if (target == null)
                return;
            CameraFrame frame = ComputeFrame();
            focus = new Vector3(frame.Focus.X, target.position.y + focusHeight, frame.Focus.Y);
            distance = frame.Distance;
            focusVelocity = Vector3.zero;
            distanceVelocity = 0f;
            Apply();
        }

        private void Apply()
        {
            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            transform.SetPositionAndRotation(focus - rotation * Vector3.forward * distance, rotation);
        }
    }
}
