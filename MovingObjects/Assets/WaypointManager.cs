using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public class WaypointManager : MonoBehaviour
{// ADD these fields to your WaypointManager.cs class:

    [Header("Pause/Continue Controls")]
    [Range(0.5f, 3f)]
    public float joystickHoldDuration = 1f; // How long to hold joystick to pause/continue
    [Range(0.7f, 1f)]
    public float joystickThreshold = 0.8f; // How far joystick needs to be moved
    public bool debugPauseSystem = true;

    // Pause system state variables
    private bool isGamePaused = false;


    // Properties
    public bool IsGamePaused => isGamePaused;

    // ADD this method to handle pause/continue input in your Update() method:
    // MODIFY your HandlePauseControls method to avoid conflicts:
    void HandlePauseControls()
    {
        try
        {
            // Use LEFT controller X and Y buttons for pause/continue
            bool yButtonDown = OVRInput.GetDown(OVRInput.Button.Four, OVRInput.Controller.LTouch);   // Y button (pause)
            bool xButtonDown = OVRInput.GetDown(OVRInput.Button.Three, OVRInput.Controller.LTouch);  // X button (continue)

            // Only check pause controls if navigation is running
            if (avatarController == null || !avatarController.IsMoving)
            {
                return;
            }

            // Y button = PAUSE (only when game is running)
            if (yButtonDown && !isGamePaused)
            {
                PauseGame();
                if (debugPauseSystem)
                {
                    Debug.Log("Y BUTTON PRESSED - Game paused");
                }
            }

            // X button = CONTINUE (only when game is paused)
            if (xButtonDown && isGamePaused)
            {
                ContinueGame();
                if (debugPauseSystem)
                {
                    Debug.Log("X BUTTON PRESSED - Game continued");
                }
            }
        }
        catch (System.Exception e)
        {
            if (debugPauseSystem)
            {
                Debug.LogWarning($"Pause control input failed: {e.Message}");
            }
        }
    }
    void PauseGame()
    {
        if (isGamePaused) return;

        // Only allow pause if navigation is actually running
        if (avatarController == null || !avatarController.IsMoving)
        {
            if (debugPauseSystem)
            {
                Debug.Log("Cannot pause - navigation is not running");
            }
            return;
        }

        isGamePaused = true;
        Time.timeScale = 0f;

        if (debugPauseSystem)
        {
            Debug.Log("GAME PAUSED - Avatar movement suspended. Hold joystick DOWN to continue or press A/B to stop/start navigation.");
        }

        ShowPauseIndicator();
    }

    void ContinueGame()
    {
        if (!isGamePaused) return;

        isGamePaused = false;
        Time.timeScale = 1f;

        if (debugPauseSystem)
        {
            Debug.Log("GAME CONTINUED - Navigation resumed");
        }

        HidePauseIndicator();
    }
    // ADD these optional visual feedback methods:
    void ShowPauseIndicator()
    {
        // You can add visual feedback here like:
        // - Change avatar color to indicate pause
        // - Show UI text
        // - Play pause sound

        if (avatarController != null)
        {
            Renderer avatarRenderer = avatarController.GetComponent<Renderer>();
            if (avatarRenderer != null)
            {
                avatarRenderer.material.color = Color.red; // Visual pause indicator
            }
        }
    }

    void HidePauseIndicator()
    {
        // Restore normal avatar appearance
        if (avatarController != null)
        {
            Renderer avatarRenderer = avatarController.GetComponent<Renderer>();
            if (avatarRenderer != null)
            {
                avatarRenderer.material.color = Color.white; // Restore normal color
            }
        }
    }
    // MODIFY your HandleVRControllerInputFirst method to ensure it works when paused:
    void HandleVRControllerInputFirst()
    {
        try
        {
            // Check for navigation controls FIRST
            bool bButtonDown = OVRInput.GetDown(OVRInput.Button.Two, OVRInput.Controller.RTouch);
            bool aButtonDown = OVRInput.GetDown(OVRInput.Button.One, OVRInput.Controller.RTouch);

            // DEBUG: Show what we're detecting
            if (bButtonDown || aButtonDown)
            {
                Debug.Log($"NAVIGATION INPUT - B_Down: {bButtonDown}, A_Down: {aButtonDown}, Game_Paused: {isGamePaused}");
            }

            // Navigation controls work even when paused
            if (bButtonDown)
            {
                Debug.Log("B BUTTON DETECTED - Starting navigation");

                // If game is paused, continue it automatically when starting navigation
                if (isGamePaused)
                {
                    ContinueGame();
                }

                StartAvatarNavigation();
                return;
            }

            if (aButtonDown)
            {
                Debug.Log("A BUTTON DETECTED - Stopping navigation");
                StopAvatarNavigation();

                // Auto-continue game when stopping
                if (isGamePaused)
                {
                    ContinueGame();
                }

                return;
            }

            // RIGHT CONTROLLER utility controls
            if (OVRInput.GetDown(OVRInput.Button.Four, OVRInput.Controller.RTouch)) // Right Y button
            {
                ResetWaypointsToDefault();
            }

            if (OVRInput.GetDown(OVRInput.Button.Three, OVRInput.Controller.RTouch)) // Right X button
            {
                ShowCurrentParameters();
            }

        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"VR controller input failed: {e.Message}");
        }
    }
    // MODIFY your existing Update() method to include pause controls:
    void Update()
    {
        if (enableLargeSpaceMode && autoRecenterWhenFar)
        {
            CheckTrackingDistance();
        }

        // PRIORITY 1: Always handle navigation controls (even when paused)
        HandleVRControllerInputFirst();

        // PRIORITY 2: Handle pause controls 
        HandlePauseControls();

        // PRIORITY 3: Skip other updates if paused (but navigation still works above)
        if (isGamePaused)
        {
            return; // Navigation can still start/stop, but movement is frozen
        }

        // PRIORITY 4: Continue with normal updates only when not paused
        MaintainAvatarVisibility();
        HandleControllerInput();
        UpdateControllerRay();
        HandleKeyboardTestingInput();
        HandleParameterAdjustments();
        UpdateAvatarParameters();
    }


    // ADD public methods for external control:
    public void TogglePause()
    {
        if (isGamePaused)
        {
            ContinueGame();
        }
        else
        {
            PauseGame();
        }
    }

    public void SetPauseHoldDuration(float duration)
    {
        joystickHoldDuration = Mathf.Clamp(duration, 0.5f, 3f);
        Debug.Log($"Pause hold duration set to: {joystickHoldDuration:F1} seconds");
    }
    [Header("Prefabs")]
    public GameObject waypointPrefab;
    public GameObject avatarPrefab;


    [Header("Warning Sound Controls")] // Keep only this one
    public KeyCode increaseWarningCooldownKey = KeyCode.Plus;
    public KeyCode decreaseWarningCooldownKey = KeyCode.Minus;
    public KeyCode testWarningKey = KeyCode.T;
    public float cooldownAdjustmentStep = 1f;




    [Header("Start Waypoint Settings")]
    public bool createStartWaypoint = true;
    public Vector3 startOffset = Vector3.forward * 2f; // Where avatar starts relative to user
    public Color startWaypointColor = Color.white;


    [Header("Path System")]
    public GameObject pathWaypointPrefab; // Small cube for path points
    public bool enablePathSystem = true;
    private SimplePathSystem pathSystem; // Changed from PathWaypointSystem

    [Header("Trail System Settings")]
    public Material trailMaterial;
    public Color trailColor = Color.cyan;
    public float trailWidth = 0.3f;
    public bool enableTrailGlow = true;

    [Header("Auto Generation Settings")]
    public float waypointDistance = 1f;
    public float waypointHeight = 1.5f;
    public int numberOfWaypoints = 20; // Changed from hardcoded 4

    [Header("Follow-Me System")]
    [Range(0.1f, 5f)]
    public float maxUserDistance = 3f; // 30cm = 0.3f, but 3f is more practical
    [Range(0.1f, 3f)]
    public float resumeDistance = 2f; // Distance to resume movement
    public AudioClip userTooFarSound; // Alert sound when user is too far
    public KeyCode increaseDistanceKey = KeyCode.PageUp;
    public KeyCode decreaseDistanceKey = KeyCode.PageDown;

    [Header("Avatar Movement Parameters")]
    [Range(0.5f, 10f)]
    public float avatarMoveSpeed = 2f;

    [Header("Audio Settings")]
    public AudioClip[] waypointAudioClips = new AudioClip[20]; // Changed from 4 to 18
    [Range(0f, 10f)]
    public float preAudioWaitTime = 2f;  // Wait before playing audio
    [Range(0f, 5f)]
    public float postAudioWaitTime = 1f; // Wait after audio finishes

    [Header("Controller Settings")]
    public Transform rightControllerTransform;
    public LineRenderer controllerRay;
    public float rayDistance = 10f;

    [Header("Runtime Controls")]
    public KeyCode increaseSpeedKey = KeyCode.UpArrow;
    public KeyCode decreaseSpeedKey = KeyCode.DownArrow;
    public KeyCode increaseWaitKey = KeyCode.RightArrow;
    public KeyCode decreaseWaitKey = KeyCode.LeftArrow;
    public float speedAdjustmentStep = 0.5f;
    public float waitAdjustmentStep = 0.5f;

    [Header("Large Space Settings")]
    public bool enableLargeSpaceMode = true;
    public float maxTrackingDistance = 100f;
    public bool autoRecenterWhenFar = true;

    [Header("Debug Controls")]
    public KeyCode forceReleaseKey = KeyCode.Escape;

    private List<GameObject> waypoints = new List<GameObject>();
    private GameObject avatar;
    private AvatarController avatarController;
    private WaypointController selectedWaypoint;
    private bool isGrabbing = false;

    void Start()
    {
        if (enableLargeSpaceMode)
        {
            ConfigureLargeSpaceMode();
        }

        GenerateWaypointsAroundUser();
        CreateAvatar();
        SetupControllerRay();
        UpdateAvatarParameters();
    }

    void ConfigureLargeSpaceMode()
    {
        if (OVRManager.instance != null)
        {
            OVRManager.instance.trackingOriginType = OVRManager.TrackingOrigin.FloorLevel;
            OVRManager.instance.enableMixedReality = true;
        }

        Debug.Log("Large space mode configured");
    }

    void GenerateWaypointsAroundUser()
    {
        Vector3 userPosition = Camera.main.transform.position;

        for (int i = 0; i < numberOfWaypoints; i++)
        {
            // Arrange 18 waypoints in a circle around user
            float angle = i * (360f / numberOfWaypoints) * Mathf.Deg2Rad;
            Vector3 offset = new Vector3(
                Mathf.Cos(angle) * waypointDistance,
                waypointHeight - userPosition.y,
                Mathf.Sin(angle) * waypointDistance
            );

            Vector3 waypointPosition = userPosition + offset;

            GameObject waypoint = Instantiate(waypointPrefab, waypointPosition, Quaternion.identity);
            var grabAndLocate = waypoint.GetComponent<Meta.XR.MRUtilityKit.BuildingBlocks.GrabAndLocate>();
            if (grabAndLocate != null)
            {
                DestroyImmediate(grabAndLocate);
            }

            waypoints.Add(waypoint);

            WaypointController controller = waypoint.GetComponent<WaypointController>();
            if (controller != null)
            {
                controller.SetWaypointNumber(i + 1);
                controller.SetPlaced(true);

                // Assign audio clip if available
                if (i < waypointAudioClips.Length && waypointAudioClips[i] != null)
                {
                    controller.SetAudioClip(waypointAudioClips[i]);
                    Debug.Log($"Assigned audio '{waypointAudioClips[i].name}' to waypoint {i + 1}");
                }
                else
                {
                    Debug.LogWarning($"No audio clip assigned to waypoint {i + 1}");
                }
            }
        }

        Debug.Log($"Generated {waypoints.Count} waypoints with audio assignments");
    }

    void ResetWaypointsToDefault()
    {
        Vector3 userPosition = Camera.main.transform.position;

        for (int i = 0; i < waypoints.Count; i++)
        {
            float angle = i * (360f / numberOfWaypoints) * Mathf.Deg2Rad;
            Vector3 offset = new Vector3(
                Mathf.Cos(angle) * waypointDistance,
                waypointHeight - userPosition.y,
                Mathf.Sin(angle) * waypointDistance
            );

            waypoints[i].transform.position = userPosition + offset;
        }

        Debug.Log("Waypoints reset to default positions around user!");
    }
    void SetupPathSystem()
    {
        GameObject pathSystemObject = new GameObject("SimplePathSystem");
        pathSystem = pathSystemObject.AddComponent<SimplePathSystem>();
        pathSystem.pathWaypointPrefab = pathWaypointPrefab;

        Debug.Log("Simple path waypoint system created");
    }
    void CreateAvatar()
    {
        // FIRST: Hide any existing Fairy in the scene
        HideExistingFairy();

        // THEN: Create new avatar from prefab
        Vector3 userPosition = Camera.main.transform.position;
        Vector3 avatarPosition;

        if (enablePathSystem)
        {
            SetupPathSystem();
        }

        if (createStartWaypoint)
        {
            avatarPosition = userPosition + startOffset;
            avatarPosition.y = waypointHeight;
        }
        else
        {
            avatarPosition = userPosition + Vector3.forward * 1f;
            avatarPosition.y = waypointHeight;
        }

        avatar = Instantiate(avatarPrefab, avatarPosition, Quaternion.identity);
        avatarController = avatar.GetComponent<AvatarController>();

        // ENSURE AVATAR IS ALWAYS VISIBLE
        EnsureAvatarVisibility();

        // Setup trail system
        AvatarTrailSystem trailSystem = avatar.GetComponent<AvatarTrailSystem>();
        if (trailSystem == null)
        {
            trailSystem = avatar.AddComponent<AvatarTrailSystem>();
        }

        // Configure trail system
        if (trailMaterial != null)
            trailSystem.trailMaterial = trailMaterial;
        trailSystem.trailColor = trailColor;
        trailSystem.trailWidth = trailWidth;
        trailSystem.glowEffect = enableTrailGlow;

        // Assign waypoints to avatar
        foreach (GameObject waypoint in waypoints)
        {
            avatarController.waypoints.Add(waypoint.transform);
        }

        Debug.Log("Avatar created with trail system - existing fairy hidden");
    }
    private GameObject hiddenExistingFairy = null;
    void HideExistingFairy()
    {
        // Try to find existing fairy by name
        GameObject existingFairy = GameObject.Find("Fairy");

        if (existingFairy == null)
        {
            // Try to find by tag if it exists
            try
            {
                existingFairy = GameObject.FindWithTag("Fairy");
            }
            catch
            {
                // Tag doesn't exist, ignore
            }
        }

        if (existingFairy != null)
        {
            hiddenExistingFairy = existingFairy;
            existingFairy.SetActive(false);
            Debug.Log("Existing Fairy found and hidden");
        }
        else
        {
            Debug.Log("No existing Fairy found to hide");
        }
    }

    // ADD this method to show the fairy again when needed:
    void ShowExistingFairy()
    {
        if (hiddenExistingFairy != null)
        {
            hiddenExistingFairy.SetActive(true);
            Debug.Log("Existing Fairy restored to visible");
        }
    }

    // OPTIONALLY: Add this to your cleanup/exit methods if you want to restore the original fairy:
    void OnDestroy()
    {
        ShowExistingFairy();
    }

    void EnsureAvatarVisibility()
    {
        if (avatar == null) return;

        // Force enable all renderers on the avatar
        Renderer[] avatarRenderers = avatar.GetComponentsInChildren<Renderer>();
        foreach (Renderer renderer in avatarRenderers)
        {
            renderer.enabled = true;
            Debug.Log($"Avatar renderer '{renderer.name}' forced to visible");
        }

        // Force enable any text components on the avatar
        TMPro.TextMeshPro[] avatarTexts = avatar.GetComponentsInChildren<TMPro.TextMeshPro>();
        foreach (TMPro.TextMeshPro text in avatarTexts)
        {
            text.enabled = true;
        }

        // Ensure the avatar GameObject itself is active
        avatar.SetActive(true);

        // Set avatar to a specific layer that won't be affected by hiding systems (optional)
        SetAvatarLayer(avatar);

        Debug.Log("Avatar visibility enforced - all renderers enabled and GameObject active");
    }
    void MaintainAvatarVisibility()
    {
        if (avatar != null && avatar.activeInHierarchy)
        {
            // Check if avatar renderers are still enabled
            Renderer[] renderers = avatar.GetComponentsInChildren<Renderer>();
            bool allVisible = true;

            foreach (Renderer renderer in renderers)
            {
                if (!renderer.enabled)
                {
                    allVisible = false;
                    renderer.enabled = true;
                    Debug.LogWarning($"Avatar renderer '{renderer.name}' was disabled - re-enabling it");
                }
            }

            if (!avatar.activeInHierarchy)
            {
                avatar.SetActive(true);
                Debug.LogWarning("Avatar GameObject was deactivated - re-activating it");
            }
        }
    }
    void SetAvatarLayer(GameObject avatarObj)
    {
        // Set to layer 0 (Default) or create a custom "Avatar" layer
        int avatarLayer = 0; // Change this to a custom layer if needed

        avatarObj.layer = avatarLayer;

        // Also set all child objects to the same layer
        Transform[] children = avatarObj.GetComponentsInChildren<Transform>();
        foreach (Transform child in children)
        {
            child.gameObject.layer = avatarLayer;
        }
    }
    void SetupControllerRay()
    {
        if (controllerRay == null && rightControllerTransform != null)
        {
            GameObject rayObject = new GameObject("ControllerRay");
            rayObject.transform.SetParent(rightControllerTransform);
            controllerRay = rayObject.AddComponent<LineRenderer>();

            controllerRay.material = new Material(Shader.Find("Sprites/Default"));
            controllerRay.startWidth = 0.01f;
            controllerRay.endWidth = 0.01f;
            controllerRay.positionCount = 2;
        }
    }


    // Also add this public method for manual avatar visibility restoration
    public void ForceAvatarVisible()
    {
        Debug.Log("Manually forcing avatar visibility");
        EnsureAvatarVisibility();
    }
    void CheckTrackingDistance()
    {
        Vector3 headPosition = Camera.main.transform.position;
        float distanceFromOrigin = Vector3.Distance(headPosition, Vector3.zero);

        if (distanceFromOrigin > maxTrackingDistance)
        {
            Debug.Log($"Far from origin ({distanceFromOrigin:F1}m) - recentering available with R key");
        }
    }

    void HandleParameterAdjustments()
    {
        // Speed adjustments
        if (Input.GetKeyDown(increaseSpeedKey))
        {
            avatarMoveSpeed = Mathf.Min(avatarMoveSpeed + speedAdjustmentStep, 10f);
            Debug.Log($"Avatar speed increased to: {avatarMoveSpeed:F1} units/sec");
        }

        if (Input.GetKeyDown(decreaseSpeedKey))
        {
            avatarMoveSpeed = Mathf.Max(avatarMoveSpeed - speedAdjustmentStep, 0.5f);
            Debug.Log($"Avatar speed decreased to: {avatarMoveSpeed:F1} units/sec");
        }

        // Audio wait time adjustments
        if (Input.GetKeyDown(increaseWaitKey))
        {
            preAudioWaitTime = Mathf.Min(preAudioWaitTime + waitAdjustmentStep, 10f);
            Debug.Log($"Pre-audio wait time increased to: {preAudioWaitTime:F1} seconds");
        }

        if (Input.GetKeyDown(decreaseWaitKey))
        {
            preAudioWaitTime = Mathf.Max(preAudioWaitTime - waitAdjustmentStep, 0f);
            Debug.Log($"Pre-audio wait time decreased to: {preAudioWaitTime:F1} seconds");
        }

        // Follow-me distance adjustments  
        if (Input.GetKeyDown(increaseDistanceKey))
        {
            maxUserDistance = Mathf.Min(maxUserDistance + 0.5f, 10f);
            resumeDistance = Mathf.Min(resumeDistance, maxUserDistance - 0.5f);
            Debug.Log($"Max user distance increased to: {maxUserDistance:F1}m");
            UpdateAvatarFollowMeParameters();
        }

        if (Input.GetKeyDown(decreaseDistanceKey))
        {
            maxUserDistance = Mathf.Max(maxUserDistance - 0.5f, 0.5f);
            resumeDistance = Mathf.Min(resumeDistance, maxUserDistance - 0.2f);
            Debug.Log($"Max user distance decreased to: {maxUserDistance:F1}m");
            UpdateAvatarFollowMeParameters();
        }

        // WARNING SOUND CONTROLS (keep only these ones)
        if (Input.GetKeyDown(increaseWarningCooldownKey) || Input.GetKeyDown(KeyCode.Equals))
        {
            if (avatarController != null)
            {
                float newCooldown = avatarController.warningCooldown + cooldownAdjustmentStep;
                avatarController.SetWarningCooldown(newCooldown);
            }
        }

        if (Input.GetKeyDown(decreaseWarningCooldownKey))
        {
            if (avatarController != null)
            {
                float newCooldown = avatarController.warningCooldown - cooldownAdjustmentStep;
                avatarController.SetWarningCooldown(newCooldown);
            }
        }

        HandleControllerParameterAdjustments();
    }

    void UpdateAvatarFollowMeParameters()
    {
        if (avatarController != null)
        {
            avatarController.SetFollowMeParameters(maxUserDistance, resumeDistance, userTooFarSound);
        }
    }

    // Update your UpdateAvatarParameters method:
    void UpdateAvatarParameters()
    {
        if (avatarController != null)
        {
            avatarController.SetMovementParameters(avatarMoveSpeed, preAudioWaitTime, postAudioWaitTime);
            avatarController.SetFollowMeParameters(maxUserDistance, resumeDistance, userTooFarSound);
        }
    }

    void HandleControllerParameterAdjustments()
    {
        // Controller thumbstick adjustments
        Vector2 thumbstick = Vector2.zero;

        try
        {
            thumbstick = OVRInput.Get(OVRInput.Axis2D.PrimaryThumbstick, OVRInput.Controller.RTouch);
        }
        catch
        {
            // Fallback for non-VR testing
            thumbstick = new Vector2(Input.GetAxis("Horizontal"), Input.GetAxis("Vertical"));
        }

        if (Mathf.Abs(thumbstick.y) > 0.8f)
        {
            if (Time.time % 0.5f < Time.deltaTime)
            {
                if (thumbstick.y > 0)
                {
                    avatarMoveSpeed = Mathf.Min(avatarMoveSpeed + speedAdjustmentStep * 0.5f, 10f);
                    Debug.Log($"Avatar speed: {avatarMoveSpeed:F1} units/sec");
                }
                else
                {
                    avatarMoveSpeed = Mathf.Max(avatarMoveSpeed - speedAdjustmentStep * 0.5f, 0.5f);
                    Debug.Log($"Avatar speed: {avatarMoveSpeed:F1} units/sec");
                }
            }
        }

        if (Mathf.Abs(thumbstick.x) > 0.8f)
        {
            if (Time.time % 0.5f < Time.deltaTime)
            {
                if (thumbstick.x > 0)
                {
                    preAudioWaitTime = Mathf.Min(preAudioWaitTime + waitAdjustmentStep * 0.5f, 10f);
                    Debug.Log($"Pre-audio wait: {preAudioWaitTime:F1} seconds");
                }
                else
                {
                    preAudioWaitTime = Mathf.Max(preAudioWaitTime - waitAdjustmentStep * 0.5f, 0f);
                    Debug.Log($"Pre-audio wait: {preAudioWaitTime:F1} seconds");
                }
            }
        }
    }


    void HandleControllerInput()
    {
        if (rightControllerTransform == null) return;

        bool triggerPressed = Input.GetButton("Submit");
        bool triggerDown = Input.GetButtonDown("Submit");
        bool triggerUp = Input.GetButtonUp("Submit");

        try
        {
            triggerPressed = OVRInput.Get(OVRInput.Button.PrimaryIndexTrigger, OVRInput.Controller.RTouch);
            triggerDown = OVRInput.GetDown(OVRInput.Button.PrimaryIndexTrigger, OVRInput.Controller.RTouch);
            triggerUp = OVRInput.GetUp(OVRInput.Button.PrimaryIndexTrigger, OVRInput.Controller.RTouch);
        }
        catch
        {
            // Fallback to keyboard for editor testing
        }

        // Handle grabbing state first
        if (isGrabbing)
        {
            if (triggerPressed && selectedWaypoint != null)
            {
                Vector3 newPosition = rightControllerTransform.position +
                                    rightControllerTransform.forward * 0.3f;
                selectedWaypoint.transform.position = newPosition;
            }
            else
            {
                Debug.Log("Released waypoint!");
                isGrabbing = false;
                if (selectedWaypoint != null)
                {
                    selectedWaypoint.OnReleased();
                    selectedWaypoint = null;
                }
            }
            return;
        }

        // Look for new waypoints to select
        RaycastHit hit;
        Vector3 rayOrigin = rightControllerTransform.position;
        Vector3 rayDirection = rightControllerTransform.forward;

        if (Physics.Raycast(rayOrigin, rayDirection, out hit, rayDistance))
        {
            WaypointController waypoint = hit.collider.GetComponent<WaypointController>();

            if (waypoint != null)
            {
                if (selectedWaypoint != waypoint)
                {
                    if (selectedWaypoint != null)
                        selectedWaypoint.SetHighlighted(false);

                    selectedWaypoint = waypoint;
                    selectedWaypoint.SetHighlighted(true);
                }

                if (triggerDown)
                {
                    Debug.Log($"Started grabbing waypoint: {waypoint.name}");
                    isGrabbing = true;
                    selectedWaypoint.OnGrabbed();
                }
            }
            else
            {
                ClearWaypointSelection();
            }
        }
        else
        {
            ClearWaypointSelection();
        }
    }

    void ClearWaypointSelection()
    {
        if (selectedWaypoint != null && !isGrabbing)
        {
            selectedWaypoint.SetHighlighted(false);
            selectedWaypoint = null;
        }
    }

    void UpdateControllerRay()
    {
        if (controllerRay == null || rightControllerTransform == null) return;

        Vector3 rayStart = rightControllerTransform.position;
        Vector3 rayEnd = rayStart + rightControllerTransform.forward * rayDistance;

        controllerRay.SetPosition(0, rayStart);
        controllerRay.SetPosition(1, rayEnd);

        if (selectedWaypoint != null)
        {
            //
        }
        else
        {
            //
        }
    }

    void HandleKeyboardInput()
    {
        // Path system controls
        if (Input.GetKeyDown(KeyCode.C))
        {
            if (pathSystem != null)
            {
                pathSystem.TogglePathCreationMode();
            }
        }

        // Show path info
        if (Input.GetKeyDown(KeyCode.I))
        {
            if (pathSystem != null)
            {
                pathSystem.ShowPathInfo();
            }
        }
        // === VR CONTROLLER CONTROLS (PRIMARY) ===
        HandleVRControllerInput();

        // === KEYBOARD CONTROLS (TESTING ONLY) ===
        HandleKeyboardTestingInput();

        // === DEBUG AND UTILITY ===
        HandleDebugInput();
    }

    void HandleVRControllerInput()
    {
        try
        {
            // B Button (Button Two) = START navigation
            if (OVRInput.GetDown(OVRInput.Button.Two, OVRInput.Controller.RTouch))
            {
                StartAvatarNavigation();
            }

            // A Button (Button One) = STOP navigation  
            if (OVRInput.GetDown(OVRInput.Button.One, OVRInput.Controller.RTouch))
            {
                StopAvatarNavigation();
            }

            // Optional: Y Button = Reset waypoints to default positions
            if (OVRInput.GetDown(OVRInput.Button.Four, OVRInput.Controller.RTouch))
            {
                ResetWaypointsToDefault();
            }

            // Optional: X Button = Show current parameters
            if (OVRInput.GetDown(OVRInput.Button.Three, OVRInput.Controller.RTouch))
            {
                ShowCurrentParameters();
            }
        }
        catch (System.Exception)
        {
            // VR controller not available - silent fallback
        }
    }

    void HandleKeyboardTestingInput()
    {
        if (Input.GetKeyDown(KeyCode.S))
        {
            StartAvatarNavigation();
        }

        if (Input.GetKeyDown(KeyCode.X))
        {
            StopAvatarNavigation();
        }
    }

    // Add to your HandleDebugInput method:
    // UPDATE your debug input method to reflect new controls:
    void HandleDebugInput()
    {
        if (Input.GetKeyDown(KeyCode.P))
        {
            ShowCurrentParameters();
        }

        if (Input.GetKeyDown(KeyCode.R))
        {
            GetComponent<BoundaryManager>()?.RecenterTracking();
        }

        if (Input.GetKeyDown(KeyCode.V))
        {
            WaypointVisibilityController visController = FindObjectOfType<WaypointVisibilityController>();
            if (visController != null)
            {
                //visController.ForceToggleVisibility();
                Debug.Log("Manually toggled waypoint visibility");
            }
        }

        // NEW PAUSE SYSTEM DEBUG CONTROLS - match the VR buttons
        if (Input.GetKeyDown(KeyCode.Y))
        {
            if (!isGamePaused)
            {
                PauseGame();
                Debug.Log("Manual pause with Y key (simulates Left Y button)");
            }
        }

        if (Input.GetKeyDown(KeyCode.X))
        {
            if (isGamePaused)
            {
                ContinueGame();
                Debug.Log("Manual continue with X key (simulates Left X button)");
            }
        }

        // Keep space for quick toggle during testing
        if (Input.GetKeyDown(KeyCode.Space))
        {
            TogglePause();
            Debug.Log("Manual pause toggle with SPACE key");
        }

        // EMERGENCY: Force release any stuck waypoints
        if (Input.GetKeyDown(forceReleaseKey))
        {
            ForceReleaseAllWaypoints();
        }
    }
    void StartAvatarNavigation()
    {
        if (avatarController != null)
        {
            avatarController.StartNavigation();
            Debug.Log("🎮 Navigation STARTED with controller B button!");
        }
    }

    void StopAvatarNavigation()
    {
        if (avatarController != null)
        {
            avatarController.StopNavigation();
            Debug.Log("🎮 Navigation STOPPED with controller A button!");
        }
    }
    void ShowCurrentParameters()
    {
        Debug.Log($"📊 Movement Parameters - Speed: {avatarMoveSpeed:F1} units/sec");
        Debug.Log($"⏱️ Audio Timing - Pre-wait: {preAudioWaitTime:F1}s, Post-wait: {postAudioWaitTime:F1}s");
        Debug.Log($"📍 Avatar Status: {(avatarController?.IsMoving == true ? "Moving" : "Stopped")}");
        Debug.Log($"🔊 Warning Cooldown: {avatarController?.warningCooldown:F1} seconds");
    }



    public void ForceReleaseAllWaypoints()
    {
        Debug.Log("🚨 EMERGENCY RELEASE: Freeing all waypoints!");

        isGrabbing = false;

        if (selectedWaypoint != null)
        {
            selectedWaypoint.OnReleased();
            selectedWaypoint.SetHighlighted(false);
            selectedWaypoint = null;
        }

        foreach (GameObject waypoint in waypoints)
        {
            WaypointController controller = waypoint.GetComponent<WaypointController>();
            if (controller != null)
            {
                controller.SetHighlighted(false);
                controller.OnReleased();
            }
        }

        Debug.Log("✅ All waypoints released!");
    }

    public void SetAvatarSpeed(float speed)
    {
        avatarMoveSpeed = Mathf.Clamp(speed, 0.5f, 10f);
        Debug.Log($"Avatar speed set to: {avatarMoveSpeed:F1} units/sec");
    }

    public void SetPreAudioWait(float waitTime)
    {
        preAudioWaitTime = Mathf.Clamp(waitTime, 0f, 10f);
        Debug.Log($"Pre-audio wait time set to: {preAudioWaitTime:F1} seconds");
    }

    public void SetPostAudioWait(float waitTime)
    {
        postAudioWaitTime = Mathf.Clamp(waitTime, 0f, 5f);
        Debug.Log($"Post-audio wait time set to: {postAudioWaitTime:F1} seconds");
    }
}