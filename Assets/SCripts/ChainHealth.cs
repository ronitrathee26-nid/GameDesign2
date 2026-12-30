using UnityEngine;

public class ChainHealth : MonoBehaviour
{
    public ChainControl control;
    public float slowSeconds = 5f;
    float safeUntil;

    public void TakeHit(Ball ball)
    {
        if (Time.time < safeUntil) return;
        safeUntil = Time.time + 1f;

        if (control.attackReady)
        {
            control.attackReady = false;
            ball.Slow(slowSeconds);
        }
        else control.RemoveLast();
    }
}