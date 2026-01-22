using SealcoatGame.Gameplay.Tools;
using UnityEngine;

namespace SealcoatGame.Gameplay.Surface
{
    [DisallowMultipleComponent]
    public class SealcoatSurface : MonoBehaviour
    {
        public struct SurfaceProgress
        {
            public float dirtRemaining;
            public float crackRemaining;
            public float sealCoverage;
            public float sealEvenness;
            public float dirtBleed;
            public float spillAmount;
            public float crackFillWaste;
            public float sealWaste;

            public float Cleanliness => 1f - dirtRemaining;
            public float CrackCompletion => 1f - crackRemaining;
        }

        private struct SurfaceCell
        {
            public float dirt;
            public float crack;
            public float seal;
            public float wet;
        }

        [Header("Surface Shape")]
        public Vector2 size = new Vector2(8f, 4f);
        public int resolution = 64;
        public float surfaceThickness = 0.2f;

        [Header("Initial State")]
        [Range(0f, 1f)] public float initialDirt = 0.65f;
        [Range(0f, 1f)] public float initialCrack = 0.45f;
        public float dirtNoiseScale = 2.3f;
        public float crackNoiseScale = 3.1f;
        public float crackThreshold = 0.55f;

        [Header("Sealcoat")]
        public float sealDryRate = 0.25f;
        public float coverageThreshold = 0.6f;

        [Header("Boundary + Debug")]
        public Collider boundaryCollider;
        public bool spawnSpillMarkers = false;
        public float spillMarkerLifetime = 3f;

        [Header("Visuals")]
        public Renderer targetRenderer;
        public Color asphaltColor = new Color(0.35f, 0.35f, 0.36f, 1f);
        public Color dirtColor = new Color(0.45f, 0.36f, 0.28f, 1f);
        public Color crackColor = new Color(0.15f, 0.15f, 0.15f, 1f);
        public Color sealedDryColor = new Color(0.12f, 0.12f, 0.12f, 1f);
        public Color sealedWetColor = new Color(0.05f, 0.05f, 0.05f, 1f);

        private SurfaceCell[] cells;
        private Texture2D surfaceTexture;
        private Color[] pixels;
        private Material surfaceMaterial;
        private float cellSizeX;
        private float cellSizeZ;
        private float spillAmount;
        private float crackFillWaste;
        private float sealWaste;
        private bool textureDirty;

        public float SpillAmount => spillAmount;
        public float CrackFillWaste => crackFillWaste;
        public float SealWaste => sealWaste;

        private void Awake()
        {
            Initialize();
        }

        private void Update()
        {
            if (cells == null || cells.Length == 0)
            {
                return;
            }

            bool anyWetChanged = false;
            for (int i = 0; i < cells.Length; i++)
            {
                if (cells[i].wet <= 0f)
                {
                    continue;
                }

                float newWet = Mathf.Max(0f, cells[i].wet - sealDryRate * Time.deltaTime);
                if (!Mathf.Approximately(newWet, cells[i].wet))
                {
                    cells[i].wet = newWet;
                    anyWetChanged = true;
                }
            }

            if (anyWetChanged)
            {
                textureDirty = true;
            }

            if (textureDirty)
            {
                UpdateTexture();
            }
        }

