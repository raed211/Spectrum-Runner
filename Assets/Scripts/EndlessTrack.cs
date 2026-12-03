using UnityEngine;

public class EndlessTrack : MonoBehaviour
{
    public Transform player;
    public float segmentLength = 200f;
    public int segmentCount = 3;
    public float recycleBehind = 220f;

    private Transform[] segments;

    void Start()
    {
        if (player == null)
        {
            var p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) player = p.transform;
        }

        // Build segments from direct children named TrackSegment*
        var list = new System.Collections.Generic.List<Transform>();
        foreach (Transform child in transform)
        {
            if (child.name.StartsWith("TrackSegment")) list.Add(child);
        }
        list.Sort((a, b) => a.position.z.CompareTo(b.position.z));
        segments = list.ToArray();
        if (segments.Length == 0)
        {
            // Fallback: treat this object as single segment container not configured.
            enabled = false;
        }
    }

    void LateUpdate()
    {
        if (player == null || segments == null || segments.Length == 0) return;

        for (int i = 0; i < segments.Length; i++)
        {
            Transform seg = segments[i];
            if (seg == null) continue;
            if (player.position.z - seg.position.z > recycleBehind)
            {
                float maxZ = GetMaxZ();
                Vector3 pos = seg.position;
                pos.z = maxZ + segmentLength;
                seg.position = pos;
            }
        }
    }

    private float GetMaxZ()
    {
        float maxZ = float.MinValue;
        for (int i = 0; i < segments.Length; i++)
        {
            if (segments[i] == null) continue;
            if (segments[i].position.z > maxZ) maxZ = segments[i].position.z;
        }
        return maxZ;
    }
}
