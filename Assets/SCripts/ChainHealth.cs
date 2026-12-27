using UnityEngine;
using UnityEngine.SceneManagement;

public class ChainHealth : MonoBehaviour
{
    public GameObject[] tail;   // Box4, Box3, Box2
    int hits;
    float safeUntil;

    public void TakeHit()
    {
        if (hits >= tail.Length || Time.time < safeUntil) return;

        Destroy(tail[hits]);
        hits++;
        safeUntil = Time.time + 1f;

        if (hits == tail.Length) Invoke(nameof(Restart), 1f);
    }

    void Restart()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}