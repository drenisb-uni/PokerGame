using UnityEngine;
using UnityEngine.UI;

namespace PokerGame.Client.UI.Graphics
{
    /// <summary>
    /// Renders an angled convex quad inside its RectTransform using normalized corner coordinates [0..1].
    /// Used for the 3 diagonal trapezoid action regions (Fold / Call / Raise) in the Bottom Zone.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class AngledRegionGraphic : MaskableGraphic
    {
        [Tooltip("Normalized quad corners in order: BottomLeft, BottomRight, TopRight, TopLeft.")]
        [SerializeField] private Vector2 bottomLeft = new Vector2(0f, 0f);
        [SerializeField] private Vector2 bottomRight = new Vector2(1f, 0f);
        [SerializeField] private Vector2 topRight = new Vector2(1f, 1f);
        [SerializeField] private Vector2 topLeft = new Vector2(0f, 1f);

        public void SetNormalizedCorners(Vector2 bl, Vector2 br, Vector2 tr, Vector2 tl)
        {
            bottomLeft = bl;
            bottomRight = br;
            topRight = tr;
            topLeft = tl;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = rectTransform.rect;

            Vector2 p0 = ToLocal(r, bottomLeft);
            Vector2 p1 = ToLocal(r, bottomRight);
            Vector2 p2 = ToLocal(r, topRight);
            Vector2 p3 = ToLocal(r, topLeft);

            Color32 c = color;
            vh.AddVert(p0, c, Vector4.zero);
            vh.AddVert(p1, c, Vector4.zero);
            vh.AddVert(p2, c, Vector4.zero);
            vh.AddVert(p3, c, Vector4.zero);

            vh.AddTriangle(0, 1, 2);
            vh.AddTriangle(0, 2, 3);
        }

        private static Vector2 ToLocal(Rect r, Vector2 norm)
        {
            return new Vector2(
                Mathf.Lerp(r.xMin, r.xMax, norm.x),
                Mathf.Lerp(r.yMin, r.yMax, norm.y));
        }
    }
}
