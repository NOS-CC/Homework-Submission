using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Basic 3D metaballs using an implicit field and Marching Tetrahedra.
/// Attach to an empty GameObject. The surface is clipped to regionSize.
/// </summary>
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class BasicMetaballSystem : MonoBehaviour
{
    [Header("Finite Region")]
    public Vector3 regionSize = new Vector3(5f, 4f, 5f);
    [Range(8, 48)] public int resolution = 20;

    [Header("Metaballs")]
    [Range(1, 10)] public int metaballCount = 4;
    [Min(0.05f)] public float metaballRadius = 0.85f;
    [Min(0.01f)] public float isoLevel = 1f;
    public bool animate = true;
    [Min(0f)] public float movementSpeed = 0.8f;

    [Header("Appearance")]
    public Color surfaceColor = new Color(0.15f, 0.65f, 1f, 1f);

    private class Ball
    {
        public Vector3 position;
        public Vector3 velocity;
        public float radius;
    }

    private readonly List<Ball> balls = new List<Ball>();
    private readonly List<Vector3> vertices = new List<Vector3>(30000);
    private readonly List<int> triangles = new List<int>(45000);
    private Mesh mesh;
    private Material material;
    private float[,,] field;
    private readonly Vector3[] cornerPositions = new Vector3[8];
    private readonly float[] cornerValues = new float[8];

    private static readonly int[,] Corners =
    {
        {0,0,0},{1,0,0},{1,1,0},{0,1,0},
        {0,0,1},{1,0,1},{1,1,1},{0,1,1}
    };

    // Six tetrahedra split each cube along its 0-6 diagonal.
    private static readonly int[,] Tetrahedra =
    {
        {0,5,1,6},{0,1,2,6},{0,2,3,6},
        {0,3,7,6},{0,7,4,6},{0,4,5,6}
    };

    private static readonly int[,] Edges =
    {
        {0,1},{0,2},{0,3},{1,2},{1,3},{2,3}
    };

    private void Start()
    {
        MeshFilter filter = GetComponent<MeshFilter>();
        MeshRenderer renderer = GetComponent<MeshRenderer>();

        mesh = new Mesh { name = "Metaball Surface" };
        mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.MarkDynamic();
        filter.sharedMesh = mesh;

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        if (shader == null) shader = Shader.Find("Unlit/Color");
        if (shader != null)
        {
            material = new Material(shader);
            material.color = surfaceColor;
            renderer.sharedMaterial = material;
        }

        CreateBalls();
        RebuildMesh();
    }

    private void Update()
    {
        if (balls.Count != metaballCount) CreateBalls();

        if (animate)
        {
            MoveBalls();
            RebuildMesh();
        }
    }

    private void OnValidate()
    {
        resolution = Mathf.Clamp(resolution, 8, 48);
        metaballCount = Mathf.Clamp(metaballCount, 1, 10);
        regionSize = new Vector3(
            Mathf.Max(0.1f, regionSize.x),
            Mathf.Max(0.1f, regionSize.y),
            Mathf.Max(0.1f, regionSize.z));
        metaballRadius = Mathf.Max(0.05f, metaballRadius);
        isoLevel = Mathf.Max(0.01f, isoLevel);
    }

    private void CreateBalls()
    {
        balls.Clear();
        Vector3 range = regionSize * 0.28f;

        for (int i = 0; i < metaballCount; i++)
        {
            Vector3 direction = Random.insideUnitSphere;
            if (direction.sqrMagnitude < 0.001f) direction = Vector3.right;

            balls.Add(new Ball
            {
                position = new Vector3(
                    Random.Range(-range.x, range.x),
                    Random.Range(-range.y, range.y),
                    Random.Range(-range.z, range.z)),
                velocity = direction.normalized * movementSpeed,
                radius = metaballRadius * Random.Range(0.85f, 1.15f)
            });
        }
    }

    private void MoveBalls()
    {
        Vector3 limit = regionSize * 0.5f;

        foreach (Ball ball in balls)
        {
            ball.position += ball.velocity * Time.deltaTime;

            for (int axis = 0; axis < 3; axis++)
            {
                float p = GetAxis(ball.position, axis);
                float v = GetAxis(ball.velocity, axis);
                float bound = GetAxis(limit, axis) - ball.radius * 0.25f;

                if (p > bound) { p = bound; v = -Mathf.Abs(v); }
                if (p < -bound) { p = -bound; v = Mathf.Abs(v); }

                SetAxis(ref ball.position, axis, p);
                SetAxis(ref ball.velocity, axis, v);
            }
        }
    }

    private static float GetAxis(Vector3 v, int axis)
    {
        return axis == 0 ? v.x : axis == 1 ? v.y : v.z;
    }

    private static void SetAxis(ref Vector3 v, int axis, float value)
    {
        if (axis == 0) v.x = value;
        else if (axis == 1) v.y = value;
        else v.z = value;
    }

    // F(p) = sum(radius_i^2 / (distance_i^2 + epsilon)).
    // The metaball surface is the isosurface F(p) = isoLevel.
    private float EvaluateField(Vector3 p)
    {
        float value = 0f;
        foreach (Ball ball in balls)
        {
            float distanceSquared = (p - ball.position).sqrMagnitude;
            value += ball.radius * ball.radius / (distanceSquared + 0.0001f);
        }
        return value;
    }

    private void RebuildMesh()
    {
        int n = resolution;
        field = new float[n + 1, n + 1, n + 1];

        Vector3 step = new Vector3(regionSize.x / n, regionSize.y / n, regionSize.z / n);
        Vector3 min = -regionSize * 0.5f;

        // Sample scalar field on the 3D grid.
        for (int x = 0; x <= n; x++)
        for (int y = 0; y <= n; y++)
        for (int z = 0; z <= n; z++)
        {
            Vector3 p = min + Vector3.Scale(new Vector3(x, y, z), step);
            field[x, y, z] = EvaluateField(p);
        }

        vertices.Clear();
        triangles.Clear();

        // Marching Tetrahedra: polygonize every tetrahedron in every cell.
        for (int x = 0; x < n; x++)
        for (int y = 0; y < n; y++)
        for (int z = 0; z < n; z++)
        {
            for (int c = 0; c < 8; c++)
            {
                int gx = x + Corners[c, 0];
                int gy = y + Corners[c, 1];
                int gz = z + Corners[c, 2];
                cornerPositions[c] = min + Vector3.Scale(new Vector3(gx, gy, gz), step);
                cornerValues[c] = field[gx, gy, gz];
            }

            for (int t = 0; t < 6; t++)
                PolygonizeTetrahedron(t);
        }

        mesh.Clear();
        if (vertices.Count == 0) return;

        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
    }

    private void PolygonizeTetrahedron(int tetraIndex)
    {
        Vector3[] intersections = new Vector3[4];
        int count = 0;

        for (int e = 0; e < 6; e++)
        {
            int a = Tetrahedra[tetraIndex, Edges[e, 0]];
            int b = Tetrahedra[tetraIndex, Edges[e, 1]];

            bool insideA = cornerValues[a] >= isoLevel;
            bool insideB = cornerValues[b] >= isoLevel;
            if (insideA == insideB) continue;

            float denominator = cornerValues[b] - cornerValues[a];
            float t = Mathf.Abs(denominator) < 0.000001f
                ? 0.5f
                : (isoLevel - cornerValues[a]) / denominator;

            Vector3 point = Vector3.Lerp(cornerPositions[a], cornerPositions[b], t);
            bool duplicate = false;
            for (int k = 0; k < count; k++)
                if ((intersections[k] - point).sqrMagnitude < 0.0000001f)
                    duplicate = true;

            if (!duplicate && count < 4)
                intersections[count++] = point;
        }

        if (count == 3)
        {
            AddTriangle(intersections[0], intersections[1], intersections[2]);
        }
        else if (count == 4)
        {
            // Sort the quad vertices around their center before triangulation.
            Vector3 center = (intersections[0] + intersections[1] +
                              intersections[2] + intersections[3]) * 0.25f;
            Vector3 normal = Vector3.Cross(
                intersections[1] - intersections[0],
                intersections[2] - intersections[0]).normalized;
            if (normal.sqrMagnitude < 0.0001f) normal = Vector3.up;

            Vector3 axisX = (intersections[0] - center).normalized;
            Vector3 axisY = Vector3.Cross(normal, axisX).normalized;
            float[] angles = new float[4];

            for (int i = 0; i < 4; i++)
            {
                Vector3 d = intersections[i] - center;
                angles[i] = Mathf.Atan2(Vector3.Dot(d, axisY), Vector3.Dot(d, axisX));
            }

            for (int i = 0; i < 4; i++)
            for (int j = i + 1; j < 4; j++)
            {
                if (angles[j] < angles[i])
                {
                    float angle = angles[i]; angles[i] = angles[j]; angles[j] = angle;
                    Vector3 point = intersections[i]; intersections[i] = intersections[j]; intersections[j] = point;
                }
            }

            AddTriangle(intersections[0], intersections[1], intersections[2]);
            AddTriangle(intersections[0], intersections[2], intersections[3]);
        }
    }

    private void AddTriangle(Vector3 a, Vector3 b, Vector3 c)
    {
        // Determine outward winding from the negative gradient of the field.
        Vector3 center = (a + b + c) / 3f;
        Vector3 outward = -EstimateGradient(center);
        if (Vector3.Dot(Vector3.Cross(b - a, c - a), outward) < 0f)
        {
            Vector3 temp = b; b = c; c = temp;
        }

        int start = vertices.Count;
        vertices.Add(a);
        vertices.Add(b);
        vertices.Add(c);
        triangles.Add(start);
        triangles.Add(start + 1);
        triangles.Add(start + 2);
    }

    private Vector3 EstimateGradient(Vector3 p)
    {
        const float h = 0.002f;
        return new Vector3(
            EvaluateField(p + Vector3.right * h) - EvaluateField(p - Vector3.right * h),
            EvaluateField(p + Vector3.up * h) - EvaluateField(p - Vector3.up * h),
            EvaluateField(p + Vector3.forward * h) - EvaluateField(p - Vector3.forward * h));
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube(Vector3.zero, regionSize);
    }

    private void OnDestroy()
    {
        if (mesh != null)
        {
            if (Application.isPlaying) Destroy(mesh);
            else DestroyImmediate(mesh);
        }
        if (material != null)
        {
            if (Application.isPlaying) Destroy(material);
            else DestroyImmediate(material);
        }
    }
}
