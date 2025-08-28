using UnityEngine;

public class FairyLookController : MonoBehaviour
{
    [Header("Look Behavior Settings")]
    public LookMode currentLookMode = LookMode.LookAtUser;

    [Header("Target References")]
    public Transform userCamera; // Main camera or user's head
    public Transform movementTarget; // Current waypoint she's moving toward

    [Header("Look Speed & Smoothing")]
    [Range(0.5f, 10f)]
    public float lookSpeed = 3f;
    [Range(0.1f, 1f)]
    public float lookSmoothness = 0.8f;

    [Header("Look Constraints")]
    public bool constrainVerticalLook = true;
    [Range(0f, 90f)]
    public float maxVerticalAngle = 45f; // Maximum up/down look angle

    [Header("Movement Direction Settings")]
    [Range(0.1f, 2f)]
    public float movementDirectionThreshold = 0.1f; // Minimum movement speed to look ahead

    [Header("Debug Settings")]
    public bool showDebugRays = true;
    public bool showCurrentMode = true;

    // Internal state tracking
    private Vector3 currentLookDirection;
    private Vector3 targetLookDirection;
    private Vector3 lastPosition;
    private bool isInitialized = false;

    // Cached components
    private AvatarController avatarController;

    public enum LookMode
    {
        LookAtUser,        // Face the user (during talking/waiting)
        LookAtMovementDirection, // Look where she's moving (during navigation)
        LookAtTarget,      // Look at specific target (waypoint)
        LookForward        // Look straight ahead
    }

    // Properties for external access
    public LookMode CurrentLookMode
    {
        get => currentLookMode;
        set => SetLookMode(value);
    }

    public bool IsFacingUser => currentLookMode == LookMode.LookAtUser;

    void Start()
    {
        InitializeController();
    }

    void InitializeController()
    {
        // Auto-find user camera if not assigned
        if (userCamera == null)
        {
            userCamera = Camera.main?.transform;
            if (userCamera == null)
            {
                Debug.LogWarning("FairyLookController: No user camera found!");
            }
        }

        // Get avatar controller reference
        avatarController = GetComponent<AvatarController>();

        // Initialize tracking variables
        lastPosition = transform.position;
        currentLookDirection = transform.forward;

        isInitialized = true;

        if (showCurrentMode)
        {
            Debug.Log($"FairyLookController initialized - Mode: {currentLookMode}");
        }
    }

    void Update()
    {
        if (!isInitialized) return;

        UpdateLookBehavior();
        ApplyLookRotation();
        UpdateDebugDisplay();
    }

    void UpdateLookBehavior()
    {
        switch (currentLookMode)
        {
            case LookMode.LookAtUser:
                UpdateLookAtUser();
                break;

            case LookMode.LookAtMovementDirection:
                UpdateLookAtMovementDirection();
                break;

            case LookMode.LookAtTarget:
                UpdateLookAtTarget();
                break;

            case LookMode.LookForward:
                UpdateLookForward();
                break;
        }
    }

    void UpdateLookAtUser()
    {
        if (userCamera == null) return;

        Vector3 directionToUser = (userCamera.position - transform.position).normalized;

        // Apply vertical constraint if enabled
        if (constrainVerticalLook)
        {
            directionToUser = ConstrainVerticalLook(directionToUser);
        }

        targetLookDirection = directionToUser;
    }

    void UpdateLookAtMovementDirection()
    {
        Vector3 movementDirection = (transform.position - lastPosition) / Time.deltaTime;

        // If moving fast enough, look in movement direction
        if (movementDirection.magnitude > movementDirectionThreshold)
        {
            targetLookDirection = movementDirection.normalized;
        }
        else
        {
            // If barely moving or stopped, fall back to looking at user
            if (userCamera != null)
            {
                targetLookDirection = (userCamera.position - transform.position).normalized;
                if (constrainVerticalLook)
                {
                    targetLookDirection = ConstrainVerticalLook(targetLookDirection);
                }
            }
        }

        lastPosition = transform.position;
    }

