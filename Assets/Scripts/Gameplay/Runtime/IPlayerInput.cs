using UnityEngine;

namespace Echoborne.Gameplay
{
    // Oyuncuyu süren giriş. İnsan için klavye/fare, eğitim ve ölçüm için bot aynı arayüzü kullanır.
    public interface IPlayerInput
    {
        Vector2 Move { get; }          // x: sağ/sol, y: ileri/geri (dünya ekseninde)
        bool HasAim { get; }
        Vector3 AimPoint { get; }      // zeminde nişan noktası
        bool AttackPressed { get; }    // bu karede basıldı mı
        bool SkillPressed { get; }
        bool DashPressed { get; }
        bool SwitchPressed { get; }
        bool InteractPressed { get; }  // sandık, kapı
    }
}
