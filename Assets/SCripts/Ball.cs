using UnityEngine;

public class Ball : MonoBehaviour
{
    public ChainHealth chain;

    public float speed = 4f;
    public float smallSpeedMultiplier = 1.15f;
    public float smallSizeMultiplier = 0.5f;

    public bool IsSmall { get; private set; }

    Rigidbody2D rb;
    bool initialized;
    bool destroyed;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    void Start()
    {
        if (!initialized)
        {
            Vector2 direction = Random.insideUnitCircle.normalized;

            if (direction.sqrMagnitude < 0.01f)
                direction = Vector2.right;

            rb.linearVelocity = direction * speed;
            initialized = true;
        }
    }

    void FixedUpdate()
    {
        if (destroyed || !initialized)
            return;

        float currentSpeed = IsSmall
            ? speed * smallSpeedMultiplier
            : speed;

        Vector2 direction = rb.linearVelocity.normalized;

        if (direction.sqrMagnitude < 0.01f)
            direction = Vector2.right;

        rb.linearVelocity = direction * currentSpeed;
    }

    public void SetupSmall(
        ChainHealth newChain,
        Vector2 direction)
    {
        chain = newChain;
        IsSmall = true;
        initialized = true;
        destroyed = false;

        transform.localScale *= smallSizeMultiplier;

        rb.linearVelocity =
            direction.normalized * speed * smallSpeedMultiplier;
    }

    public void DestroyByAttack()
    {
        if (destroyed)
            return;

        destroyed = true;

        if (!IsSmall)
        {
            Vector2 direction = rb.linearVelocity.normalized;

            if (direction.sqrMagnitude < 0.01f)
                direction = Vector2.right;

            Vector2 splitDirection =
                new Vector2(-direction.y, direction.x);

            SpawnSmall(splitDirection);
            SpawnSmall(-splitDirection);
        }

        gameObject.SetActive(false);
        Destroy(gameObject);
    }

    void SpawnSmall(Vector2 direction)
    {
        Vector2 spawnPosition =
            rb.position + direction * 0.6f;

        if (chain != null &&
            chain.control != null &&
            chain.control.shapes != null)
        {
            spawnPosition = chain.control.shapes.KeepInside(
                spawnPosition, 0.5f);
        }

        GameObject newObject = Instantiate(
            gameObject,
            spawnPosition,
            Quaternion.identity);

        Ball smallBall = newObject.GetComponent<Ball>();

        smallBall.SetupSmall(chain, direction);
    }

    void OnCollisionEnter2D(Collision2D hit)
    {
        if (destroyed || chain == null)
            return;

        if (hit.gameObject.CompareTag("Box"))
            chain.TakeHit(this);
    }
}