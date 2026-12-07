# Migration notes

## Core and sample separation

Reusable building mechanics live in `Runtime/`; optional examples and concrete starter implementations live in `Samples~/Scripts/`.

The sample scripts compile into `LOGIYGames.SurvivalBuilding.Samples` and reference `LOGIYGames.SurvivalBuilding`. Import the **Starter Pack** sample to use the supplied prefabs, ScriptableObject assets, UI and audio examples.

## API changes

- `PieceDefinition.IsSupportAnchor(PieceKey, BuildGrid)` is the extension point used by the support scan. Definitions that can anchor a structure should override it.
- `BuildPlanner` publishes presentation events instead of depending directly on `BuildHintView` or `BuildMessages`.
- Existing placement, grid, service, selection and destruction APIs remain in the core assembly.
- `BuildCatalog` provides `FindPiece`, `FindMaterial` and `TryGetHotkey` for safe catalog lookups.
- `BuildPlanner.SetPieceByHotkey` selects a configured catalog entry without requiring input code to inspect the catalog list.

## Serialized-reference compatibility

Moved sample scripts retain their original `.meta` GUIDs. The `BuildGrid` MonoBehaviour also remains in its original source file with its original GUID. The new source files have their own Unity metadata; public type names, namespaces and assembly references have not changed.

## Unity API baseline

- Minimum Editor version: `6000.6` (Unity 6.6).
- Falling rigidbodies use `Rigidbody.linearVelocity`.
- The event hub uses `Object.FindAnyObjectByType<T>()`.

## Runtime source organization

- `BuildGrid.cs` contains the `BuildGrid` component and its occupancy/support behavior.
- `GridPrimitives.cs` contains `PieceKey`, `Slot`, `SlotKind` and `GridSettings`.
- `PlacementData.cs` contains the placement context/result types, enums and input-state data.
- `BuildTargetRaycaster.cs` contains the internal marker-trigger and solid-surface hit-selection implementation.

These are organizational changes. Existing code can continue using the same public types and namespace.

## Safer registration

Grid registration validates the runtime piece's owning grid and logical key, and materializes the complete slot/column footprint before mutating indexes. The build service resolves the piece footprint before replacing existing pieces. Custom `GetDependents` implementations must return live pieces registered in the same grid; stale or foreign references are ignored during support traversal.

## Built-in target raycasting

The sample `ExampleBuildController` no longer performs physics queries. It creates a camera ray and passes it to `BuildPlanner.TryTick(Ray)`. The ray origin is already the camera/observer position, so no second position argument is needed. The planner delegates target resolution to the internal `BuildTargetRaycaster`, which checks marker triggers and solid world surfaces, prioritizes a marker that overlaps its supporting surface, and prevents a marker from being selected through a nearer solid obstruction.

Configure `RaycastDistance`, `RaycastLayers` and `MarkerSurfaceTolerance` on the `BuildPlanner` component. Custom controllers do not need to query `BuildMarker` components or configure `QueryTriggerInteraction`. When there is no hit, `TryTick` clears the current preview automatically.

The lower-level `Tick(RaycastHit, Vector3)` overload remains available for projects that intentionally implement their own hit selection.

## Existing behavior retained in Core

- Unregistering a piece removes only slot mappings owned by that piece.
- Replacing an occupied slot does not destroy the grid being reused.
- Unsupported fragments are detached from their grid before physics conversion or destruction.
- Stair placement rejects an occupied stair slot during both preview and marker commits.
- Missing material prefabs produce the explicit `NoMaterialVariant` placement reason.
- The planner clears stale placement state after selection, orientation and mode changes, and does not allow commits while in destroy mode.

## Corner pillars

- `Slot.Corner` provides one canonical slot for a corner regardless of which of the four surrounding floor cells is used to address it.
- `PillarPiece` can only be placed when all four cells around a corner contain floor pieces.
- A placed pillar offers floor placement in all four adjacent cells one level above.
- Base floors depend on the pillar only while all four foundation tiles remain present. Removing one of those foundation floors is blocked while the pillar is attached.
- Upper floors depend on the pillar in the support graph, so pillar removal and collapse prevention use the same support checks as walls.
