using UnityEngine;
using UnityEngine.UI;

namespace PokerGame.Client.UI.Graphics
{
    /// <summary>
    /// Crisp procedural vector UI graphic rendering the vibrant multi-colored faceted geometric hexagon
    /// centerpiece from the mockup. Scales sharply at any compact or expanded resolution.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class FacetedHexagonGraphic : MaskableGraphic
    {
        [Range(0.2f, 0.7f)]
        [SerializeField] private float innerRingScale = 0.52f;

        [SerializeField] private float borderThickness = 0.04f;

        private static readonly Color[] OuterFacetColors =
        {
            Hex("#FF9F1C"), // Top-Right A (Amber)
            Hex("#FFBF00"), // Top-Right B (Marigold)
            Hex("#FF6B35"), // Top A (Tangerine)
            Hex("#FF3B5C"), // Top B (Coral)
            Hex("#E11D48"), // Top-Left A (Crimson)
            Hex("#EC4899"), // Top-Left B (Rose)
            Hex("#F43F5E"), // Bottom-Left A (Pink-Coral)
            Hex("#10B981"), // Bottom-Left B (Mint)
            Hex("#06B6D4"), // Bottom A (Cyan)
            Hex("#2563EB"), // Bottom B (Cobalt)
            Hex("#4F46E5"), // Bottom-Right A (Indigo)
            Hex("#7C3AED")  // Bottom-Right B (Violet)
        };

        private static readonly Color[] InnerFacetColors =
        {
            Hex("#FDE68A"),
            Hex("#FCD34D"),
            Hex("#FCA5A5"),
            Hex("#F9A8D4"),
            Hex("#E9D5FF"),
            Hex("#C4B5FD"),
            Hex("#A7F3D0"),
            Hex("#99F6E4"),
            Hex("#BAE6FD"),
            Hex("#93C5FD"),
            Hex("#A5B4FC"),
            Hex("#DDD6FE")
        };

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();

            Rect r = rectTransform.rect;
            Vector2 center = r.center;
            float outerRadius = Mathf.Min(r.width, r.height) * 0.5f;
            float midRadius = outerRadius * innerRingScale;
            float coreRadius = outerRadius * 0.22f;

            // Optional crisp white outer rim behind the colored hexagon
            if (borderThickness > 0.001f)
            {
                float rimRadius = outerRadius;
                outerRadius *= (1f - borderThickness);
                for (int i = 0; i < 6; i++)
                {
                    Vector2 a = HexVertex(center, rimRadius, i);
                    Vector2 b = HexVertex(center, rimRadius, i + 1);
                    AddTriangle(vh, center, a, b, Color.white);
                }
            }

            // Build 12 outer triangular facets + 12 inner crystal facets + 6 bright core facets
            for (int i = 0; i < 6; i++)
            {
                Vector2 o0 = HexVertex(center, outerRadius, i);
                Vector2 o1 = HexVertex(center, outerRadius, i + 1);
                Vector2 oMid = (o0 + o1) * 0.5f;

                Vector2 m0 = HexVertex(center, midRadius, i);
                Vector2 m1 = HexVertex(center, midRadius, i + 1);
                Vector2 mMid = (m0 + m1) * 0.5f;

                Vector2 c0 = HexVertex(center, coreRadius, i);
                Vector2 c1 = HexVertex(center, coreRadius, i + 1);

                int idxA = (i * 2) % OuterFacetColors.Length;
                int idxB = (i * 2 + 1) % OuterFacetColors.Length;

                // Outer ring split cleanly into diagonal prism triangles
                AddTriangle(vh, o0, oMid, m0, OuterFacetColors[idxA]);
                AddTriangle(vh, oMid, mMid, m0, Color.Lerp(OuterFacetColors[idxA], Color.white, 0.14f));
                AddTriangle(vh, oMid, o1, m1, OuterFacetColors[idxB]);
                AddTriangle(vh, oMid, m1, mMid, Color.Lerp(OuterFacetColors[idxB], Color.black, 0.08f));

                // Mid ring crystal triangles
                AddTriangle(vh, m0, mMid, c0, InnerFacetColors[idxA]);
                AddTriangle(vh, mMid, c1, c0, Color.Lerp(InnerFacetColors[idxA], Color.white, 0.25f));
                AddTriangle(vh, mMid, m1, c1, InnerFacetColors[idxB]);

                // Bright luminous center core
                AddTriangle(vh, center, c0, c1, Color.Lerp(InnerFacetColors[idxB], Color.white, 0.65f));
            }
        }

        private static Vector2 HexVertex(Vector2 center, float radius, int index)
        {
            // Pointy-top hexagon matching the mockup (90 deg = top vertex)
            float angleRad = (90f - index * 60f) * Mathf.Deg2Rad;
            return new Vector2(
                center.x + Mathf.Cos(angleRad) * radius,
                center.y + Mathf.Sin(angleRad) * radius);
        }

        private static void AddTriangle(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Color col)
        {
            int start = vh.currentVertCount;
            vh.AddVert(a, col, Vector4.zero);
            vh.AddVert(b, col, Vector4.zero);
            vh.AddVert(c, col, Vector4.zero);
            vh.AddTriangle(start, start + 1, start + 2);
        }

        private static Color Hex(string hex)
        {
            return ColorUtility.TryParseHtmlString(hex, out Color c) ? c : Color.white;
        }
    }
}
