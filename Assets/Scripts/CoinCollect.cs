using UnityEngine;

public class CoinCollect : MonoBehaviour
{
    public GameObject coinCollectEffect;
    public AudioClip coinCollectSound;

    private void OnTriggerEnter(Collider other)
    {
        if (other.gameObject.name == "Player")
        {
            ScoreManager scoreManager =
                FindFirstObjectByType<ScoreManager>();

            if (scoreManager != null)
            {
                scoreManager.AddScore();
            }

            // Create golden sparkles when collecting a coin
            if (coinCollectEffect != null)
            {
                GameObject effect = Instantiate(
                    coinCollectEffect,
                    transform.position,
                    Quaternion.identity
                );

                ParticleSystem particles =
                    effect.GetComponent<ParticleSystem>();

                if (particles != null)
                {
                    particles.Play();
                }

                Destroy(effect, 2f);
            }

            // Play the coin collection sound
            if (coinCollectSound != null)
            {
                AudioSource.PlayClipAtPoint(
                    coinCollectSound,
                    transform.position,
                    0.7f * PlayerPreferences.SoundVolume
                );
            }

            Debug.Log("Coin collected!");

            // Make the coin disappear and respawn
            CoinRespawn coinRespawn =
                GetComponent<CoinRespawn>();

            if (coinRespawn != null)
            {
                coinRespawn.RespawnCoin();
            }
        }
    }
}
