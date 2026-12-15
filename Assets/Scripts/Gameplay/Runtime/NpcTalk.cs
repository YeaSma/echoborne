using UnityEngine;

namespace Echoborne.Gameplay
{
    // Köylüyle konuşma: her seferinde sıradaki sohbet (demirci_1, demirci_2, yine demirci_1)
    public class NpcTalk : Interactable
    {
        [SerializeField] private string section = "demirci";   // diyaloglar.json'daki bölüm adının başı
        [SerializeField] private int talks = 2;

        private int turn;

        public override string Prompt { get { return "E: konuş"; } }

        protected override void Use()
        {
            DialogueBox.Show(DialogueLibrary.Lines(DialogueTurns.Talk(section, turn++, talks)));
        }
    }
}
