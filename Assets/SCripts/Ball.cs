using UnityEngine;

public class Ball : MonoBehaviour
{
    public ChainHealth chain;
    public float speed = 4f;
    public float slowFactor = 0.35f;
    float slowedUntil;
    Rigidbody2D rb;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.linearVelocity = Random.insideUnitCircle.normalized * speed;
    }

    void FixedUpdate()
    {
        float current = Time.time < slowedUntil ? speed * slowFactor : speed;
        rb.linearVelocity = rb.linearVelocity.normalized * current;
    }

    public void Slow(float seconds) { slowedUntil = Time.time + seconds; }

    void OnCollisionEnter2D(Collision2D hit)
    {
        if (hit.gameObject.CompareTag("Box")) chain.TakeHit(this);
    }
}