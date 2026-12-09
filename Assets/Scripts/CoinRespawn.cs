using UnityEngine;
using System.Collections;

public class CoinRespawn : MonoBehaviour
{
    public float respawnDelay = 2f;

    public float minX = -13f;
    public float maxX = 13f;
    public float minZ = -13f;
    public float maxZ = 13f;

    private Renderer coinRenderer;
    private Collider coinCollider;

    void Start()
    {
        coinRenderer = GetComponent<Renderer>();
        coinCollider = GetComponent<Collider>();
    }

    public void RespawnCoin()
    {
        StartCoroutine(Respawn());
    }

    IEnumerator Respawn()
    {
        coinRenderer.enabled = false;
        coinCollider.enabled = false;

        yield return new WaitForSeconds(respawnDelay);

        float randomX = Random.Range(minX, maxX);
        float randomZ = Random.Range(minZ, maxZ);

        transform.position = new Vector3(
            randomX,
            transform.position.y,
            randomZ
        );

        coinRenderer.enabled = true;
        coinCollider.enabled = true;
    }
}