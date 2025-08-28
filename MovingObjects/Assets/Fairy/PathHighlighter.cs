using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class PathHighlighter : MonoBehaviour
{
    public SplinePath path;
    public int samples = 200;          // how smooth the line is
    public float baseWidth = 0.06f;    // line width
    public float pulseAmp = 0.015f;    // width pulse amount
    public float pulseFreq = 1.5f;     // Hz
    public bool autoUpdateFromChildren = true;

    LineRenderer lr;

    void Awake() { lr = GetComponent<LineRenderer>(); }
    void OnEnable() { Redraw(); }

#if UNITY_EDITOR
    void OnDrawGizmosSelected() { Redraw(); }  // updates in editor when selected
#endif

    void Update()
    {
        if (!lr || path == null || path.points.Count < 2) return;

        // width pulse for a “flowing energy” look
        float w = baseWidth + Mathf.Sin(Time.time * Mathf.PI * 2f * pulseFreq) * pulseAmp;
        lr.startWidth = lr.endWidth = Mathf.Max(0.001f, w);

        // keep line synced if you move waypoints in editor
        if (autoUpdateFromChildren)
            Redraw();
    }

    public void Redraw()
    {
        if (path == null || path.points.Count < 2) return;

        lr.positionCount = samples + 1;
        float maxT = path.loop ? path.points.Count : path.points.Count - 1f;

        for (int i = 0; i <= samples; i++)
        {
            float t = Mathf.Lerp(0f, maxT, i / (float)samples);
            lr.SetPosition(i, path.GetPoint(t));
        }
        lr.loop = path.loop;
    }
}
