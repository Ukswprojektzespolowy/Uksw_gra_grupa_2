using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;

/// <summary>Generuje początkowe i kolejne losowe segmenty trasy z przypisanych prefabrykatów.</summary>
public class MapGenerator : MonoBehaviour
{
    [Header("Road Segments")]
    public List<GameObject> segmentPrefabs = new List<GameObject>();

    [Header("Spawn Placement")]
    public Vector3 spawnPoint;
    [Header("Start placements")]
    public List<Vector3> startPlacements;

/// <summary>Tworzy początkowe segmenty trasy przy starcie komponentu.</summary>
    public void Start()
    {
        //Temporary. should be called later after leaving main menu
        SpawnInitialSegments();
    }

/// <summary>Spawnuje losowe segmenty trasy na pozycjach zdefiniowanych w <see cref="startPlacements"/>.</summary>
    private void SpawnInitialSegments()
    {
        foreach(Vector3 pos in startPlacements)
        {
            GameObject prefab = GetRandomSegment();
            if (prefab == null)
            {
                Debug.LogWarning("Error spawning start segments");
                return;
            }

            Instantiate(prefab, pos, Quaternion.identity);
        }
    }

/// <summary>Losuje i zwraca poprawny prefabrykat segmentu z <see cref="segmentPrefabs"/>.</summary>
    private GameObject GetRandomSegment()
    {
        if (segmentPrefabs == null || segmentPrefabs.Count == 0)
        {
            Debug.LogWarning("[MapGenerator] No segment prefabs assigned.");
            return null;
        }

        int index = Random.Range(0, segmentPrefabs.Count);
        GameObject prefab = segmentPrefabs[index];
        if (prefab == null)
        {
            Debug.LogWarning($"[MapGenerator] Segment prefab at index {index} is null.");
            return null;
        }

        return prefab;
    }

/// <summary>Spawnuje losowy segment trasy w punkcie <see cref="spawnPoint"/>.</summary>
    public void spawnSegment()
    {
        GameObject prefab = GetRandomSegment();
        if (prefab == null)
        {
            return;
        }

        Instantiate(prefab, spawnPoint, Quaternion.identity);
    }
}