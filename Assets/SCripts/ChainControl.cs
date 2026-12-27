using UnityEngine;
using UnityEngine.InputSystem;

public class ChainControl : MonoBehaviour
{
    public GameObject[] boxes;   // Leader, Box2, Box3, Box4
    public float limitX = 6.5f;
    public float limitY = 4.5f;
    bool started;

    void Start()
    {
        Time.timeScale = 0;   // freeze until the first left click
    }

    void Update()
    {
        if (!started)
        {
            if (!Mouse.current.leftButton.wasPressedThisFrame) return;
            started = true;
            Time.timeScale = 1;
        }

        Vector2 mouse = Camera.main.ScreenToWorldPoint(Mouse.current.position.ReadValue());
        mouse.x = Mathf.Clamp(mouse.x, -limitX, limitX);
        mouse.y = Mathf.Clamp(mouse.y, -limitY, limitY);

        // find the last box that is still alive
        int end = boxes.Length - 1;
        while (end > 0 && boxes[end] == null) end--;

        int leader = Mouse.current.leftButton.isPressed ? 0 : end;

        for (int i = 0; i < boxes.Length; i++)
        {
            if (boxes[i] == null) continue;

            TargetJoint2D joint = boxes[i].GetComponent<TargetJoint2D>();
            joint.target = mouse;
            joint.enabled = (i == leader);

            boxes[i].GetComponent<SpriteRenderer>().color = (i == leader) ? Color.yellow : Color.white;
        }
    }
}