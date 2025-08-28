using UnityEngine;

public class IdleFlyFloat : MonoBehaviour
{
    [Header("Vertical Bob")]
    public float hoverAmplitude = 0.15f;  // up/down distance
    public float hoverFrequency = 1.2f;   // speed

    [Header("Tilt (Pitch & Roll)")]
    public float tiltAngle = 6f;          // degrees
    public float tiltFrequency = 0.7f;    // speed

    [Header("Yaw Sway (Optional)")]
    public float yawAngle = 6f;           // degrees
    public float yawFrequency = 0.35f;    // speed

    Vector3 startPos;
    Quaternion startRot;

    void Start()
    {
        startPos = transform.position;
        startRot = transform.rotation;
    }

    void Update()
    {
        float t = Time.time;

        // Hover
        float y = Mathf.Sin(t * hoverFrequency) * hoverAmplitude;

        // Gentle tilt
        float pitch = Mathf.Sin(t * tiltFrequency * 1.3f) * tiltAngle;
        float roll = Mathf.Sin(t * tiltFrequency) * tiltAngle * 0.8f;

        // Optional yaw
        float yaw = Mathf.Sin(t * yawFrequency) * yawAngle;

        transform.position = startPos + new Vector3(0, y, 0);
        transform.rotation = startRot * Quaternion.Euler(pitch, yaw, roll);
    }
}
