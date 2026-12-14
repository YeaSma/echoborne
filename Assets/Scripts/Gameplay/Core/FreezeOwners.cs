using System;
using System.Collections.Generic;

namespace Echoborne.Gameplay
{
    // Oyunu durduranların listesi: öğretici ve menü üst üste açılabilir, oyun ancak sonuncusu bırakınca yürür.
    // Bırakılan karede de girdi yutulur: ekranı kapatan tıklama silaha gitmesin.
    public class FreezeOwners
    {
        private readonly List<object> owners = new List<object>();
        private int releasedFrame = int.MinValue;

        public bool Active { get { return owners.Count > 0; } }
        public bool BlocksInput(int frame) { return Active || frame == releasedFrame; }

        // ilk sahip gelince true: oyun şimdi duruyor
        public bool Hold(object owner)
        {
            if (owner == null) throw new ArgumentNullException(nameof(owner));
            if (owners.Contains(owner))
                return false;
            owners.Add(owner);
            return owners.Count == 1;
        }

        // son sahip bırakınca true: oyun şimdi yürüyor
        public bool Release(object owner, int frame)
        {
            if (!owners.Remove(owner) || Active)
                return false;
            releasedFrame = frame;
            return true;
        }

        // bırakmadan yok olanlar (sahne değişti) oyunu asılı tutmasın
        public bool Prune(Predicate<object> gone, int frame)
        {
            if (owners.RemoveAll(gone) == 0 || Active)
                return false;
            releasedFrame = frame;
            return true;
        }
    }
}
