using UnityEngine;

public class RunTimer : MonoBehaviour
{
    public ChainControl control;
    float time, best;

    void Start()
    {
        best = PlayerPrefs.GetFloat("best", 0);
    }

    void Update()
    {
        if (control.boxes.Count > 1) time += Time.deltaTime;

        if (time > best)
        {
            best = time;
            PlayerPrefs.SetFloat("best", best);
        }
    }

    void OnGUI()
    {
        GUIStyle style = new GUIStyle(GUI.skin.label) { fontSize = 32 };
        style.normal.textColor = Color.white;

        GUI.Label(new Rect(20, 15, 500, 45), "Time: " + time.ToString("F1"), style);
        GUI.Label(new Rect(20, 55, 500, 45), "Best: " + best.ToString("F1"), style);

        if (control.StickTimeLeft > 0)
            GUI.Label(new Rect(20, 95, 500, 45), "New box in: " + control.StickTimeLeft.ToString("F1"), style);
        else if (time == 0)
            GUI.Label(new Rect(20, 95, 500, 45), "Left click to start", style);
    }
}