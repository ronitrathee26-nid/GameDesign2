using UnityEngine;

public class ChainHealth : MonoBehaviour
{
    public ChainControl control;
    float safeUntil;

    public void TakeHit()
    {
        if (Time.time < safeUntil) return;
        safeUntil = Time.time + 1f;
        control.RemoveLast();
    }
}