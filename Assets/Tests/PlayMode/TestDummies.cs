using Echoborne.Gameplay;
using UnityEngine;

namespace Echoborne.Tests
{
    // Talim mankenleri oyundan kalktı (Emre, 2026-12-15); vuruş testleri mankeni kendisi kurar.
    // Eski Arena mankeninin aynısı: kökte kapsül çarpıştırıcı, "Sallanan" altında görsel parçalar, can 60, düşman takımı.
    public static class TestDummies
    {
        public static readonly Vector3 SpotA = new Vector3(-2.5f, 0f, 3f), SpotB = new Vector3(3.5f, 0f, 6f);

        // eski Arena'daki iki mankenin yerinde
        public static TrainingDummy[] SpawnArenaPair()
        {
            return new[] { Spawn("Manken A", SpotA), Spawn("Manken B", SpotB) };
        }

        public static TrainingDummy Spawn(string name, Vector3 position)
        {
            // Damageable canını Awake'te kurar: alanlar etkinleşmeden önce yazılır
            GameObject dummy = new GameObject(name);
            dummy.SetActive(false);
            dummy.transform.position = position;
            CapsuleCollider col = dummy.AddComponent<CapsuleCollider>();
            col.height = 1.9f;
            col.radius = 0.45f;
            col.center = new Vector3(0f, 0.95f, 0f);

            GameObject wobble = new GameObject("Sallanan");
            wobble.transform.SetParent(dummy.transform, false);
            Part(wobble, PrimitiveType.Cylinder, new Vector3(0f, 0.6f, 0f), new Vector3(0.12f, 0.6f, 0.12f));
            Part(wobble, PrimitiveType.Capsule, new Vector3(0f, 1.25f, 0f), new Vector3(0.7f, 0.5f, 0.55f));
            Part(wobble, PrimitiveType.Sphere, new Vector3(0f, 1.95f, 0f), new Vector3(0.42f, 0.42f, 0.42f));
            Part(wobble, PrimitiveType.Cube, new Vector3(0f, 1.45f, 0f), new Vector3(1.3f, 0.12f, 0.12f));

            Damageable dmg = dummy.AddComponent<Damageable>();
            Set(dmg, "team", Team.Enemy);
            Set(dmg, "maxHealth", 60f);
            Set(dmg, "flashRenderers", wobble.GetComponentsInChildren<Renderer>());
            TrainingDummy td = dummy.AddComponent<TrainingDummy>();
            Set(td, "wobbleRoot", wobble.transform);

            dummy.SetActive(true);
            Physics.SyncTransforms();
            return td;
        }

        // yalnız görsel parça: çarpıştırıcısı hemen silinir
        private static void Part(GameObject parent, PrimitiveType type, Vector3 localPos, Vector3 localScale)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent.transform, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
        }

        private static void Set(object target, string field, object value)
        {
            target.GetType().GetField(field, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .SetValue(target, value);
        }
    }
}
