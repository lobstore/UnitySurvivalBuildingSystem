using UnityEngine;

namespace LOGIYGames.SurvivalBuilding
{
    /// <summary>
    /// Optional legacy-input sample controller.
    /// Handles player input and forwards a camera ray to BuildPlanner; target detection and
    /// placement-preview logic are owned by the runtime package.
    /// </summary>
    public class ExampleBuildController : MonoBehaviour
    {
        [Header("Refs")]
        public Camera Cam;
        public BuildPlanner Planner;
        public BuildCatalog Catalog;

        /// <summary>Indicates whether the connected planner currently accepts building input.</summary>
        public bool BuildingEnabled => Planner != null && Planner.Enabled;

        private void Update()
        {
            if (Planner == null)
                return;

            if (Input.GetKeyDown(KeyCode.B))
                Planner.SetEnabled(!Planner.Enabled);

            if (Cam == null || !Planner.Enabled)
                return;

            if (Input.GetKeyDown(KeyCode.X))
                Planner.ToggleMode();

            if (Planner.Mode == BuildMode.Build)
                HandleBuildInput();

            var screenCenter = new Vector3(Screen.width * 0.5f, Screen.height * 0.5f, 0f);
            var ray = Cam.ScreenPointToRay(screenCenter);

            // BuildPlanner owns raycasting, marker priority, preview updates and miss handling.
            if (!Planner.TryTick(ray, Cam.transform.position))
                return;

            if (!Input.GetMouseButtonDown(0))
                return;

            if (Planner.Mode == BuildMode.Destroy)
                Planner.TryDestroy();
            else
                Planner.TryCommit();
        }

        /// <summary>Processes piece, material and orientation shortcuts while in build mode.</summary>
        private void HandleBuildInput()
        {
            if (Catalog != null)
            {
                for (var index = 0; index < 9; index++)
                {
                    var key = (KeyCode)((int)KeyCode.Alpha1 + index);
                    if (Input.GetKeyDown(key) && Catalog.TryGetHotkey(index, out var piece))
                        Planner.SetPiece(piece);
                }
            }

            if (Input.GetKeyDown(KeyCode.Tab))
            {
                var backwards = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
                Planner.NextMaterial(backwards ? -1 : 1);
            }

            var scroll = Input.mouseScrollDelta.y;
            if (Mathf.Abs(scroll) > 0.01f)
                Planner.StepOrientation(scroll > 0f ? 1 : -1);
        }
    }
}
