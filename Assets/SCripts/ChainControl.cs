using UnityEngine;
using UnityEngine.InputSystem;

public class ChainControl : MonoBehaviour
{
    public GameObject[] boxes;
    public Collider2D[] walls;
    public float limitX = 6.5f, limitY = 4.5f;
    public float followForce = 150f, stickForce = 600f;

    bool started;
    Collider2D stuckWall;          // empty = not stuck
    Vector2[] stickPoints;         // one spot on the wall per box

    void Start()
    {
        stickPoints = new Vector2[boxes.Length];
        Time.timeScale = 0;
    }

    void Update()
    {
        if (!started)
        {
            if (!Mouse.current.leftButton.wasPressedThisFrame) return;
            started = true;
            Time.timeScale = 1;
            return;
        }

        if (Mouse.current.leftButton.wasPressedThisFrame) StickToNearestWall();
        if (Mouse.current.leftButton.wasReleasedThisFrame) stuckWall = null;

        Vector2 mouse = Camera.main.ScreenToWorldPoint(Mouse.current.position.ReadValue());
        mouse.x = Mathf.Clamp(mouse.x, -limitX, limitX);
        mouse.y = Mathf.Clamp(mouse.y, -limitY, limitY);

        for (int i = 0; i < boxes.Length; i++)
        {
            if (boxes[i] == null) continue;

            TargetJoint2D joint = boxes[i].GetComponent<TargetJoint2D>();
            bool stuck = stuckWall != null;

            joint.enabled = stuck || i == 0;
            joint.maxForce = stuck ? stickForce : followForce;
            joint.frequency = stuck ? 6f : 3f;
            joint.dampingRatio = stuck ? 1f : 0.7f;
            joint.target = stuck ? (Vector2)stuckWall.transform.TransformPoint(stickPoints[i]) : mouse;

            boxes[i].GetComponent<SpriteRenderer>().color =
                stuck ? Color.cyan : (i == 0 ? Color.yellow : Color.white);
        }
    }

    void StickToNearestWall()
    {
        // 1. find the wall closest to any box
        float best = Mathf.Infinity;
        int count = 0, first = -1, last = -1;
        float spacing = 1.5f;

        for (int i = 0; i < boxes.Length; i++)
        {
            if (boxes[i] == null) continue;

            count++;
            if (first < 0) first = i;
            last = i;

            DistanceJoint2D link = boxes[i].GetComponent<DistanceJoint2D>();
            if (link != null) spacing = link.distance;

            foreach (Collider2D wall in walls)
            {
                Vector2 position = boxes[i].transform.position;
                float distance = Vector2.Distance(position, wall.ClosestPoint(position));
                if (distance < best) { best = distance; stuckWall = wall; }
            }
        }

        // 2. work out which way that wall runs, and which side is inside
        Transform w = stuckWall.transform;
        Vector2 wallSize = stuckWall.bounds.size;
        bool flat = wallSize.x > wallSize.y;
        Vector2 along = flat ? Vector2.right : Vector2.up;
        Vector2 center = w.position;
        Vector2 toMiddle = (Vector2)w.parent.position - center;
        Vector2 inward = flat ? new Vector2(0, Mathf.Sign(toMiddle.y))
                              : new Vector2(Mathf.Sign(toMiddle.x), 0);
        float thickness = flat ? wallSize.y : wallSize.x;
        float length = flat ? wallSize.x : wallSize.y;

        // 3. give each box its own spot in a row
        Vector2 a = boxes[first].transform.position;
        Vector2 b = boxes[last].transform.position;
        float direction = Vector2.Dot(b - a, along) >= 0 ? 1 : -1;
        float size = boxes[first].transform.localScale.x;
        float half = (count - 1) * spacing / 2;
        float room = Mathf.Max(0, length / 2 - size - half);
        float middle = Mathf.Clamp(Vector2.Dot((a + b) / 2 - center, along), -room, room);

        int k = 0;
        for (int i = 0; i < boxes.Length; i++)
        {
            if (boxes[i] == null) continue;

            float offset = middle + direction * (k * spacing - half);
            Vector2 point = center + along * offset + inward * ((thickness + size) / 2);
            stickPoints[i] = w.InverseTransformPoint(point);
            k++;
        }
    }
}