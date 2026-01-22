using SealcoatGame.Gameplay.Surface;
using SealcoatGame.Gameplay.Tools;
using UnityEngine;

namespace SealcoatGame.Gameplay.UI
{
    [DisallowMultipleComponent]
    public class JobHUD : MonoBehaviour
    {
        public SealcoatSurface surface;
        public ToolController toolController;
        public bool autoFind = true;
        public Rect panelRect = new Rect(16f, 16f, 320f, 180f);

        private GUIStyle headerStyle;

        private void Awake()
        {
            headerStyle = new GUIStyle(GUI.skin.label)
            {
                fontStyle = FontStyle.Bold
            };
        }

        private void Update()
        {
            if (!autoFind)
            {
                return;
            }

            if (surface == null)
            {
                surface = FindObjectOfType<SealcoatSurface>();
            }

            if (toolController == null)
            {
                toolController = FindObjectOfType<ToolController>();
            }
        }

        private void OnGUI()
        {
            if (surface == null)
            {
                return;
            }

            SealcoatSurface.SurfaceProgress progress = surface.GetProgress();

            GUILayout.BeginArea(panelRect, GUI.skin.box);
            GUILayout.Label("Job Status", headerStyle);
            GUILayout.Space(4f);
            GUILayout.Label($"Tool: {(toolController != null ? toolController.CurrentToolName : "None")}");
            GUILayout.Label($"Cleanliness: {progress.Cleanliness:P0}");
            GUILayout.Label($"Crack Fill: {progress.CrackCompletion:P0}");
            GUILayout.Label($"Coverage: {progress.sealCoverage:P0}");
            GUILayout.Label($"Evenness: {progress.sealEvenness:P0}");
            GUILayout.Label($"Dirt Bleed: {progress.dirtBleed:P0}");
            GUILayout.Label($"Spill Penalty: {progress.spillAmount:0.00}");
            GUILayout.EndArea();
        }
    }
}