    void UpdateLookAtTarget()
    {
        if (movementTarget == null) return;

        Vector3 directionToTarget = (movementTarget.position - transform.position).normalized;

        if (constrainVerticalLook)
        {
            directionToTarget = ConstrainVerticalLook(directionToTarget);
        }

        targetLookDirection = directionToTarget;
    }

    void UpdateLookForward()
    {
        targetLookDirection = transform.forward;
    }

    Vector3 ConstrainVerticalLook(Vector3 direction)
    {
        // Calculate the angle from horizontal
        float verticalAngle = Mathf.Asin(direction.y) * Mathf.Rad2Deg;

        // Clamp the angle
        verticalAngle = Mathf.Clamp(verticalAngle, -maxVerticalAngle, maxVerticalAngle);

        // Reconstruct the direction with clamped vertical angle
        float horizontalMagnitude = Mathf.Cos(verticalAngle * Mathf.Deg2Rad);
        Vector3 horizontalDirection = new Vector3(direction.x, 0, direction.z).normalized * horizontalMagnitude;

        return new Vector3(horizontalDirection.x, Mathf.Sin(verticalAngle * Mathf.Deg2Rad), horizontalDirection.z).normalized;
    }

    void ApplyLookRotation()
    {
        // Smoothly interpolate to target direction
        currentLookDirection = Vector3.Slerp(currentLookDirection, targetLookDirection, lookSpeed * lookSmoothness * Time.deltaTime);

        // Apply the rotation
        if (currentLookDirection != Vector3.zero)
        {
            Quaternion targetRotation = Quaternion.LookRotation(currentLookDirection);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, lookSpeed * Time.deltaTime);
        }
    }

    void UpdateDebugDisplay()
    {
        if (showDebugRays)
        {
            // Show current look direction
            Debug.DrawRay(transform.position, currentLookDirection * 2f, Color.green);

            // Show target look direction
            Debug.DrawRay(transform.position, targetLookDirection * 1.5f, Color.yellow);

            // Show direction to user if applicable
            if (userCamera != null)
            {
                Vector3 toUser = (userCamera.position - transform.position).normalized;
                Debug.DrawRay(transform.position, toUser * 1f, Color.blue);
            }
        }
    }

    // Public methods for external control
    public void SetLookMode(LookMode newMode)
    {
        if (currentLookMode != newMode)
        {
            currentLookMode = newMode;

            if (showCurrentMode)
            {
                Debug.Log($"Fairy look mode changed to: {newMode}");
            }
        }
    }

    public void LookAtUser()
    {
        SetLookMode(LookMode.LookAtUser);
    }

    public void LookAtMovementDirection()
    {
        SetLookMode(LookMode.LookAtMovementDirection);
    }

    public void LookAtWaypoint(Transform waypoint)
    {
        movementTarget = waypoint;
        SetLookMode(LookMode.LookAtTarget);
    }

    public void SetMovementTarget(Transform target)
    {
        movementTarget = target;
    }

    public void SetUserCamera(Transform camera)
    {
        userCamera = camera;
    }

    // Methods to integrate with existing avatar controller states
    public void OnStartedWaitingForUser()
    {
        LookAtUser();
        if (showCurrentMode)
        {
            Debug.Log("Fairy started waiting for user - looking at user");
        }
    }

    public void OnStartedMovingToWaypoint(Transform waypoint)
    {
        SetMovementTarget(waypoint);
        LookAtMovementDirection();
        if (showCurrentMode)
        {
            Debug.Log("Fairy started moving - looking at movement direction");
        }
    }

    public void OnStartedPlayingAudio()
    {
        LookAtUser();
        if (showCurrentMode)
        {
            Debug.Log("Fairy started talking - looking at user");
        }
    }

    public void OnFinishedPlayingAudio()
    {
        // Could stay looking at user or switch to another mode
        // Keeping user focus for now
    }

    // Properties for parameter access
    public float LookSpeed
    {
        get => lookSpeed;
        set => lookSpeed = Mathf.Clamp(value, 0.5f, 10f);
    }

    public float MaxVerticalAngle
    {
        get => maxVerticalAngle;
        set => maxVerticalAngle = Mathf.Clamp(value, 0f, 90f);
    }

}