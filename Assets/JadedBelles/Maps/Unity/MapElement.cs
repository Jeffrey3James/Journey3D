using System.Collections.Generic;
using Maps;
using UnityEngine;
using UnityEngine.UIElements;

namespace MapsUnity
{
    /// <summary>
    /// Draws one MapFrame with UI Toolkit. The same element is the minimap and the full map; only the frame and the size differ.
    /// Layers, bottom to top: [turning layer: picture, fog] then the "N" then the markers.
    /// Give it a square size (style.width and height in pixels) and call Render every frame.
    /// </summary>
    public sealed class MapElement : VisualElement
    {
        static readonly Color PlainBackdrop = new Color(0.10f, 0.12f, 0.15f, 1f);
        static readonly Color FogColour = new Color(0f, 0f, 0f, 0.88f);

        readonly VisualElement turning = new VisualElement();
        readonly VisualElement picture = new VisualElement();
        readonly VisualElement fog = new VisualElement();
        readonly VisualElement markerLayer = new VisualElement();
        readonly Label north = new Label("N");
        readonly List<PipElement> pips = new List<PipElement>();

        Texture2D fogTexture;
        Color32[] fogPixels;
        ExploredGrid fogGrid;
        int fogVersion = -1;

        public MapElement(MapShape shape)
        {
            style.overflow = Overflow.Hidden;
            style.backgroundColor = PlainBackdrop;
            style.borderTopWidth = style.borderBottomWidth = style.borderLeftWidth = style.borderRightWidth = 3f;
            Color rim = new Color(0.85f, 0.78f, 0.55f, 1f);
            style.borderTopColor = style.borderBottomColor = style.borderLeftColor = style.borderRightColor = rim;
            if (shape == MapShape.Circle)
            {
                var half = new Length(50f, LengthUnit.Percent);
                style.borderTopLeftRadius = style.borderTopRightRadius = style.borderBottomLeftRadius = style.borderBottomRightRadius = half;
            }

            Absolute(turning); Absolute(picture); Absolute(fog); Absolute(markerLayer);
            turning.pickingMode = picture.pickingMode = fog.pickingMode = markerLayer.pickingMode = PickingMode.Ignore;
            fog.style.display = DisplayStyle.None;
            fog.style.backgroundSize = new BackgroundSize(Length.Percent(100f), Length.Percent(100f));
            picture.style.backgroundSize = new BackgroundSize(Length.Percent(100f), Length.Percent(100f));

            north.pickingMode = PickingMode.Ignore;
            north.style.position = Position.Absolute;
            north.style.width = 18f; north.style.height = 18f;
            north.style.unityTextAlign = TextAnchor.MiddleCenter;
            north.style.fontSize = 13f;
            north.style.unityFontStyleAndWeight = FontStyle.Bold;
            north.style.color = new Color(1f, 0.9f, 0.6f, 1f);

            picture.Add(fog);
            turning.Add(picture);
            Add(turning);
            Add(north);
            Add(markerLayer);
        }

        static void Absolute(VisualElement e) { e.style.position = Position.Absolute; }

