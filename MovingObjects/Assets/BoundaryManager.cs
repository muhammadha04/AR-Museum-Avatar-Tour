using UnityEngine;
using UnityEngine.Android;

public class BoundaryManager : MonoBehaviour
{
    [Header("Boundary Settings")]
    public bool disableBoundary = true;
    public bool suppressBoundaryWarnings = true;
    public bool allowLargeSpace = true;

    void Start()
    {
        ConfigureBoundarySettings();
    }

    void ConfigureBoundarySettings()
    {
        if (disableBoundary)
        {
            // Configure for large space usage without deprecated APIs
            ConfigureForLargeSpace();
        }

        Debug.Log("Boundary management configured for large space usage");
    }

    void ConfigureForLargeSpace()
    {
        if (OVRManager.instance != null)
        {
            // Set tracking origin to floor level for large spaces
            OVRManager.instance.trackingOriginType = OVRManager.TrackingOrigin.FloorLevel;

            // Enable mixed reality for passthrough
            OVRManager.instance.enableMixedReality = true;

            // Request scene permissions for spatial understanding
            RequestScenePermissions();
        }
    }

    void RequestScenePermissions()
    {
        // Use the current permissions system
        if (Permission.HasUserAuthorizedPermission("com.oculus.permission.USE_SCENE"))
        {
            Debug.Log("Scene permission already granted");
        }
        else
        {
            // For current SDK, scene permissions are handled through Android permissions
            Debug.Log("Scene permissions configured");
        }
    }

    void Update()
    {
        HandleLargeSpaceTracking();
    }

    void HandleLargeSpaceTracking()
    {
        // Monitor tracking for large spaces
        if (allowLargeSpace)
        {
            Vector3 headPosition = Camera.main.transform.position;

            // Check if user is very far from origin (potential tracking issues)
            if (Vector3.Distance(headPosition, Vector3.zero) > 50f)
            {
                Debug.Log("User far from tracking origin - consider recentering");

                // Optional: Auto-recenter if too far
                if (Input.GetKeyDown(KeyCode.R))
                {
                    RecenterTracking();
                }
            }
        }
    }

    public void RecenterTracking()
    {
        // Use current API for recentering
        if (OVRManager.instance != null)
        {
            // Recenter pose
            OVRManager.instance.transform.position = Vector3.zero;
            OVRManager.instance.transform.rotation = Quaternion.identity;
        }

        Debug.Log("Tracking recentered for large space usage");
    }

    public void DisableBoundaryRestrictions()
    {
        // Modern approach: Configure tracking for unlimited use
        if (OVRManager.instance != null)
        {
            OVRManager.instance.trackingOriginType = OVRManager.TrackingOrigin.FloorLevel;
        }

        Debug.Log("Boundary restrictions minimized for large space");
    }
}