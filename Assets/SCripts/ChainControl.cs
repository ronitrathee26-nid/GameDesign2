using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class ChainControl : MonoBehaviour
{
    [Header("Chain")]
    public List<GameObject> boxes;

    public ArenaShapes shapes;

    [HideInInspector]
    public Collider2D[] walls;

    public float followForce = 200f;
    public float stickForce = 600f;

    [Header("Pickup")]
    public float stickTime = 2f;
    public int maxBoxes = 8;
    public Pickup pickupPrefab;

    [Header("Attack")]
    public int attackLength = 5;
    public int boxesAfterAttack = 3;

    [HideInInspector]
    public bool attackReady;

    bool started;
    bool rewarded;
    bool ended;

    float stickTimer;

    Pickup pickup;

    Collider2D stuckWall;
    Vector2[] stickPoints;

    public bool IsRunning => started && !ended;

    public float StickTimeLeft =>
        stickTimer > 0
            ? Mathf.Max(0, stickTime - stickTimer)
            : 0;

    struct SpringSetup
    {
        public int back;

        public float distance;
        public float frequency;
        public float damping;

        public Vector2 anchor;
        public Vector2 connectedAnchor;

        public bool collide;
    }

    List<SpringSetup> springs =
        new List<SpringSetup>();

    void Start()
    {
        attackReady = false;

        // Remember the springs used by the last box.
        GameObject last = boxes[boxes.Count - 1];

        foreach (SpringJoint2D s in
                 last.GetComponents<SpringJoint2D>())
        {
            if (!s.enabled || s.connectedBody == null)
                continue;

            int connectedIndex =
                boxes.IndexOf(s.connectedBody.gameObject);

            if (connectedIndex < 0)
                continue;

            springs.Add(new SpringSetup
            {
                back = boxes.Count - 1 - connectedIndex,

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
        if (Mouse.current == null)
            return;

        if (ended)
            return;

        // First click starts the run.
        if (!started)
        {
            if (!Mouse.current.leftButton.wasPressedThisFrame)
                return;

            started = true;
            Time.timeScale = 1;
        }

        // Hold left click to stick.
        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            StickToNearestWall();
        }

        // Release to move freely.
        if (Mouse.current.leftButton.wasReleasedThisFrame)
        {
            stuckWall = null;
            stickTimer = 0;
            rewarded = false;
        }

        // Charge a pickup while sticking.
        if (stuckWall != null &&
            !rewarded &&
            pickup == null &&
            boxes.Count < maxBoxes)
        {
            stickTimer += Time.deltaTime;

            if (stickTimer >= stickTime)
                SpawnPickup();
        }

        Vector2 mouse = Camera.main.ScreenToWorldPoint(
            Mouse.current.position.ReadValue());

        mouse = shapes.KeepInside(mouse, 0.5f);

        for (int i = 0; i < boxes.Count; i++)
        {
            TargetJoint2D joint =
                boxes[i].GetComponent<TargetJoint2D>();

            bool stuck = stuckWall != null;

            joint.enabled = stuck || i == 0;

            joint.maxForce =
                stuck ? stickForce : followForce;

            joint.frequency = stuck ? 6f : 3f;

            joint.dampingRatio = stuck ? 1f : 0.7f;

            if (stuck)
            {
                joint.target =
                    shapes.transform.TransformPoint(
                        stickPoints[i]);
            }
            else
            {
                joint.target = mouse;
            }

            SpriteRenderer sprite =
                boxes[i].GetComponent<SpriteRenderer>();

            if (stuck)
            {
                sprite.color = Color.Lerp(
                    Color.cyan,
                    Color.green,
                    Mathf.Clamp01(stickTimer / stickTime));
            }
            else if (attackReady)
            {
                sprite.color = Color.magenta;
            }
            else
            {
                sprite.color =
                    i == 0 ? Color.yellow : Color.white;
            }
        }
    }

    void SpawnPickup()
    {
        if (walls == null || walls.Length == 0)
            return;

        Collider2D low = walls[0];

        foreach (Collider2D wall in walls)
        {
            if (wall.transform.position.y <
                low.transform.position.y)
            {
                low = wall;
            }
        }

        float size =
            pickupPrefab.transform.localScale.x;

        Vector2 spot =
            (Vector2)low.transform.position +
            shapes.Inward(low.transform) *
            (size / 2 + 0.3f);

        spot = shapes.KeepInside(
            spot, size / 2 + 0.1f);

        pickup = Instantiate(
            pickupPrefab,
            spot,
            Quaternion.identity,
            shapes.transform);

        pickup.control = this;

        rewarded = true;
        stickTimer = 0;
    }

    public void OnShapeChanged()
    {
        if (Mouse.current != null &&
            Mouse.current.leftButton.isPressed &&
            started)
        {
            StickToNearestWall();
        }
        else
        {
            stuckWall = null;
        }

        if (pickup != null)
        {
            pickup.transform.position =
                shapes.KeepInside(
                    pickup.transform.position,
                    0.6f);
        }
    }

    public void Grow()
    {
        if (!IsRunning ||
            boxes.Count < 2 ||
            boxes.Count >= maxBoxes)
        {
            return;
        }

        GameObject last = boxes[boxes.Count - 1];

        DistanceJoint2D oldLink =
            last.GetComponent<DistanceJoint2D>();

        if (oldLink == null)
        {
            Debug.LogError(
                "The last box needs a DistanceJoint2D.");

            return;
        }

        float spacing = oldLink.distance;

        Vector3 toMiddle =
            (shapes.transform.position -
             last.transform.position).normalized;

        Vector3 spawnPosition =
            last.transform.position +
            toMiddle * spacing;

        spawnPosition = shapes.KeepInside(
            spawnPosition, 0.5f);

        GameObject box = Instantiate(
            last,
            spawnPosition,
            Quaternion.identity);

        DistanceJoint2D link =
            box.GetComponent<DistanceJoint2D>();

        link.autoConfigureDistance = false;

        link.autoConfigureConnectedAnchor = false;

        link.connectedBody =
            last.GetComponent<Rigidbody2D>();

        link.distance = spacing;

        link.anchor = Vector2.zero;
        link.connectedAnchor = Vector2.zero;

        // Remove copied spring joints.
        foreach (SpringJoint2D old in
                 box.GetComponents<SpringJoint2D>())
        {
            old.enabled = false;
            Destroy(old);
        }

        // Recreate the springs for the new box.
        foreach (SpringSetup s in springs)
        {
            SpringJoint2D joint =
                box.AddComponent<SpringJoint2D>();

            joint.autoConfigureDistance = false;

            joint.autoConfigureConnectedAnchor = false;

            int index = Mathf.Max(
                0, boxes.Count - s.back);

            joint.connectedBody =
                boxes[index].GetComponent<Rigidbody2D>();

            joint.distance = s.distance;

            joint.frequency = s.frequency;

            joint.dampingRatio = s.damping;

            joint.anchor = s.anchor;

            joint.connectedAnchor = s.connectedAnchor;

            joint.enableCollision = s.collide;
        }

        boxes.Add(box);

        // Unlock or recharge the attack.
        if (boxes.Count >= attackLength)
            attackReady = true;

        if (stuckWall != null)
            StickToNearestWall();
    }

    public void SpendAttack()
    {
        attackReady = false;

        // Successful attack reduces the chain to 3.
        while (boxes.Count > boxesAfterAttack)
        {
            RemoveLast();
        }
    }

    public void RemoveLast()
    {
        if (boxes.Count <= 1 || ended)
            return;

        int lastIndex = boxes.Count - 1;

        GameObject last = boxes[lastIndex];

        boxes.RemoveAt(lastIndex);

        last.SetActive(false);
        Destroy(last);

        if (boxes.Count < attackLength)
            attackReady = false;

        if (boxes.Count == 1)
        {
            ended = true;
            stuckWall = null;

            Invoke(nameof(Restart), 1f);

            return;
        }

        if (stuckWall != null)
            StickToNearestWall();
    }

    void Restart()
    {
        Time.timeScale = 1;

        SceneManager.LoadScene(
            SceneManager.GetActiveScene().name);
    }

    void StickToNearestWall()
    {
        if (walls == null || walls.Length == 0)
            return;

        stickPoints = new Vector2[boxes.Count];

        float best = Mathf.Infinity;

        stuckWall = null;

        foreach (GameObject box in boxes)
        {
            foreach (Collider2D wall in walls)
            {
                if (wall == null)
                    continue;

                Vector2 position =
                    box.transform.position;

                float distance = Vector2.Distance(
                    position,
                    wall.ClosestPoint(position));

                if (distance < best)
                {
                    best = distance;
                    stuckWall = wall;
                }
            }
        }

        if (stuckWall == null)
            return;

        float spacing = 1.5f;

        if (boxes.Count > 1)
        {
            DistanceJoint2D link =
                boxes[1].GetComponent<DistanceJoint2D>();

            if (link != null)
                spacing = link.distance;
        }

        Vector2 along = stuckWall.transform.right;

        Vector2 first = boxes[0].transform.position;

        Vector2 last =
            boxes[boxes.Count - 1].transform.position;

        Vector2 middle = (first + last) / 2f;

        float direction =
            Vector2.Dot(last - first, along) >= 0
                ? 1f
                : -1f;

        float half =
            (boxes.Count - 1) * spacing / 2f;

        float size = boxes[0].transform.localScale.x;

        for (int i = 0; i < boxes.Count; i++)
        {
            float offset =
                direction * (i * spacing - half);

            // Follow the arena perimeter around corners.
            Vector2 point = shapes.PointAlongWall(
                stuckWall,
                middle,
                offset,
                size / 2f);

            stickPoints[i] =
                shapes.transform.InverseTransformPoint(
                    point);
        }
    }
}