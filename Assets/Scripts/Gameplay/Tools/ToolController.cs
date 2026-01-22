using System;
using SealcoatGame.Gameplay.Surface;
using UnityEngine;

namespace SealcoatGame.Gameplay.Tools
{
    [DisallowMultipleComponent]
    public class ToolController : MonoBehaviour
    {
        [Serializable]
        public struct ToolProfile
        {
            public ToolType tool;
            public float radius;
            public float strength;
            public float swayAmount;
        }

        public ToolProfile[] profiles;
        public ToolType currentTool = ToolType.Broom;
        public float maxRange = 2.5f;
        public LayerMask surfaceMask = ~0;
        public Transform toolVisual;
        public float toolSwaySpeed = 6f;

        private Camera mainCamera;
        private Quaternion toolBaseRotation;

        private void Awake()
        {
            if (profiles == null || profiles.Length == 0)
            {
                profiles = new[]
                {
                    new ToolProfile { tool = ToolType.Broom, radius = 0.7f, strength = 1.6f, swayAmount = 8f },
                    new ToolProfile { tool = ToolType.CrackFiller, radius = 0.4f, strength = 1.2f, swayAmount = 6f },
                    new ToolProfile { tool = ToolType.Sealer, radius = 0.55f, strength = 1.1f, swayAmount = 10f }
                };
            }
        }

        private void Start()
        {
            mainCamera = Camera.main;
            if (toolVisual != null)
            {
                toolBaseRotation = toolVisual.localRotation;
            }
        }

        private void Update()
        {
            HandleToolSwitch();
            HandleToolUse();
            UpdateToolSway();
        }

        public string CurrentToolName => currentTool.ToString();

        private void HandleToolSwitch()
        {
            if (Input.GetKeyDown(KeyCode.Alpha1))
            {
                currentTool = ToolType.Broom;
            }
            else if (Input.GetKeyDown(KeyCode.Alpha2))
            {
                currentTool = ToolType.CrackFiller;
            }
            else if (Input.GetKeyDown(KeyCode.Alpha3))
            {
                currentTool = ToolType.Sealer;
            }
        }

        private void HandleToolUse()
        {
            if (!Input.GetMouseButton(0))
            {
                return;
            }

            if (mainCamera == null)
            {
                mainCamera = Camera.main;
            }

            if (mainCamera == null)
            {
                return;
            }

            Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);
            if (!Physics.Raycast(ray, out RaycastHit hit, maxRange, surfaceMask, QueryTriggerInteraction.Ignore))
            {
                return;
            }

            SealcoatSurface surface = hit.collider.GetComponentInParent<SealcoatSurface>();
            if (surface == null)
            {
                return;
            }

            ToolProfile profile = GetProfile(currentTool);
            surface.ApplyTool(currentTool, hit.point, profile.radius, profile.strength, Time.deltaTime);
        }

        private void UpdateToolSway()
        {
            if (toolVisual == null)
            {
                return;
            }

            float sway = GetProfile(currentTool).swayAmount;
            float mouseX = Input.GetAxis("Mouse X");
            float mouseY = Input.GetAxis("Mouse Y");
            Quaternion targetRotation = toolBaseRotation * Quaternion.Euler(-mouseY * sway, mouseX * sway, 0f);
            toolVisual.localRotation = Quaternion.Slerp(toolVisual.localRotation, targetRotation, Time.deltaTime * toolSwaySpeed);
        }

        private ToolProfile GetProfile(ToolType tool)
        {
            for (int i = 0; i < profiles.Length; i++)
            {
                if (profiles[i].tool == tool)
                {
                    return profiles[i];
                }
            }

            return profiles.Length > 0 ? profiles[0] : default;
        }
    }
}
