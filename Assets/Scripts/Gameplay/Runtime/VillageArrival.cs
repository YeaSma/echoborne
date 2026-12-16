using System.Collections;
using UnityEngine;

namespace Echoborne.Gameplay
{
    // Köye geliş (Emre, 2026-12-15): ölünce ya da boss'tan sonra oyuncu akı kayasının haresinde geri gelir.
    // Aydınlık açılırken kamera kayayı ve hareyi görür, oyuncu görünmez; kaya parlar, hareye ışık iner,
    // oyuncu içinden çıkar. Sonra köylüler konuşur (ilk ölüm, sıradaki ölüm ya da boss); ilk boss'tan sonra teşekkür.
    // Köy doğrudan açıldıysa (editör, zindandan değil) sade başlar.
    public class VillageArrival : MonoBehaviour
    {
        [SerializeField] private SpiritRock rock;
        [SerializeField] private Transform view;     // açılışta kameranın baktığı yer: kaya ile harenin arası

        private PlayerController player;
        private ArmLight arm;
        private CameraRig rig;

        public static bool Playing { get; private set; }   // ışık sürerken; konuşma bunun ardından
        public ArrivalReason Reason { get; private set; }
        public string Section { get; private set; }         // açılan konuşma
        public bool Thanks { get; private set; }
        public bool Done { get; private set; }               // konuşma ve teşekkür kapandı, oyuncu serbest

        private void Awake()
        {
            Reason = RunProgress.Current.TakeArrival();
            Playing = Reason != ArrivalReason.None;
            Done = !Playing;
        }

        private void Start()
        {
            if (!Playing)
                return;
            player = FindAnyObjectByType<PlayerController>();
            rig = FindAnyObjectByType<CameraRig>();
            if (player == null)
            {
                Playing = false;
                return;
            }
            arm = player.GetComponentInChildren<ArmLight>();
            Section = ArrivalScript.Dialogue(Reason, RunProgress.Current.Deaths);
            Thanks = ArrivalScript.Thanks(Reason, RunProgress.Current.BossKills);
            player.Frozen = true;
            if (rig != null && view != null)
                rig.Target = view;
            Pose(0f);
            StartCoroutine(Play());
        }

        private IEnumerator Play()
        {
            bool flared = false, back = false;
            float t = 0f;
            while (t < SpiritFade.ArriveTime)
            {
                if (!flared && t >= SpiritFade.FlareAt)
                {
                    flared = true;
                    rock.Flare(SpiritFade.FlareTime);
                }
                // oyuncu belirdikten sonra kamera ona döner
                if (!back && t >= SpiritFade.Fade && rig != null)
                {
                    back = true;
                    rig.Follow(player.transform);
                }
                Pose(t);
                yield return null;
                t += Mathf.Min(Time.deltaTime, 0.05f);   // yükleme karesi ışığı atlatmasın
            }
            if (arm != null)
                arm.Clear();
            if (rig != null && !back)
                rig.Follow(player.transform);
            Playing = false;
            DialogueBox.Show(DialogueLibrary.Lines(Section), AfterTalk);
        }

        private void Pose(float t)
        {
            if (arm != null)
                arm.Pose(SpiritFade.Arrive(t), arm.Center, 0.3f);
        }

        // konuşma kutusu kapanınca oyuncuyu donuk bırakır: çözmek bizim işimiz. İlk gelişte demirci ilk iksiri verir.
        private void AfterTalk()
        {
            SmithGift.Offer(player, AfterGift);
        }

        private void AfterGift()
        {
            if (Thanks)
                ThanksCard.Show(player, Free);
            else
                Free();
        }

        private void Free()
        {
            if (player != null)
                player.Frozen = false;
            Done = true;
        }

        private void OnDestroy()
        {
            if (Playing)
                Playing = false;
        }
    }
}
