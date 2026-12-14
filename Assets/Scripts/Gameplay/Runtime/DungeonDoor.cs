using UnityEngine;

namespace Echoborne.Gameplay
{
    // Köydeki zindan ağzı
    public class DungeonDoor : Interactable
    {
        [SerializeField] private string scene = "Arena";

        public override string Prompt { get { return "E: zindana in"; } }

        protected override void Use() { SceneTravel.Go(scene); }
    }
}