        /// <param name="defaultPipSize">Pixels, for markers whose icon has no size of its own.</param>
        public void Render(MapFrame frame, MapIconLibrary icons, float defaultPipSize)
        {
            // style.width/height are set by whoever owns this element, in pixels; inside the 3px border the usable square is smaller.
            float size = resolvedStyle.width - resolvedStyle.borderLeftWidth - resolvedStyle.borderRightWidth;
            if (float.IsNaN(size) || size < 8f) return;

            if (!frame.HasArea)
            {
                turning.style.display = DisplayStyle.None;
                north.style.display = DisplayStyle.None;
                HidePips(0);
                return;
            }
            turning.style.display = DisplayStyle.Flex;

            turning.style.left = 0f; turning.style.top = 0f; turning.style.width = size; turning.style.height = size;
            turning.style.rotate = new Rotate(new Angle(frame.RotationClockwise, AngleUnit.Degree));

            // view units (-1..1, y up) -> pixels (0..size, y down)
            var a = frame.ArtRect;
            picture.style.left = (a.X * 0.5f + 0.5f) * size;
            picture.style.top = (0.5f - (a.Y + a.Height) * 0.5f) * size;
            picture.style.width = a.Width * 0.5f * size;
            picture.style.height = a.Height * 0.5f * size;

            var art = frame.Area.Art as TextureMapArt;
            picture.style.backgroundImage = art != null && art.Texture != null ? new StyleBackground(art.Texture) : new StyleBackground(StyleKeyword.None);
            picture.style.backgroundColor = art != null ? new Color(0f, 0f, 0f, 0f) : new Color(0.17f, 0.2f, 0.17f, 1f);

            DrawFog(frame.Fog, frame.Area.Bounds);

            north.style.display = DisplayStyle.Flex;
            PlaceCentered(north, new Vector2(frame.North.X * 0.86f, frame.North.Y * 0.86f), size, 18f, 18f);

            var list = frame.Pips;
            for (int i = 0; i < list.Count; i++)
            {
                var pip = list[i];
                PipElement el = GetPip(i);
                MapIconLibrary.Entry entry = null;
                float px = defaultPipSize;
                if (icons != null && icons.TryGet(pip.Type, out entry))
                {
                    el.SetSprite(entry.sprite, entry.tint);
                    if (entry.size > 0f) px = entry.size;
                }
                else
                {
                    var c = pip.Type.Color;
                    el.SetShape(pip.Type.Shape, new Color(c.R, c.G, c.B, c.A));
                }
                if (pip.Type.Id == MarkerType.Player.Id) px *= 1.25f;
                PlaceCentered(el, new Vector2(pip.Position.X, pip.Position.Y), size, px, px);
                el.style.rotate = pip.Type.ShowsHeading ? new Rotate(new Angle(pip.Heading, AngleUnit.Degree)) : new Rotate(new Angle(0f, AngleUnit.Degree));
                el.style.opacity = pip.IsPinned ? 0.85f : 1f;
                el.style.display = DisplayStyle.Flex;
            }
            HidePips(list.Count);
        }

        // Places an element so its centre is at a view-unit position (x right, y up).
        static void PlaceCentered(VisualElement e, Vector2 viewUnits, float size, float w, float h)
        {
            e.style.width = w;
            e.style.height = h;
            e.style.left = (viewUnits.x * 0.5f + 0.5f) * size - w * 0.5f;
            e.style.top = (0.5f - viewUnits.y * 0.5f) * size - h * 0.5f;
        }

        PipElement GetPip(int index)
        {
            while (pips.Count <= index)
            {
                var p = new PipElement();
                pips.Add(p);
                markerLayer.Add(p);
            }
            return pips[index];
        }

        void HidePips(int from)
        {
            for (int i = from; i < pips.Count; i++) pips[i].style.display = DisplayStyle.None;
        }

        // ------------------------------------------------------------------ fog

        void DrawFog(ExploredGrid grid, MapRect areaBounds)
        {
            if (grid == null) { fog.style.display = DisplayStyle.None; return; }
            fog.style.display = DisplayStyle.Flex;

            if (grid != fogGrid || fogTexture == null)
            {
                if (fogTexture != null) Object.Destroy(fogTexture);
                fogTexture = new Texture2D(grid.Columns, grid.Rows, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "MapFog" };
                fogPixels = new Color32[grid.Columns * grid.Rows];
                fogGrid = grid;
                fogVersion = -1;
                fog.style.backgroundImage = new StyleBackground(fogTexture);
                fog.style.backgroundColor = new Color(0f, 0f, 0f, 0f);
                // the last column/row can reach past the area's edge; sized in percent of the picture, pinned to its south-west corner
                fog.style.left = 0f;
                fog.style.bottom = 0f;
                fog.style.width = Length.Percent(grid.Columns * grid.CellSize / areaBounds.Width * 100f);
                fog.style.height = Length.Percent(grid.Rows * grid.CellSize / areaBounds.Height * 100f);
            }

            if (fogVersion == grid.Version) return;
            Color32 hidden = FogColour;
            Color32 seen = new Color32(0, 0, 0, 0);
            for (int r = 0; r < grid.Rows; r++)
                for (int c = 0; c < grid.Columns; c++)
                    fogPixels[r * grid.Columns + c] = grid.IsExplored(c, r) ? seen : hidden;   // texture row 0 is the south edge
            fogTexture.SetPixels32(fogPixels);
            fogTexture.Apply(false);
            fogVersion = grid.Version;
        }

        /// <summary>Frees the fog texture. Call when the element goes away for good.</summary>
        public void Release()
        {
            if (fogTexture != null) Object.Destroy(fogTexture);
            fogTexture = null; fogGrid = null; fogVersion = -1;
        }
    }
}
