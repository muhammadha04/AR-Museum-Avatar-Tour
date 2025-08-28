using UnityEngine;
using System.Collections.Generic;

[ExecuteAlways]
public class SplinePath : MonoBehaviour
{
    [Tooltip("Use all children of this object as path points in order.")]
    public bool useChildrenAsPoints = true;

    [Tooltip("If you want manual assignment, uncheck the box above and fill this list.")]
    public List<Transform> points = new List<Transform>();

    public bool loop = true;

    void OnEnable() { if (useChildrenAsPoints) RebuildFromChildren(); }

#if UNITY_EDITOR
    void OnTransformChildrenChanged() { if (useChildrenAsPoints) RebuildFromChildren(); }
#endif

    public void RebuildFromChildren()
    {
        points.Clear();
        foreach (Transform c in transform) points.Add(c);
    }

    // t in [0, count) ; integer part is the segment index
    public Vector3 GetPoint(float t)
    {
        if (points.Count < 2) return transform.position;

        int n = points.Count;
        if (!loop) t = Mathf.Clamp(t, 0f, n - 1f);

        int i0 = Mathf.FloorToInt(t);
        float lt = t - i0;

        int i_1 = Wrap(i0 - 1, n);
        int i1 = Wrap(i0, n);
        int i2 = Wrap(i0 + 1, n);
        int i3 = Wrap(i0 + 2, n);

        Vector3 P0 = points[i_1].position;
        Vector3 P1 = points[i1].position;
        Vector3 P2 = points[i2].position;
        Vector3 P3 = points[i3].position;

        return CatmullRom(P0, P1, P2, P3, lt);
    }

    public Vector3 GetTangent(float t)
    {
        float dt = 0.01f;
        Vector3 p1 = GetPoint(t);
        Vector3 p2 = GetPoint(t + dt);
        return (p2 - p1).normalized;
    }

    static int Wrap(int i, int n) => (i % n + n) % n;

    static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
    {
        float t2 = t * t, t3 = t2 * t;
        return 0.5f * ((2f * p1)
                     + (-p0 + p2) * t
                     + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2
                     + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
    }

#if UNITY_EDITOR
    void OnDrawGizmos()
    {
        if (useChildrenAsPoints) RebuildFromChildren();
        if (points.Count < 2) return;

        Gizmos.color = new Color(0.2f, 0.9f, 1f, 0.9f);
        Vector3 prev = GetPoint(0f);
        int samples = 200;
        float maxT = loop ? points.Count : points.Count - 1f;
        for (int i = 1; i <= samples; i++)
        {
            float t = Mathf.Lerp(0f, maxT, i / (float)samples);
            Vector3 p = GetPoint(t);
            Gizmos.DrawLine(prev, p);
            prev = p;
        }

        Gizmos.color = Color.yellow;
        foreach (var tr in points) if (tr) Gizmos.DrawSphere(tr.position, 0.05f);
    }
#endif
}
