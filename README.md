# LOGIYGames SurvivalBuilding

A modular, grid-based building system for Unity 6. The package separates reusable building mechanics from optional starter content and sample implementations.

## Requirements

- Unity Editor **6000.6** (Unity 6.6).
- A physics setup with colliders on build surfaces and building prefabs.
- A camera or other observer that supplies the placement raycast.

## Install

Install the package through **Window → Package Manager → + → Add package from git URL**:

```text
https://github.com/lobstore/UnitySurvivalBuildingSystem.git
```

After installation, select **LOGIYGames SurvivalBuilding** in Package Manager and import the **Starter Pack** sample. The sample contains example floor, wall, stair, doorway and pillar definitions, prefabs, materials, UI, and a legacy-input controller.

## Package layout

- `Runtime/` — reusable grid, placement data, piece/material contracts, planner, build service, marker handling, ghost preview, and event hub.
- `Samples~/Scripts/` — optional concrete piece definitions, legacy-input controller, UI and audio feedback.
- `Samples~/Data/`, `Samples~/Prefabs/`, `Samples~/Materials/` — sample ScriptableObject assets, prefabs and materials.

The core assembly does not depend on sample piece types or presentation components. You can import the core package without importing the Starter Pack.

## Quick setup

1. Import the **Starter Pack** sample from Package Manager.
2. Create a catalog with **Assets → Create → Building → Catalog**.
3. Add the supplied piece definitions to **Pieces**, in the order you want to use for number-key selection. Add the material assets to **Materials**; the first non-null entry is the default material.
4. Add `BuildPlanner` to a scene GameObject. Unity adds its required `BuildService`, `GhostView`, `MarkerManager`, and `BuildEvents` components automatically.
5. Assign the catalog to `BuildPlanner.Catalog`. Configure `RaycastDistance`, `RaycastLayers`, `MarkerSurfaceTolerance`, blocker layers, and the piece-specific settings on the supplied ScriptableObjects.
6. Add the sample `ExampleBuildController` and assign its camera and planner. The controller uses Unity's legacy `UnityEngine.Input` API; it does not need its own catalog, raycast or marker settings.

The sample controller is optional. A project using the Input System package or a custom input solution can implement its own controller against the planner API.

## Using the planner API

The input layer only creates a ray from the cursor or crosshair and forwards it to the planner. The planner finds marker triggers and world surfaces, resolves overlapping hits, updates the preview, and clears it when the ray finds no target:

```csharp
// Run every frame while the building tool is active.
Ray ray = camera.ScreenPointToRay(cursorPosition);
bool hasTarget = planner.TryTick(ray, camera.transform.position);

// Confirm only when the ray currently points at a building target.
if (hasTarget && confirmPressed)
{
    if (planner.Mode == BuildMode.Destroy)
        planner.TryDestroy();
    else
        planner.TryCommit();
}
```

Configure the targeting behavior on the `BuildPlanner` component:

| Setting | Purpose |
| --- | --- |
| `RaycastDistance` | Maximum distance to search for a target |
| `RaycastLayers` | Layers used for solid world-surface raycasts |
| `MarkerSurfaceTolerance` | Allows a marker trigger to win when it slightly overlaps its supporting surface |

Marker triggers are queried separately, so they do not need to be included in `RaycastLayers`. The lower-level `Tick(RaycastHit, Vector3)` overload remains available when a project already has its own hit-selection implementation.

Useful public operations:

| Operation | Purpose |
| --- | --- |
| `SetPiece(PieceDefinition)` | Select a building piece |
| `SetPieceByHotkey(int index)` | Select a piece from the planner catalog by index |
| `SetMaterial(MaterialDefinition)` | Select a material |
| `NextMaterial(int direction)` | Cycle through configured materials |
| `StepOrientation(int direction)` | Rotate the current piece |
| `SetMode(BuildMode.Destroy)` | Enter removal mode |
| `TryDestroy()` | Remove the current destroy target |
| `SetEnabled(bool)` | Enable or disable building input |
| `TryTick(Ray, Vector3)` | Resolve the current target and update the preview |
| `ClearPreview()` | Manually clear the preview when needed |

Use `BuildPlanner` as the public entry point. Let `BuildService` own grid creation and piece lifecycle; avoid editing `BuildGrid.Occupied` or `SlotIndex` directly.

## Custom building pieces

Create a ScriptableObject that derives from `PieceDefinition` in your own assembly. The key extension points are:

- `GetSlots` — return the logical grid slots occupied by a placed piece.
- `ValidatePlacement` and `CheckPlacement` — validate a candidate key against the target grid.
- `Evaluate` — calculate a preview from the current raycast and placement context.
- `GetMarkerSpots` — yield marker candidates for grid-based placement.
- `GetDependents` — describe pieces that rely on this piece for structural support.
- `IsSupportAnchor` — return true for a piece that can anchor a connected structure.
- `GetOccupiedColumns` — describe horizontal columns used by cross-grid overlap rules.

Use `GetPrefab(material)` and `GetGhostPrefab(material)` to resolve material variants. Keep the definition focused on placement and support rules; handle input, UI and audio in separate components.

The sample controller and the UI/audio scripts are examples, not dependencies of the runtime API.

## Presentation and events

The planner publishes optional presentation requests through `PlacementHintRequested`, `DestroyHintRequested`, `MessageHintRequested`, and `HintHidden`. Subscribe a UI component to these events to display messages. `BuildEvents` publishes system-wide changes such as successful placement, removal, selection and mode changes.

No UI component is required by the core package.

## Placement marker raycasts

The supplied marker prefabs use **trigger colliders**. `BuildPlanner.TryTick` handles marker-trigger queries with `QueryTriggerInteraction.Collide`, independent of the global trigger-query setting. It prioritizes a marker that overlaps its supporting surface without allowing the marker to be selected through a nearer solid obstruction.

A custom controller does not need to know about marker colliders or trigger-query settings. It only needs to provide a world-space `Ray` and the observer position. Projects with their own hit-selection logic can continue to call `BuildPlanner.Tick(RaycastHit, Vector3)` directly.

## Structural support

Support is evaluated as a graph rooted at pieces whose `IsSupportAnchor` returns true. `GetDependents` describes the direction from a supporting piece to pieces that rely on it. `BuildPlanner.TryDestroy` checks the selected definition's `CanBeDestroyed` rule before removal. Systems that need a physical collapse can call `BuildService.RemoveWithPhysics`; `EnablePhysicalDestruction` controls whether unsupported pieces become falling fragments or are destroyed.

The Starter Pack includes corner pillars. A pillar can be placed only at a corner shared by four floor tiles. It can support floor pieces in the four cells above that corner.

## Validation checklist

After changing a piece definition, prefab or grid rule, test the following in a Unity scene:

- Place a floor on terrain and on an existing supported grid.
- Place wall, stair and pillar pieces through their marker triggers.
- Verify that occupied slots cannot be claimed twice.
- Remove a support piece and verify that dependent pieces either remain supported or fall as expected.
- Test cross-grid overlap and configured blocker layers.
- Switch materials, piece types, orientation and build/destroy modes while a preview is visible.

The repository does not include an automated Unity Editor test runner configuration; runtime and prefab behavior should be verified in the target Unity Editor version.
