using System;
using System.Collections.Generic;
using System.Numerics;

namespace Echoborne.Gameplay
{
    // Odanın yürünebilir yerleri, kare ızgara (zemin düzlemi: x, z). Düşman oyuncuya düz yürüyemiyorsa
    // engelin çevresinden dolaşan yolu bulur (A*). Yürüyenin genişliği ızgara kurulurken hesaba katılmıştır.
    public class WalkGrid
    {
        private const float Diagonal = 1.41421356f;
        private static readonly int[] Dx = { 1, -1, 0, 0, 1, 1, -1, -1 };
        private static readonly int[] Dz = { 0, 0, 1, -1, 1, -1, 1, -1 };

        private readonly Vector2 min;
        private readonly float cell;
        private readonly int width, depth;
        private readonly bool[] open;

        // arama belleği: her aramada yeniden kullanılır
        private readonly float[] cost;
        private readonly int[] from;
        private readonly int[] seen;      // son aramanın numarası
        private readonly bool[] closed;
        private readonly List<KeyValuePair<float, int>> heap = new List<KeyValuePair<float, int>>();
        private int search;

        // isOpen: yürüyen, ortası bu noktadayken hiçbir engele değmiyor mu
        public WalkGrid(Vector2 min, float cell, int width, int depth, Func<Vector2, bool> isOpen)
        {
            if (isOpen == null) throw new ArgumentNullException(nameof(isOpen));
            if (cell <= 0f) throw new ArgumentOutOfRangeException(nameof(cell));
            if (width < 1 || depth < 1) throw new ArgumentOutOfRangeException(nameof(width));
            this.min = min;
            this.cell = cell;
            this.width = width;
            this.depth = depth;
            int n = width * depth;
            open = new bool[n];
            cost = new float[n];
            from = new int[n];
            seen = new int[n];
            closed = new bool[n];
            for (int i = 0; i < n; i++)
                open[i] = isOpen(Center(i));
        }

        public bool IsOpen(Vector2 p)
        {
            int i = IndexOf(p);
            return i >= 0 && open[i];
        }

        // a ile b arasındaki doğrunun geçtiği hücrelerin hepsi açık mı
        public bool LineClear(Vector2 a, Vector2 b)
        {
            if (!IsOpen(a) || !IsOpen(b))
                return false;
            Vector2 p = (a - min) / cell, q = (b - min) / cell, d = q - p;
            int x = (int)Math.Floor(p.X), z = (int)Math.Floor(p.Y);
            int endX = (int)Math.Floor(q.X), endZ = (int)Math.Floor(q.Y);
            int stepX = d.X > 0f ? 1 : -1, stepZ = d.Y > 0f ? 1 : -1;
            // doğrunun sıradaki dikey ve yatay hücre çizgisine vardığı an (0..1)
            float nextX = d.X != 0f ? ((stepX > 0 ? x + 1 : x) - p.X) / d.X : float.PositiveInfinity;
            float nextZ = d.Y != 0f ? ((stepZ > 0 ? z + 1 : z) - p.Y) / d.Y : float.PositiveInfinity;
            float perX = d.X != 0f ? Math.Abs(1f / d.X) : float.PositiveInfinity;
            float perZ = d.Y != 0f ? Math.Abs(1f / d.Y) : float.PositiveInfinity;
            for (int left = Math.Abs(endX - x) + Math.Abs(endZ - z); left > 0; left--)
            {
                // son eksende sayı hatası öteye taşırmasın
                bool alongX = x != endX && (z == endZ || nextX < nextZ);
                if (alongX) { x += stepX; nextX += perX; }
                else { z += stepZ; nextZ += perZ; }
                if (!open[z * width + x])
                    return false;
            }
            return true;
        }

