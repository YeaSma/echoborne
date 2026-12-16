using UnityEngine;

namespace Echoborne.Gameplay
{
    // Görünmez sınır: oyuncuyu tutar, oku tutmaz (Emre, 2026-12-15: ok lav kıyısında boşlukta sönüyordu).
    // Ok bundan geçer; Reach > 0 ise ardından bu kadar gidip söner (ötesinde çarpışmasız uçurum, kaya ya da ağaç var).
    public class ArrowPass : MonoBehaviour
    {
        [SerializeField] private float reach;

        public float Reach { get { return reach; } set { reach = value; } }
    }
}