        public void Initialize()
        {
            resolution = Mathf.Max(4, resolution);
            cells = new SurfaceCell[resolution * resolution];
            pixels = new Color[cells.Length];
            cellSizeX = size.x / resolution;
            cellSizeZ = size.y / resolution;

            float seedX = Random.Range(0f, 1000f);
            float seedY = Random.Range(0f, 1000f);

            for (int y = 0; y < resolution; y++)
            {
                for (int x = 0; x < resolution; x++)
                {
                    float dirtNoise = Mathf.PerlinNoise(seedX + x * dirtNoiseScale / resolution, seedY + y * dirtNoiseScale / resolution);
                    float crackNoise = Mathf.PerlinNoise(seedY + x * crackNoiseScale / resolution, seedX + y * crackNoiseScale / resolution);

                    SurfaceCell cell = new SurfaceCell
                    {
                        dirt = Mathf.Clamp01(initialDirt * Mathf.Lerp(0.4f, 1f, dirtNoise)),
                        crack = Mathf.Clamp01(initialCrack * Mathf.InverseLerp(crackThreshold, 1f, crackNoise)),
                        seal = 0f,
                        wet = 0f
                    };

                    cells[y * resolution + x] = cell;
                }
            }

            if (targetRenderer == null)
            {
                targetRenderer = GetComponent<Renderer>();
            }

            if (targetRenderer != null)
            {
                surfaceMaterial = targetRenderer.material;
            }

            surfaceTexture = new Texture2D(resolution, resolution, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            if (surfaceMaterial != null)
            {
                surfaceMaterial.mainTexture = surfaceTexture;
            }

            textureDirty = true;
            UpdateTexture();
        }

        public bool WorldToCell(Vector3 worldPoint, out int x, out int y)
        {
            Vector3 local = transform.InverseTransformPoint(worldPoint);
            if (Mathf.Abs(local.y) > surfaceThickness)
            {
                x = 0;
                y = 0;
                return false;
            }

            float u = local.x / size.x + 0.5f;
            float v = local.z / size.y + 0.5f;
            if (u < 0f || u > 1f || v < 0f || v > 1f)
            {
                x = 0;
                y = 0;
                return false;
            }

            x = Mathf.Clamp(Mathf.FloorToInt(u * resolution), 0, resolution - 1);
            y = Mathf.Clamp(Mathf.FloorToInt(v * resolution), 0, resolution - 1);
            return true;
        }

        public bool IsInsideBoundary(Vector3 worldPoint)
        {
            if (boundaryCollider == null)
            {
                return WorldToCell(worldPoint, out _, out _);
            }

            Vector3 closest = boundaryCollider.ClosestPoint(worldPoint);
            return (closest - worldPoint).sqrMagnitude < 0.0004f;
        }

        public void ApplyTool(ToolType tool, Vector3 worldPoint, float radius, float strength, float deltaTime)
        {
            if (tool == ToolType.Sealer && !IsInsideBoundary(worldPoint))
            {
                RegisterSpill(strength * deltaTime, worldPoint);
                return;
            }

            if (!WorldToCell(worldPoint, out int centerX, out int centerY))
            {
                return;
            }

            float cellRadius = Mathf.Max(cellSizeX, cellSizeZ);
            int cellRange = Mathf.CeilToInt(radius / cellRadius);
            float radiusSqr = radius * radius;

            for (int y = centerY - cellRange; y <= centerY + cellRange; y++)
            {
                if (y < 0 || y >= resolution)
                {
                    continue;
                }

                for (int x = centerX - cellRange; x <= centerX + cellRange; x++)
                {
                    if (x < 0 || x >= resolution)
                    {
                        continue;
                    }

                    Vector3 cellWorld = CellToWorld(x, y);
                    float distSqr = (new Vector2(cellWorld.x, cellWorld.z) - new Vector2(worldPoint.x, worldPoint.z)).sqrMagnitude;
                    if (distSqr > radiusSqr)
                    {
                        continue;
                    }

                    float falloff = 1f - Mathf.Sqrt(distSqr) / radius;
                    float delta = falloff * strength * deltaTime;
                    int index = y * resolution + x;
                    SurfaceCell cell = cells[index];

                    switch (tool)
                    {
                        case ToolType.Broom:
                            cell.dirt = Mathf.Clamp01(cell.dirt - delta);
                            break;
                        case ToolType.CrackFiller:
                        {
                            float before = cell.crack;
                            cell.crack = Mathf.Clamp01(cell.crack - delta);
                            crackFillWaste += Mathf.Max(0f, delta - before);
                            break;
                        }
                        case ToolType.Sealer:
                        {
                            float before = cell.seal;
                            cell.seal = Mathf.Clamp01(cell.seal + delta);
                            cell.wet = 1f;
                            sealWaste += Mathf.Max(0f, before + delta - 1f);
                            break;
                        }
                    }

                    cells[index] = cell;
                }
            }

            textureDirty = true;
        }

        public SurfaceProgress GetProgress()
        {
            if (cells == null || cells.Length == 0)
            {
                return default;
            }

            float dirtSum = 0f;
            float crackSum = 0f;
            float sealSum = 0f;
            float sealSqSum = 0f;
            float dirtBleedSum = 0f;
            int sealedCells = 0;

            for (int i = 0; i < cells.Length; i++)
            {
                SurfaceCell cell = cells[i];
                dirtSum += cell.dirt;
                crackSum += cell.crack;
                sealSum += cell.seal;
                sealSqSum += cell.seal * cell.seal;

                if (cell.seal >= coverageThreshold)
                {
                    sealedCells++;
                    dirtBleedSum += cell.dirt;
                }
            }

            float count = cells.Length;
            float meanSeal = sealSum / count;
            float variance = Mathf.Max(0f, sealSqSum / count - meanSeal * meanSeal);
            float evenness = 1f - Mathf.Clamp01(Mathf.Sqrt(variance) / 0.5f);

            return new SurfaceProgress
            {
                dirtRemaining = dirtSum / count,
                crackRemaining = crackSum / count,
                sealCoverage = sealedCells / count,
                sealEvenness = evenness,
                dirtBleed = sealedCells > 0 ? dirtBleedSum / sealedCells : 0f,
                spillAmount = spillAmount,
                crackFillWaste = crackFillWaste,
                sealWaste = sealWaste
            };
        }

        public void ResetSurface()
        {
            spillAmount = 0f;
            crackFillWaste = 0f;
            sealWaste = 0f;
            Initialize();
        }

        private Vector3 CellToWorld(int x, int y)
        {
            float localX = (x + 0.5f) / resolution * size.x - size.x * 0.5f;
            float localZ = (y + 0.5f) / resolution * size.y - size.y * 0.5f;
            return transform.TransformPoint(new Vector3(localX, 0f, localZ));
        }

        private void RegisterSpill(float amount, Vector3 point)
        {
            spillAmount += amount;

            if (!spawnSpillMarkers)
            {
                return;
            }

            GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            marker.transform.position = point + Vector3.up * 0.02f;
            marker.transform.localScale = Vector3.one * 0.1f;
            Destroy(marker.GetComponent<Collider>());

            Renderer markerRenderer = marker.GetComponent<Renderer>();
            if (markerRenderer != null)
            {
                markerRenderer.material.color = Color.red;
            }

            Destroy(marker, spillMarkerLifetime);
        }

        private void UpdateTexture()
        {
            if (surfaceTexture == null || pixels == null || cells == null)
            {
                return;
            }

            float wetSum = 0f;
            for (int i = 0; i < cells.Length; i++)
            {
                SurfaceCell cell = cells[i];
                wetSum += cell.wet;
                pixels[i] = EvaluateCellColor(cell);
            }

            surfaceTexture.SetPixels(pixels);
            surfaceTexture.Apply();

            if (surfaceMaterial != null)
            {
                float avgWet = wetSum / cells.Length;
                if (surfaceMaterial.HasProperty("_Glossiness"))
                {
                    surfaceMaterial.SetFloat("_Glossiness", Mathf.Lerp(0.2f, 0.85f, avgWet));
                }
                else if (surfaceMaterial.HasProperty("_Smoothness"))
                {
                    surfaceMaterial.SetFloat("_Smoothness", Mathf.Lerp(0.2f, 0.85f, avgWet));
                }
            }

            textureDirty = false;
        }

        private Color EvaluateCellColor(SurfaceCell cell)
        {
            Color color = Color.Lerp(asphaltColor, crackColor, cell.crack);
            color = Color.Lerp(color, dirtColor, cell.dirt);

            if (cell.seal > 0f)
            {
                Color sealed = Color.Lerp(sealedDryColor, sealedWetColor, cell.wet);
                color = Color.Lerp(color, sealed, cell.seal);
            }

            return color;
        }
    }
}
