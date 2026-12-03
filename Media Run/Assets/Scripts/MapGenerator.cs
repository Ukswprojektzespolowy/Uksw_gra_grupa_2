using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;

public class MapGenerator : MonoBehaviour
{
    [Header("Road Segments")]
    public List<GameObject> segmentPrefabs = new List<GameObject>();

    [Header("Spawn Placement")]
    public Vector3 spawnPoint;
    [Header("Start placements")]
    public List<Vector3> startPlacements;

    public void Start()
    {
        //Temporary. should be called later after leaving main menu
        SpawnInitialSegments();
    }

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