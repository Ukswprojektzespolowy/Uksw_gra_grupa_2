using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>Typy aktywnych efektów nakładanych na gracza.</summary>
public enum PlayerEffectType
{
    Ducking
}

/// <summary>Definicja danych przeszkody oraz efektów chroniących przed przegraną.</summary>
[CreateAssetMenu(fileName = "NewObstacleData", menuName = "Runner/Obstacle Data")]
public class ObstacleData : ScriptableObject
{
    [Tooltip("Opcjonalna nazwa przeszkody do debugowania/UI")]
    public string obstacleName;

    [Tooltip("Czy kolizja powoduje przegraną, gdy gracz nie ma żadnego chroniącego efektu")]
    public bool causesDefeat = true;

    [Tooltip("Lista efektów gracza, które pozwalają uniknąć przegranej przy tej przeszkodzie")]
    public List<PlayerEffectType> negatedByEffects = new List<PlayerEffectType>();

    /// <summary>Sprawdza, czy podany zbiór aktywnych efektów neguje przegraną na tej przeszkodzie.</summary>
    public bool IsDefeatNegated(IReadOnlyCollection<PlayerEffectType> activeEffects)
    {
        if (!causesDefeat)
        {
            return true;
        }

        if (activeEffects == null || negatedByEffects == null || negatedByEffects.Count == 0)
        {
            return false;
        }

        foreach (PlayerEffectType effect in negatedByEffects)
        {
            if (activeEffects.Contains(effect))
            {
                return true;
            }
        }

        return false;
    }
}