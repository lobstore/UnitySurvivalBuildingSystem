using System;
using System.Collections.Generic;
using UnityEngine;

namespace LOGIYGames.SurvivalBuilding
{
    /// <summary>Stable logical identity of one construction piece inside a grid.</summary>
    public readonly struct PieceKey : IEquatable<PieceKey>
    {
        public readonly int PieceId;
        public readonly Vector3Int Anchor;
        public readonly int Variant;

        /// <summary>Creates a piece key.</summary>
        /// <param name="pieceId">Stable identifier from the piece definition.</param>
        /// <param name="anchor">Grid cell used as the piece's anchor.</param>
        /// <param name="variant">Orientation or side variant.</param>
        public PieceKey(int pieceId, Vector3Int anchor, int variant)
        {
            PieceId = pieceId;
            Anchor = anchor;
            Variant = variant;
        }

        /// <inheritdoc/>
        public bool Equals(PieceKey other)
            => PieceId == other.PieceId && Anchor == other.Anchor && Variant == other.Variant;

        /// <inheritdoc/>
        public override bool Equals(object obj) => obj is PieceKey other && Equals(other);

        /// <inheritdoc/>
        public override string ToString() => $"Piece {PieceId} at {Anchor} (variant {Variant})";

        /// <inheritdoc/>
        public override int GetHashCode()
        {
            unchecked
            {
                var hash = PieceId;
                hash = (hash * 397) ^ Anchor.GetHashCode();
                hash = (hash * 397) ^ Variant;
                return hash;
            }
        }

        /// <summary>Checks equality between two piece keys.</summary>
        public static bool operator ==(PieceKey left, PieceKey right) => left.Equals(right);

        /// <summary>Checks inequality between two piece keys.</summary>
        public static bool operator !=(PieceKey left, PieceKey right) => !left.Equals(right);
    }

    /// <summary>Logical category of a reservable construction slot.</summary>
    public enum SlotKind
    {
        Cell,
        Edge,
        Stair,
        Corner
    }

    /// <summary>
    /// Canonical key for a grid slot. Opposite references to the same edge resolve to one slot.
    /// </summary>
    public readonly struct Slot : IEquatable<Slot>
    {
        public readonly SlotKind Kind;
        public readonly Vector3Int Cell;
        public readonly int Side;

        private Slot(SlotKind kind, Vector3Int cell, int side)
        {
            Kind = kind;
            Cell = cell;
            Side = side;
        }

        /// <summary>Creates the slot occupied by a floor cell.</summary>
        public static Slot CellSlot(Vector3Int cell) => new Slot(SlotKind.Cell, cell, 0);

        /// <summary>Creates the stair slot associated with a cell.</summary>
        public static Slot StairSlot(Vector3Int cell) => new Slot(SlotKind.Stair, cell, 0);

        /// <summary>
        /// Creates a canonical edge slot. Adjacent cells referring to the same edge produce equal values.
        /// </summary>
        /// <param name="anchor">Cell from which the edge is referenced.</param>
        /// <param name="side">Side index in the range 0-3; values are normalized modulo four.</param>
        public static Slot Edge(Vector3Int anchor, int side)
        {
            side &= 3;
            var adjacent = anchor + BuildGrid.SideOffset(side);
            return Compare(anchor, adjacent) < 0
                ? new Slot(SlotKind.Edge, anchor, side)
                : new Slot(SlotKind.Edge, adjacent, (side + 2) & 3);
        }

        /// <summary>
        /// Creates a canonical corner slot. Each of the four cells sharing a corner resolves to the same slot.
        /// X and Z are stored in doubled cell coordinates so half-cell corners remain exact integers.
        /// </summary>
        /// <param name="anchor">One of the floor cells adjacent to the corner.</param>
        /// <param name="corner">Corner between this side and the next clockwise side, normalized modulo four.</param>
        public static Slot Corner(Vector3Int anchor, int corner)
        {
            var offset = BuildGrid.CornerOffset(corner);
            var canonicalCorner = new Vector3Int(
                anchor.x * 2 + Mathf.RoundToInt(offset.x * 2f),
                anchor.y,
                anchor.z * 2 + Mathf.RoundToInt(offset.z * 2f));

            return new Slot(SlotKind.Corner, canonicalCorner, 0);
        }

        /// <inheritdoc/>
        public bool Equals(Slot other)
            => Kind == other.Kind && Cell == other.Cell && Side == other.Side;

        /// <inheritdoc/>
        public override bool Equals(object obj) => obj is Slot other && Equals(other);

        /// <inheritdoc/>
        public override string ToString()
            => Kind == SlotKind.Edge
                ? $"{Kind} at {Cell}, side {Side}"
                : $"{Kind} at {Cell}";

        /// <inheritdoc/>
        public override int GetHashCode()
        {
            unchecked
            {
                var hash = (int)Kind;
                hash = (hash * 397) ^ Cell.GetHashCode();
                hash = (hash * 397) ^ Side;
                return hash;
            }
        }

        /// <summary>Checks whether two slots refer to the same logical grid location.</summary>
        public static bool operator ==(Slot left, Slot right) => left.Equals(right);

        /// <summary>Checks whether two slots refer to different logical grid locations.</summary>
        public static bool operator !=(Slot left, Slot right) => !left.Equals(right);

        private static int Compare(Vector3Int left, Vector3Int right)
        {
            if (left.x != right.x) return left.x.CompareTo(right.x);
            if (left.y != right.y) return left.y.CompareTo(right.y);
            return left.z.CompareTo(right.z);
        }
    }

    /// <summary>World-space dimensions shared by newly created building grids.</summary>
    [Serializable]
    public class GridSettings
    {
        [Min(0.25f)] public float Cell = 2f;
        [Min(0.25f)] public float Level = 2f;
    }

}
