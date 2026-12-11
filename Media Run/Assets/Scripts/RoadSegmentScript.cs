using UnityEngine;

/// <summary>Przesuwa segment trasy wzdłuż osi Z i usuwa go po przekroczeniu ustalonej granicy.</summary>
public class RoadSegmentScript : MonoBehaviour
{

    private float speed = 6f;

/// <summary>Przesuwa segment w każdej klatce i niszczy go po osiągnięciu pozycji Z większej niż 20.</summary>
    private void Update()
    {
        transform.position += Vector3.forward * (speed * Time.deltaTime);
        if (transform.position.z > 20)
        {
            Destroy(gameObject);
        }
    }
}