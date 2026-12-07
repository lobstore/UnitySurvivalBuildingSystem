using System;
using System.Collections.Generic;
using UnityEngine;

namespace LOGIYGames.SurvivalBuilding
{
    /// <summary>Material-specific prefab references for a piece definition.</summary>
    [Serializable]
    public class MaterialVariant
    {
        public MaterialDefinition Material;
        public GameObject Prefab;
        public GameObject GhostPrefab;
    }

    /// <summary>All data available to a piece while it evaluates a placement attempt.</summary>
    public struct PlacementContext
    {
        public RaycastHit Hit;
        public BuildPiece HitPiece;
        public BuildMarker HitMarker;
        public BuildGrid Grid;
        public Vector3 ObserverPosition;
        public MaterialDefinition Material;
        public BuildInputState Input;
        public float FirstYaw;
        public float FloorThickness;
    }

    /// <summary>Complete preview and commit data produced by a piece definition.</summary>
    public struct PlacementResult
    {
        public bool Show;
        public bool Valid;
        public PlacementFailReason FailReason;
        public PieceKey Key;
        public Vector3 Position;
        public Quaternion Rotation;
        public BuildGrid TargetGrid;
        public GameObject Prefab;
        public GameObject GhostPrefab;
    }

    /// <summary>Reasons why a placed piece cannot be removed safely.</summary>
    public enum DestroyFailReason
    {
        None,
        HasStairOnFloor,
        HasWallOnFloor,
        HasFloorOnWall,
        HasFloorOnStair,
        WouldOrphanAdjacentFloor,
        HasFloorOnPillar,
        HasPillarOnFloor,
    }

    /// <summary>Reasons why a placement attempt is invalid.</summary>
    public enum PlacementFailReason
    {
        None,
        WrongSurface,
        SlotOccupied,
        NoSupport,
        CrossesOtherGrid,
        BlockedByWorld,
        NoMaterialVariant,
        CantileverTooFar,
    }

    /// <summary>Candidate position offered by a placement marker.</summary>
    public struct MarkerSpot
    {
        public PieceDefinition Piece;
        public BuildGrid Grid;
        public PieceKey Key;
        public Vector3 Position;
        public Quaternion Rotation;
    }

    /// <summary>Stores per-definition rotation input while the planner is active.</summary>
    public class BuildInputState
    {
        public readonly Dictionary<PieceDefinition, int> Rotations = new();
        public float FirstYawAccum;

        /// <summary>Gets the normalized quarter-turn rotation for a definition.</summary>
        /// <param name="piece">Definition whose rotation is requested.</param>
        /// <returns>Rotation step from zero to three.</returns>
        public int GetRot(PieceDefinition piece)
            => piece != null && Rotations.TryGetValue(piece, out var value) ? value : 0;

        /// <summary>Stores a normalized quarter-turn rotation for a definition.</summary>
        /// <param name="piece">Definition whose rotation is updated.</param>
        /// <param name="value">Rotation step; normalized modulo four.</param>
        public void SetRot(PieceDefinition piece, int value)
        {
            if (piece == null)
                return;

            Rotations[piece] = value & 3;
        }
    }
}
