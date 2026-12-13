"""Yontma taş duvar modülü için Forma betiği üretir.

Kullanım: python duvar_uret.py <çıktı.forma> <tohum>
Modül 4 m uzunluk, 3 m yükseklik, 0,7 m derinlik. Taşlar sıra sıra dizilir, her sıra
kaydırılarak başlar; boyut, derinlik, pah ve dönüş küçük oranlarda rastgeledir.
Renkler Unity'de malzeme adına göre (tas_a, tas_b, tas_c, harc) yeniden atanır.
"""
import random
import sys

out_path = sys.argv[1]
random.seed(int(sys.argv[2]) if len(sys.argv) > 2 else 5)

L, H, D, GAP = 4.0, 3.0, 0.7, 0.035
lines = [
    f'harc = box({L:.3f}, {D - 0.14:.3f}, {H:.3f}, at=(0, 0, {H / 2:.3f})) '
    f'| mat("harc", color=(0.05, 0.05, 0.05)) | flat()'
]

z, i = 0.0, 0
while z < H - 0.05:
    h = random.uniform(0.38, 0.55)
    if H - (z + h) < 0.25:
        h = H - z
    x, first = -L / 2, True
    while x < L / 2 - 0.05:
        w = random.uniform(0.25, 1.0) if first else random.uniform(0.5, 1.1)
        first = False
        if L / 2 - (x + w) < 0.25:
            w = L / 2 - x
        cx, cz = x + w / 2, z + h / 2
        dy = random.uniform(-0.035, 0.035)
        dd = random.uniform(-0.05, 0.03)
        rz = random.uniform(-1.2, 1.2)
        tone = random.choice(["tas_a", "tas_b", "tas_c"])
        bev = random.uniform(0.03, 0.06)
        lines.append(
            f'b{i} = box({w - GAP:.3f}, {D + dd:.3f}, {h - GAP:.3f}) | bevel(all, {bev:.3f}) '
            f'| rot(0, 0, {rz:.2f}) | move({cx:.3f}, {dy:.3f}, {cz:.3f}) '
            f'| mat("{tone}", color=(0.3, 0.3, 0.3)) | flat()'
        )
        i += 1
        x += w
    z += h

with open(out_path, "w", encoding="ascii") as f:
    f.write("\n".join(lines) + "\n")
print(i, "blok")
