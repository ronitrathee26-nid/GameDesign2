using UnityEngine;

public class ArenaKick : MonoBehaviour
{
    public float strength = 40f;
    public float interval = 2f;
    float timer;

    void FixedUpdate()
    {
        timer += Time.fixedDeltaTime;

        if (timer >= interval)
        {
            GetComponent<Rigidbody2D>().AddForce(
                Random.insideUnitCircle.normalized * strength, ForceMode2D.Impulse);
            timer = 0;
        }
    }
}