using UnityEngine;

/// <summary>
/// Basic 3D Boids flocking simulation. Attach to an empty GameObject.
/// Assign a prefab, or leave it empty to use automatically-created spheres.
/// </summary>
public class Boids3D : MonoBehaviour
{
    [Header("Flock")]
    [Min(1)] public int boidCount = 60;
    [Min(0.1f)] public float minSpeed = 2f;
    [Min(0.1f)] public float maxSpeed = 5f;
    [Min(0.1f)] public float spawnSpeed = 3f;
    [Min(0.1f)] public float maxSteerForce = 3f;

    [Header("Neighbour Detection")]
    [Min(0.1f)] public float perceptionRadius = 4f;
    [Min(0.1f)] public float separationRadius = 1.2f;

    [Header("Behaviour Weights")]
    [Min(0f)] public float separationWeight = 1.8f;
    [Min(0f)] public float alignmentWeight = 1f;
    [Min(0f)] public float cohesionWeight = 1f;
    [Min(0f)] public float boundaryWeight = 2.5f;

    [Header("Simulation Area")]
    public Vector3 areaSize = new Vector3(20f, 10f, 20f);
    [Min(0.1f)] public float boundaryMargin = 3f;

    [Header("Visual")]
    public GameObject boidPrefab;
    [Min(0.01f)] public float fallbackBoidScale = 0.22f;
    public Material fallbackMaterial;
    [Min(0f)] public float turnSmoothness = 8f;

    private Transform[] boids;
    private Vector3[] positions;
    private Vector3[] velocities;
    private Vector3[] accelerations;

    private void Start()
    {
        InitializeFlock();
    }

    private void Update()
    {
        if (boids == null || boids.Length == 0) return;

        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        // Read all positions before calculating any steering forces.
        for (int i = 0; i < boidCount; i++)
            positions[i] = boids[i].position;

        for (int i = 0; i < boidCount; i++)
            accelerations[i] = CalculateAcceleration(i);

        for (int i = 0; i < boidCount; i++)
        {
            velocities[i] += accelerations[i] * dt;
            float speed = velocities[i].magnitude;

            if (speed > maxSpeed)
                velocities[i] = velocities[i].normalized * maxSpeed;
            else if (speed < minSpeed)
                velocities[i] = (speed > 0.0001f ? velocities[i].normalized : Random.onUnitSphere) * minSpeed;

            boids[i].position = positions[i] + velocities[i] * dt;

            if (velocities[i].sqrMagnitude > 0.0001f)
            {
                Quaternion target = Quaternion.LookRotation(velocities[i].normalized, Vector3.up);
                boids[i].rotation = Quaternion.Slerp(boids[i].rotation, target, turnSmoothness * dt);
            }
        }
    }

    private Vector3 CalculateAcceleration(int index)
    {
        Vector3 separation = Vector3.zero;
        Vector3 averageVelocity = Vector3.zero;
        Vector3 centerOfMass = Vector3.zero;
        int neighbourCount = 0;
        int separationCount = 0;

        float perceptionSqr = perceptionRadius * perceptionRadius;
        float separationSqr = separationRadius * separationRadius;

        for (int j = 0; j < boidCount; j++)
        {
            if (j == index) continue;

            Vector3 offset = positions[index] - positions[j];
            float distanceSqr = offset.sqrMagnitude;

            if (distanceSqr < perceptionSqr && distanceSqr > 0.000001f)
            {
                averageVelocity += velocities[j];
                centerOfMass += positions[j];
                neighbourCount++;

                if (distanceSqr < separationSqr)
                {
                    separation += offset.normalized / Mathf.Max(distanceSqr, 0.01f);
                    separationCount++;
                }
            }
        }

        Vector3 steering = Vector3.zero;

        if (separationCount > 0)
            steering += SteerTowards(index, separation.normalized) * separationWeight;

        if (neighbourCount > 0)
        {
            Vector3 averageDirection = (averageVelocity / neighbourCount).normalized;
            Vector3 groupCenter = centerOfMass / neighbourCount;
            Vector3 cohesionDirection = (groupCenter - positions[index]).normalized;

            steering += SteerTowards(index, averageDirection) * alignmentWeight;
            steering += SteerTowards(index, cohesionDirection) * cohesionWeight;
        }

        steering += CalculateBoundarySteering(positions[index]) * boundaryWeight;
        return Vector3.ClampMagnitude(steering, maxSteerForce);
    }

