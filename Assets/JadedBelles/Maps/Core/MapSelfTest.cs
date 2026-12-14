using System;
using System.Collections.Generic;
using System.Text;

namespace Maps
{
    /// <summary>
    /// Checks the map rules without Unity. Tools > Engine > Run map self-tests prints the result.
    /// Returns a report; any line starting with FAIL is a bug.
    /// </summary>
    public static class MapSelfTest
    {
        sealed class Viewer : IMapViewer
        {
            public MapAreaId Area { get; set; }
            public MapVec Position { get; set; }
            public float Heading { get; set; }
        }

        static int passed, failed;
        static StringBuilder log;

        public static string Run()
        {
            passed = 0; failed = 0; log = new StringBuilder();
            Areas(); Fog(); Saving(); Placement(); Pinning(); Filters(); Zoom(); FreeCamera(); System_();
            log.Insert(0, "Map self-tests: " + passed + " passed, " + failed + " failed\n");
            return log.ToString();
        }

        static void Check(bool ok, string what)
        {
            if (ok) passed++;
            else { failed++; log.AppendLine("FAIL: " + what); }
        }

        static bool Near(float a, float b) { return Math.Abs(a - b) < 0.001f; }
        static bool Near(MapVec a, float x, float y) { return Near(a.X, x) && Near(a.Y, y); }

        static readonly MapAreaId Meadow = new MapAreaId(2);
        static readonly MapAreaId Cave = new MapAreaId(3);

        static MapSystem Fresh(float fog = 0f)
        {
            var s = new MapSystem();
            s.Registry.AddArea(new MapAreaDef(Meadow, "Meadow", MapRect.FromCenter(MapVec.Zero, 200f, 200f), null, fog));
            s.Registry.AddArea(new MapAreaDef(Cave, "Cave", MapRect.FromCenter(MapVec.Zero, 50f, 50f)));
            return s;
        }

        static void Areas()
        {
            bool threw = false;
            try { new MapAreaDef(MapAreaId.None, "x", new MapRect(0, 0, 1, 1)); } catch (ArgumentException) { threw = true; }
            Check(threw, "an area with no id is refused");
            threw = false;
            try { new MapAreaDef(Meadow, "x", new MapRect(0, 0, 0, 5)); } catch (ArgumentException) { threw = true; }
            Check(threw, "an area with no size is refused");
            Check(MarkerType.Get(1) == MarkerType.Player && MarkerType.Get(8) == MarkerType.Landmark, "built-in marker ids are fixed");
            var custom = MarkerType.Define("Herb", MapColor.White);
            Check(custom.Id >= 100 && MarkerType.Get(custom.Id) == custom, "custom marker types get their own id");
        }

        static void Fog()
        {
            var s = Fresh(fog: 10f);
            var grid = s.Exploration.GridFor(Meadow);
            Check(grid != null && grid.Columns == 20 && grid.Rows == 20, "a 200x200 area with 10-unit cells has 20x20 cells");
            Check(s.Exploration.GridFor(Cave) == null, "an area with no fog has no grid");
            Check(s.Exploration.IsExplored(Cave, new MapVec(5, 5)), "an area with no fog counts as explored");
            Check(!grid.IsExplored(new MapVec(0, 0)), "fog starts hidden");
            int v0 = grid.Version;
            int added = grid.Reveal(new MapVec(0, 0), 12f);
            Check(added > 0 && grid.IsExplored(new MapVec(0, 0)), "revealing uncovers the spot");
            Check(grid.Version == v0 + 1, "revealing bumps the version once");
            Check(grid.Reveal(new MapVec(0, 0), 12f) == 0 && grid.Version == v0 + 1, "revealing the same spot again changes nothing");
            Check(!grid.IsExplored(new MapVec(90, 90)), "far away stays hidden");
            Check(!grid.IsExplored(new MapVec(500, 0)), "outside the area counts as hidden");
            Check(grid.Reveal(new MapVec(1000, 1000), 5f) == 0, "revealing outside the area is harmless");
            grid.RevealAll();
            Check(Near(grid.ExploredFraction, 1f), "RevealAll uncovers everything");
        }

