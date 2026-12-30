using System.Collections.Generic;
using UnityEngine;

public class ArenaShapes : MonoBehaviour
{
    [Header("References")]
    public ChainControl control;
    public BoxCollider2D wallPrefab;
    public Rigidbody2D[] balls;

    [Header("Arena Size")]
    [Min(1f)]
    public float radius = 7f;

    [Min(0.1f)]
    public float horizontalStretch = 1.25f;

    [Min(0.05f)]
    public float thickness = 0.25f;

    [Header("Stage Timing")]
    public float[] changeTimes =
    {
        10f, 20f, 40f, 60f, 80f, 100f
    };

    [Header("Current Stage")]
    [SerializeField] int level;
    [SerializeField] int currentSides = 3;

    float time;

    List<BoxCollider2D> walls =
        new List<BoxCollider2D>();

    List<Vector2> corners =
        new List<Vector2>();

    void Start()
    {
        level = 0;
        time = 0;

        Build();
    }

    void Update()
    {
        if (control == null || !control.IsRunning)
            return;

        time += Time.deltaTime;

        if (level >= changeTimes.Length)
            return;

        if (time >= changeTimes[level])
        {
            level++;

            Build();

            RecoverObjectsOutsideArena();
        }
    }

    void Build()
    {
        // Remove old walls.
        foreach (BoxCollider2D old in walls)
        {
            if (old == null)
                continue;

            old.gameObject.SetActive(false);
            Destroy(old.gameObject);
        }

        walls.Clear();
        corners.Clear();

        // Shape changes while radius stays constant.
        currentSides = 3 + level;

        for (int i = 0; i < currentSides; i++)
        {
            float angle =
                (-90f - 180f / currentSides +
                 i * 360f / currentSides) *
                Mathf.Deg2Rad;

            float x =
                Mathf.Cos(angle) *
                radius *
                horizontalStretch;

            float y =
                Mathf.Sin(angle) * radius;

            corners.Add(new Vector2(x, y));
        }

        // Create the new walls.
        for (int i = 0; i < currentSides; i++)
        {
            Vector2 a = corners[i];

            Vector2 b =
                corners[(i + 1) % currentSides];

            Vector2 edge = b - a;

            BoxCollider2D wall =
                Instantiate(wallPrefab, transform);

            wall.transform.localPosition =
                (a + b) / 2f;

            float angle =
                Mathf.Atan2(edge.y, edge.x) *
                Mathf.Rad2Deg;

            wall.transform.localRotation =
                Quaternion.Euler(0, 0, angle);

            wall.transform.localScale =
                new Vector3(
                    edge.magnitude + thickness,
                    thickness,
                    1f);

            walls.Add(wall);
        }

        control.walls = walls.ToArray();

        Physics2D.SyncTransforms();
    }

    public Vector2 Inward(Transform wall)
    {
        Vector2 normal = wall.up;

        Vector2 towardCenter =
            (Vector2)transform.position -
            (Vector2)wall.position;

        if (Vector2.Dot(towardCenter, normal) < 0)
            normal = -normal;

        return normal;
    }

    // Keep a position inside the current arena.
    // Moving toward the center avoids pushing an
    // outside object farther across another wall.
    public Vector2 KeepInside(
        Vector2 position,
        float margin)
    {
        if (walls.Count == 0)
            return position;

        Vector2 center = transform.position;
        Vector2 offset = position - center;

        float allowedScale = 1f;

        foreach (BoxCollider2D wall in walls)
        {
            if (wall == null)
                continue;

            Vector2 normal =
                Inward(wall.transform);

            float halfThickness =
                Mathf.Abs(
                    wall.transform.lossyScale.y) / 2f;

            Vector2 innerFace =
                (Vector2)wall.transform.position +
                normal * halfThickness;

            float centerDistance = Vector2.Dot(
                center - innerFace,
                normal);

            float directionDistance = Vector2.Dot(
                offset,
                normal);

            if (directionDistance < -0.0001f)
            {
                float limit =
                    (centerDistance - margin) /
                    -directionDistance;

                allowedScale = Mathf.Min(
                    allowedScale, limit);
            }
        }

        return center +
            offset * Mathf.Clamp01(allowedScale);
    }

    bool IsInside(Vector2 position, float margin)
    {
        Vector2 safePosition =
            KeepInside(position, margin);

        return (safePosition - position)
            .sqrMagnitude < 0.0001f;
    }

    float BoxMargin(GameObject box)
    {
        Collider2D col =
            box.GetComponent<Collider2D>();

        if (col != null)
            return col.bounds.extents.magnitude + 0.05f;

        return 0.75f;
    }

