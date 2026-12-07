# Migration notes

## Core and sample separation

The package now keeps reusable mechanics in `Runtime/` and moves optional/example implementations into `Samples~/Scripts/`.

Moved scripts (their original `.meta` files and GUIDs are retained):

- `ExampleBuildController`
- `BuildHintView` and `BuildMessages`
- `BuildHudController`
- `BuildAudioFeedback`
- Concrete sample definitions: `FloorPiece`, `WallPiece`, `StairPiece`, and `DoorwayPiece`

The sample scripts compile into `LOGIYGames.SurvivalBuilding.Samples` and reference `LOGIYGames.SurvivalBuilding`. Import the **Starter Pack** sample to use its prefabs and starter assets.

## API changes

- `PieceDefinition.IsSupportAnchor(PieceKey, BuildGrid)` is the extension point used by the core support scan. Definitions that can anchor a structure should override it.
- `BuildPlanner` no longer holds a direct reference to `BuildHintView` or `BuildMessages`. It raises presentation events instead; optional views subscribe to those events.
- Existing placement, grid, service, selection and destruction APIs remain in the core assembly.

## Serialized-reference compatibility

Moved scripts retain their original `.meta` GUIDs. References from the supplied sample prefabs and ScriptableObject assets therefore continue to resolve when the Starter Pack is imported. The new sample assembly definition is separate from the core assembly definition.

## Unity API baseline

- Minimum Editor version: `6000.6` (Unity 6.6).
- Falling rigidbodies use `Rigidbody.linearVelocity`.
- The event hub uses `Object.FindAnyObjectByType<T>()`.

## Existing behavior retained in Core

- Grid registration validates all requested slots before changing indexes.
- Unregistering a piece removes only slot mappings owned by that piece.
- Replacing an occupied slot does not destroy the grid being reused.
- Unsupported fragments are detached from their grid before physics conversion or destruction.
- Stair placement rejects an occupied stair slot during both preview and marker commits.
- Missing material prefabs produce the explicit `NoMaterialVariant` placement reason.
- The planner clears stale placement state after selection, orientation and mode changes, and does not allow commits while in destroy mode.

## Marker trigger raycasts

Starter marker prefabs use trigger colliders. Target detection now belongs to `BuildPlanner.TryTick(Ray, Vector3)`, which handles marker triggers, world surfaces, hit priority and preview clearing internally. Custom controllers can simply pass a ray and observer position. Configure `RaycastDistance`, `RaycastLayers` and `MarkerSurfaceTolerance` on the planner. The direct `Tick(RaycastHit, Vector3)` API remains available for projects that intentionally own raycast selection.

## Corner pillars

- `Slot.Corner` provides one canonical slot for a corner regardless of which of the four surrounding floor cells is used to address it.
- `PillarPiece` can only be placed when all four cells around a corner contain floor pieces.
- A placed pillar offers floor placement in all four adjacent cells one level above.
- Base floors depend on the pillar only while all four foundation tiles remain present. Removing one of those foundation floors is blocked while the pillar is attached.
- Upper floors depend on the pillar in the support graph, so pillar removal and collapse prevention use the same support checks as walls.

## Runtime source organization

The `BuildGrid` component remains in `Runtime/BuildGrid.cs`. Related value types now live in `Runtime/GridPrimitives.cs`, while placement context/result contracts and related enums live in `Runtime/PlacementData.cs`. These are source-file moves only: public type names, namespaces and assembly references are unchanged. Existing projects do not need to change their scripts or serialized references.

`BuildCatalog` also exposes safe lookup helpers (`FindPiece`, `FindMaterial`, and `TryGetHotkey`) and its default-material lookup skips null entries.

## Safer registration

Grid registration now validates the runtime piece's owning grid and logical key, and materializes the complete slot/column footprint before mutating indexes. The build service also resolves a piece's footprint before replacing existing pieces. Custom `GetDependents` implementations must return live pieces registered in the same grid; stale or foreign references are ignored during support traversal.


## Built-in target raycasting

The sample `ExampleBuildController` no longer performs physics queries. It creates an aim ray and passes it to `BuildPlanner.TryTick(Ray, Vector3)`. The runtime planner delegates marker-trigger and solid-surface selection to the internal `BuildTargetRaycaster`, applies marker priority rules, updates the preview, and clears stale preview state when there is no hit.

Configure `RaycastDistance`, `RaycastLayers` and `MarkerSurfaceTolerance` on the `BuildPlanner` component. Custom controllers do not need to query `BuildMarker` components or configure `QueryTriggerInteraction`. The existing `Tick(RaycastHit, Vector3)` overload remains available for projects that intentionally provide their own target hit.

## Corner pillars

- `Slot.Corner` provides one canonical slot for a corner regardless of which of the four surrounding floor cells is used to address it.
- `PillarPiece` can only be placed when all four cells around a corner contain floor pieces.
- A placed pillar offers floor placement in all four adjacent cells one level above.
- Base floors depend on the pillar only while all four foundation tiles remain present. Removing one of those foundation floors is blocked while the pillar is attached.
- Upper floors depend on the pillar in the support graph, so pillar removal and collapse prevention use the same support checks as walls.

## Runtime source organization

The `BuildGrid` component remains in `Runtime/BuildGrid.cs`. Related value types now live in `Runtime/GridPrimitives.cs`, while placement context/result contracts and related enums live in `Runtime/PlacementData.cs`. These are source-file moves only: public type names, namespaces and assembly references are unchanged. Existing projects do not need to change their scripts or serialized references.

`BuildCatalog` also exposes safe lookup helpers (`FindPiece`, `FindMaterial`, and `TryGetHotkey`) and its default-material lookup skips null entries.

## Safer registration

Grid registration now validates the runtime piece's owning grid and logical key, and materializes the complete slot/column footprint before mutating indexes. The build service also resolves a piece's footprint before replacing existing pieces. Custom `GetDependents` implementations must return live pieces registered in the same grid; stale or foreign references are ignored during support traversal.


## Planner-owned target detection

The sample `ExampleBuildController` no longer performs physics queries. Replace its old marker/world raycast code with:

```csharp
Ray ray = camera.ScreenPointToRay(cursorPosition);
planner.TryTick(ray, camera.transform.position);
planner.SetPieceByHotkey(0); // optional catalog-backed selection
```

Move `MaxDistance`, `RaycastLayers` and marker-surface tolerance settings from the controller to the corresponding `BuildPlanner` inspector fields: `RaycastDistance`, `RaycastLayers` and `MarkerSurfaceTolerance`. This removes the need for integrations to understand marker trigger colliders or the order of physics queries.