        // Hedefe giderken şimdi yürünecek nokta. Yol düzse hedefin kendisi, değilse dolaşan yolda görülen en uzak nokta.
        // Hedefe hiç ulaşılamıyorsa (ör. oyuncu kıyıya yapışık) ulaşılabilen en yakın yere gider. Yürünecek yer yoksa false.
        public bool Next(Vector2 position, Vector2 target, out Vector2 next)
        {
            next = target;
            int start = NearestOpen(position);
            if (start < 0)
                return false;
            if (LineClear(position, target))
                return true;
            int end = FindPath(start, target);
            // sondan başa: ilk görülen nokta en uzağı
            for (int i = end; i != start; i = from[i])
            {
                if (LineClear(position, Center(i)))
                {
                    next = Center(i);
                    return true;
                }
                if (from[i] == start)
                    next = Center(i);
            }
            if (end == start || !IsOpen(position))
                next = Center(start);
            return true;
        }

        // başlangıçtan ulaşılan, hedefe en yakın hücre; yol `from` dizisinde
        private int FindPath(int start, Vector2 target)
        {
            search++;
            heap.Clear();
            Reach(start, -1, 0f, target);
            int best = start;
            float bestDistance = Vector2.Distance(Center(start), target);
            while (heap.Count > 0)
            {
                int i = Pop();
                if (closed[i])
                    continue;
                closed[i] = true;
                float d = Vector2.Distance(Center(i), target);
                if (d < bestDistance) { bestDistance = d; best = i; }
                if (d <= cell * 0.75f)
                    return i;
                int x = i % width, z = i / width;
                for (int k = 0; k < 8; k++)
                {
                    int nx = x + Dx[k], nz = z + Dz[k];
                    if (nx < 0 || nz < 0 || nx >= width || nz >= depth)
                        continue;
                    int n = nz * width + nx;
                    if (!open[n] || (seen[n] == search && closed[n]))
                        continue;
                    // köşeyi kesme: çaprazın iki yanı da açık olmalı
                    if (k >= 4 && (!open[z * width + nx] || !open[nz * width + x]))
                        continue;
                    float c = cost[i] + (k >= 4 ? Diagonal : 1f) * cell;
                    if (seen[n] != search || c < cost[n])
                        Reach(n, i, c, target);
                }
            }
            return best;
        }

        private void Reach(int i, int parent, float c, Vector2 target)
        {
            seen[i] = search;
            closed[i] = false;
            cost[i] = c;
            from[i] = parent;
            Push(c + Vector2.Distance(Center(i), target), i);
        }

        private Vector2 Center(int i)
        {
            return min + new Vector2((i % width + 0.5f) * cell, (i / width + 0.5f) * cell);
        }

        private int IndexOf(Vector2 p)
        {
            int x = (int)Math.Floor((p.X - min.X) / cell), z = (int)Math.Floor((p.Y - min.Y) / cell);
            return x < 0 || z < 0 || x >= width || z >= depth ? -1 : z * width + x;
        }

        // engele sürtünürken gövdenin ortası kapalı hücreye düşebilir: oradan en yakın açık hücre
        private int NearestOpen(Vector2 p)
        {
            int at = IndexOf(p);
            if (at >= 0 && open[at])
                return at;
            int best = -1;
            float bestD = float.MaxValue;
            for (int i = 0; i < open.Length; i++)
            {
                if (!open[i]) continue;
                float d = Vector2.DistanceSquared(Center(i), p);
                if (d < bestD) { bestD = d; best = i; }
            }
            return best;
        }

        // ---------------- ikili yığın ----------------

        private void Push(float key, int value)
        {
            heap.Add(new KeyValuePair<float, int>(key, value));
            int i = heap.Count - 1;
            while (i > 0 && heap[(i - 1) / 2].Key > heap[i].Key)
            {
                Swap(i, (i - 1) / 2);
                i = (i - 1) / 2;
            }
        }

        private int Pop()
        {
            int value = heap[0].Value;
            heap[0] = heap[heap.Count - 1];
            heap.RemoveAt(heap.Count - 1);
            int i = 0;
            while (true)
            {
                int s = i, l = i * 2 + 1, r = l + 1;
                if (l < heap.Count && heap[l].Key < heap[s].Key) s = l;
                if (r < heap.Count && heap[r].Key < heap[s].Key) s = r;
                if (s == i)
                    return value;
                Swap(i, s);
                i = s;
            }
        }

        private void Swap(int a, int b)
        {
            KeyValuePair<float, int> t = heap[a];
            heap[a] = heap[b];
            heap[b] = t;
        }
    }
}
