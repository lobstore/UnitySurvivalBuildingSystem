using System;
using System.Collections.Generic;
using UnityEngine;

namespace LOGIYGames.SurvivalBuilding
{
    /// <summary>
    /// Stores the coordinate system, occupancy map and support graph for one connected building.
    /// </summary>
    public class BuildGrid : MonoBehaviour
    {
        /// <summary>Unique horizontal columns occupied by registered pieces.</summary>
        public readonly HashSet<Vector2Int> Columns = new();

        public Vector3 Origin;
        public Quaternion Rotation;
        public float Cell = 2f;
        public float Level = 2f;

        public Vector3Int MinCell = new(int.MaxValue, int.MaxValue, int.MaxValue);
        public Vector3Int MaxCell = new(int.MinValue, int.MinValue, int.MinValue);

        /// <summary>Indicates whether the grid currently contains at least one piece.</summary>
        public bool HasCells => Occupied.Count > 0;

        /// <summary>Maps each piece key to its runtime component.</summary>
        public readonly Dictionary<PieceKey, BuildPiece> Occupied = new();

        /// <summary>Maps each logical slot to the piece key that occupies it.</summary>
        public readonly Dictionary<Slot, PieceKey> SlotIndex = new();

        /// <summary>Converts a grid cell coordinate to its world-space center.</summary>
        /// <param name="cell">Grid coordinate.</param>
        /// <returns>World-space cell center.</returns>
        public Vector3 CellCenter(Vector3Int cell)
            => Origin + Rotation * new Vector3(cell.x * Cell, cell.y * Level, cell.z * Cell);

        /// <summary>Gets the world-space center point on the requested cell edge.</summary>
        /// <param name="cell">Grid coordinate containing the edge.</param>
        /// <param name="side">Edge direction, normalized modulo four.</param>
        /// <returns>World-space edge center.</returns>
        public Vector3 EdgePoint(Vector3Int cell, int side)
            => CellCenter(cell) + Rotation * (SideDir(side) * (Cell * 0.5f));

        /// <summary>Gets the world-space position of a floor-cell corner.</summary>
        /// <param name="cell">One of the floor cells adjacent to the corner.</param>
        /// <param name="corner">Corner index from zero to three.</param>
        public Vector3 CornerPoint(Vector3Int cell, int corner)
            => CellCenter(cell) + Rotation * (CornerOffset(corner) * Cell);

        /// <summary>Converts a world-space point to the nearest grid cell.</summary>
        /// <param name="worldPosition">World-space position.</param>
        /// <returns>Nearest integer grid coordinate.</returns>
        public Vector3Int WorldToCell(Vector3 worldPosition)
        {
            var local = Quaternion.Inverse(Rotation) * (worldPosition - Origin);
            var safeCell = Mathf.Max(Cell, 0.0001f);
            var safeLevel = Mathf.Max(Level, 0.0001f);

            return new Vector3Int(
                Mathf.RoundToInt(local.x / safeCell),
                Mathf.RoundToInt(local.y / safeLevel),
                Mathf.RoundToInt(local.z / safeCell));
        }

        /// <summary>Finds the horizontal grid side closest to a world-space direction.</summary>
        /// <param name="worldDirection">Direction in world space.</param>
        /// <returns>Side index from 0 to 3.</returns>
        public int SideFromWorld(Vector3 worldDirection)
        {
            var local = Quaternion.Inverse(Rotation) * worldDirection;
            local.y = 0f;

            return Mathf.Abs(local.x) > Mathf.Abs(local.z)
                ? (local.x > 0f ? 1 : 3)
                : (local.z > 0f ? 0 : 2);
        }

        /// <summary>Gets the local-space unit direction for a grid side.</summary>
        /// <param name="side">Side index, normalized modulo four.</param>
        public static Vector3 SideDir(int side) => (side & 3) switch
        {
            0 => Vector3.forward,
            1 => Vector3.right,
            2 => Vector3.back,
            _ => Vector3.left
        };

        /// <summary>Gets the local-space half-cell offset from a cell center to one of its four corners.</summary>
        /// <param name="corner">Corner index from zero to three.</param>
        public static Vector3 CornerOffset(int corner)
            => (SideDir(corner) + SideDir((corner + 1) & 3)) * 0.5f;

        /// <summary>Gets the cell-coordinate offset for a grid side.</summary>
        /// <param name="side">Side index, normalized modulo four.</param>
        public static Vector3Int SideOffset(int side) => (side & 3) switch
        {
            0 => new Vector3Int(0, 0, 1),
            1 => new Vector3Int(1, 0, 0),
            2 => new Vector3Int(0, 0, -1),
            _ => new Vector3Int(-1, 0, 0)
        };

