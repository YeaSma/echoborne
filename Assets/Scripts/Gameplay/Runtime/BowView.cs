using UnityEngine;

namespace Echoborne.Gameplay
{
    // Yayın ipi ve elde gerilen ok. Yayın kendi ipi yoktur: uçlardaki düğümler arasında ruhtan bir çizgi çizilir,
    // gerilirken ortası ruh eline gider, bırakınca düz durur (kısacık titrer).
    [DefaultExecutionOrder(110)]   // gövde belini büktükten sonra
    public class BowView : MonoBehaviour
    {
        private const float CatchTime = 0.04f, QuiverTime = 0.22f, Quiver = 0.07f;

        [SerializeField] private Transform upperTip;
        [SerializeField] private Transform lowerTip;
        [SerializeField] private Transform hand;        // ruh eli
        [SerializeField] private Transform arrow;       // eldeki ok; kirişten yayın kabzasına uzanır
        [SerializeField] private LineRenderer line;

        private float pull, loosedAt = -10f;
        private bool drawn;

        public bool Drawn
        {
            get { return drawn; }
            set
            {
                if (drawn && !value)
                    loosedAt = Time.time;
                drawn = value;
            }
        }

        public Vector3 Nock { get; private set; }       // ipin ortası (dünya)

        private void OnEnable()
        {
            pull = 0f;
            drawn = false;
            Refresh(0f);
        }

        private void LateUpdate()
        {
            pull = drawn ? Mathf.MoveTowards(pull, 1f, Time.deltaTime / CatchTime) : 0f;
            Refresh(pull);
        }

        // k: 0 ip düz, 1 ip elde. Öğretici resmi de bunu çağırır.
        public void Refresh(float k)
        {
            Vector3 rest = (upperTip.position + lowerTip.position) * 0.5f;
            Nock = Vector3.Lerp(rest, hand.position, k);
            float since = (Time.time - loosedAt) / QuiverTime;
            if (k <= 0f && since < 1f)
                Nock += (transform.position - rest).normalized * (Quiver * (1f - since) * Mathf.Cos(since * 26f));
            line.positionCount = 3;
            line.SetPosition(0, upperTip.position);
            line.SetPosition(1, Nock);
            line.SetPosition(2, lowerTip.position);
            bool show = k > 0.5f;
            if (arrow.gameObject.activeSelf != show)
                arrow.gameObject.SetActive(show);
            if (show)
                arrow.SetPositionAndRotation(Nock, Quaternion.LookRotation(transform.position - Nock, Vector3.up));
        }
    }
}
