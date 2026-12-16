using System;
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
            // yay bir kez alındıysa sonraki odalara da gelir, elde kalan silah da aynı kalır
            if (RunProgress.Current.HasBow && TakeBow() && RunProgress.Current.BowInHand)
                Switch();
        }

        // Oyuncuda kapalı duran yayı ikinci yuvaya takar; elde kılıç kalır
        public bool TakeBow()
        {
            BowWeapon bow = GetComponentInChildren<BowWeapon>(true);
            if (bow == null || weapons.Contains(bow))
                return false;
            bow.gameObject.SetActive(true);
            Equip(bow);
            return true;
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
            RunProgress.Current.BowInHand = Current is BowWeapon;
            return true;
        }

        // silah gerçekten kullanılınca; ikinci değer beceri mi. Gövde animasyonu bunu dinler.
        public event Action<WeaponBase, bool> Used;

        public bool Attack()
        {
            if (Current == null || !Current.TryAttack())
                return false;
            Used?.Invoke(Current, false);
            return true;
        }

        public bool Skill()
        {
            if (Current == null || !Current.TrySkill())
                return false;
            Used?.Invoke(Current, true);
            return true;
        }

        // atılma başladı: eldeki silahın yarım kalan hazırlığı bırakılır
        public void Interrupt()
        {
            if (Current != null)
                Current.Interrupt();
        }
    }
}
