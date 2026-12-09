using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// Firebase anonymous identity and HTTPS client for the Cloud Run leaderboard API.
/// If the service is not configured or reachable, the game's local score system keeps working.
/// </summary>
public class LeaderboardManager : MonoBehaviour
{
    [Serializable]
    public class LeaderboardEntry
    {
        public string displayName;
        public int score;
    }

    [Serializable]
    private class AuthResponse
    {
        public string idToken;
        public string refreshToken;
        public string id_token;
        public string refresh_token;
        public string localId;
        public string user_id;
        public string expiresIn;
        public string expires_in;
    }

    [Serializable]
    private class FirebaseErrorResponse
    {
        public FirebaseError error;
    }

    [Serializable]
    private class FirebaseError
    {
        public string message;
    }

    [Serializable]
    private class SubmitResponse
    {
        public bool inTop5;
        public int bestScore;
    }

    [Serializable]
    private class EntryArray
    {
        public LeaderboardEntry[] items;
    }

    [Serializable]
    private class ScorePayload
    {
        public string gameId;
        public int score;
    }

    [Serializable]
    private class NamePayload
    {
        public string gameId;
        public string displayName;
    }

    private const string RefreshTokenKey = "CoinCollector.Leaderboard.RefreshToken";
    private const string UserIdKey = "CoinCollector.Leaderboard.UserId";
    private const string DisplayNameKey = "CoinCollector.Leaderboard.DisplayName";
    private const string SignUpUrl = "https://identitytoolkit.googleapis.com/v1/accounts:signUp?key=";
    private const string RefreshUrl = "https://securetoken.googleapis.com/v1/token?key=";

    public static LeaderboardManager Instance { get; private set; }

    private LeaderboardConfig config;
    private string idToken;
    private float idTokenExpiresAt;
    private bool authReady;
    private bool authInProgress;

