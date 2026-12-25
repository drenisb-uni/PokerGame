using System.Collections.Generic;
using UnityEngine;

namespace PokerGame.Client.UI.Graphics
{
    public enum UIArrowDirection
    {
        Left,
        Up,
        Right,
        CurvedDeal
    }

    /// <summary>
    /// Generates and caches crisp anti-aliased procedural UI sprites (rounded rects, circles, rings,
    /// soft glows, geometric card back, suit icons, and directional arrows) so the UI runs with zero external art assets.
    /// </summary>
    public static class PokerProceduralSprites
    {
        private static Sprite _roundedRect;
        private static Sprite _roundedRectBorder;
        private static Sprite _circle;
        private static Sprite _circleBorder;
        private static Sprite _circleRing;
        private static Sprite _softGlow;
        private static Sprite _cardBack;
        private static readonly Dictionary<PokerSuit, Sprite> SuitSprites = new Dictionary<PokerSuit, Sprite>();
        private static readonly Dictionary<UIArrowDirection, Sprite> ArrowSprites = new Dictionary<UIArrowDirection, Sprite>();

        public static Sprite GetRoundedRect()
        {
            if (_roundedRect != null) return _roundedRect;
            _roundedRect = CreateRoundedRectSprite(128, 32f, 0f, false);
            return _roundedRect;
        }

        public static Sprite GetRoundedRectOutline()
        {
            if (_roundedRectBorder != null) return _roundedRectBorder;
            _roundedRectBorder = CreateRoundedRectSprite(128, 32f, 3.5f, true);
            return _roundedRectBorder;
        }

        public static Sprite GetCircle()
        {
            if (_circle != null) return _circle;
            const int size = 128;
            var tex = NewTexture(size, size);
            float center = (size - 1) * 0.5f;
            float radius = size * 0.48f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                    float alpha = SmoothEdge(radius - dist, 1.5f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }

            tex.Apply();
            _circle = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            return _circle;
        }

        public static Sprite GetCircleOutline()
        {
            if (_circleBorder != null) return _circleBorder;
            const int size = 64;
            var tex = NewTexture(size, size);
            float center = (size - 1) * 0.5f;
            float outer = size * 0.47f;
            float inner = size * 0.34f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                    float alpha = SmoothEdge(outer - dist, 1.4f) * SmoothEdge(dist - inner, 1.4f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }

            tex.Apply();
            _circleBorder = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            return _circleBorder;
        }

