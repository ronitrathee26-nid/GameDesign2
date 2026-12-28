using UnityEngine;
using UnityEngine.InputSystem;

public class ChainControl : MonoBehaviour
{
    public GameObject[] boxes;    // Leader, Box2, Box3, Box4
    public Collider2D[] walls;    // the four walls
    public float limitX = 6.5f, limitY = 4.5f;
    public float followForce = 150f, stickForce = 10000f;

    bool started;
    GameObject stuckBox;
    Collider2D stuckWall;
    Vector2 stickPoint;           // remembered relative to the wall

    void Start() { Time.timeScale = 0; }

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
        if (Mouse.current.leftButton.wasReleasedThisFrame) stuckBox = null;

        Vector2 mouse = Camera.main.ScreenToWorldPoint(Mouse.current.position.ReadValue());
        mouse.x = Mathf.Clamp(mouse.x, -limitX, limitX);
        mouse.y = Mathf.Clamp(mouse.y, -limitY, limitY);

        for (int i = 0; i < boxes.Length; i++)
        {
            if (boxes[i] == null) continue;

            TargetJoint2D joint = boxes[i].GetComponent<TargetJoint2D>();
            bool stuck = boxes[i] == stuckBox;
            bool leads = stuckBox == null && i == 0;

            joint.enabled = stuck || leads;
            joint.maxForce = stuck ? stickForce : followForce;
            joint.target = stuck ? (Vector2)stuckWall.transform.TransformPoint(stickPoint) : mouse;

            boxes[i].GetComponent<SpriteRenderer>().color = joint.enabled ? Color.yellow : Color.white;
        }
    }

    void StickToNearestWall()
    {
        float best = Mathf.Infinity;

        foreach (GameObject box in boxes)
        {
            if (box == null) continue;

            foreach (Collider2D wall in walls)
            {
                Vector2 position = box.transform.position;
                Vector2 point = wall.ClosestPoint(position);
                float distance = Vector2.Distance(position, point);
                if (distance >= best) continue;

                best = distance;
                stuckBox = box;
                stuckWall = wall;
                Vector2 away = (position - point).normalized;
                stickPoint = wall.transform.InverseTransformPoint(point + away * box.transform.localScale.x * 0.5f);
            }
        }
    }
}