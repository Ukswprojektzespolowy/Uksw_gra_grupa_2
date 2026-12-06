using UnityEngine;

public class RunnerScore : MonoBehaviour
{
    public RunnerPlayer player;

    private float startZ;

    void Start()
    {
        startZ = player.transform.position.z;
    }

    void OnGUI()
    {
        if (player == null) return;

        int score = Mathf.Max(0, Mathf.FloorToInt(
            player.transform.position.z - startZ
        ));

        GUIStyle style = new GUIStyle(GUI.skin.label);
        style.fontSize = 26;
        style.normal.textColor = Color.white;

        GUI.Label(
            new Rect(20, 20, 300, 50),
            "Score: " + score,
            style
        );

        if (player.IsGameOver)
        {
            style.alignment = TextAnchor.MiddleCenter;

            GUI.Label(
                new Rect(
                    0, Screen.height / 2 - 30,
                    Screen.width, 60
                ),
                "GAME OVER - Score: " + score,
                style
            );
        }
    }
}