    private Vector3 SteerTowards(int index, Vector3 desiredDirection)
    {
        if (desiredDirection.sqrMagnitude < 0.0001f) return Vector3.zero;

        Vector3 desiredVelocity = desiredDirection.normalized * maxSpeed;
        return Vector3.ClampMagnitude(desiredVelocity - velocities[index], maxSteerForce);
    }

    private Vector3 CalculateBoundarySteering(Vector3 worldPosition)
    {
        Vector3 local = transform.InverseTransformPoint(worldPosition);
        Vector3 half = areaSize * 0.5f;
        float margin = Mathf.Max(0.01f, Mathf.Min(boundaryMargin,
            Mathf.Min(half.x, Mathf.Min(half.y, half.z))));
        Vector3 force = Vector3.zero;

        if (local.x > half.x - margin) force.x -= Mathf.InverseLerp(half.x, half.x - margin, local.x);
        if (local.x < -half.x + margin) force.x += Mathf.InverseLerp(-half.x, -half.x + margin, local.x);
        if (local.y > half.y - margin) force.y -= Mathf.InverseLerp(half.y, half.y - margin, local.y);
        if (local.y < -half.y + margin) force.y += Mathf.InverseLerp(-half.y, -half.y + margin, local.y);
        if (local.z > half.z - margin) force.z -= Mathf.InverseLerp(half.z, half.z - margin, local.z);
        if (local.z < -half.z + margin) force.z += Mathf.InverseLerp(-half.z, -half.z + margin, local.z);

        return transform.TransformDirection(force.normalized);
    }

    [ContextMenu("Initialize / Rebuild Flock")]
    public void InitializeFlock()
    {
        ClearFlock();

        boidCount = Mathf.Max(1, boidCount);
        positions = new Vector3[boidCount];
        velocities = new Vector3[boidCount];
        accelerations = new Vector3[boidCount];
        boids = new Transform[boidCount];

        Vector3 half = areaSize * 0.5f;

        for (int i = 0; i < boidCount; i++)
        {
            Vector3 localPosition = new Vector3(
                Random.Range(-half.x * 0.8f, half.x * 0.8f),
                Random.Range(-half.y * 0.8f, half.y * 0.8f),
                Random.Range(-half.z * 0.8f, half.z * 0.8f));

            Vector3 worldPosition = transform.TransformPoint(localPosition);
            GameObject instance;

            if (boidPrefab != null)
            {
                instance = Instantiate(boidPrefab, worldPosition, Quaternion.identity, transform);
            }
            else
            {
                instance = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                instance.transform.SetParent(transform);
                instance.transform.position = worldPosition;
                instance.transform.localScale = Vector3.one * fallbackBoidScale;

                Collider collider = instance.GetComponent<Collider>();
                if (collider != null) Destroy(collider);

                if (fallbackMaterial != null)
                {
                    Renderer renderer = instance.GetComponent<Renderer>();
                    if (renderer != null) renderer.sharedMaterial = fallbackMaterial;
                }
            }

            instance.name = "Boid_" + i;
            boids[i] = instance.transform;
            positions[i] = worldPosition;
            velocities[i] = Random.onUnitSphere * Random.Range(minSpeed, Mathf.Max(minSpeed, spawnSpeed));
        }
    }

    private void ClearFlock()
    {
        if (boids == null) return;

        for (int i = 0; i < boids.Length; i++)
        {
            if (boids[i] == null) continue;
            if (Application.isPlaying) Destroy(boids[i].gameObject);
            else DestroyImmediate(boids[i].gameObject);
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Matrix4x4 oldMatrix = Gizmos.matrix;
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube(Vector3.zero, areaSize);
        Gizmos.matrix = oldMatrix;
    }
}