    // Called immediately after an arena change.
    void RecoverObjectsOutsideArena()
    {
        RecoverChain();

        // Includes original balls and split balls.
        Ball[] activeBalls =
            FindObjectsByType<Ball>(
                FindObjectsSortMode.None);

        foreach (Ball ball in activeBalls)
        {
            Rigidbody2D rb =
                ball.GetComponent<Rigidbody2D>();

            if (rb == null)
                continue;

            Collider2D col =
                ball.GetComponent<Collider2D>();

            float margin = 0.6f;

            if (col != null)
            {
                margin = Mathf.Max(
                    col.bounds.extents.x,
                    col.bounds.extents.y) + 0.05f;
            }

            if (IsInside(rb.position, margin))
                continue;

            float speed = rb.linearVelocity.magnitude;

            rb.position = KeepInside(
                rb.position, margin);

            Vector2 direction =
                ((Vector2)transform.position -
                 rb.position).normalized;

            rb.linearVelocity = direction * speed;
            rb.angularVelocity = 0;
        }

        Physics2D.SyncTransforms();

        // Refresh wall sticking and pickup positions.
        control.OnShapeChanged();
    }

    void RecoverChain()
    {
        int count = control.boxes.Count;

        if (count == 0)
            return;

        bool needsRecovery = false;

        foreach (GameObject box in control.boxes)
        {
            float margin = BoxMargin(box);

            if (!IsInside(
                box.transform.position, margin))
            {
                needsRecovery = true;
                break;
            }
        }

        // Preserve the chain's position when safe.
        if (!needsRecovery)
            return;

        float spacing = 1.5f;

        if (count > 1)
        {
            DistanceJoint2D link =
                control.boxes[1]
                .GetComponent<DistanceJoint2D>();

            if (link != null && link.distance > 0)
                spacing = link.distance;
        }

        Vector2 center = transform.position;

        Vector2 right = transform.right;
        Vector2 up = transform.up;

        Vector2[] positions =
            new Vector2[count];

        // Arrange the chain in a curve near the
        // center so its boxes do not stack together.
        float stepAngle = Mathf.Min(
            45f, 240f / Mathf.Max(1, count - 1));

        float stepRadians =
            stepAngle * Mathf.Deg2Rad;

        float curveRadius =
            spacing /
            (2f * Mathf.Sin(stepRadians / 2f));

        float scale = 1f;

        for (int attempt = 0; attempt < 30; attempt++)
        {
            float averageY = 0f;

            for (int i = 0; i < count; i++)
            {
                float angle =
                    (i - (count - 1) / 2f) *
                    stepRadians;

                positions[i] = new Vector2(
                    curveRadius * Mathf.Sin(angle),
                    curveRadius * Mathf.Cos(angle));

                averageY += positions[i].y;
            }

            averageY /= count;

            bool fits = true;

            for (int i = 0; i < count; i++)
            {
                Vector2 local = positions[i];

                Vector2 point = center +
                    right * local.x * scale +
                    up * (local.y - averageY) * scale;

                positions[i] = point;

                if (!IsInside(
                    point, BoxMargin(control.boxes[i])))
                {
                    fits = false;
                }
            }

            if (fits)
                break;

            scale *= 0.9f;
        }

        // Move the entire chain together.
        for (int i = 0; i < count; i++)
        {
            Rigidbody2D rb =
                control.boxes[i]
                .GetComponent<Rigidbody2D>();

            rb.position = KeepInside(
                positions[i],
                BoxMargin(control.boxes[i]));

            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0;
        }
    }

    // Used by ChainControl for sticking.
    public Vector2 PointAlongWall(
        Collider2D wall,
        Vector2 near,
        float offset,
        float inset)
    {
        if (corners.Count < 3)
            return KeepInside(near, inset);

        int index = walls.IndexOf(
            wall as BoxCollider2D);

        if (index < 0)
            index = 0;

        Vector2 a = transform.TransformPoint(
            corners[index]);

        Vector2 b = transform.TransformPoint(
            corners[(index + 1) % corners.Count]);

        Vector2 edge = b - a;

        float length = edge.magnitude;

        if (length < 0.001f)
            return KeepInside(near, inset);

        float t = Mathf.Clamp01(
            Vector2.Dot(near - a, edge) /
            edge.sqrMagnitude);

        float distance = t * length + offset;

        int safety = 0;

        while (distance < 0 && safety < 1000)
        {
            index =
                (index - 1 + corners.Count) %
                corners.Count;

            a = transform.TransformPoint(
                corners[index]);

            b = transform.TransformPoint(
                corners[(index + 1) % corners.Count]);

            distance += Vector2.Distance(a, b);
            safety++;
        }

        safety = 0;

        while (safety < 1000)
        {
            a = transform.TransformPoint(
                corners[index]);

            b = transform.TransformPoint(
                corners[(index + 1) % corners.Count]);

            length = Vector2.Distance(a, b);

            if (distance <= length ||
                length < 0.001f)
                break;

            distance -= length;

            index = (index + 1) % corners.Count;
            safety++;
        }

        float along = length > 0.001f
            ? Mathf.Clamp01(distance / length)
            : 0f;

        Vector2 point =
            Vector2.Lerp(a, b, along);

        Vector2 normal =
            Inward(walls[index].transform);

        float halfThickness =
            Mathf.Abs(
                walls[index].transform.lossyScale.y)
                / 2f;

        point += normal * (halfThickness + inset);

        return KeepInside(point, inset);
    }
}