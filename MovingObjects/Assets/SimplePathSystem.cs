using UnityEngine;
using System.Collections.Generic;

public class SimplePathSystem : MonoBehaviour
{
    [Header("Path Waypoint Settings")]
    public GameObject pathWaypointPrefab;
    public float pathWaypointSize = 0.3f;
    public Color pathWaypointColor = Color.yellow;

    [Header("Path Creation")]
    public bool isCreatingPath = false;

    [Header("Current Path Segment")]
    public int currentSegment = 0; // 0=1→2, 1=2→3, ... 17=18→1
    public int totalWaypoints = 20;

    // Storage for all path waypoints by segment
    private List<List<Transform>> pathSegments = new List<List<Transform>>();
    private Transform rightControllerTransform;
    private List<Transform> mainWaypoints;

    void Start()
    {
        InitializePathSystem();
    }

    void InitializePathSystem()
    {
        // Initialize path segments for 18 waypoints (17 segments + 1 back to start)
        int totalSegments = totalWaypoints;
        for (int i = 0; i < totalSegments; i++)
        {
            pathSegments.Add(new List<Transform>());
        }

        rightControllerTransform = GameObject.Find("RightControllerAnchor")?.transform;

        Debug.Log($"Simple path system initialized with {totalSegments} segments for {totalWaypoints} waypoints");
    }

    public void SetMainWaypoints(List<Transform> waypoints)
    {
        mainWaypoints = waypoints;
        totalWaypoints = waypoints.Count;
    }

    void Update()
    {
        HandlePathControls();

        if (isCreatingPath)
        {
            HandlePathCreation();
        }
    }

    void HandlePathControls()
    {
        // Toggle path creation mode
        if (Input.GetKeyDown(KeyCode.C))
        {
            TogglePathCreationMode();
        }

        // Switch to next segment
        if (Input.GetKeyDown(KeyCode.N) && isCreatingPath)
        {
            SwitchToNextSegment();
        }

        // Switch to previous segment
        if (Input.GetKeyDown(KeyCode.M) && isCreatingPath)
        {
            SwitchToPreviousSegment();
        }

        // Clear current segment
        if (Input.GetKeyDown(KeyCode.Delete) && isCreatingPath)
        {
            ClearCurrentSegment();
        }
    }

    void HandlePathCreation()
    {
        if (rightControllerTransform == null) return;

        // Use left trigger to place path waypoints
        bool triggerPressed = Input.GetButtonDown("Submit");

        try
        {
            triggerPressed = OVRInput.GetDown(OVRInput.Button.SecondaryIndexTrigger, OVRInput.Controller.RTouch);
        }
        catch
        {
            // Fallback
        }

        if (triggerPressed)
        {
            CreatePathWaypoint();
        }
    }

    public void TogglePathCreationMode()
    {
        isCreatingPath = !isCreatingPath;

        if (isCreatingPath)
        {
            string segmentName = GetSegmentName(currentSegment);
            Debug.Log($"Path creation mode ON - Creating path for segment: {segmentName}");
            Debug.Log("Controls: Left Trigger = Place waypoint, N = Next segment, M = Previous segment, Delete = Clear segment, C = Exit");
        }
        else
        {
            Debug.Log("Path creation mode OFF");
        }
    }

    void SwitchToNextSegment()
    {
        currentSegment = (currentSegment + 1) % totalWaypoints;
        string segmentName = GetSegmentName(currentSegment);
        Debug.Log($"Switched to path segment: {segmentName}");
    }

    void SwitchToPreviousSegment()
    {
        currentSegment = (currentSegment - 1 + totalWaypoints) % totalWaypoints;
        string segmentName = GetSegmentName(currentSegment);
        Debug.Log($"Switched to path segment: {segmentName}");
    }

    string GetSegmentName(int segment)
    {
        int from = segment + 1;
        int to = (segment + 1) % totalWaypoints + 1;
        return $"{from}→{to}";
    }

    void CreatePathWaypoint()
    {
        Vector3 position = rightControllerTransform.position + rightControllerTransform.forward * 0.5f;

        // Snap to ground level
        RaycastHit hit;
        if (Physics.Raycast(position + Vector3.up * 2f, Vector3.down, out hit, 5f))
        {
            position = hit.point + Vector3.up * 0.1f;
        }

        GameObject pathWaypoint = CreateSimplePathWaypoint(position);

        // Add to current segment
        pathSegments[currentSegment].Add(pathWaypoint.transform);

        int waypointCount = pathSegments[currentSegment].Count;
        string segmentName = GetSegmentName(currentSegment);
        Debug.Log($"Added path waypoint to {segmentName} (total: {waypointCount})");
    }

    GameObject CreateSimplePathWaypoint(Vector3 position)
    {
        GameObject pathWaypoint;

        if (pathWaypointPrefab != null)
        {
            pathWaypoint = Instantiate(pathWaypointPrefab, position, Quaternion.identity);
        }
        else
        {
            pathWaypoint = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pathWaypoint.transform.localScale = Vector3.one * pathWaypointSize;

            if (pathWaypoint.GetComponent<Collider>())
            {
                DestroyImmediate(pathWaypoint.GetComponent<Collider>());
            }
        }

        pathWaypoint.name = $"PathPoint_{GetSegmentName(currentSegment)}_{pathSegments[currentSegment].Count + 1}";

        Renderer renderer = pathWaypoint.GetComponent<Renderer>();
        if (renderer != null)
        {
            renderer.material.color = pathWaypointColor;
        }

        return pathWaypoint;
    }

    void ClearCurrentSegment()
    {
        if (currentSegment >= pathSegments.Count) return;

        List<Transform> segment = pathSegments[currentSegment];

        foreach (Transform waypoint in segment)
        {
            if (waypoint != null)
            {
                Destroy(waypoint.gameObject);
            }
        }

        segment.Clear();

        string segmentName = GetSegmentName(currentSegment);
        Debug.Log($"Cleared path segment {segmentName}");
    }

    public List<Transform> GetPathToWaypoint(int targetWaypointIndex)
    {
        List<Transform> completePath = new List<Transform>();

        if (targetWaypointIndex >= 0 && targetWaypointIndex < pathSegments.Count)
        {
            completePath.AddRange(pathSegments[targetWaypointIndex]);
        }

        if (mainWaypoints != null && targetWaypointIndex < mainWaypoints.Count)
        {
            completePath.Add(mainWaypoints[targetWaypointIndex]);
        }

        return completePath;
    }

    public void ClearAllPaths()
    {
        for (int i = 0; i < pathSegments.Count; i++)
        {
            foreach (Transform waypoint in pathSegments[i])
            {
                if (waypoint != null)
                {
                    Destroy(waypoint.gameObject);
                }
            }
            pathSegments[i].Clear();
        }

        Debug.Log("All path segments cleared");
    }

    public void ShowPathInfo()
    {
        for (int i = 0; i < pathSegments.Count; i++)
        {
            string segmentName = GetSegmentName(i);
            int count = pathSegments[i].Count;
            Debug.Log($"Segment {segmentName}: {count} waypoints");
        }
    }

    // Jump to specific segment
    public void SetCurrentSegment(int segmentIndex)
    {
        if (segmentIndex >= 0 && segmentIndex < totalWaypoints)
        {
            currentSegment = segmentIndex;
            string segmentName = GetSegmentName(currentSegment);
            Debug.Log($"Current segment set to: {segmentName}");
        }
    }
}