        /// <summary>
        /// Generates a segmented arc ring used for the animated active-player turn highlight.
        /// </summary>
        public static Sprite GetTurnRing()
        {
            if (_circleRing != null) return _circleRing;
            const int size = 192;
            var tex = NewTexture(size, size);
            float center = (size - 1) * 0.5f;
            float outer = size * 0.48f;
            float inner = size * 0.405f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - center;
                    float dy = y - center;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float ringAlpha = SmoothEdge(outer - dist, 1.6f) * SmoothEdge(dist - inner, 1.6f);

                    float angle = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
                    if (angle < 0f) angle += 360f;
                    // Leave a stylish subtle break so rotation feels alive
                    float gapFade = (angle > 325f && angle < 350f) ? 0.25f : 1f;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, ringAlpha * gapFade));
                }
            }

            tex.Apply();
            _circleRing = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            return _circleRing;
        }

        public static Sprite GetSoftGlow()
        {
            if (_softGlow != null) return _softGlow;
            const int size = 256;
            var tex = NewTexture(size, size);
            float center = (size - 1) * 0.5f;
            float maxDist = size * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float t = Mathf.Clamp01(Vector2.Distance(new Vector2(x, y), new Vector2(center, center)) / maxDist);
                    float alpha = Mathf.Pow(1f - t, 2.1f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }

            tex.Apply();
            _softGlow = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            return _softGlow;
        }

        /// <summary>
        /// Renders the 4-quadrant geometric Swiss card back matching the UI mockup:
        /// white frame, Cobalt/Marigold/Coral/Violet blocks, and crisp white 4-point center star.
        /// </summary>
        public static Sprite GetGeometricCardBack()
        {
            if (_cardBack != null) return _cardBack;

            const int w = 256;
            const int h = 360;
            var tex = NewTexture(w, h);

            Color white = Color.white;
            Color topLeft = PokerUITheme.AccentBlue;
            Color topRight = PokerUITheme.AccentYellow;
            Color bottomLeft = PokerUITheme.AccentCoral;
            Color bottomRight = PokerUITheme.AccentViolet;

            float outerRadius = 26f;
            float framePad = 14f;
            float innerRadius = 14f;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float outerSd = RoundedBoxSdf(x - (w - 1) * 0.5f, y - (h - 1) * 0.5f, w * 0.5f - 2f, h * 0.5f - 2f, outerRadius);
                    float outerAlpha = SmoothEdge(-outerSd, 1.5f);
                    if (outerAlpha <= 0f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    float innerSd = RoundedBoxSdf(x - (w - 1) * 0.5f, y - (h - 1) * 0.5f, w * 0.5f - framePad, h * 0.5f - framePad, innerRadius);
                    float innerMask = SmoothEdge(-innerSd, 1.5f);

                    Color px = white;
                    if (innerMask > 0f)
                    {
                        float nx = (x - w * 0.5f) / (w * 0.5f - framePad);
                        float ny = (y - h * 0.5f) / (h * 0.5f - framePad);

                        Color quadColor = ny >= 0f
                            ? (nx < 0f ? topLeft : topRight)
                            : (nx < 0f ? bottomLeft : bottomRight);

                        // Crisp white 4-point concave star carved out in the middle
                        float ax = Mathf.Abs(nx);
                        float ay = Mathf.Abs(ny * ((h * 0.5f - framePad) / (w * 0.5f - framePad)));
                        float starDist = Mathf.Pow(ax, 0.58f) + Mathf.Pow(ay, 0.58f);
                        float starMask = SmoothEdge(0.92f - starDist, 0.03f);

                        Color artColor = Color.Lerp(quadColor, white, starMask);
                        px = Color.Lerp(white, artColor, innerMask);
                    }

                    px.a = outerAlpha;
                    tex.SetPixel(x, y, px);
                }
            }

            tex.Apply();
            _cardBack = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
            return _cardBack;
        }

        public static Sprite GetSuitSprite(PokerSuit suit)
        {
            if (SuitSprites.TryGetValue(suit, out Sprite cached) && cached != null)
            {
                return cached;
            }

            const int size = 128;
            var tex = NewTexture(size, size);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    // Normalized coordinates in [-1, 1]
                    float nx = (x / (float)(size - 1)) * 2f - 1f;
                    float ny = (y / (float)(size - 1)) * 2f - 1f;
                    float dist = SuitSdf(suit, nx, ny);
                    float alpha = SmoothEdge(-dist, 0.035f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }

            tex.Apply();
            var sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            SuitSprites[suit] = sprite;
            return sprite;
        }

        public static Sprite GetArrowSprite(UIArrowDirection dir)
        {
            if (ArrowSprites.TryGetValue(dir, out Sprite cached) && cached != null)
            {
                return cached;
            }

            const int size = 128;
            var tex = NewTexture(size, size);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x / (float)(size - 1)) * 2f - 1f;
                    float ny = (y / (float)(size - 1)) * 2f - 1f;

                    float alpha = dir == UIArrowDirection.CurvedDeal
                        ? SampleCurvedArrow(nx, ny)
                        : SampleStraightArrow(nx, ny, dir);

                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }

            tex.Apply();
            var sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            ArrowSprites[dir] = sprite;
            return sprite;
        }

        private static Sprite CreateRoundedRectSprite(int size, float radius, float borderThickness, bool outlineOnly)
        {
            var tex = NewTexture(size, size);
            float half = size * 0.5f - 1f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float sd = RoundedBoxSdf(x - (size - 1) * 0.5f, y - (size - 1) * 0.5f, half, half, radius);
                    float alpha;
                    if (outlineOnly)
                    {
                        float outer = SmoothEdge(-sd, 1.2f);
                        float inner = SmoothEdge(sd + borderThickness, 1.2f);
                        alpha = outer * inner;
                    }
                    else
                    {
                        alpha = SmoothEdge(-sd, 1.2f);
                    }

                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }

            tex.Apply();
            int border = Mathf.CeilToInt(radius + 2f);
            return Sprite.Create(
                tex,
                new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(border, border, border, border));
        }

        private static float RoundedBoxSdf(float px, float py, float halfW, float halfH, float radius)
        {
            float qx = Mathf.Abs(px) - halfW + radius;
            float qy = Mathf.Abs(py) - halfH + radius;
            float outside = Mathf.Sqrt(Mathf.Max(qx, 0f) * Mathf.Max(qx, 0f) + Mathf.Max(qy, 0f) * Mathf.Max(qy, 0f));
            float inside = Mathf.Min(Mathf.Max(qx, qy), 0f);
            return outside + inside - radius;
        }

        private static float SuitSdf(PokerSuit suit, float x, float y)
        {
            switch (suit)
            {
                case PokerSuit.Diamonds:
                {
                    // Classic sharp diamond
                    return (Mathf.Abs(x) * 1.28f + Mathf.Abs(y) * 0.96f) - 0.78f;
                }
                case PokerSuit.Hearts:
                {
                    // Exact closed-form smooth heart SDF (zero seam artifacts)
                    float hx = Mathf.Abs(x * 0.72f);
                    float hy = y * 0.72f + 0.52f;
                    return ExactHeartSdf(hx, hy);
                }
                case PokerSuit.Spades:
                {
                    // Exact inverted smooth heart + overlapping solid flared stem
                    float sx = Mathf.Abs(x * 0.76f);
                    float sy = -y * 0.76f + 0.56f;
                    float head = ExactHeartSdf(sx, sy);
                    // Overlap center bridge so zero pinhole ever forms between lobes and stem
                    float bridge = RoundedBoxSdf(x, y + 0.30f, 0.14f, 0.26f, 0.04f);
                    float stem = RoundedBoxSdf(x, y + 0.66f, 0.11f + Mathf.Max(0f, -y - 0.42f) * 0.55f, 0.26f, 0.03f);
                    return Mathf.Min(head, Mathf.Min(bridge, stem));
                }
                case PokerSuit.Clubs:
                {
                    float topLobe = Vector2.Distance(new Vector2(x, y), new Vector2(0f, 0.38f)) - 0.36f;
                    float leftLobe = Vector2.Distance(new Vector2(x, y), new Vector2(-0.38f, -0.08f)) - 0.35f;
                    float rightLobe = Vector2.Distance(new Vector2(x, y), new Vector2(0.38f, -0.08f)) - 0.35f;
                    float stem = RoundedBoxSdf(x, y + 0.52f, 0.12f + Mathf.Max(0f, -y - 0.42f) * 0.50f, 0.32f, 0.04f);
                    float bridge = RoundedBoxSdf(x, y + 0.05f, 0.18f, 0.18f, 0.05f);
                    return Mathf.Min(Mathf.Min(Mathf.Min(topLobe, leftLobe), rightLobe), Mathf.Min(stem, bridge));
                }
                default:
                    return 1f;
            }
        }

        private static float ExactHeartSdf(float px, float py)
        {
            if (py + px > 1f)
            {
                float dx = px - 0.25f;
                float dy = py - 0.75f;
                return Mathf.Sqrt(dx * dx + dy * dy) - Mathf.Sqrt(2f) / 4f;
            }

            float d1x = px;
            float d1y = py - 1f;
            float d1 = d1x * d1x + d1y * d1y;

            float m = 0.5f * Mathf.Max(px + py, 0f);
            float d2x = px - m;
            float d2y = py - m;
            float d2 = d2x * d2x + d2y * d2y;

            return Mathf.Sqrt(Mathf.Min(d1, d2)) * Mathf.Sign(px - py);
        }

        private static float SampleStraightArrow(float x, float y, UIArrowDirection dir)
        {
            float ax = x;
            float ay = y;
            if (dir == UIArrowDirection.Left)
            {
                ax = -x;
            }
            else if (dir == UIArrowDirection.Up)
            {
                ax = y;
                ay = -x;
            }

            // Now draw a clean right-pointing arrow in (ax, ay)
            float shaft = SegmentDistance(ax, ay, -0.68f, 0f, 0.56f, 0f) - 0.115f;
            float headTop = SegmentDistance(ax, ay, 0.10f, 0.44f, 0.58f, 0f) - 0.115f;
            float headBot = SegmentDistance(ax, ay, 0.10f, -0.44f, 0.58f, 0f) - 0.115f;
            float dist = Mathf.Min(shaft, Mathf.Min(headTop, headBot));
            return SmoothEdge(-dist, 0.045f);
        }

        private static float SampleCurvedArrow(float x, float y)
        {
            // Smooth arc sweeping from bottom-left up toward top-right with crisp arrowhead
            Vector2 p0 = new Vector2(-0.72f, -0.52f);
            Vector2 p1 = new Vector2(-0.32f, 0.12f);
            Vector2 p2 = new Vector2(0.45f, 0.30f);

            float minDist = float.MaxValue;
            const int steps = 20;
            Vector2 prev = p0;
            for (int i = 1; i <= steps; i++)
            {
                float t = i / (float)steps;
                Vector2 cur = (1 - t) * (1 - t) * p0 + 2 * (1 - t) * t * p1 + t * t * p2;
                float d = SegmentDistance(x, y, prev.x, prev.y, cur.x, cur.y);
                if (d < minDist) minDist = d;
                prev = cur;
            }

            // Tapering feel: slightly thicker towards tip
            float tipProximity = Mathf.Clamp01((x + 0.72f) / 1.17f);
            float shaft = minDist - Mathf.Lerp(0.035f, 0.095f, tipProximity);

            // Arrowhead at p2 pointing roughly right/up-right
            float headTop = SegmentDistance(x, y, 0.24f, 0.58f, 0.68f, 0.32f) - 0.06f;
            float headBot = SegmentDistance(x, y, 0.34f, -0.02f, 0.68f, 0.32f) - 0.06f;
            float dist = Mathf.Min(shaft, Mathf.Min(headTop, headBot));
            return SmoothEdge(-dist, 0.04f);
        }

        private static float SegmentDistance(float px, float py, float ax, float ay, float bx, float by)
        {
            float pax = px - ax;
            float pay = py - ay;
            float bax = bx - ax;
            float bay = by - ay;
            float denom = bax * bax + bay * bay;
            float h = denom > 0.00001f ? Mathf.Clamp01((pax * bax + pay * bay) / denom) : 0f;
            float dx = pax - bax * h;
            float dy = pay - bay * h;
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        private static float SmoothEdge(float signedDist, float width)
        {
            return Mathf.Clamp01((signedDist / width) + 0.5f);
        }

        private static Texture2D NewTexture(int width, int height)
        {
            return new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
        }
    }
}