        /// <summary>
        /// Registers a piece and all its occupied slots. The operation validates the entire registration
        /// before mutating the indexes, preventing partial index updates.
        /// </summary>
        /// <param name="key">Logical key of the piece.</param>
        /// <param name="piece">Runtime piece component.</param>
        /// <param name="slots">All slots occupied by the piece.</param>
        /// <exception cref="ArgumentNullException">A required argument is missing.</exception>
        /// <exception cref="InvalidOperationException">The key or any requested slot is already occupied.</exception>
        public void Register(PieceKey key, BuildPiece piece, IEnumerable<Slot> slots)
        {
            if (piece == null)
                throw new ArgumentNullException(nameof(piece));
            if (slots == null)
                throw new ArgumentNullException(nameof(slots));
            if (piece.Definition == null)
                throw new ArgumentException("The piece has no definition.", nameof(piece));

            Register(key, piece, slots, piece.Definition.GetOccupiedColumns(key));
        }

        /// <summary>
        /// Registers a piece using precomputed slots and columns.
        /// Internal callers can validate custom definition enumerables before replacing existing pieces.
        /// </summary>
        internal void Register(
            PieceKey key,
            BuildPiece piece,
            IEnumerable<Slot> slots,
            IEnumerable<Vector2Int> columns)
        {
            if (piece == null) throw new ArgumentNullException(nameof(piece));
            if (slots == null) throw new ArgumentNullException(nameof(slots));
            if (columns == null) throw new ArgumentNullException(nameof(columns));
            if (piece.Definition == null) throw new ArgumentException("The piece has no definition.", nameof(piece));
            if (piece.Grid != this)
                throw new ArgumentException("The piece must be initialized for this grid before registration.", nameof(piece));
            if (piece.Key != key)
                throw new ArgumentException("The registration key must match the piece key.", nameof(key));
            if (Occupied.ContainsKey(key))
                throw new InvalidOperationException($"Piece '{key}' is already registered.");

            // Materialize and validate every sequence before changing any index.
            var slotList = new List<Slot>(slots);
            var uniqueSlots = new HashSet<Slot>();
            foreach (var slot in slotList)
            {
                if (!uniqueSlots.Add(slot))
                    throw new InvalidOperationException($"Piece '{key}' attempts to occupy slot '{slot}' more than once.");
                if (SlotIndex.ContainsKey(slot))
                    throw new InvalidOperationException($"Slot '{slot}' is already occupied.");
            }

            var columnSet = new HashSet<Vector2Int>(columns);

            Occupied.Add(key, piece);
            foreach (var slot in slotList)
                SlotIndex.Add(slot, key);

            foreach (var column in columnSet)
                Columns.Add(column);

            MinCell = Vector3Int.Min(MinCell, key.Anchor);
            MaxCell = Vector3Int.Max(MaxCell, key.Anchor);
        }

        /// <summary>Unregisters a piece by key and removes all slot-index entries owned by it.</summary>
        /// <param name="key">Key of the piece to unregister.</param>
        public void Unregister(PieceKey key)
        {
            Occupied.Remove(key);

            var ownedSlots = new List<Slot>();
            foreach (var pair in SlotIndex)
            {
                if (pair.Value == key)
                    ownedSlots.Add(pair.Key);
            }

            foreach (var slot in ownedSlots)
                SlotIndex.Remove(slot);

            RebuildColumns();
            RebuildBounds();
        }

        /// <summary>Unregisters a piece using its known slot list.</summary>
        /// <param name="key">Key of the piece to unregister.</param>
        /// <param name="slots">Slots previously registered for the piece.</param>
        public void Unregister(PieceKey key, IEnumerable<Slot> slots)
        {
            if (slots == null)
            {
                Unregister(key);
                return;
            }

            Occupied.Remove(key);

            foreach (var slot in slots)
            {
                // Do not remove another piece's index entry if the grid was already inconsistent.
                if (SlotIndex.TryGetValue(slot, out var owner) && owner == key)
                    SlotIndex.Remove(slot);
            }

            RebuildColumns();
            RebuildBounds();
        }

        /// <summary>Checks whether a slot is currently occupied.</summary>
        /// <param name="slot">Slot to inspect.</param>
        public bool IsSlotOccupied(Slot slot) => SlotIndex.ContainsKey(slot);

