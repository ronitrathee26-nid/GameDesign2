using UnityEngine;

public class ChainHealth : MonoBehaviour
{
    public ChainControl control;

    public float hitProtectionTime = 1f;

    float safeUntil;

    // 1 = half a box of damage
    // 2 = one full box of damage
    int accumulatedDamage;

    public void TakeHit(Ball ball)
    {
        if (ball == null || control == null)
            return;

        if (!control.IsRunning)
            return;

        if (Time.time < safeUntil)
            return;

        safeUntil = Time.time + hitProtectionTime;

        // Successful attack
        if (control.attackReady)
        {
            ball.DestroyByAttack();

            control.SpendAttack();

            return;
        }

        // Normal damage
        int damage = ball.IsSmall ? 1 : 2;

        accumulatedDamage += damage;

        while (accumulatedDamage >= 2 &&
               control.IsRunning)
        {
            accumulatedDamage -= 2;

            control.RemoveLast();
        }
    }
}