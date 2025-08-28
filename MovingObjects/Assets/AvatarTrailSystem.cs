using UnityEngine;
using System.Collections.Generic;
using System.Collections;

public class AvatarTrailSystem : MonoBehaviour
{
    [Header("Trail Settings")]
    public Material trailMaterial;
    public float trailWidth = 0.2f;
    public float trailTime = 30f; // How long trail lasts
    public Color trailColor = Color.cyan;
    public float trailHeight = 0.1f; // Height above ground

    [Header("Path Detection")]
    public float pathColliderRadius = 0.5f; // Radius for detecting user walking on path
    public LayerMask groundLayer = 1; // Layer for ground detection

    [Header("Visual Effects")]
    public bool glowEffect = true;
    public float glowIntensity = 2f;
    public bool animateGlow = true;
    public float glowSpeed = 2f;

    private TrailRenderer trailRenderer;
    private List<GameObject> pathColliders = new List<GameObject>();
    private Transform userTransform;
    private bool isTrailActive = false;
    private Coroutine trailCoroutine;

    // Events
    public System.Action OnTrailCompleted;
    public System.Action<Vector3> OnUserWalkedOnPath;

    void Start()
    {
        SetupTrailRenderer();
        userTransform = Camera.main.transform;
    }

    void SetupTrailRenderer()
    {
        trailRenderer = GetComponent<TrailRenderer>();
        if (trailRenderer == null)
        {
            trailRenderer = gameObject.AddComponent<TrailRenderer>();
        }

        // Configure trail renderer
        trailRenderer.material = trailMaterial != null ? trailMaterial : CreateDefaultTrailMaterial();
        trailRenderer.startWidth = trailWidth;
        trailRenderer.endWidth = trailWidth * 0.3f;
        trailRenderer.time = trailTime;
        trailRenderer.minVertexDistance = 0.1f;
        trailRenderer.autodestruct = false;
        trailRenderer.enabled = false;

        // Set trail color
        Gradient gradient = new Gradient();
        GradientColorKey[] colorKeys = new GradientColorKey[]
        {
            new GradientColorKey(trailColor, 0f),
            new GradientColorKey(trailColor, 1f)
        };
        GradientAlphaKey[] alphaKeys = new GradientAlphaKey[]
        {
            new GradientAlphaKey(1f, 0f),
            new GradientAlphaKey(0f, 1f)
        };
        gradient.SetKeys(colorKeys, alphaKeys);
        trailRenderer.colorGradient = gradient;

        Debug.Log("Trail system initialized");
    }

    Material CreateDefaultTrailMaterial()
    {
        Material mat = new Material(Shader.Find("Sprites/Default"));
        mat.color = trailColor;

        if (glowEffect)
        {
            // Try to use a glowing shader if available
            Shader glowShader = Shader.Find("Legacy Shaders/Particles/Additive");
            if (glowShader != null)
            {
                mat = new Material(glowShader);
                mat.color = trailColor * glowIntensity;
            }
        }

        return mat;
    }

    void Update()
    {
        if (isTrailActive && animateGlow)
        {
            AnimateTrailGlow();
        }

        MonitorUserPathWalking();
    }

    void AnimateTrailGlow()
    {
        if (trailRenderer != null && trailRenderer.material != null)
        {
            float glowValue = Mathf.Sin(Time.time * glowSpeed) * 0.5f + 0.5f;
            Color currentColor = trailColor * (glowIntensity * (0.5f + glowValue * 0.5f));
            trailRenderer.material.color = currentColor;
        }
    }

    void MonitorUserPathWalking()
    {
        if (!isTrailActive || userTransform == null) return;

        // Check if user is walking on any part of the trail
        foreach (GameObject collider in pathColliders)
        {
            if (collider != null)
            {
                float distance = Vector3.Distance(userTransform.position, collider.transform.position);
                if (distance < pathColliderRadius)
                {
                    OnUserWalkedOnTrail(collider);
                }
            }
        }
    }

