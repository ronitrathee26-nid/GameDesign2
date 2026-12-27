using UnityEngine;
using UnityEngine.InputSystem;

public class FollowMouse : MonoBehaviour
{
    public TargetJoint2D joint;

    void Update()
    {
        Vector2 mouseOnScreen = Mouse.current.position.ReadValue();
        Vector2 mouseInWorld = Camera.main.ScreenToWorldPoint(mouseOnScreen);
        mouseInWorld.x = Mathf.Clamp(mouseInWorld.x, -6.5f, 6.5f);
        mouseInWorld.y = Mathf.Clamp(mouseInWorld.y, -4.5f, 4.5f);
        joint.target = mouseInWorld;
    }
}