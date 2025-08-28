using UnityEngine;
using TMPro;

public class WaypointController : MonoBehaviour
{
    [Header("Visual Feedback")]
    public Color defaultColor = Color.blue;
    public Color highlightedColor = Color.yellow;
    public Color grabbedColor = Color.red;
    public Color placedColor = Color.green;
    public Color activeColor = Color.magenta;
    public Color playingAudioColor = Color.cyan;

    [Header("Audio")]
    public AudioClip audioClip;
    private AudioSource audioSource;

    [Header("Text Label")]
    public int waypointNumber = 1;
    private TextMeshPro textLabel;
    private GameObject textObject;

    private Renderer waypointRenderer;
    private bool isPlaced = true;
    private bool isHighlighted = false;
    private bool isGrabbed = false;
    private bool isActive = false;
    private bool isPlayingAudio = false;

    // Add timeout to prevent permanent grab state
    private float grabTimeout = 5f;
    private float grabStartTime = 0f;

    public bool IsPlaced => isPlaced;
    public bool IsGrabbed => isGrabbed;
    public bool IsPlayingAudio => isPlayingAudio;
    public AudioClip AudioClip => audioClip;
    public float AudioLength => audioClip != null ? audioClip.length : 0f;

    void Start()
    {
        SetupRenderer();
        SetupAudioSource();
        SetupTextLabel();
        UpdateColor();
    }

    void SetupRenderer()
    {
        waypointRenderer = GetComponent<Renderer>();
        if (waypointRenderer == null)
        {
            waypointRenderer = GetComponentInChildren<Renderer>();
        }

        if (GetComponent<Collider>() == null)
        {
            gameObject.AddComponent<BoxCollider>();
        }
    }

    void SetupAudioSource()
    {
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }

        // Configure audio source
        audioSource.clip = audioClip;
        audioSource.playOnAwake = false;
        audioSource.loop = false;
        audioSource.volume = 0.8f;
        audioSource.spatialBlend = 1.0f; // 3D audio
        audioSource.rolloffMode = AudioRolloffMode.Linear;
        audioSource.maxDistance = 10f;
    }

    void SetupTextLabel()
    {
        // Create text object above waypoint
        textObject = new GameObject("WaypointLabel");
        textObject.transform.SetParent(transform);
        textObject.transform.localPosition = Vector3.up * 0.7f;
        textObject.transform.localRotation = Quaternion.identity;

        // Add TextMeshPro component
        textLabel = textObject.AddComponent<TextMeshPro>();
        textLabel.text = waypointNumber.ToString();
        textLabel.fontSize = 2f;
        textLabel.color = Color.white;
        textLabel.alignment = TextAlignmentOptions.Center;
        textLabel.fontStyle = FontStyles.Bold;

        // Make text always face camera
        textObject.AddComponent<LookAtCamera>();
    }

    void Update()
    {
        // Auto-release if grabbed for too long (safety mechanism)
        if (isGrabbed && Time.time > grabStartTime + grabTimeout)
        {
            Debug.LogWarning($"Auto-releasing stuck waypoint: {name}");
            OnReleased();
        }

        // Update audio playing status
        if (isPlayingAudio && !audioSource.isPlaying)
        {
            OnAudioFinished();
        }
    }

    public void SetWaypointNumber(int number)
    {
        waypointNumber = number;
        if (textLabel != null)
        {
            textLabel.text = number.ToString();
        }
        name = $"Waypoint_{number}";
    }

    public void SetAudioClip(AudioClip clip)
    {
        audioClip = clip;
        if (audioSource != null)
        {
            audioSource.clip = clip;
        }
    }

    public void PlayAudio()
    {
        if (audioClip != null && audioSource != null)
        {
            isPlayingAudio = true;
            audioSource.Play();
            UpdateColor();
            Debug.Log($"🔊 Playing audio at waypoint {waypointNumber}");
        }
    }

    public void StopAudio()
    {
        if (audioSource != null && audioSource.isPlaying)
        {
            audioSource.Stop();
        }
        OnAudioFinished();
    }

    void OnAudioFinished()
    {
        isPlayingAudio = false;
        UpdateColor();
        Debug.Log($"🔇 Audio finished at waypoint {waypointNumber}");
    }

    public void SetHighlighted(bool highlighted)
    {
        isHighlighted = highlighted;
        UpdateColor();
    }

    public void OnGrabbed()
    {
        isGrabbed = true;
        grabStartTime = Time.time;
        UpdateColor();
        Debug.Log($"Waypoint {waypointNumber} grabbed");
    }

    public void OnReleased()
    {
        isGrabbed = false;
        isHighlighted = false;
        isPlaced = true;
        UpdateColor();
        Debug.Log($"Waypoint {waypointNumber} released and placed");
    }

    public void SetPlaced(bool placed)
    {
        isPlaced = placed;
        UpdateColor();
    }

    public void SetActive(bool active)
    {
        isActive = active;
        UpdateColor();
    }

    void UpdateColor()
    {
        if (waypointRenderer == null) return;

        Color targetColor;

        if (isPlayingAudio)
            targetColor = playingAudioColor;
        else if (isActive)
            targetColor = activeColor;
        else if (isGrabbed)
            targetColor = grabbedColor;
        else if (isHighlighted)
            targetColor = highlightedColor;
        else if (isPlaced)
            targetColor = placedColor;
        else
            targetColor = defaultColor;

        waypointRenderer.material.color = targetColor;
    }
}

// Helper component to make text always face camera
public class LookAtCamera : MonoBehaviour
{
    void Update()
    {
        if (Camera.main != null)
        {
            transform.LookAt(Camera.main.transform);
            transform.Rotate(0, 180, 0); // Flip to face camera correctly
        }
    }
}