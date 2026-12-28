using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class ChainControl : MonoBehaviour
{
    public List<GameObject> boxes;    // leader, box 2, box 3, box 4
    public Collider2D[] walls;
    public float limitX = 6.5f, limitY = 4.5f;
    public float followForce = 150f, stickForce = 600f;

    [Header("Pickup")]
    public float stickTime = 5f;
    public int maxBoxes = 8;
    public Pickup pickupPrefab;
    public Collider2D bottomWall;

    bool started, rewarded;
    float stickTimer;
    Pickup pickup;
    Collider2D stuckWall;
    Vector2[] stickPoints;

    struct SpringSetup
    {
        public int back;
        public float distance, frequency, damping;
        public Vector2 anchor, connectedAnchor;
        public bool collide;
    }
    List<SpringSetup> springs = new List<SpringSetup>();

    public float StickTimeLeft => stickTimer > 0 ? stickTime - stickTimer : 0;

    void Start()
    {
        // remember how the original last box is sprung
        foreach (SpringJoint2D s in boxes[boxes.Count - 1].GetComponents<SpringJoint2D>())
        {
            if (!s.enabled || s.connectedBody == null) continue;

            springs.Add(new SpringSetup
            {
                back = boxes.Count - 1 - boxes.IndexOf(s.connectedBody.gameObject),
                distance = s.distance,
                frequency = s.frequency,
                damping = s.dampingRatio,
                anchor = s.anchor,
                connectedAnchor = s.connectedAnchor,
                collide = s.enableCollision
            });
        }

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
        if (Mouse.current.leftButton.wasReleasedThisFrame)
        {
            stuckWall = null;
            stickTimer = 0;
            rewarded = false;
        }

        if (stuckWall != null && !rewarded && pickup == null && boxes.Count < maxBoxes)
        {
            stickTimer += Time.deltaTime;
            if (stickTimer >= stickTime) SpawnPickup();
        }

        Vector2 mouse = Camera.main.ScreenToWorldPoint(Mouse.current.position.ReadValue());
        mouse.x = Mathf.Clamp(mouse.x, -limitX, limitX);
        mouse.y = Mathf.Clamp(mouse.y, -limitY, limitY);

        for (int i = 0; i < boxes.Count; i++)
        {
            TargetJoint2D joint = boxes[i].GetComponent<TargetJoint2D>();
            bool stuck = stuckWall != null;

            joint.enabled = stuck || i == 0;
            joint.maxForce = stuck ? stickForce : followForce;
            joint.frequency = stuck ? 6f : 3f;
            joint.dampingRatio = stuck ? 1f : 0.7f;
            joint.target = stuck ? (Vector2)stuckWall.transform.TransformPoint(stickPoints[i]) : mouse;

            boxes[i].GetComponent<SpriteRenderer>().color =
                stuck ? Color.Lerp(Color.cyan, Color.green, stickTimer / stickTime)
                      : (i == 0 ? Color.yellow : Color.white);
        }
    }

    void SpawnPickup()
    {
        Bounds b = bottomWall.bounds;
        float size = pickupPrefab.transform.localScale.x;
        Vector3 spot = new Vector3(Random.Range(b.min.x + 1, b.max.x - 1), b.max.y + size / 2 + 0.1f, 0);

        pickup = Instantiate(pickupPrefab, spot, Quaternion.identity, bottomWall.transform.parent);
        pickup.control = this;
        rewarded = true;
        stickTimer = 0;
    }

    public void Grow()
    {
        GameObject last = boxes[boxes.Count - 1];
        float spacing = last.GetComponent<DistanceJoint2D>().distance;
        Vector3 toMiddle = (bottomWall.transform.parent.position - last.transform.position).normalized;

        GameObject box = Instantiate(last, last.transform.position + toMiddle * spacing, Quaternion.identity);

        DistanceJoint2D link = box.GetComponent<DistanceJoint2D>();
        link.autoConfigureDistance = false;
        link.autoConfigureConnectedAnchor = false;
        link.connectedBody = last.GetComponent<Rigidbody2D>();
        link.distance = spacing;
        link.anchor = Vector2.zero;
        link.connectedAnchor = Vector2.zero;

        // throw away the copied springs and build fresh ones
        foreach (SpringJoint2D old in box.GetComponents<SpringJoint2D>())
        {
            old.enabled = false;
            Destroy(old);
        }

        foreach (SpringSetup s in springs)
        {
            SpringJoint2D joint = box.AddComponent<SpringJoint2D>();
            joint.autoConfigureDistance = false;
            joint.autoConfigureConnectedAnchor = false;
            joint.connectedBody = boxes[Mathf.Max(0, boxes.Count - s.back)].GetComponent<Rigidbody2D>();
            joint.distance = s.distance;
            joint.frequency = s.frequency;
            joint.dampingRatio = s.damping;
            joint.anchor = s.anchor;
            joint.connectedAnchor = s.connectedAnchor;
            joint.enableCollision = s.collide;
        }

        boxes.Add(box);

        if (stuckWall != null) StickToNearestWall();
    }

    public void RemoveLast()
    {
        if (boxes.Count <= 1) return;

        Destroy(boxes[boxes.Count - 1]);
        boxes.RemoveAt(boxes.Count - 1);

        if (boxes.Count == 1) Invoke(nameof(Restart), 1f);
    }

    void Restart() { SceneManager.LoadScene(SceneManager.GetActiveScene().name); }

    void StickToNearestWall()
    {
        stickPoints = new Vector2[boxes.Count];
        float best = Mathf.Infinity;
        float spacing = 1.5f;

        foreach (GameObject box in boxes)
        {
            DistanceJoint2D link = box.GetComponent<DistanceJoint2D>();
            if (link != null) spacing = link.distance;

            foreach (Collider2D wall in walls)
            {
                Vector2 position = box.transform.position;
                float distance = Vector2.Distance(position, wall.ClosestPoint(position));
                if (distance < best) { best = distance; stuckWall = wall; }
            }
        }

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

        Vector2 a = boxes[0].transform.position;
        Vector2 b = boxes[boxes.Count - 1].transform.position;
        float direction = Vector2.Dot(b - a, along) >= 0 ? 1 : -1;
        float size = boxes[0].transform.localScale.x;
        float half = (boxes.Count - 1) * spacing / 2;
        float room = Mathf.Max(0, length / 2 - size - half);
        float middle = Mathf.Clamp(Vector2.Dot((a + b) / 2 - center, along), -room, room);

        for (int i = 0; i < boxes.Count; i++)
        {
            float offset = middle + direction * (i * spacing - half);
            Vector2 point = center + along * offset + inward * ((thickness + size) / 2);
            stickPoints[i] = w.InverseTransformPoint(point);
        }
    }
}