using SealcoatGame.Gameplay.Player;
using SealcoatGame.Gameplay.Surface;
using SealcoatGame.Gameplay.Tools;
using SealcoatGame.Gameplay.UI;
using UnityEngine;

namespace SealcoatGame.Gameplay.Level
{
    public class DrivewayLevelBootstrap : MonoBehaviour
    {
        public Vector2 drivewaySize = new Vector2(8f, 4f);
        public Vector2 lotSize = new Vector2(22f, 14f);
        public Vector3 playerSpawn = new Vector3(-2f, 1f, -4f);
        public bool buildOnStart = true;

        private static bool spawned;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoSpawn()
        {
            if (spawned || FindObjectOfType<DrivewayLevelBootstrap>() != null)
            {
                return;
            }

            spawned = true;
            GameObject root = new GameObject("DrivewayLevelBootstrap");
            DrivewayLevelBootstrap bootstrap = root.AddComponent<DrivewayLevelBootstrap>();
            bootstrap.Build();
        }

        private void Start()
        {
            if (buildOnStart)
            {
                Build();
            }
        }

        public void Build()
        {
            if (FindObjectOfType<SealcoatSurface>() != null)
            {
                return;
            }

            CreateLighting();
            CreateGround();
            SealcoatSurface surface = CreateDriveway();
            GameObject player = CreatePlayer();
            CreateCamera(player.transform);
            CreateHUD(surface, player.GetComponent<ToolController>());
        }

        private void CreateLighting()
        {
            if (FindObjectOfType<Light>() != null)
            {
                return;
            }

            GameObject lightObject = new GameObject("Directional Light");
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.1f;
            lightObject.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        }

        private void CreateGround()
        {
            GameObject lot = GameObject.CreatePrimitive(PrimitiveType.Plane);
            lot.name = "ParkingLot";
            lot.transform.position = Vector3.zero;
            lot.transform.localScale = new Vector3(lotSize.x / 10f, 1f, lotSize.y / 10f);
            ApplyColor(lot, new Color(0.22f, 0.5f, 0.25f, 1f));
        }

        private SealcoatSurface CreateDriveway()
        {
            GameObject driveway = GameObject.CreatePrimitive(PrimitiveType.Plane);
            driveway.name = "DrivewaySurface";
            driveway.transform.position = new Vector3(0f, 0.02f, 2f);
            driveway.transform.localScale = new Vector3(drivewaySize.x / 10f, 1f, drivewaySize.y / 10f);

            BoxCollider boundary = driveway.AddComponent<BoxCollider>();
            boundary.size = new Vector3(drivewaySize.x, 0.25f, drivewaySize.y);
            boundary.center = new Vector3(0f, 0.02f, 0f);

            SealcoatSurface surface = driveway.AddComponent<SealcoatSurface>();
            surface.size = drivewaySize;
            surface.boundaryCollider = boundary;
            surface.spawnSpillMarkers = true;
            surface.Initialize();

            return surface;
        }

        private GameObject CreatePlayer()
        {
            GameObject player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            player.name = "Player";
            player.transform.position = playerSpawn;

            Rigidbody body = player.AddComponent<Rigidbody>();
            body.mass = 70f;
            body.drag = 3f;
            body.angularDrag = 2f;

            ThirdPersonController controller = player.AddComponent<ThirdPersonController>();
            controller.groundMask = ~0;

            ToolController tools = player.AddComponent<ToolController>();
            tools.surfaceMask = ~0;

            return player;
        }

        private void CreateCamera(Transform target)
        {
            if (Camera.main != null)
            {
                return;
            }

            GameObject cameraObject = new GameObject("ThirdPersonCamera");
            Camera cameraComponent = cameraObject.AddComponent<Camera>();
            cameraComponent.clearFlags = CameraClearFlags.Skybox;
            cameraObject.tag = "MainCamera";

            ThirdPersonCameraRig rig = cameraObject.AddComponent<ThirdPersonCameraRig>();
            rig.target = target;
        }

        private void CreateHUD(SealcoatSurface surface, ToolController tools)
        {
            GameObject hudObject = new GameObject("JobHUD");
            JobHUD hud = hudObject.AddComponent<JobHUD>();
            hud.surface = surface;
            hud.toolController = tools;
            hud.autoFind = false;
        }

        private void ApplyColor(GameObject target, Color color)
        {
            Renderer renderer = target.GetComponent<Renderer>();
            if (renderer == null)
            {
                return;
            }

            Material material = renderer.material;
            material.color = color;

            if (material.HasProperty("_Glossiness"))
            {
                material.SetFloat("_Glossiness", 0.05f);
            }
            else if (material.HasProperty("_Smoothness"))
            {
                material.SetFloat("_Smoothness", 0.05f);
            }
        }
    }
}