        static void Saving()
        {
            var a = Fresh(fog: 10f);
            a.Exploration.Reveal(Meadow, new MapVec(30, 30), 15f);
            var snap = a.Exploration.Save();

            var b = new MapSystem();
            b.Exploration.Load(snap);                                           // loaded BEFORE the area exists
            b.Registry.AddArea(new MapAreaDef(Meadow, "Meadow", MapRect.FromCenter(MapVec.Zero, 200f, 200f), null, 10f));
            Check(b.Exploration.GridFor(Meadow).IsExplored(new MapVec(30, 30)), "saved fog comes back when its area is registered");
            Check(!b.Exploration.GridFor(Meadow).IsExplored(new MapVec(-60, -60)), "and only what was explored");

            var c = new MapSystem();
            c.Exploration.Load(snap);
            c.Registry.AddArea(new MapAreaDef(Meadow, "Meadow", MapRect.FromCenter(MapVec.Zero, 100f, 100f), null, 10f));
            Check(!c.Exploration.GridFor(Meadow).IsExplored(new MapVec(30, 30)), "fog saved for a differently sized area is dropped, not misapplied");

            var d = new MapSystem();
            d.Exploration.Load(snap);
            Check(d.Exploration.Save().Areas.Count == 1, "fog of an area not visited yet survives a save");
        }

        static void Placement()
        {
            var s = Fresh();
            var viewer = new Viewer { Area = Meadow, Position = new MapVec(10, 10), Heading = 0f };
            s.Viewer = viewer;
            s.Minimap.Settings.Orientation = MapOrientation.NorthUp;
            s.Minimap.SetZoom(0);                                   // radius 25
            s.Registry.Add(new MapMarker(MarkerType.Npc, Meadow, new MapVec(22.5f, 10)));   // 12.5 east
            var f = s.BuildMinimap();
            Check(f.HasArea && f.Pips.Count == 1, "a marker in view becomes a pip");
            Check(Near(f.Pips[0].Position, 0.5f, 0f), "12.5 east at radius 25 is half way right");
            Check(Near(f.North, 0f, 1f) && Near(f.RotationClockwise, 0f), "north up: no rotation");

            // facing east (heading 90), ViewerUp: east must be at the TOP
            s.Minimap.Settings.Orientation = MapOrientation.ViewerUp;
            viewer.Heading = 90f;
            f = s.BuildMinimap();
            Check(Near(f.Pips[0].Position, 0f, 0.5f), "facing east, a thing to the east is straight ahead (up)");
            Check(Near(f.North, -1f, 0f), "facing east, north is to the left");
            Check(Near(f.RotationClockwise, -90f), "the art turns -90 clockwise (90 counter-clockwise)");

            // the art: viewer on the centre of a 200 wide area at radius 25 -> art is 8 view-units wide, centred
            viewer.Position = MapVec.Zero; viewer.Heading = 0f;
            f = s.BuildMinimap();
            Check(Near(f.ArtRect.Width, 8f) && Near(f.ArtRect.X, -4f) && Near(f.ArtRect.Y, -4f), "art rect scales and centres on the viewer");

            // a marker's own heading is shown relative to the map's turn
            var enemy = new MapMarker(MarkerType.Enemy, Meadow, new MapVec(5, 0)) { Heading = 90f };
            s.Registry.Add(enemy);
            viewer.Heading = 90f;
            f = s.BuildMinimap();
            MapPip pip = f.Pips.Find(p => p.Marker == enemy);
            Check(Near(pip.Heading, 0f), "an enemy facing the same way as the viewer points up");
        }

        static void Pinning()
        {
            var s = Fresh();
            s.Viewer = new Viewer { Area = Meadow, Position = MapVec.Zero };
            s.Minimap.Settings.Orientation = MapOrientation.NorthUp;
            s.Minimap.SetZoom(0);                                   // radius 25
            var quest = new MapMarker(MarkerType.Quest, Meadow, new MapVec(100, 0));
            var enemy = new MapMarker(MarkerType.Enemy, Meadow, new MapVec(100, 0));
            s.Registry.Add(quest); s.Registry.Add(enemy);
            var f = s.BuildMinimap();
            Check(f.Pips.Count == 1 && f.Pips[0].Marker == quest, "a far quest marker stays, a far enemy is dropped");
            Check(f.Pips[0].IsPinned && Near(f.Pips[0].Position, 0.9f, 0f), "the quest marker is pinned inside the rim");

            quest.Position = new MapVec(100, 100);
            s.Minimap.Settings.Shape = MapShape.Square;
            f = s.BuildMinimap();
            Check(Near(Math.Max(Math.Abs(f.Pips[0].Position.X), Math.Abs(f.Pips[0].Position.Y)), 0.9f), "on a square map the pin sits on the square rim");
        }

