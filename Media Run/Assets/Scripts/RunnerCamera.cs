using UnityEngine;

public class RunnerCamera : MonoBehaviour
{
    public Transform player;

    public Vector3 offset = new Vector3(0, 5, -8);

    public float smoothSpeed = 8f;

    void LateUpdate()
    {
        if (player == null) return;

        Vector3 targetPosition = player.position + offset;

        transform.position = Vector3.Lerp(
            transform.position,
            targetPosition,
            1f - Mathf.Exp(-smoothSpeed * Time.deltaTime)
        );

        transform.LookAt(player.position + Vector3.forward * 5f);
    }
}