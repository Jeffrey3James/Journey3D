using System;
using System.Collections.Generic;

namespace Maps
{
    /// <summary>Which cells of one area the player has seen. One byte per cell (0 = hidden, 1 = explored).</summary>
    public sealed class ExploredGrid
    {
        readonly byte[] cells;

        public readonly MapAreaId Area;
        public readonly MapRect Bounds;
        public readonly float CellSize;
        public readonly int Columns;
        public readonly int Rows;

        /// <summary>Goes up every time a cell is revealed. A renderer redraws its fog only when this changes.</summary>
        public int Version { get; private set; }

        public ExploredGrid(MapAreaDef area)
        {
            if (area.FogCellSize <= 0f) throw new ArgumentException("This area has no fog.", "area");
            Area = area.Id;
            Bounds = area.Bounds;
            CellSize = area.FogCellSize;
            Columns = Math.Max(1, (int)Math.Ceiling(area.Bounds.Width / CellSize));
            Rows = Math.Max(1, (int)Math.Ceiling(area.Bounds.Height / CellSize));
            cells = new byte[Columns * Rows];
        }

        public bool IsExplored(int column, int row)
        {
            if (column < 0 || column >= Columns || row < 0 || row >= Rows) return false;
            return cells[row * Columns + column] != 0;
        }

        public bool IsExplored(MapVec world)
        {
            if (!Bounds.Contains(world)) return false;
            int c = Math.Min(Columns - 1, (int)((world.X - Bounds.X) / CellSize));
            int r = Math.Min(Rows - 1, (int)((world.Y - Bounds.Y) / CellSize));
            return cells[r * Columns + c] != 0;
        }

        /// <summary>Marks every cell whose centre is within radius of the point. Returns how many were newly revealed.</summary>
        public int Reveal(MapVec center, float radius)
        {
            int c0 = Math.Max(0, (int)Math.Floor((center.X - radius - Bounds.X) / CellSize));
            int c1 = Math.Min(Columns - 1, (int)Math.Floor((center.X + radius - Bounds.X) / CellSize));
            int r0 = Math.Max(0, (int)Math.Floor((center.Y - radius - Bounds.Y) / CellSize));
            int r1 = Math.Min(Rows - 1, (int)Math.Floor((center.Y + radius - Bounds.Y) / CellSize));
            float sqr = radius * radius;
            int added = 0;
            for (int r = r0; r <= r1; r++)
            {
                for (int c = c0; c <= c1; c++)
                {
                    int i = r * Columns + c;
                    if (cells[i] != 0) continue;
                    float cx = Bounds.X + (c + 0.5f) * CellSize - center.X;
                    float cy = Bounds.Y + (r + 0.5f) * CellSize - center.Y;
                    if (cx * cx + cy * cy > sqr) continue;
                    cells[i] = 1;
                    added++;
                }
            }
            if (added > 0) Version++;
            return added;
        }

        /// <summary>Reveals everything (a map item, a cheat, a cleared dungeon).</summary>
        public void RevealAll()
        {
            for (int i = 0; i < cells.Length; i++) cells[i] = 1;
            Version++;
        }

        public float ExploredFraction
        {
            get
            {
                int n = 0;
                for (int i = 0; i < cells.Length; i++) if (cells[i] != 0) n++;
                return (float)n / cells.Length;
            }
        }

        internal byte[] CopyCells() { var copy = new byte[cells.Length]; Array.Copy(cells, copy, cells.Length); return copy; }

        internal bool TryLoad(AreaExploration saved)
        {
            if (saved.Columns != Columns || saved.Rows != Rows || saved.Cells == null || saved.Cells.Length != cells.Length) return false;
            Array.Copy(saved.Cells, cells, cells.Length);
            Version++;
            return true;
        }
    }

    /// <summary>The save data for the fog of one area. Plain fields, so JsonUtility or any serializer can write it.</summary>
    [Serializable]
    public sealed class AreaExploration
    {
        public int Area;
        public int Columns;
        public int Rows;
        public byte[] Cells;
    }

    /// <summary>The save data for every area's fog.</summary>
    [Serializable]
    public sealed class ExplorationSnapshot
    {
        public List<AreaExploration> Areas = new List<AreaExploration>();
    }

    /// <summary>The fog of every area. Grids are made on first use, so an area costs nothing until the player is in it.</summary>
    public sealed class Exploration
    {
        readonly MapRegistry registry;
        readonly Dictionary<MapAreaId, ExploredGrid> grids = new Dictionary<MapAreaId, ExploredGrid>();
        readonly Dictionary<MapAreaId, AreaExploration> pending = new Dictionary<MapAreaId, AreaExploration>();

        public Exploration(MapRegistry registry)
        {
            if (registry == null) throw new ArgumentNullException("registry");
            this.registry = registry;
        }

        /// <summary>The fog grid for this area, or null if the area is unknown or has no fog.</summary>
        public ExploredGrid GridFor(MapAreaId id)
        {
            var def = registry.GetArea(id);
            if (def == null || def.FogCellSize <= 0f) return null;

            ExploredGrid grid;
            // The area was edited (new bounds or cell size) since the grid was made: start a matching one.
            if (grids.TryGetValue(id, out grid) && grid.CellSize == def.FogCellSize && grid.Bounds.Width == def.Bounds.Width && grid.Bounds.Height == def.Bounds.Height) return grid;

            var fresh = new ExploredGrid(def);
            AreaExploration saved;
            if (pending.TryGetValue(id, out saved) && fresh.TryLoad(saved)) pending.Remove(id);
            grids[id] = fresh;
            return fresh;
        }

        public int Reveal(MapAreaId area, MapVec center, float radius)
        {
            var grid = GridFor(area);
            return grid == null ? 0 : grid.Reveal(center, radius);
        }

        /// <summary>True if the spot has been seen, or the area has no fog at all.</summary>
        public bool IsExplored(MapAreaId area, MapVec world)
        {
            var grid = GridFor(area);
            return grid == null || grid.IsExplored(world);
        }

        public ExplorationSnapshot Save()
        {
            var snap = new ExplorationSnapshot();
            foreach (var g in grids.Values)
                snap.Areas.Add(new AreaExploration { Area = g.Area.Value, Columns = g.Columns, Rows = g.Rows, Cells = g.CopyCells() });
            foreach (var p in pending.Values) snap.Areas.Add(p);   // fog of areas not yet visited this session is kept, not lost
            return snap;
        }

        /// <summary>Replaces the fog with a saved one. Areas that are not registered yet are applied when they are.</summary>
        public void Load(ExplorationSnapshot snapshot)
        {
            grids.Clear();
            pending.Clear();
            if (snapshot == null) return;
            for (int i = 0; i < snapshot.Areas.Count; i++)
            {
                var a = snapshot.Areas[i];
                pending[new MapAreaId(a.Area)] = a;
            }
        }
    }
}