        static void Filters()
        {
            var s = Fresh(fog: 10f);
            s.Viewer = new Viewer { Area = Meadow, Position = MapVec.Zero };
            s.Minimap.Settings.Orientation = MapOrientation.NorthUp;
            var everywhere = new MapMarker(MarkerType.Landmark, MapAreaId.None, new MapVec(3, 3));
            var elsewhere = new MapMarker(MarkerType.Landmark, Cave, new MapVec(3, 3));
            var hidden = new MapMarker(MarkerType.Npc, Meadow, new MapVec(4, 4)) { IsVisible = false };
            var inFog = new MapMarker(MarkerType.Item, Meadow, new MapVec(20, 20));
            s.Registry.Add(everywhere); s.Registry.Add(elsewhere); s.Registry.Add(hidden); s.Registry.Add(inFog);
            s.Update();                                              // reveals around the viewer (15), so (20,20) is still fogged
            var f = s.BuildMinimap();
            Check(f.Pips.Count == 1 && f.Pips[0].Marker == everywhere, "area-less marker shows, other-area and invisible ones don't, fogged item hidden");
            s.Exploration.GridFor(Meadow).RevealAll();
            f = s.BuildMinimap();
            Check(f.Pips.Exists(p => p.Marker == inFog), "the fogged item appears once explored");

            var legend = MarkerType.Define("MapOnly", MapColor.White);
            legend.ShowOnMinimap = false;
            s.Registry.Add(new MapMarker(legend, Meadow, new MapVec(1, 1)));
            Check(!s.BuildMinimap().Pips.Exists(p => p.Type == legend), "a type that is off the minimap is left out of it");
            Check(s.BuildFullMap().Pips.Exists(p => p.Type == legend), "but shown on the full map");

            var low = new MapMarker(MarkerType.Landmark, Meadow, new MapVec(2, 2));
            var high = new MapMarker(MarkerType.Quest, Meadow, new MapVec(2, 2));
            s.Registry.Add(high); s.Registry.Add(low);
            f = s.BuildMinimap();
            Check(f.Pips.FindIndex(p => p.Marker == low) < f.Pips.FindIndex(p => p.Marker == high), "higher-order types are drawn later (on top)");
        }

        static void Zoom()
        {
            var s = Fresh();
            int changes = 0;
            s.Minimap.ZoomChanged += () => changes++;
            s.Minimap.SetZoom(0);
            s.Minimap.ZoomIn(); s.Minimap.ZoomIn();
            Check(s.Minimap.ZoomIndex == 0, "zooming in stops at the closest step");
            s.Minimap.ZoomOut(); s.Minimap.ZoomOut(); s.Minimap.ZoomOut(); s.Minimap.ZoomOut();
            Check(s.Minimap.ZoomIndex == s.Minimap.ZoomSteps - 1, "zooming out stops at the farthest step");
            Check(changes >= 1 && Near(s.Minimap.ViewRadius, 70f), "zoom raises its event and changes the radius");
        }

        static void FreeCamera()
        {
            var s = Fresh();
            s.Viewer = new Viewer { Area = Meadow, Position = new MapVec(30, 0), Heading = 45f };
            var f = s.BuildFullMap();
            Check(Near(f.RotationClockwise, 0f), "the full map never rotates");
            s.FullMap.Pan(new MapVec(1000, 0));
            f = s.BuildFullMap();
            // camera clamped to the east edge (x = 100): the area's west edge is 200 units left of the centre
            Check(Near(f.ArtRect.X, -200f / s.FullMap.ViewRadius), "panning stops at the edge of the area");
            s.FullMap.Recenter();
            f = s.BuildFullMap();
            Check(Near(f.ArtRect.X, (-100f - 30f) / s.FullMap.ViewRadius), "recentering puts the camera back on the viewer");
            s.FullMap.AreaOverride = Cave;
            f = s.BuildFullMap();
            Check(f.Area.Id == Cave, "the full map can browse another area");
        }

        static void System_()
        {
            var s = Fresh(fog: 10f);
            var viewer = new Viewer { Area = Meadow, Position = MapVec.Zero };
            s.Viewer = viewer;
            var seen = new List<string>();
            s.AreaChanged += (o, n) => seen.Add(o.Value + ">" + n.Value);
            s.Update();
            viewer.Area = Cave;
            s.Update();
            s.Update();
            Check(seen.Count == 2 && seen[0] == "0>2" && seen[1] == "2>3", "AreaChanged fires once per change");
            Check(s.CurrentArea == Cave, "CurrentArea follows the viewer");
            viewer.Area = MapAreaId.None;
            s.Update();
            Check(!s.BuildMinimap().HasArea, "no area means an empty frame, not an error");
            s.Viewer = null;
            s.Update();
            Check(!s.BuildMinimap().HasArea, "no viewer means an empty frame, not an error");
        }
    }
}
