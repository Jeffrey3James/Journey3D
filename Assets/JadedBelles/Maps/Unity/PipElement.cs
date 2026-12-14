using Maps;
using UnityEngine;
using UnityEngine.UIElements;

namespace MapsUnity
{
    /// <summary>One marker on the map: a sprite if the icon library has one, otherwise the type's coloured shape.</summary>
    public sealed class PipElement : VisualElement
    {
        MarkerShape shape;
        Color fill = Color.white;
        bool hasSprite;

        public PipElement()
        {
            pickingMode = PickingMode.Ignore;
            style.position = Position.Absolute;
            generateVisualContent += Draw;
        }

        public void SetShape(MarkerShape newShape, Color color)
        {
            if (!hasSprite && shape == newShape && fill == color) return;
            hasSprite = false;
            shape = newShape;
            fill = color;
            style.backgroundImage = StyleKeyword.None;
            MarkDirtyRepaint();
        }

        public void SetSprite(Sprite sprite, Color tint)
        {
            hasSprite = true;
            style.backgroundImage = new StyleBackground(sprite);
            style.unityBackgroundImageTintColor = tint;
            MarkDirtyRepaint();
        }

        void Draw(MeshGenerationContext ctx)
        {
            if (hasSprite) return;
            float w = contentRect.width, h = contentRect.height;
            if (w < 1f || h < 1f) return;

            var c = new Vector2(w * 0.5f, h * 0.5f);
            float r = Mathf.Min(w, h) * 0.5f - 1f;
            var p = ctx.painter2D;
            p.fillColor = fill;
            p.strokeColor = new Color(0f, 0f, 0f, 0.85f);
            p.lineWidth = 1.5f;
            p.BeginPath();
            switch (shape)
            {
                case MarkerShape.Dot:
                    p.Arc(c, r, Angle.Degrees(0f), Angle.Degrees(360f));
                    break;
                case MarkerShape.Square:
                    p.MoveTo(new Vector2(c.x - r, c.y - r)); p.LineTo(new Vector2(c.x + r, c.y - r));
                    p.LineTo(new Vector2(c.x + r, c.y + r)); p.LineTo(new Vector2(c.x - r, c.y + r));
                    break;
                case MarkerShape.Diamond:
                    p.MoveTo(new Vector2(c.x, c.y - r)); p.LineTo(new Vector2(c.x + r, c.y));
                    p.LineTo(new Vector2(c.x, c.y + r)); p.LineTo(new Vector2(c.x - r, c.y));
                    break;
                case MarkerShape.Arrow:   // points up; the element is rotated to the heading
                    p.MoveTo(new Vector2(c.x, c.y - r)); p.LineTo(new Vector2(c.x + r * 0.8f, c.y + r));
                    p.LineTo(new Vector2(c.x, c.y + r * 0.4f)); p.LineTo(new Vector2(c.x - r * 0.8f, c.y + r));
                    break;
            }
            p.ClosePath();
            p.Fill();
            p.Stroke();
        }
    }
}
