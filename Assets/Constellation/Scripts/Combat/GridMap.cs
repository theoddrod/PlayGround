using System;
using System.Collections.Generic;
using UnityEngine;

namespace Constellation.Combat
{
    public enum AreaShape { Single, Line, Cone, Radius }
    public enum HazardKind { None, Damage, Slow }

    [Serializable]
    public sealed class TileData
    {
        public Vector2Int coordinate;
        public bool walkable = true;
        public int height;
        [Range(0, 3)] public int cover;
        public HazardKind hazard;
    }

    /// <summary>Visual-free map rules. Presentation can render these records however the project needs.</summary>
    public sealed class GridMap
    {
        private readonly TileData[,] tiles;
        private readonly HashSet<Vector2Int> occupied = new HashSet<Vector2Int>();
        public int Width { get; }
        public int Height { get; }
        public GridMap(int width, int height)
        {
            if (width <= 0 || height <= 0) throw new ArgumentOutOfRangeException();
            Width = width; Height = height; tiles = new TileData[width, height];
            for (int x = 0; x < width; x++) for (int y = 0; y < height; y++) tiles[x, y] = new TileData { coordinate = new Vector2Int(x, y) };
        }
        public TileData At(Vector2Int p) => InBounds(p) ? tiles[p.x, p.y] : null;
        public bool InBounds(Vector2Int p) => p.x >= 0 && p.y >= 0 && p.x < Width && p.y < Height;
        public bool IsWalkable(Vector2Int p) => InBounds(p) && tiles[p.x, p.y].walkable && !occupied.Contains(p);
        public void SetOccupied(Vector2Int p, bool value) { if (value) occupied.Add(p); else occupied.Remove(p); }
        public List<Vector2Int> MovementRange(Vector2Int origin, int range)
        {
            var result = new List<Vector2Int>();
            for (int x = Math.Max(0, origin.x - range); x <= Math.Min(Width - 1, origin.x + range); x++)
                for (int y = Math.Max(0, origin.y - range); y <= Math.Min(Height - 1, origin.y + range); y++)
                {
                    var p = new Vector2Int(x, y);
                    if (Manhattan(origin, p) <= range && IsWalkable(p)) result.Add(p);
                }
            return result;
        }
        public bool HasLineOfSight(Vector2Int from, Vector2Int to)
        {
            // Integer grid ray; intermediate blocked/high tiles obscure the target.
            int steps = Math.Max(Math.Abs(to.x - from.x), Math.Abs(to.y - from.y));
            if (steps <= 1) return true;
            int fromHeight = At(from)?.height ?? 0;
            for (int i = 1; i < steps; i++)
            {
                var p = new Vector2Int(Mathf.RoundToInt(Mathf.Lerp(from.x, to.x, i / (float)steps)), Mathf.RoundToInt(Mathf.Lerp(from.y, to.y, i / (float)steps)));
                var tile = At(p);
                if (tile == null || !tile.walkable || tile.height > fromHeight) return false;
            }
            return true;
        }
        public static int Manhattan(Vector2Int a, Vector2Int b) => Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);
    }
}