        /// <summary>Tries to resolve a slot to its registered runtime piece.</summary>
        /// <param name="slot">Slot to inspect.</param>
        /// <param name="piece">Resolved piece, or <see langword="null"/> when lookup fails.</param>
        /// <returns><see langword="true"/> when the slot maps to a live registered piece.</returns>
        public bool TryGetPieceAtSlot(Slot slot, out BuildPiece piece)
        {
            piece = null;
            return SlotIndex.TryGetValue(slot, out var key)
                && Occupied.TryGetValue(key, out piece)
                && piece != null;
        }

        /// <summary>
        /// Determines whether all remaining pieces would still be connected to a ground-supported piece
        /// after removing the supplied key.
        /// </summary>
        /// <param name="removedKey">Piece key hypothetically removed from this grid.</param>
        /// <returns><see langword="true"/> when no remaining piece would become unsupported.</returns>
        public bool WouldRemainSupported(PieceKey removedKey)
        {
            if (Occupied.Count == 0)
                return true;

            if (Occupied.Count == 1 && Occupied.ContainsKey(removedKey))
                return true;

            var visited = new HashSet<PieceKey>();
            var queue = new Queue<PieceKey>();

            foreach (var pair in Occupied)
            {
                if (pair.Key == removedKey || pair.Value == null || pair.Value.Definition == null
                    || pair.Value.Grid != this || pair.Value.Key != pair.Key)
                {
                    continue;
                }

                if (pair.Value.Definition.IsSupportAnchor(pair.Key, this))
                {
                    if (visited.Add(pair.Key))
                        queue.Enqueue(pair.Key);
                }
            }

            while (queue.Count > 0)
            {
                var currentKey = queue.Dequeue();
                if (!Occupied.TryGetValue(currentKey, out var current) || current == null || current.Definition == null)
                    continue;

                foreach (var dependent in current.Definition.GetDependents(currentKey, this))
                {
                    if (dependent == null || dependent.Definition == null || dependent.Key == removedKey || dependent.Grid != this)
                        continue;

                    // Ignore stale or foreign references returned by custom definition code.
                    if (Occupied.TryGetValue(dependent.Key, out var registered)
                        && registered == dependent
                        && visited.Add(dependent.Key))
                    {
                        queue.Enqueue(dependent.Key);
                    }
                }
            }

            foreach (var pair in Occupied)
            {
                if (pair.Key != removedKey && !visited.Contains(pair.Key))
                    return false;
            }

            return true;
        }

        /// <summary>Measures the shortest distance from a world point to the grid's axis-aligned cell bounds.</summary>
        /// <param name="worldPosition">World-space position to measure from.</param>
        /// <returns>Distance in world units, or <see cref="float.MaxValue"/> for an empty grid.</returns>
        public float DistanceToBounds(Vector3 worldPosition)
        {
            if (!HasCells)
                return float.MaxValue;

            var local = Quaternion.Inverse(Rotation) * (worldPosition - Origin);
            var safeCell = Mathf.Max(Cell, 0.0001f);
            var safeLevel = Mathf.Max(Level, 0.0001f);

            var cellX = local.x / safeCell;
            var cellY = local.y / safeLevel;
            var cellZ = local.z / safeCell;

            var dx = (cellX - Mathf.Clamp(cellX, MinCell.x, MaxCell.x)) * safeCell;
            var dy = (cellY - Mathf.Clamp(cellY, MinCell.y, MaxCell.y)) * safeLevel;
            var dz = (cellZ - Mathf.Clamp(cellZ, MinCell.z, MaxCell.z)) * safeCell;

            return Mathf.Sqrt(dx * dx + dy * dy + dz * dz);
        }

        /// <summary>Rebuilds the set of horizontal columns from the current occupancy map.</summary>
        private void RebuildColumns()
        {
            Columns.Clear();
            foreach (var pair in Occupied)
            {
                if (pair.Value == null || pair.Value.Definition == null)
                    continue;

                foreach (var column in pair.Value.Definition.GetOccupiedColumns(pair.Key))
                    Columns.Add(column);
            }
        }

        /// <summary>Recalculates the minimum and maximum occupied anchor coordinates.</summary>
        private void RebuildBounds()
        {
            if (Occupied.Count == 0)
            {
                MinCell = new Vector3Int(int.MaxValue, int.MaxValue, int.MaxValue);
                MaxCell = new Vector3Int(int.MinValue, int.MinValue, int.MinValue);
                return;
            }

            var min = new Vector3Int(int.MaxValue, int.MaxValue, int.MaxValue);
            var max = new Vector3Int(int.MinValue, int.MinValue, int.MinValue);

            foreach (var key in Occupied.Keys)
            {
                min = Vector3Int.Min(min, key.Anchor);
                max = Vector3Int.Max(max, key.Anchor);
            }

            MinCell = min;
            MaxCell = max;
        }
    }

}
