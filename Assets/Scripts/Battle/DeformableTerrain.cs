using UnityEngine;

namespace TankOne
{
    /// <summary>
    /// 2D hilly deformable terrain rendered with a tiled soil mesh and a crisp lime-green grass surface line.
    /// Supports real-time circular crater carving on explosions.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer), typeof(EdgeCollider2D))]
    public class DeformableTerrain : MonoBehaviour
    {
        [Header("Geometry")]
        [SerializeField] private float minX = -26f;
        [SerializeField] private float maxX = 26f;
        [SerializeField] private float bottomY = -11f;
        [SerializeField] private int sampleCount = 417; // 0.125 unit spacing

        [Header("Visuals")]
        [SerializeField] private Texture2D soilTexture;

        private float[] _heights;
        private Mesh _mesh;
        private MeshFilter _meshFilter;
        private MeshRenderer _meshRenderer;
        private EdgeCollider2D _edgeCollider;
        private LineRenderer _grassLine;

        public float MinX => minX;
        public float MaxX => maxX;

        private void Awake()
        {
            _meshFilter = GetComponent<MeshFilter>();
            _meshRenderer = GetComponent<MeshRenderer>();
            _edgeCollider = GetComponent<EdgeCollider2D>();

            EnsureVisualComponents();
            GenerateHills(0);
        }

        public void SetSoilTexture(Texture2D tex)
        {
            soilTexture = tex;
            if (_meshRenderer != null && _meshRenderer.sharedMaterial != null)
            {
                _meshRenderer.sharedMaterial.mainTexture = soilTexture;
            }
        }

        public void SetBiomeColors(Color grassColor, Color soilTint)
        {
            EnsureVisualComponents();
            if (_meshRenderer != null && _meshRenderer.sharedMaterial != null)
            {
                _meshRenderer.sharedMaterial.color = soilTint;
            }
            if (_grassLine != null)
            {
                if (_grassLine.sharedMaterial != null) _grassLine.sharedMaterial.color = grassColor;
                _grassLine.startColor = grassColor;
                _grassLine.endColor = grassColor;
            }
        }

        private void EnsureVisualComponents()
        {
            if (_mesh == null)
            {
                _mesh = new Mesh { name = "TerrainMesh" };
                _meshFilter.sharedMesh = _mesh;
            }

            if (_meshRenderer.sharedMaterial == null || _meshRenderer.sharedMaterial.name == "Default-Material")
            {
                var mat = new Material(Shader.Find("Sprites/Default"));
                mat.name = "TerrainSoilMat";
                mat.color = TankPalette.White;
                if (soilTexture != null) mat.mainTexture = soilTexture;
                _meshRenderer.sharedMaterial = mat;
            }
            _meshRenderer.sortingLayerName = "Terrain";
            _meshRenderer.sortingOrder = 0;

            if (_grassLine == null)
            {
                var grassGo = transform.Find("GrassCrust")?.gameObject;
                if (grassGo == null)
                {
                    grassGo = new GameObject("GrassCrust");
                    grassGo.transform.SetParent(transform, false);
                }
                _grassLine = grassGo.GetComponent<LineRenderer>();
                if (_grassLine == null) _grassLine = grassGo.AddComponent<LineRenderer>();
                _grassLine.useWorldSpace = false;
                _grassLine.startWidth = 0.20f;
                _grassLine.endWidth = 0.20f;
                _grassLine.numCapVertices = 4;
                _grassLine.numCornerVertices = 4;
                var lineMat = new Material(Shader.Find("Sprites/Default"));
                lineMat.name = "TerrainGrassMat";
                lineMat.color = TankPalette.TerrainGrass;
                _grassLine.sharedMaterial = lineMat;
                _grassLine.startColor = TankPalette.TerrainGrass;
                _grassLine.endColor = TankPalette.TerrainGrass;
                _grassLine.sortingLayerName = "Terrain";
                _grassLine.sortingOrder = 2;
            }
        }

