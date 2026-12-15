using System.Collections;
using Echoborne.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Echoborne.Tests
{
    // Akı kayası ve lav eşi: parlar, yatışır, hare kayanın önünde yerdedir.
    public class SpiritRockTests
    {
        [UnityTest]
        public IEnumerator Kaya_parlar_ve_yatisir([Values("AkiKayasi", "AkiKayasiLav")] string prefab)
        {
#if UNITY_EDITOR
            GameObject proto = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/" + prefab + ".prefab");
            GameObject go = Object.Instantiate(proto, new Vector3(500f, 0f, 500f), Quaternion.identity);
            SpiritRock rock = go.GetComponent<SpiritRock>();
            Light glow = go.GetComponentInChildren<Light>();
            yield return null;
            Assert.IsFalse(rock.Flaring);
            Assert.AreEqual(0f, rock.Level);
            float calm = glow.intensity;

            rock.Flare(1f);
            yield return new WaitForSeconds(0.3f);
            Assert.Greater(rock.Level, 0.95f, "Kaya parlamadı.");
            Assert.Greater(glow.intensity, calm * 3f, "Işığı çevreye yayılmadı.");

            // halkalar da sönsün
            yield return new WaitForSeconds(2.4f);
            Assert.IsFalse(rock.Flaring, "Kaya yatışmadı.");
            Assert.AreEqual(0f, rock.Level);
            Assert.Less(glow.intensity, calm * 1.6f);

            // hare kayanın çarpışmasının dışında ve yerde: oyuncu orada belirecek
            Vector3 halo = rock.Halo.position;
            Assert.AreEqual(0f, halo.y, 0.01f);
            Assert.IsFalse(Physics.CheckCapsule(halo + Vector3.up * 0.5f, halo + Vector3.up * 1.4f, 0.4f), "Hare kayanın içinde.");
            Object.Destroy(go);
#else
            yield break;
#endif
        }
    }
}
