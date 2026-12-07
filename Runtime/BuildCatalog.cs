using System.Collections.Generic;
using UnityEngine;

namespace LOGIYGames.SurvivalBuilding
{
    /// <summary>
    /// Serializable catalog of buildable piece and material definitions.
    /// Provides safe lookup methods so controllers do not need to know how the lists are stored.
    /// </summary>
    [CreateAssetMenu(menuName = "Building/Catalog")]
    public class BuildCatalog : ScriptableObject
    {
        [Tooltip("Piece definitions in the order used by the sample hotkeys.")]
        public List<PieceDefinition> Pieces = new();

        [Tooltip("Available material definitions. The first non-null item is the default material.")]
        public List<MaterialDefinition> Materials = new();

        /// <summary>Gets the piece assigned to a zero-based hotkey index.</summary>
        /// <param name="index">Zero-based index in <see cref="Pieces"/>.</param>
        /// <returns>The matching definition, or <see langword="null"/> for an invalid index.</returns>
        public PieceDefinition ByHotkey(int index)
            => Pieces != null && index >= 0 && index < Pieces.Count ? Pieces[index] : null;

        /// <summary>Gets the piece with the supplied stable identifier.</summary>
        /// <param name="pieceId">Identifier configured on the piece definition.</param>
        /// <returns>The first matching definition, or <see langword="null"/> when none exists.</returns>
        public PieceDefinition FindPiece(int pieceId)
        {
            if (Pieces == null)
                return null;

            foreach (var piece in Pieces)
            {
                if (piece != null && piece.PieceId == pieceId)
                    return piece;
            }

            return null;
        }

        /// <summary>Gets a material by its stable string identifier.</summary>
        /// <param name="id">Material identifier.</param>
        /// <returns>The matching material, or <see langword="null"/> when none exists.</returns>
        public MaterialDefinition FindMaterial(string id)
        {
            if (string.IsNullOrWhiteSpace(id) || Materials == null)
                return null;

            foreach (var material in Materials)
            {
                if (material != null && material.Id == id)
                    return material;
            }

            return null;
        }

        /// <summary>Gets the first configured material, or <see langword="null"/> when no material exists.</summary>
        public MaterialDefinition DefaultMaterial
        {
            get
            {
                if (Materials == null)
                    return null;

                foreach (var material in Materials)
                {
                    if (material != null)
                        return material;
                }

                return null;
            }
        }

        /// <summary>Checks whether the catalog contains a non-null piece at the requested index.</summary>
        public bool TryGetHotkey(int index, out PieceDefinition piece)
        {
            piece = ByHotkey(index);
            return piece != null;
        }
    }
}
