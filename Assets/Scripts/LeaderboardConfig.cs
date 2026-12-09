using UnityEngine;

/// <summary>
/// Public client configuration for the optional cloud leaderboard.
/// The Firebase Web API key identifies the Firebase project; it is not a server credential.
/// Never put a service-account key or other private credential in this asset.
/// </summary>
[CreateAssetMenu(fileName = "LeaderboardConfig", menuName = "Coin Collector/Leaderboard Config")]
public class LeaderboardConfig : ScriptableObject
{
    [Tooltip("HTTPS base URL of the deployed leaderboard API, without a trailing slash.")]
    public string apiUrl = string.Empty;

    [Tooltip("Firebase project's Web API key. This key is intended for client applications.")]
    public string firebaseWebApiKey = string.Empty;

    [Tooltip("Stable identifier used to separate this game's scores from other games.")]
    public string gameId = "coin-collector-adventure";
}
