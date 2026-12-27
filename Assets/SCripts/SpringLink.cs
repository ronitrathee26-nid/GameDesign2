using UnityEngine;

public class SpringLink : MonoBehaviour
{
    public Rigidbody2D ahead;   // the box to chase
    public float restLength = 1.5f;
    public float stiffness = 80f;
    public float damping = 5f;

    void FixedUpdate()
    {
        Rigidbody2D me = GetComponent<Rigidbody2D>();

        Vector2 gap = ahead.position - me.position;
        Vector2 direction = gap.normalized;
        float stretch = gap.magnitude - restLength;
        float separating = Vector2.Dot(ahead.linearVelocity - me.linearVelocity, direction);

        Vector2 force = direction * (stretch * stiffness + separating * damping);

        me.AddForce(force);
        ahead.AddForce(-force);
    }
}