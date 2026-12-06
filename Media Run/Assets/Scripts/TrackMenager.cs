using UnityEngine;
using System.Collections.Generic;

public class TrackManager : MonoBehaviour
{
    public Transform player;
    public GameObject groundPrefab;
    public GameObject obstaclePrefab;

    public float segmentLength = 40f;
    public float spawnAhead = 100f;

    private float nextZ = -10f;

    private Queue<GameObject> segments =
        new Queue<GameObject>();

    void Update()
    {
        if (player == null) return;

        while (nextZ < player.position.z + spawnAhead)
        {
            SpawnSegment();
        }

        while (segments.Count > 0 &&
            segments.Peek().transform.position.z
            + segmentLength < player.position.z - 25f)
        {
            Destroy(segments.Dequeue());
        }
    }

    void SpawnSegment()
    {
        GameObject segment = new GameObject("TrackSegment");

        segment.transform.position =
            new Vector3(0, 0, nextZ);

        Instantiate(
            groundPrefab,
            new Vector3(
                0, -0.5f, nextZ + segmentLength / 2
            ),
            Quaternion.identity,
            segment.transform
        );

        // Pierwszy fragment bez przeszkód.
        if (nextZ > 0)
        {
            int lane = Random.Range(-1, 2);

            Instantiate(
                obstaclePrefab,
                new Vector3(
                    lane * 3f, 0.5f, nextZ + 20f
                ),
                Quaternion.identity,
                segment.transform
            );
        }

        segments.Enqueue(segment);
        nextZ += segmentLength;
    }
}