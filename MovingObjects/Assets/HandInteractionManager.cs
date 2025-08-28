using UnityEngine;
using System.Collections.Generic;

public class HandInteractionManager : MonoBehaviour
{
    [Header("Hand Tracking")]
    public Transform leftHandTransform;
    public Transform rightHandTransform;

    [Header("Interaction Settings")]
    public float grabDistance = 0.15f;
    public LayerMask waypointLayer = 1;

    private WaypointController currentGrabbedWaypoint;
    private Transform activeHand;

    void Update()
    {
        HandleHandInteractions();
    }

    void HandleHandInteractions()
    {
        // Check both hands for interactions
        CheckHandInteraction(leftHandTransform, "LeftHand");
        CheckHandInteraction(rightHandTransform, "RightHand");
    }

    void CheckHandInteraction(Transform handTransform, string handName)
    {
        if (handTransform == null) return;

        // Find nearby waypoints
        Collider[] nearbyWaypoints = Physics.OverlapSphere(
            handTransform.position,
            grabDistance,
            waypointLayer
        );

        foreach (Collider waypoint in nearbyWaypoints)
        {
            WaypointController waypointController = waypoint.GetComponent<WaypointController>();
            if (waypointController != null)
            {
                // Simulate pinch gesture (you can replace this with actual hand tracking data)
                bool isPinching = Input.GetKey(KeyCode.Space) || IsHandPinching(handName);

                if (isPinching && currentGrabbedWaypoint == null)
                {
                    // Start grabbing
                    currentGrabbedWaypoint = waypointController;
                    activeHand = handTransform;
                    waypointController.OnGrabbed();
                }
                else if (!isPinching && currentGrabbedWaypoint == waypointController)
                {
                    // Release
                    waypointController.OnReleased();
                    currentGrabbedWaypoint = null;
                    activeHand = null;
                }
            }
        }

        // Move grabbed waypoint
        if (currentGrabbedWaypoint != null && activeHand == handTransform)
        {
            currentGrabbedWaypoint.transform.position = handTransform.position;
        }
    }

    bool IsHandPinching(string handName)
    {
        // This would integrate with actual hand tracking from Building Blocks
        // For now, using keyboard simulation
        return Input.GetKey(KeyCode.LeftShift) && handName == "LeftHand" ||
               Input.GetKey(KeyCode.RightShift) && handName == "RightHand";
    }
}