    public bool IsConfigured
    {
        get
        {
            return config != null &&
                !string.IsNullOrWhiteSpace(config.apiUrl) &&
                !string.IsNullOrWhiteSpace(config.firebaseWebApiKey) &&
                config.apiUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase);
        }
    }

    public string SavedDisplayName => PlayerPrefs.GetString(DisplayNameKey, string.Empty);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void CreateBeforeFirstScene()
    {
        if (Instance == null)
        {
            GameObject managerObject = new GameObject("LeaderboardManager");
            managerObject.AddComponent<LeaderboardManager>();
        }
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        config = Resources.Load<LeaderboardConfig>("LeaderboardConfig");

        if (IsConfigured)
        {
            StartCoroutine(Authenticate(true));
        }
        else
        {
            Debug.Log("Cloud leaderboard is not configured. Local high scores remain available.");
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public void FetchTopScores(Action<List<LeaderboardEntry>, string> completed)
    {
        if (!IsConfigured)
        {
            completed?.Invoke(new List<LeaderboardEntry>(), "Online leaderboard is not configured.");
            return;
        }

        StartCoroutine(FetchTopScoresRoutine(completed));
    }

    public void SubmitScore(int score, Action<bool, string> completed)
    {
        if (!IsConfigured)
        {
            completed?.Invoke(false, "Online leaderboard is not configured.");
            return;
        }

        StartCoroutine(SubmitScoreRoutine(Mathf.Max(0, score), completed));
    }

    public void SetDisplayName(string displayName, Action<bool, string> completed)
    {
        string safeName = (displayName ?? string.Empty).Trim();
        if (safeName.Length < 1 || safeName.Length > 24 || safeName.IndexOfAny(new[] { '<', '>', '\n', '\r' }) >= 0)
        {
            completed?.Invoke(false, "Use a name of 1–24 characters without angle brackets.");
            return;
        }

        if (!IsConfigured)
        {
            completed?.Invoke(false, "Online leaderboard is not configured.");
            return;
        }

        StartCoroutine(SetDisplayNameRoutine(safeName, completed));
    }

    private IEnumerator FetchTopScoresRoutine(Action<List<LeaderboardEntry>, string> completed)
    {
        string url = ApiBaseUrl + "/leaderboard/" + UnityWebRequest.EscapeURL(GameId) + "?limit=5";
        using (UnityWebRequest request = UnityWebRequest.Get(url))
        {
            request.timeout = 12;
            yield return request.SendWebRequest();
            if (request.result != UnityWebRequest.Result.Success)
            {
                completed?.Invoke(new List<LeaderboardEntry>(), "Could not load online scores.");
                yield break;
            }

            string wrappedJson = "{\"items\":" + request.downloadHandler.text + "}";
            EntryArray response = JsonUtility.FromJson<EntryArray>(wrappedJson);
            List<LeaderboardEntry> entries = response != null && response.items != null
                ? new List<LeaderboardEntry>(response.items)
                : new List<LeaderboardEntry>();
            completed?.Invoke(entries, string.Empty);
        }
    }

    private IEnumerator SubmitScoreRoutine(int score, Action<bool, string> completed)
    {
        yield return EnsureFreshToken();
        if (!authReady || string.IsNullOrEmpty(idToken))
        {
            completed?.Invoke(false, "Could not sign in to the online leaderboard.");
            yield break;
        }

        ScorePayload payload = new ScorePayload { gameId = GameId, score = score };
        using (UnityWebRequest request = CreateJsonRequest(ApiBaseUrl + "/submitScore", JsonUtility.ToJson(payload)))
        {
            request.SetRequestHeader("Authorization", "Bearer " + idToken);
            request.timeout = 12;
            yield return request.SendWebRequest();
            if (request.result != UnityWebRequest.Result.Success)
            {
                completed?.Invoke(false, "Could not submit the score. Check the online service connection.");
                yield break;
            }

            SubmitResponse response = JsonUtility.FromJson<SubmitResponse>(request.downloadHandler.text);
            completed?.Invoke(response != null && response.inTop5, string.Empty);
        }
    }

    private IEnumerator SetDisplayNameRoutine(string displayName, Action<bool, string> completed)
    {
        yield return EnsureFreshToken();
        if (!authReady || string.IsNullOrEmpty(idToken))
        {
            completed?.Invoke(false, "Could not sign in to the online leaderboard.");
            yield break;
        }

        NamePayload payload = new NamePayload { gameId = GameId, displayName = displayName };
        using (UnityWebRequest request = CreateJsonRequest(ApiBaseUrl + "/setDisplayName", JsonUtility.ToJson(payload)))
        {
            request.SetRequestHeader("Authorization", "Bearer " + idToken);
            request.timeout = 12;
            yield return request.SendWebRequest();
            if (request.result != UnityWebRequest.Result.Success)
            {
                completed?.Invoke(false, "Could not save that display name.");
                yield break;
            }

            PlayerPrefs.SetString(DisplayNameKey, displayName);
            PlayerPrefs.Save();
            completed?.Invoke(true, "Display name saved.");
        }
    }

    private IEnumerator EnsureFreshToken()
    {
        if (authReady && Time.realtimeSinceStartup < idTokenExpiresAt - 60f)
        {
            yield break;
        }

        if (authInProgress)
        {
            float waitUntil = Time.realtimeSinceStartup + 15f;
            while (authInProgress && Time.realtimeSinceStartup < waitUntil)
            {
                yield return null;
            }

            if (authReady && Time.realtimeSinceStartup < idTokenExpiresAt - 60f)
            {
                yield break;
            }
        }

        yield return Authenticate(true);
    }

    private IEnumerator Authenticate(bool allowSignUp)
    {
        if (authInProgress)
        {
            float waitUntil = Time.realtimeSinceStartup + 15f;
            while (authInProgress && Time.realtimeSinceStartup < waitUntil)
            {
                yield return null;
            }
            yield break;
        }

        authInProgress = true;
        authReady = false;

        string refreshToken = PlayerPrefs.GetString(RefreshTokenKey, string.Empty);
        if (!string.IsNullOrEmpty(refreshToken))
        {
            WWWForm refreshForm = new WWWForm();
            refreshForm.AddField("grant_type", "refresh_token");
            refreshForm.AddField("refresh_token", refreshToken);
            using (UnityWebRequest request = UnityWebRequest.Post(RefreshUrl + UnityWebRequest.EscapeURL(config.firebaseWebApiKey), refreshForm))
            {
                request.timeout = 12;
                yield return request.SendWebRequest();
                if (request.result == UnityWebRequest.Result.Success)
                {
                    AcceptAuthResponse(request.downloadHandler.text);
                }
                else if (IsInvalidRefreshToken(request.downloadHandler.text))
                {
                    PlayerPrefs.DeleteKey(RefreshTokenKey);
                    PlayerPrefs.DeleteKey(UserIdKey);
                    PlayerPrefs.Save();
                }
            }
        }

        if (!authReady && allowSignUp && string.IsNullOrEmpty(PlayerPrefs.GetString(RefreshTokenKey, string.Empty)))
        {
            const string signUpBody = "{\"returnSecureToken\":true}";
            using (UnityWebRequest request = CreateJsonRequest(SignUpUrl + UnityWebRequest.EscapeURL(config.firebaseWebApiKey), signUpBody))
            {
                request.timeout = 12;
                yield return request.SendWebRequest();
                if (request.result == UnityWebRequest.Result.Success)
                {
                    AcceptAuthResponse(request.downloadHandler.text);
                }
                else
                {
                    Debug.LogWarning("Anonymous leaderboard sign-in failed: " + request.error);
                }
            }
        }

        authInProgress = false;
    }

    private void AcceptAuthResponse(string json)
    {
        AuthResponse response = JsonUtility.FromJson<AuthResponse>(json);
        if (response == null)
        {
            return;
        }

        idToken = !string.IsNullOrEmpty(response.idToken) ? response.idToken : response.id_token;
        string receivedRefreshToken = !string.IsNullOrEmpty(response.refreshToken)
            ? response.refreshToken
            : response.refresh_token;
        if (string.IsNullOrEmpty(idToken) || string.IsNullOrEmpty(receivedRefreshToken))
        {
            return;
        }

        authReady = true;
        float expiresIn;
        string expiryText = !string.IsNullOrEmpty(response.expiresIn) ? response.expiresIn : response.expires_in;
        if (!float.TryParse(expiryText, out expiresIn))
        {
            expiresIn = 3600f;
        }
        idTokenExpiresAt = Time.realtimeSinceStartup + Mathf.Max(60f, expiresIn);
        PlayerPrefs.SetString(RefreshTokenKey, receivedRefreshToken);

        string userId = !string.IsNullOrEmpty(response.localId) ? response.localId : response.user_id;
        if (!string.IsNullOrEmpty(userId))
        {
            PlayerPrefs.SetString(UserIdKey, userId);
        }
        PlayerPrefs.Save();
    }

    private static bool IsInvalidRefreshToken(string responseJson)
    {
        if (string.IsNullOrEmpty(responseJson))
        {
            return false;
        }

        FirebaseErrorResponse response = JsonUtility.FromJson<FirebaseErrorResponse>(responseJson);
        string message = response != null && response.error != null ? response.error.message : string.Empty;
        return message == "INVALID_REFRESH_TOKEN" || message == "TOKEN_EXPIRED" || message == "USER_NOT_FOUND";
    }

    private UnityWebRequest CreateJsonRequest(string url, string json)
    {
        UnityWebRequest request = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST);
        request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
        request.downloadHandler = new DownloadHandlerBuffer();
        request.SetRequestHeader("Content-Type", "application/json");
        return request;
    }

    private string ApiBaseUrl => config.apiUrl.TrimEnd('/');
    private string GameId => string.IsNullOrWhiteSpace(config.gameId) ? "coin-collector-adventure" : config.gameId.Trim();
}
