using UnityEngine;

namespace Echoborne.Gameplay
{
    // Köylüyle konuşma: her seferinde sıradaki sohbet (demirci_1, demirci_2, yine demirci_1).
    // Demircide konuşma bitince dükkân açılır; ilk iksir daha verilmediyse önce o (köy doğrudan açıldıysa).
    public class NpcTalk : Interactable
    {
        [SerializeField] private string section = "demirci";   // diyaloglar.json'daki bölüm adının başı
        [SerializeField] private int talks = 2;

        public const string Smith = "demirci";

        private int turn;

        public override string Prompt { get { return "E: konuş"; } }

        protected override void Use()
        {
            System.Action after = null;
            if (section == Smith)
            {
                PlayerController player = FindAnyObjectByType<PlayerController>();
                after = () => SmithGift.Offer(player, () => SmithShop.Show(player));
            }
            DialogueBox.Show(DialogueLibrary.Lines(DialogueTurns.Talk(section, turn++, talks)), after);
        }
    }
}
