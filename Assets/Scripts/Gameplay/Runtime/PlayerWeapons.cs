using System.Collections.Generic;
using UnityEngine;

namespace Echoborne.Gameplay
{
    // Oyuncunun en çok iki silahı: birincil ve ikincil. Q ile aralarında geçilir.
    public class PlayerWeapons : MonoBehaviour
    {
        public const int MaxSlots = 2;

        [SerializeField] private List<WeaponBase> weapons = new List<WeaponBase>();
        private int currentIndex;

        public int Count { get { return weapons.Count; } }
        public int CurrentIndex { get { return currentIndex; } }
        public WeaponBase Current { get { return weapons.Count > 0 ? weapons[currentIndex] : null; } }

        public float MoveScale { get { return Current != null ? Current.MoveScale : 1f; } }

        private void Start()
        {
            for (int i = 0; i < weapons.Count; i++)
                weapons[i].SetEquipped(i == currentIndex);
        }

        // boss'tan düşen silah alınınca: boş yuva varsa oraya, yoksa elindekinin yerine
        public void Equip(WeaponBase weapon)
        {
            if (weapon == null || weapons.Contains(weapon))
                return;

            if (weapons.Count < MaxSlots)
            {
                weapons.Add(weapon);
            }
            else
            {
                weapons[currentIndex].SetEquipped(false);
                weapons[currentIndex] = weapon;
            }

            weapon.transform.SetParent(transform, false);
            for (int i = 0; i < weapons.Count; i++)
                weapons[i].SetEquipped(i == currentIndex);
        }

        public bool Switch()
        {
            if (weapons.Count < 2)
                return false;
            weapons[currentIndex].SetEquipped(false);
            currentIndex = (currentIndex + 1) % weapons.Count;
            weapons[currentIndex].SetEquipped(true);
            return true;
        }

        public bool Attack() { return Current != null && Current.TryAttack(); }
        public bool Skill() { return Current != null && Current.TrySkill(); }
    }
}
