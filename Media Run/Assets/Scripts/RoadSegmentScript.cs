using UnityEngine;

public class RoadSegmentScript : MonoBehaviour
{

    private float speed = 6f;

    private void Update()
    {
        transform.position += Vector3.forward * (speed * Time.deltaTime);
        if (transform.position.z > 20)
        {
            Destroy(gameObject);
        }
    }
}