        /// <summary>
        /// Generates rolling hills for a match. Seed 0 uses a balanced classic twin-hill profile matching the reference.
        /// </summary>
        public void GenerateHills(int seed)
        {
            EnsureVisualComponents();
            if (_heights == null || _heights.Length != sampleCount)
                _heights = new float[sampleCount];

            float phase1 = seed == 0 ? 0.6f : (seed * 1.37f) % 6.28f;
            float phase2 = seed == 0 ? 2.1f : (seed * 2.53f) % 6.28f;

            for (int i = 0; i < sampleCount; i++)
            {
                float t = i / (float)(sampleCount - 1);
                float x = Mathf.Lerp(minX, maxX, t);

                // Two signature hills between tanks + gentle valleys
                float h = -2.25f
                        + 1.05f * Mathf.Sin(x * 0.26f + phase1)
                        + 0.55f * Mathf.Cos(x * 0.48f + phase2)
                        + 0.20f * Mathf.Sin(x * 0.95f);

                // Gently flatten spawn zones around x = -8.5 and +8.5 so tanks start level
                float leftFlat = Mathf.Exp(-Mathf.Pow((x + 9.0f) / 2.2f, 2f));
                float rightFlat = Mathf.Exp(-Mathf.Pow((x - 9.0f) / 2.2f, 2f));
                h = Mathf.Lerp(h, -2.0f, Mathf.Max(leftFlat, rightFlat) * 0.55f);

                _heights[i] = Mathf.Clamp(h, bottomY + 1.5f, 2.5f);
            }

            RebuildMeshAndCollider();
        }

        public float GetHeightAt(float x)
        {
            if (_heights == null || _heights.Length == 0) return -2f;
            float u = Mathf.InverseLerp(minX, maxX, x) * (sampleCount - 1);
            int i0 = Mathf.Clamp(Mathf.FloorToInt(u), 0, sampleCount - 1);
            int i1 = Mathf.Clamp(i0 + 1, 0, sampleCount - 1);
            float frac = Mathf.Clamp01(u - i0);
            return Mathf.Lerp(_heights[i0], _heights[i1], frac);
        }

        public Vector2 GetNormalAt(float x)
        {
            const float eps = 0.25f;
            float hL = GetHeightAt(x - eps);
            float hR = GetHeightAt(x + eps);
            Vector2 tangent = new Vector2(eps * 2f, hR - hL).normalized;
            return new Vector2(-tangent.y, tangent.x);
        }

        public void CarveCrater(float centerX, float radius, float depth)
        {
            if (_heights == null) return;
            bool changed = false;

            for (int i = 0; i < sampleCount; i++)
            {
                float t = i / (float)(sampleCount - 1);
                float x = Mathf.Lerp(minX, maxX, t);
                float dist = Mathf.Abs(x - centerX);
                if (dist >= radius) continue;

                float norm = dist / radius;
                float bowl = Mathf.Sqrt(Mathf.Max(0f, 1f - norm * norm)) * depth;
                float target = _heights[i] - bowl;
                _heights[i] = Mathf.Max(bottomY + 1.0f, target);
                changed = true;
            }

            if (changed) RebuildMeshAndCollider();
        }

        private void RebuildMeshAndCollider()
        {
            int vertCount = sampleCount * 2;
            var verts = new Vector3[vertCount];
            var uvs = new Vector2[vertCount];
            var tris = new int[(sampleCount - 1) * 6];
            var edgePoints = new Vector2[sampleCount];
            var grassPoints = new Vector3[sampleCount];

            const float uvTileScale = 0.28f;

            for (int i = 0; i < sampleCount; i++)
            {
                float t = i / (float)(sampleCount - 1);
                float x = Mathf.Lerp(minX, maxX, t);
                float y = _heights[i];

                verts[i * 2] = new Vector3(x, y, 0f);
                verts[i * 2 + 1] = new Vector3(x, bottomY, 0f);

                uvs[i * 2] = new Vector2(x * uvTileScale, y * uvTileScale);
                uvs[i * 2 + 1] = new Vector2(x * uvTileScale, bottomY * uvTileScale);

                edgePoints[i] = new Vector2(x, y);
                grassPoints[i] = new Vector3(x, y + 0.04f, -0.02f);

                if (i < sampleCount - 1)
                {
                    int ti = i * 6;
                    int v0 = i * 2;
                    int v1 = v0 + 1;
                    int v2 = v0 + 2;
                    int v3 = v0 + 3;

                    tris[ti] = v0;
                    tris[ti + 1] = v2;
                    tris[ti + 2] = v1;

                    tris[ti + 3] = v2;
                    tris[ti + 4] = v3;
                    tris[ti + 5] = v1;
                }
            }

            _mesh.Clear();
            _mesh.vertices = verts;
            _mesh.uv = uvs;
            _mesh.triangles = tris;
            _mesh.RecalculateNormals();
            _mesh.RecalculateBounds();

            _edgeCollider.points = edgePoints;
            _grassLine.positionCount = sampleCount;
            _grassLine.SetPositions(grassPoints);
        }
    }
}
