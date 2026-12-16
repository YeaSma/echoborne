using System.Collections.Generic;
using UnityEngine;

namespace Echoborne.Gameplay
{
    // Yanına gidip E'ye basılan şey (köylü, zindan ağzı). Birkaçı yan yana durabilir: yönerge ve basış yalnız en yakınındır.
    public abstract class Interactable : MonoBehaviour
    {
        [SerializeField] private float reach = 2.4f;

        private static readonly List<Interactable> all = new List<Interactable>();
        private static PlayerController player;
        private static DebugHud hud;

        public static Interactable Focused { get; private set; }
        public float Reach { get { return reach; } }

        public abstract string Prompt { get; }
        protected abstract void Use();

        // şu an kullanılabilir mi (boss kayası açılmadan dokunulmaz)
        public virtual bool Ready { get { return true; } }

        private void OnEnable() { all.Add(this); }

        private void OnDisable()
        {
            all.Remove(this);
            if (Focused == this)
                Focus(null);
        }

        protected virtual void Update()
        {
            if (all[0] != this)
                return;   // seçimi listenin ilki herkes adına yapar
            if (player == null)
                player = FindAnyObjectByType<PlayerController>();
            if (player == null)
                return;
            bool busy = player.Frozen || player.Health.IsDead || DialogueBox.IsOpen || SceneTravel.Busy;
            Focus(busy ? null : Nearest(player.transform.position));
            if (Focused != null && player.InteractPressed)
                Focused.Use();
        }

        private static Interactable Nearest(Vector3 from)
        {
            Interactable best = null;
            float least = float.MaxValue;
            foreach (Interactable i in all)
            {
                Vector3 d = i.transform.position - from;
                d.y = 0f;
                if (!i.Ready || d.magnitude > i.reach || d.magnitude >= least)
                    continue;
                least = d.magnitude;
                best = i;
            }
            return best;
        }

        private static void Focus(Interactable on)
        {
            if (Focused == on)
                return;
            Focused = on;
            if (hud == null)
                hud = FindAnyObjectByType<DebugHud>();
            if (hud != null)
                hud.Prompt = on != null ? on.Prompt : null;
        }
    }
}
