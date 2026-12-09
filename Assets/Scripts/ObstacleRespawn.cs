using UnityEngine;
using System.Collections;

public class ObstacleRespawn : MonoBehaviour
{
    public float respawnDelay = 2f;

    public float minX = -8f;
    public float maxX = 8f;
    public float minZ = -8f;
    public float maxZ = 8f;

    private Renderer obstacleRenderer;
    private Collider obstacleCollider;

    void Start()
    {
        obstacleRenderer = GetComponent<Renderer>();
        obstacleCollider = GetComponent<Collider>();
    }

    public void RespawnObstacle()
    {
        StartCoroutine(Respawn());
    }

    IEnumerator Respawn()
    {
        obstacleRenderer.enabled = false;
        obstacleCollider.enabled = false;

        yield return new WaitForSeconds(respawnDelay);

        float randomX = Random.Range(minX, maxX);
        float randomZ = Random.Range(minZ, maxZ);

        transform.position = new Vector3(
            randomX,
            transform.position.y,
            randomZ
        );

        obstacleRenderer.enabled = true;
        obstacleCollider.enabled = true;
    }
}