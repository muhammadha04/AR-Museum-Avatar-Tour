using UnityEngine;

public class FairyFlyer : MonoBehaviour
{
    [Header("Path")]
    public SplinePath path;
    public float speed = 2f;      // m/s-ish along curve
    public bool pingPong = false; // for non-looping paths

    [Header("Flight feel")]
    public float lookAhead = 0.05f;
    public float turnSmooth = 8f;
    public float bankAmount = 20f;
    public float bankSmoothing = 6f;

    [Header("Hover (relative)")]
    public float hoverAmplitude = 0.12f;
    public float hoverFrequency = 1.4f;

    [Header("Stops")]
    public float dwellAtEachPoint = 0f;

    float t = 0f;
    int dir = 1;
    float dwellTimer = 0f;
    Vector3 lastForward = Vector3.forward;
    float currentBank = 0f;

    void Start() { lastForward = transform.forward; }

    void Update()
    {
        if (!path || path.points.Count < 2) return;

        float maxT = path.loop ? path.points.Count : path.points.Count - 1f;

        // advance in parameter space (simple constant-speed approximation)
        float deltaT = (speed * Time.deltaTime) / 1.5f;
        t += dir * deltaT;

        if (!path.loop)
        {
            if (pingPong)
            {
                if (t > maxT) { t = maxT; dir = -1; }
                if (t < 0f) { t = 0f; dir = 1; }
            }
            else
            {
                if (t > maxT) t = 0f;
                if (t < 0f) t = maxT;
            }
        }

        // optional dwell at integer indices
        if (dwellAtEachPoint > 0f)
        {
            if (Mathf.Abs(t - Mathf.Round(t)) < 0.005f && dwellTimer <= 0f)
                dwellTimer = dwellAtEachPoint;
        }
        if (dwellTimer > 0f) { dwellTimer -= Time.deltaTime; return; }

        // position + hover
        Vector3 basePos = path.GetPoint(t);
        float y = Mathf.Sin(Time.time * hoverFrequency) * hoverAmplitude;
        transform.position = basePos + Vector3.up * y;

        // facing + banking
        Vector3 fwd = path.GetTangent(t + lookAhead);
        if (fwd.sqrMagnitude < 1e-6f) fwd = transform.forward;

        float signedTurn = Vector3.SignedAngle(lastForward, fwd, Vector3.up);
        float targetBank = Mathf.Clamp(-signedTurn, -1f, 1f) * bankAmount;
        currentBank = Mathf.Lerp(currentBank, targetBank, 1f - Mathf.Exp(-bankSmoothing * Time.deltaTime));

        Quaternion face = Quaternion.LookRotation(fwd, Vector3.up) * Quaternion.Euler(0f, 0f, currentBank);
        transform.rotation = Quaternion.Slerp(transform.rotation, face, 1f - Mathf.Exp(-turnSmooth * Time.deltaTime));

        lastForward = Vector3.Slerp(lastForward, fwd, 0.2f);
    }

    public int GetCurrentIndexT()
    {
        if (!path) return 0;
        return Mathf.Clamp(Mathf.RoundToInt(t), 0, path.points.Count - 1);
    }
}
