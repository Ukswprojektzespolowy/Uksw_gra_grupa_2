using UnityEngine;

/// <summary>Komponent przeszkody na planszy przechowujący konfigurację <see cref="ObstacleData"/>.</summary>
public class Obstacle : MonoBehaviour
{
    [Tooltip("Asset ScriptableObject definiujący zachowanie przeszkody")]
    public ObstacleData data;
}