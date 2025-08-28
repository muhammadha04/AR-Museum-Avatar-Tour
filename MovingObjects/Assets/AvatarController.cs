using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class AvatarController : MonoBehaviour
{
    [Header("Look Controller")]
    private FairyLookController lookController;
    [Header("Waypoints")]
    public List<Transform> waypoints = new List<Transform>();
    [Header("Start Waypoint System")]
    public bool useStartWaypoint = true;
    public Vector3 startWaypointOffset = Vector3.forward * 2f; // Offset from user for start position
    private Transform startWaypoint;
    private AvatarTrailSystem trailSystem;
    [Header("Movement Parameters")]
    [SerializeField] private float currentMoveSpeed = 2f;
    [SerializeField] private float currentPreAudioWait = 2f;
    [SerializeField] private float currentPostAudioWait = 1f;
    private WaypointVisibilityController visibilityController;

    [Header("Follow-Me System")]
    [Range(0.1f, 5f)]
    public float maxDistanceFromUser = 3f;
    [Range(0.1f, 2f)]
    public float resumeDistance = 2f;
    public AudioClip waitForUserSound;


    [Header("Simple Alert System")]
    [Range(2f, 30f)]
    public float warningCooldown = 5f; // Seconds between warnings
    public bool debugWarnings = true; // Show warning timing in console


    [Header("Path Following")]
    public bool usePathWaypoints = true;
    private SimplePathSystem pathSystem;
    [Header("Alert Sound Settings")]
    [Range(1f, 10f)]
    public float soundCooldownTime = 3f; // Minimum time between alert sounds
    [Range(1, 5)]
    public int maxConsecutiveSounds = 3; // Maximum sounds before longer pause
    [Range(5f, 30f)]
    public float longPauseDuration = 10f; // Long pause after max sounds
    public bool debugSoundTiming = true; // Show sound timing in console

    [Header("Visual Feedback")]
    public bool showMovementInfo = true;
    public bool showDistanceInfo = false;
    // Simple sound management variables
    private float lastWarningTime = 0f;
    private bool canPlayWarning = true;
    private int currentWaypointIndex = 0;
    private bool isMoving = false;
    private bool isWaitingForUser = false;
    private Coroutine navigationCoroutine;
    private Coroutine soundAlertCoroutine;

    // Follow-me system components
    private AudioSource alertAudioSource;
    private Renderer avatarRenderer;
    private Color originalAvatarColor;
    private Transform userTransform; // Camera/headset position

    // Sound management
    private float lastSoundPlayTime = 0f;
    private int consecutiveSoundsPlayed = 0;
    private bool isInLongPause = false;
    private bool canPlaySound = true;


    // Properties
    public float MoveSpeed => currentMoveSpeed;
    public float PreAudioWait => currentPreAudioWait;
    public float PostAudioWait => currentPostAudioWait;
    public bool IsMoving => isMoving;
    public bool IsWaitingForUser => isWaitingForUser;
    public float DistanceToUser => userTransform != null ? Vector3.Distance(transform.position, userTransform.position) : 0f;

    void Start()
    {
        SetupFollowMeSystem();
        SetupTrailSystem();
        SetupPathSystem();
        SetupLookController();

    }
    void SetupLookController()
    {
        lookController = GetComponent<FairyLookController>();
        if (lookController == null)
        {
            lookController = gameObject.AddComponent<FairyLookController>();
        }

        // Configure the look controller
        lookController.SetUserCamera(userTransform);
        lookController.LookAtUser(); // Start by looking at user

        Debug.Log("Look controller connected to avatar");
    }
    void SetupPathSystem()
    {
        pathSystem = FindObjectOfType<SimplePathSystem>();
        if (pathSystem != null)
        {
            pathSystem.SetMainWaypoints(waypoints);
            Debug.Log("Simple path system connected to avatar");
        }
    }
    void SetupTrailSystem()
    {
        trailSystem = GetComponent<AvatarTrailSystem>();
        if (trailSystem == null)
        {
            trailSystem = gameObject.AddComponent<AvatarTrailSystem>();
        }

        // Subscribe to trail events
        trailSystem.OnTrailCompleted += OnUserCompletedTrail;
        trailSystem.OnUserWalkedOnPath += OnUserWalkedOnPath;

        Debug.Log("Trail system connected to avatar");
    }

    void OnUserCompletedTrail()
    {
        Debug.Log("🎉 User successfully followed the complete trail!");
    }

    void OnUserWalkedOnPath(Vector3 position)
    {
        Debug.Log($"👟 User stepped on trail at position: {position}");
    }

    // Update the StartNavigation method:
    public void StartNavigation()
    {
        if (waypoints.Count < 1)
        {
            Debug.LogWarning("Need waypoints to start navigation!");
            return;
        }

        if (isMoving)
        {
            Debug.Log("Navigation already in progress!");
            return;
        }

        // HIDE ALL WAYPOINTS WHEN GAME STARTS
        HideAllWaypoints();

        if (useStartWaypoint)
        {
            CreateStartWaypoint();
            navigationCoroutine = StartCoroutine(NavigateFromStartWithTrail());
        }
        else
        {
            navigationCoroutine = StartCoroutine(NavigateWaypointsWithFollowMe());
        }

        if (showMovementInfo)
        {
            Debug.Log($"Guide navigation started - waypoints hidden!");
        }
    }
    void CreateStartWaypoint()
    {
        if (startWaypoint != null)
        {
            Destroy(startWaypoint.gameObject);
        }

        Vector3 userPosition = userTransform.position;
        Vector3 startPosition = userPosition + startWaypointOffset;

        GameObject startWaypointObj = new GameObject("StartWaypoint");
        startWaypointObj.transform.position = startPosition;
        startWaypoint = startWaypointObj.transform;

        // Move avatar to start waypoint
        transform.position = startPosition;

        Debug.Log("📍 Start waypoint created and avatar positioned");
    }

    // New navigation coroutine with trail system:
    IEnumerator NavigateFromStartWithTrail()
    {
        isMoving = true;
        currentWaypointIndex = 0;

        while (isMoving && currentWaypointIndex < waypoints.Count)
        {
            Transform targetWaypoint = waypoints[currentWaypointIndex];
            WaypointController controller = targetWaypoint.GetComponent<WaypointController>();

            // Highlight current target
            controller?.SetActive(true);

            if (showMovementInfo)
            {
                Debug.Log($"🎯 Moving to waypoint {currentWaypointIndex + 1} via custom path");
            }

            // Start trail for this segment
            trailSystem.StartTrail();

            // Get complete path (including intermediate path waypoints)
            List<Transform> completePath = GetPathToWaypoint(currentWaypointIndex);

            // Follow the complete path
            yield return StartCoroutine(FollowCompletePath(completePath));

            if (!isMoving) break;

            // Stop trail when reached main waypoint
            trailSystem.StopTrail();

            if (showMovementInfo)
            {
                Debug.Log($"📍 Arrived at waypoint {currentWaypointIndex + 1} - trail stopped");
            }

            // Execute the audio sequence
            yield return StartCoroutine(ExecuteAudioSequenceWithFollowMe(controller));

            if (!isMoving) break;

            // Deactivate current waypoint
            controller?.SetActive(false);

            // Move to next waypoint
            currentWaypointIndex++;
        }

        // Complete navigation
        if (isMoving && currentWaypointIndex >= waypoints.Count)
        {
            Debug.Log("🎊 Navigation tour completed!");
            currentWaypointIndex = 0; // Reset for potential loop
        }

        isMoving = false;
        isWaitingForUser = false;
        trailSystem.StopTrail();
    }

    List<Transform> GetPathToWaypoint(int targetIndex)
    {
        if (usePathWaypoints && pathSystem != null)
        {
            return pathSystem.GetPathToWaypoint(targetIndex);
        }
        else
        {
            // Fallback to direct path
            return new List<Transform> { waypoints[targetIndex] };
        }
    }

    IEnumerator FollowCompletePath(List<Transform> completePath)
    {
        foreach (Transform pathPoint in completePath)
        {
            if (!isMoving) break;

            if (showMovementInfo)
            {
                bool isMainWaypoint = waypoints.Contains(pathPoint);
                string pointType = isMainWaypoint ? "main waypoint" : "path point";
                Debug.Log($"🏃 Moving to {pointType}: {pathPoint.name}");
            }

            // Move to this path point
            yield return StartCoroutine(MoveToWaypointWithFollowMe(pathPoint));

            if (!isMoving) break;

            // Small pause at intermediate path points (not main waypoints)
            if (!waypoints.Contains(pathPoint))
            {
                yield return new WaitForSeconds(0.5f); // Brief pause at path waypoints
            }
        }
    }

    void SetupFollowMeSystem()
    {
        // Get user transform (camera/headset)
        userTransform = Camera.main.transform;

        // Setup alert audio source
        alertAudioSource = gameObject.AddComponent<AudioSource>();
        alertAudioSource.clip = waitForUserSound;
        alertAudioSource.playOnAwake = false;
        alertAudioSource.loop = false;
        alertAudioSource.volume = 1f;
        alertAudioSource.spatialBlend = 1f; // 3D audio
        alertAudioSource.rolloffMode = AudioRolloffMode.Linear;
        alertAudioSource.maxDistance = 10f;

        // Get avatar renderer for visual feedback
        avatarRenderer = GetComponent<Renderer>();
        if (avatarRenderer != null)
        {
            originalAvatarColor = avatarRenderer.material.color;
        }

        visibilityController = FindObjectOfType<WaypointVisibilityController>();

        Debug.Log("Follow-me system initialized");
    }

    void Update()
    {
        if (isMoving && userTransform != null)
        {
            CheckUserDistance();
        }
    }

    void CheckUserDistance()
    {
        float currentDistance = Vector3.Distance(transform.position, userTransform.position);

        // SIMPLE LOGIC: Are we currently waiting for user?
        if (isWaitingForUser)
        {
            // User is too far - check if they came back close enough
            if (currentDistance <= resumeDistance)
            {
                StopWaitingForUser();
            }
            else
            {
                // Still waiting - check if we should play another warning
                if (Time.time >= lastWarningTime + warningCooldown)
                {
                    PlayWarningNow();
                }
            }
        }
        else
        {
            // Not currently waiting - check if user went too far
            if (currentDistance > maxDistanceFromUser)
            {
                StartWaitingForUser();
            }
        }
    }
    void PlayWarningNow()
    {
        // Only play if we have the audio components
        if (alertAudioSource != null && waitForUserSound != null)
        {
            alertAudioSource.Play();
            lastWarningTime = Time.time;

            if (debugWarnings)
            {
                Debug.Log($"Warning played at time {Time.time:F1}");
            }
        }
    }
    void MonitorUserDistance()
    {
        if (userTransform == null) return;

        float distanceToUser = Vector3.Distance(transform.position, userTransform.position);

        // Check if user is too far
        if (!isWaitingForUser && distanceToUser > maxDistanceFromUser)
        {
            StartWaitingForUser();
        }
        // Check if user came back close enough
        else if (isWaitingForUser && distanceToUser <= resumeDistance)
        {
            StopWaitingForUser();
        }
    }

    void StartWaitingForUser()
    {
        isWaitingForUser = true;

        // Visual feedback
        if (avatarRenderer != null)
        {
            // Your existing visual feedback code
        }

        // FAIRY LOOKS AT USER WHEN WAITING
        if (lookController != null)
        {
            lookController.OnStartedWaitingForUser();
        }

        // Play first warning immediately
        PlayWarningNow();

        if (debugWarnings)
        {
            Debug.Log("Started waiting for user to catch up");
        }
    }
    void UpdateWarningCooldown()
    {
        // Update cooldown timer
        if (!canPlayWarning)
        {
            if (Time.time >= lastWarningTime + warningCooldown)
            {
                canPlayWarning = true;

                if (debugWarnings)
                {
                    Debug.Log($"🔓 Warning cooldown finished, can play warning again");
                }

                // If user is still too far, play another warning
                if (isWaitingForUser)
                {
                    PlayWarningSound();
                }
            }
        }
    }
    // Public method for testing
    public void TestWarningSound()
    {
        if (alertAudioSource != null && waitForUserSound != null)
        {
            alertAudioSource.Play();
            Debug.Log("🔔 Manual warning sound test (ignores cooldown)");
        }
        else
        {
            Debug.LogWarning("⚠️ No warning sound or audio source configured");
        }
    }

    // Method to adjust cooldown
    public void SetWarningCooldown(float cooldown)
    {
        warningCooldown = Mathf.Clamp(cooldown, 1f, 30f);
        if (debugWarnings)
        {
            Debug.Log($"Warning cooldown set to {warningCooldown:F1} seconds");
        }
    }
    void PlayWarningSound()
    {
        // Only play if cooldown allows it
        if (!canPlayWarning)
        {
            if (debugWarnings)
            {
                Debug.Log($"🔇 Warning blocked by cooldown (remaining: {(lastWarningTime + warningCooldown - Time.time):F1}s)");
            }
            return;
        }

        // Play the warning sound
        if (alertAudioSource != null && waitForUserSound != null)
        {
            alertAudioSource.Play();
            lastWarningTime = Time.time;
            canPlayWarning = false;

            if (debugWarnings)
            {
                Debug.Log($"🔔 Warning sound played! Next warning available in {warningCooldown}s");
            }
        }
        else if (debugWarnings)
        {
            Debug.LogWarning($"⚠️ Cannot play warning - missing audio source or sound clip");
        }
    }
    void StopWaitingForUser()
    {
        isWaitingForUser = false;

        // Restore visual
        if (avatarRenderer != null)
        {
            avatarRenderer.material.color = originalAvatarColor;
        }

        // FAIRY LOOKS AHEAD WHEN RESUMING MOVEMENT
        if (lookController != null)
        {
            lookController.LookAtMovementDirection();
        }

        if (debugWarnings)
        {
            Debug.Log("User caught up - resuming movement");
        }
    }

    IEnumerator PlayAlertSounds()
    {
        if (debugSoundTiming)
        {
            Debug.Log("🔊 Starting alert sound system");
        }

        while (isWaitingForUser)
        {
            // Check if we're in a long pause
            if (isInLongPause)
            {
                if (debugSoundTiming)
                {
                    Debug.Log($"😴 In long pause for {longPauseDuration}s after {maxConsecutiveSounds} sounds");
                }

                yield return new WaitForSeconds(longPauseDuration);
                ResetSoundSystem();
                continue;
            }

            // Check if we can play a sound
            if (canPlaySound && waitForUserSound != null)
            {
                PlayAlertSound();
                yield return new WaitForSeconds(soundCooldownTime);
            }
            else
            {
                // Wait a bit before checking again
                yield return new WaitForSeconds(0.5f);
            }
        }

        if (debugSoundTiming)
        {
            Debug.Log("🔇 Alert sound system stopped");
        }
    }

    void PlayAlertSound()
    {
        if (alertAudioSource == null || waitForUserSound == null) return;

        // Play the sound
        alertAudioSource.Play();
        lastSoundPlayTime = Time.time;
        consecutiveSoundsPlayed++;

        if (debugSoundTiming)
        {
            Debug.Log($"🔔 Alert sound played (#{consecutiveSoundsPlayed}/{maxConsecutiveSounds})");
        }

        // Check if we've reached the maximum consecutive sounds
        if (consecutiveSoundsPlayed >= maxConsecutiveSounds)
        {
            isInLongPause = true;
            canPlaySound = false;

            if (debugSoundTiming)
            {
                Debug.Log($"🔕 Maximum consecutive sounds reached, entering long pause");
            }
        }
    }

    void ResetSoundSystem()
    {
        consecutiveSoundsPlayed = 0;
        isInLongPause = false;
        canPlaySound = true;

        if (debugSoundTiming)
        {
            Debug.Log("🔄 Sound system reset");
        }
    }

    // Add this method for manual sound testing
    public void TestAlertSound()
    {
        if (alertAudioSource != null && waitForUserSound != null)
        {
            alertAudioSource.Play();
            Debug.Log("🔔 Manual alert sound test");
        }
        else
        {
            Debug.LogWarning("⚠️ No alert sound or audio source configured");
        }
    }

    // Update the StopNavigation method to clean up sound system:
    public void StopNavigation()
    {
        if (navigationCoroutine != null)
        {
            StopCoroutine(navigationCoroutine);
            isMoving = false;
            isWaitingForUser = false;

            // Stop sound alerts
            if (soundAlertCoroutine != null)
            {
                StopCoroutine(soundAlertCoroutine);
                soundAlertCoroutine = null;
            }
            ResetSoundSystem();

            // Stop trail system
            if (trailSystem != null)
            {
                trailSystem.StopTrail();
            }

            // Restore original color
            if (avatarRenderer != null)
            {
                avatarRenderer.material.color = originalAvatarColor;
            }

            // Stop any playing audio and reset all waypoint colors
            foreach (Transform waypoint in waypoints)
            {
                WaypointController controller = waypoint.GetComponent<WaypointController>();
                if (controller != null)
                {
                    controller.SetActive(false);
                    controller.StopAudio();
                }
            }

            // SHOW ALL WAYPOINTS WHEN GAME STOPS
            ShowAllWaypoints();

            if (showMovementInfo)
            {
                Debug.Log("Guide navigation stopped - waypoints shown!");
            }
        }
    }

    private void HideAllWaypoints()
    {
        foreach (Transform waypoint in waypoints)
        {
            if (waypoint != null)
            {
                // Hide renderers but keep functionality
                Renderer[] renderers = waypoint.GetComponentsInChildren<Renderer>();
                foreach (Renderer renderer in renderers)
                {
                    renderer.enabled = false;
                }

                // Hide text labels
                TMPro.TextMeshPro[] texts = waypoint.GetComponentsInChildren<TMPro.TextMeshPro>();
                foreach (TMPro.TextMeshPro text in texts)
                {
                    text.enabled = false;
                }
            }
        }
        Debug.Log("All waypoints hidden");
    }

    private void ShowAllWaypoints()
    {
        foreach (Transform waypoint in waypoints)
        {
            if (waypoint != null)
            {
                // Show renderers
                Renderer[] renderers = waypoint.GetComponentsInChildren<Renderer>();
                foreach (Renderer renderer in renderers)
                {
                    renderer.enabled = true;
                }

                // Show text labels  
                TMPro.TextMeshPro[] texts = waypoint.GetComponentsInChildren<TMPro.TextMeshPro>();
                foreach (TMPro.TextMeshPro text in texts)
                {
                    text.enabled = true;
                }
            }
        }
        Debug.Log("All waypoints shown");
    }
    // Public methods for runtime adjustment
    public void SetSoundCooldown(float cooldown)
    {
        soundCooldownTime = Mathf.Clamp(cooldown, 1f, 10f);
        Debug.Log($"Sound cooldown set to: {soundCooldownTime:F1} seconds");
    }

    public void SetMaxConsecutiveSounds(int maxSounds)
    {
        maxConsecutiveSounds = Mathf.Clamp(maxSounds, 1, 10);
        Debug.Log($"Max consecutive sounds set to: {maxConsecutiveSounds}");
    }

    public void SetLongPauseDuration(float pause)
    {
        longPauseDuration = Mathf.Clamp(pause, 5f, 60f);
        Debug.Log($"Long pause duration set to: {longPauseDuration:F1} seconds");
    }
    public void SetMovementParameters(float speed, float preAudioWait, float postAudioWait)
    {
        currentMoveSpeed = speed;
        currentPreAudioWait = preAudioWait;
        currentPostAudioWait = postAudioWait;
    }

    public void SetFollowMeParameters(float maxDistance, float resumeDistance, AudioClip alertSound)
    {
        maxDistanceFromUser = maxDistance;
        this.resumeDistance = resumeDistance;
        waitForUserSound = alertSound;

        if (alertAudioSource != null)
        {
            alertAudioSource.clip = alertSound;
        }
    }



    IEnumerator NavigateWaypointsWithFollowMe()
    {
        isMoving = true;
        currentWaypointIndex = 0;

        while (isMoving)
        {
            Transform targetWaypoint = waypoints[currentWaypointIndex];
            WaypointController controller = targetWaypoint.GetComponent<WaypointController>();

            // Highlight current target
            controller?.SetActive(true);

            if (showMovementInfo)
            {
                float distance = Vector3.Distance(transform.position, targetWaypoint.position);
                float estimatedTime = distance / currentMoveSpeed;
                Debug.Log($"🎯 Moving to waypoint {currentWaypointIndex + 1} (Distance: {distance:F1}m, ETA: {estimatedTime:F1}s)");
            }

            // Move to waypoint with follow-me monitoring
            yield return StartCoroutine(MoveToWaypointWithFollowMe(targetWaypoint));

            if (!isMoving) break;

            if (showMovementInfo)
            {
                Debug.Log($"📍 Arrived at waypoint {currentWaypointIndex + 1}!");
            }

            // Execute the audio sequence (also waits for user if they're far)
            yield return StartCoroutine(ExecuteAudioSequenceWithFollowMe(controller));

            if (!isMoving) break;

            // Deactivate current waypoint
            controller?.SetActive(false);

            // Move to next waypoint
            currentWaypointIndex = (currentWaypointIndex + 1) % waypoints.Count;
        }

        isMoving = false;
        isWaitingForUser = false;
    }

    IEnumerator MoveToWaypointWithFollowMe(Transform targetWaypoint)
    {
        // FAIRY LOOKS TOWARD TARGET WAYPOINT WHEN STARTING TO MOVE
        if (lookController != null)
        {
            lookController.OnStartedMovingToWaypoint(targetWaypoint);
        }

        while (Vector3.Distance(transform.position, targetWaypoint.position) > 0.2f && isMoving)
        {
            // Wait for user if they're too far
            while (isWaitingForUser && isMoving)
            {
                yield return null;
            }

            if (!isMoving) break;

            // Continue moving
            Vector3 direction = (targetWaypoint.position - transform.position).normalized;
            transform.position += direction * currentMoveSpeed * Time.deltaTime;

            // DON'T MANUALLY SET LOOKAT - let FairyLookController handle it
            // transform.LookAt(targetWaypoint); // REMOVE THIS LINE

            yield return null;
        }
    }
    IEnumerator ExecuteAudioSequenceWithFollowMe(WaypointController controller)
    {
        if (controller == null) yield break;

        // Phase 1: Wait before playing audio (also wait for user)
        if (currentPreAudioWait > 0)
        {
            if (showMovementInfo)
            {
                Debug.Log($"Waiting {currentPreAudioWait:F1}s before playing audio...");
            }

            float waitTimer = 0f;
            while (waitTimer < currentPreAudioWait && isMoving)
            {
                // Pause timer if waiting for user
                if (!isWaitingForUser)
                {
                    waitTimer += Time.deltaTime;
                }
                yield return null;
            }
        }

        if (!isMoving) yield break;

        // Phase 2: Play audio (wait for user to be close first)
        if (controller.AudioClip != null)
        {
            // Make sure user is close before playing audio
            while (isWaitingForUser && isMoving)
            {
                yield return null;
            }

            if (!isMoving) yield break;

            // FAIRY LOOKS AT USER WHEN TALKING
            if (lookController != null)
            {
                lookController.OnStartedPlayingAudio();
            }

            if (showMovementInfo)
            {
                Debug.Log($"Playing audio: '{controller.AudioClip.name}' ({controller.AudioLength:F1}s)");
            }

            controller.PlayAudio();

            // Wait for audio to finish (but also monitor user distance)
            while (controller.IsPlayingAudio && isMoving)
            {
                // If user goes too far during audio, pause and wait
                while (isWaitingForUser && isMoving && controller.IsPlayingAudio)
                {
                    // Audio continues but fairy keeps looking at user
                    yield return null;
                }

                yield return null;
            }

            // AUDIO FINISHED
            if (lookController != null)
            {
                lookController.OnFinishedPlayingAudio();
            }
        }
        else
        {
            if (showMovementInfo)
            {
                Debug.LogWarning($"No audio clip assigned to waypoint {currentWaypointIndex + 1}");
            }
        }

        if (!isMoving) yield break;

        // Phase 3: Wait after audio finishes (also wait for user)
        if (currentPostAudioWait > 0)
        {
            if (showMovementInfo)
            {
                Debug.Log($"Waiting {currentPostAudioWait:F1}s after audio finished...");
            }

            float waitTimer = 0f;
            while (waitTimer < currentPostAudioWait && isMoving)
            {
                // Pause timer if waiting for user
                if (!isWaitingForUser)
                {
                    waitTimer += Time.deltaTime;
                }
                yield return null;
            }
        }

        if (showMovementInfo)
        {
            Debug.Log($"Audio sequence completed at waypoint {currentWaypointIndex + 1}");
        }
    }
    // ADD THESE PUBLIC METHODS for external control:
    public void SetFairyLookAtUser()
    {
        if (lookController != null)
        {
            lookController.LookAtUser();
        }
    }

    public void SetFairyLookAtMovement()
    {
        if (lookController != null)
        {
            lookController.LookAtMovementDirection();
        }
    }

    public void SetFairyLookSpeed(float speed)
    {
        if (lookController != null)
        {
            lookController.LookSpeed = speed;
        }
    }

    public bool IsFairyFacingUser()
    {
        return lookController != null && lookController.IsFacingUser;
    }
    // Public methods for runtime adjustment
    public void SetMaxDistanceFromUser(float distance)
    {
        maxDistanceFromUser = Mathf.Clamp(distance, 0.1f, 10f);
        Debug.Log($"Max distance from user set to: {maxDistanceFromUser:F1}m");
    }

    public void SetResumeDistance(float distance)
    {
        resumeDistance = Mathf.Clamp(distance, 0.1f, maxDistanceFromUser);
        Debug.Log($"Resume distance set to: {resumeDistance:F1}m");
    }

    // Debug method to test waiting system
    public void TestWaitForUser()
    {
        if (!isWaitingForUser)
        {
            StartWaitingForUser();
        }
        else
        {
            StopWaitingForUser();
        }
    }
}