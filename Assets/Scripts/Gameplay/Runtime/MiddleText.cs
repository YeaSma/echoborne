using UnityEngine;
using UnityEngine.UI;

namespace Echoborne.Gameplay
{
    // Middle* hizalı yazıyı dikeyde gerçekten ortalar: satır kutusu yerine rakam ve büyük harf bandı kutunun ortasına gelir
    // (UiKit.CapShift). Rect'e dokunmaz, yalnız köşeleri tam piksel kaydırır; kontur ve gölge de birlikte kayar.
    public class MiddleText : BaseMeshEffect
    {
        public override void ModifyMesh(VertexHelper vh)
        {
            Text t = graphic as Text;
            if (!IsActive() || t == null || t.font == null)
                return;
            TextAnchor a = t.alignment;
            if (a != TextAnchor.MiddleLeft && a != TextAnchor.MiddleCenter && a != TextAnchor.MiddleRight)
                return;
            float ppu = t.pixelsPerUnit;
            float dy = Mathf.Round(UiKit.CapShift(t.font, t.fontStyle) * t.fontSize * ppu) / ppu;
            if (dy == 0f)
                return;
            UIVertex v = new UIVertex();
            for (int i = 0; i < vh.currentVertCount; i++)
            {
                vh.PopulateUIVertex(ref v, i);
                v.position.y += dy;
                vh.SetUIVertex(v, i);
            }
        }
    }
}
