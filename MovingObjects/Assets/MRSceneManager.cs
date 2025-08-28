using UnityEngine;
using Meta.XR.BuildingBlocks;
using Meta.XR.MRUtilityKit;

public class MRSceneManager : MonoBehaviour
{
    [Header("Scene Setup")]
    public GameObject waypointPrefab;
    public GameObject avatarPrefab;

    void Start()
    {
        // Building Blocks will handle passthrough automatically
        Debug.Log("MR Scene Manager with Building Blocks initialized");

        // Wait for scene model if using spatial anchors
        if (MRUK.Instance != null)
        {
            MRUK.Instance.RegisterSceneLoadedCallback(OnSceneLoaded);
        }
    }

    void OnSceneLoaded()
    {
        Debug.Log("Spatial scene data loaded!");
    }
}