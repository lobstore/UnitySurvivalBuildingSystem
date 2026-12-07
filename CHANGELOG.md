# Changelog

## Unreleased

- Split grid identity/slot primitives and placement context/result contracts into dedicated runtime files without changing their public types or namespace.
- Kept the `BuildGrid` MonoBehaviour in its original source file and preserved its Unity metadata GUID.
- Added null-safe catalog lookup helpers for piece IDs, material IDs, hotkeys and default material selection.
- Made grid registration validate and materialize slots and occupied columns before mutating grid indexes.
- Added registration checks for grid ownership and logical key consistency, with readable key/slot diagnostics.
- Hardened structural-support traversal against stale and foreign references returned by custom piece definitions.
- Preflighted custom piece footprints before replacing existing pieces and isolated initialization failures from event notifications.
- Made material cycling skip unassigned catalog entries and treat a zero direction as a no-op.
- Extracted marker-trigger and solid-surface target resolution into the internal runtime `BuildTargetRaycaster`, exposed through `BuildPlanner.TryTick(Ray)`. The observer position is derived from the ray origin.
- Exposed raycast distance, solid-surface layers and marker-overlap tolerance in the planner Inspector.
- Simplified the sample controller to forward camera rays and player input without implementing physics-query details or holding a duplicate catalog reference.
- Added `BuildPlanner.SetPieceByHotkey` for catalog-backed piece selection.
- Expanded setup, public API, custom-piece and marker-raycast documentation.

## 1.1.0 — Unity 6000.6.4f1

- Updated the package editor baseline to Unity 6.6 (`6000.6`, release `4f1`).
- Documented the runtime API with XML comments.
- Hardened grid registration, replacement and removal lifecycle.
- Improved placement validation and feedback for stairs and missing material variants.
- Improved singleton/event subscription lifecycle and null handling.
- Updated the sample controller's numeric hotkey conversion.
- Preserved existing runtime `.meta` GUIDs.

## Compatibility fix
- Restored `BuildMode` as a dedicated public enum so `BuildEvents`, `BuildPlanner`, and input controllers resolve the mode type in the runtime assembly.

## FIX3 — placement marker raycasts
- Fixed marker-based wall, stair and supported-floor placement.
- Query marker trigger colliders explicitly, independent of `Physics.queriesHitTriggers`.
- Prefer a nearby marker trigger over its supporting solid surface while still respecting nearer solid occluders.