    void OnUserWalkedOnTrail(GameObject pathCollider)
    {
        // Remove the walked-on section
        pathColliders.Remove(pathCollider);
        Destroy(pathCollider);

        OnUserWalkedOnPath?.Invoke(pathCollider.transform.position);

        Debug.Log($"User walked on trail section (remaining: {pathColliders.Count})");

        // Check if entire trail has been walked
        if (pathColliders.Count == 0)
        {
            OnTrailCompleted?.Invoke();
            Debug.Log("✅ User completed walking the entire trail!");
        }
    }

    public void StartTrail()
    {
        if (isTrailActive) return;

        isTrailActive = true;
        trailRenderer.enabled = true;
        trailRenderer.Clear();

        if (trailCoroutine != null)
            StopCoroutine(trailCoroutine);

        trailCoroutine = StartCoroutine(CreatePathColliders());

        Debug.Log("🌟 Trail started!");
    }

    public void StopTrail()
    {
        isTrailActive = false;
        trailRenderer.enabled = false;

        if (trailCoroutine != null)
        {
            StopCoroutine(trailCoroutine);
            trailCoroutine = null;
        }

        ClearPathColliders();

        Debug.Log("🛑 Trail stopped and cleared!");
    }

    public void PauseTrail()
    {
        isTrailActive = false;
        trailRenderer.enabled = false;
        Debug.Log("⏸️ Trail paused");
    }

    public void ResumeTrail()
    {
        isTrailActive = true;
        trailRenderer.enabled = true;
        Debug.Log("▶️ Trail resumed");
    }

    IEnumerator CreatePathColliders()
    {
        Vector3 lastPosition = transform.position;

        while (isTrailActive)
        {
            Vector3 currentPosition = transform.position;
            float distance = Vector3.Distance(currentPosition, lastPosition);

            // Create path collider if moved enough distance
            if (distance > 0.5f)
            {
                CreatePathColliderAt(currentPosition);
                lastPosition = currentPosition;
            }

            yield return new WaitForSeconds(0.1f);
        }
    }

    void CreatePathColliderAt(Vector3 position)
    {
        // Adjust position to ground level
        RaycastHit hit;
        if (Physics.Raycast(position + Vector3.up * 2f, Vector3.down, out hit, 5f, groundLayer))
        {
            position = hit.point + Vector3.up * trailHeight;
        }

        GameObject pathCollider = new GameObject("PathCollider");
        pathCollider.transform.position = position;

        // Add invisible sphere collider for detection
        SphereCollider collider = pathCollider.AddComponent<SphereCollider>();
        collider.isTrigger = true;
        collider.radius = pathColliderRadius;

        // Optional: Add visual indicator (small glowing orb)
        if (glowEffect)
        {
            GameObject visualOrb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            visualOrb.transform.SetParent(pathCollider.transform);
            visualOrb.transform.localPosition = Vector3.zero;
            visualOrb.transform.localScale = Vector3.one * 0.1f;

            Renderer orbRenderer = visualOrb.GetComponent<Renderer>();
            if (orbRenderer != null)
            {
                orbRenderer.material = CreateDefaultTrailMaterial();
            }

            // Remove collider from visual orb
            if (visualOrb.GetComponent<Collider>() != null)
            {
                DestroyImmediate(visualOrb.GetComponent<Collider>());
            }
        }

        pathColliders.Add(pathCollider);
    }

    void ClearPathColliders()
    {
        foreach (GameObject collider in pathColliders)
        {
            if (collider != null)
                Destroy(collider);
        }
        pathColliders.Clear();
    }

    public void ClearTrail()
    {
        trailRenderer.Clear();
        ClearPathColliders();
        Debug.Log("Trail cleared");
    }

    // Public methods for customization
    public void SetTrailColor(Color color)
    {
        trailColor = color;
        SetupTrailRenderer();
    }

    public void SetTrailWidth(float width)
    {
        trailWidth = width;
        if (trailRenderer != null)
        {
            trailRenderer.startWidth = width;
            trailRenderer.endWidth = width * 0.3f;
        }
    }
}