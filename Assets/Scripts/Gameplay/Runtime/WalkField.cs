using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using NVector2 = System.Numerics.Vector2;

namespace Echoborne.Gameplay
{
    // Sahnenin yürüme ızgarası, gerçek çarpışmalardan kurulur: yeni dekor eklenince ayrıca liste tutmak gerekmez.
    // Yürüyenin yarıçapı başına bir ızgara, ilk istendiğinde (4.900 hücre, sahne başına bir kez).
    // Oyuncu ve golemler (CharacterController) engel sayılmaz, yerleri değişir.
    public static class WalkField
    {
        private const float Extent = 17.5f, Cell = 0.5f;   // odalar sahnenin ortasında, yarı boyları en çok 15 m
        private const float Margin = 0.08f;                 // engele sürtmeden geçsin
        private const float StepHeight = 0.35f;             // bundan alçak çıkıntının üstünden yürünür

        private static readonly Dictionary<int, WalkGrid> grids = new Dictionary<int, WalkGrid>();
        private static readonly Collider[] hits = new Collider[16];
        private static Scene scene;

        public static WalkGrid For(float radius)
        {
            Scene now = SceneManager.GetActiveScene();
            if (now != scene)
            {
                grids.Clear();
                scene = now;
            }
            int key = Mathf.RoundToInt(radius * 100f);
            WalkGrid grid;
            if (!grids.TryGetValue(key, out grid))
            {
                Physics.SyncTransforms();
                int n = Mathf.RoundToInt(Extent * 2f / Cell);
                grid = new WalkGrid(new NVector2(-Extent, -Extent), Cell, n, n, p => Free(p, radius + Margin));
                grids.Add(key, grid);
            }
            return grid;
        }

        private static bool Free(NVector2 p, float radius)
        {
            // altında oda zemini var mı (lav, uçurum ve merdiven değil)
            RaycastHit ground;
            if (!Physics.Raycast(new Vector3(p.X, 1f, p.Y), Vector3.down, out ground, 1.25f, ~0, QueryTriggerInteraction.Ignore))
                return false;
            if (Mathf.Abs(ground.point.y) > 0.25f && !(ground.collider is CharacterController))
                return false;
            int n = Physics.OverlapCapsuleNonAlloc(new Vector3(p.X, StepHeight + radius, p.Y), new Vector3(p.X, StepHeight + radius + 1f, p.Y),
                radius, hits, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
                if (!(hits[i] is CharacterController))
                    return false;
            return true;
        }
    }
}
