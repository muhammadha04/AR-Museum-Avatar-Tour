using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class WaypointVisibilityController : MonoBehaviour
{
    [Header("Controller Settings")]
    public float holdDuration = 5f;
    public bool debugMode = false;

    private bool waypointsVisible = true;
    private bool isHolding = false;
    private float holdStartTime = 0f;
    private Coroutine holdCoroutine = null;

    private List<WaypointController> allWaypointControllers = new List<WaypointController>();
    private List<WaypointVisibilityData> waypointVisibilityData = new List<WaypointVisibilityData>();

    [System.Serializable]
    private class WaypointVisibilityData
    {
        public GameObject waypoint;
        public Renderer[] renderers;
        public TextMeshPro[] textLabels;
        public bool[] originalRendererStates;
        public bool[] originalTextStates;

        public WaypointVisibilityData(GameObject wp)
        {
            waypoint = wp;
            renderers = wp.GetComponentsInChildren<Renderer>();
            textLabels = wp.GetComponentsInChildren<TextMeshPro>();

            originalRendererStates = new bool[renderers.Length];
            for (int i = 0; i < renderers.Length; i++)
            {
                originalRendererStates[i] = renderers[i].enabled;
            }

            originalTextStates = new bool[textLabels.Length];
            for (int i = 0; i < textLabels.Length; i++)
            {
                originalTextStates[i] = textLabels[i].enabled;
            }
        }

        public void SetVisible(bool visible)
        {
            for (int i = 0; i < renderers.Length; i++)
            {
                renderers[i].enabled = visible ? originalRendererStates[i] : false;
            }

            for (int i = 0; i < textLabels.Length; i++)
            {
                textLabels[i].enabled = visible ? originalTextStates[i] : false;
            }
        }
    }

    void Start()
    {
        StartCoroutine(InitializeAfterWaypoints());
    }

    IEnumerator InitializeAfterWaypoints()
    {
        yield return new WaitForEndOfFrame();

        allWaypointControllers.Clear();
        allWaypointControllers.AddRange(FindObjectsOfType<WaypointController>());

        waypointVisibilityData.Clear();
        foreach (WaypointController controller in allWaypointControllers)
        {
            waypointVisibilityData.Add(new WaypointVisibilityData(controller.gameObject));
        }

        if (debugMode)
        {
            Debug.Log($"WaypointVisibilityController initialized with {allWaypointControllers.Count} waypoints");
        }
    }

    void Update()
    {
        HandleControllerInput();
    }

    void HandleControllerInput()
    {
        bool aButtonHeld = Input.GetKey(KeyCode.A);
        bool bButtonHeld = Input.GetKey(KeyCode.B);

        try
        {
            aButtonHeld = OVRInput.Get(OVRInput.Button.One, OVRInput.Controller.RTouch);
            bButtonHeld = OVRInput.Get(OVRInput.Button.Two, OVRInput.Controller.RTouch);
        }
        catch { }

        bool bothButtonsHeld = aButtonHeld && bButtonHeld;

        if (bothButtonsHeld && !isHolding)
        {
            StartHolding();
        }
        else if (!bothButtonsHeld && isHolding)
        {
            StopHolding();
        }
    }

    void StartHolding()
    {
        isHolding = true;
        holdStartTime = Time.time;

        if (holdCoroutine != null)
        {
            StopCoroutine(holdCoroutine);
        }

        holdCoroutine = StartCoroutine(HoldCountdown());

        if (debugMode)
        {
            Debug.Log("Started holding A+B buttons");
        }
    }

    void StopHolding()
    {
        isHolding = false;

        if (holdCoroutine != null)
        {
            StopCoroutine(holdCoroutine);
            holdCoroutine = null;
        }

        if (debugMode)
        {
            Debug.Log("Released A+B buttons");
        }
    }

    IEnumerator HoldCountdown()
    {
        yield return new WaitForSeconds(holdDuration);

        ToggleWaypointVisibility();
        isHolding = false;
    }

    void ToggleWaypointVisibility()
    {
        waypointsVisible = !waypointsVisible;

        foreach (WaypointVisibilityData data in waypointVisibilityData)
        {
            if (data.waypoint != null)
            {
                data.SetVisible(waypointsVisible);
            }
        }

        string state = waypointsVisible ? "VISIBLE" : "HIDDEN";
        Debug.Log($"Waypoints are now {state}");
    }
}