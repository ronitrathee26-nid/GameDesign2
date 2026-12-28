using UnityEngine;

public class Pickup : MonoBehaviour
{
    public ChainControl control;
    bool taken;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (taken || !other.CompareTag("Box")) return;

        taken = true;
        control.Grow();
        Destroy(gameObject);
    }
}