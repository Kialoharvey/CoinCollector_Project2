# Coin Collector Adventure Cloud Leaderboard

This folder contains the FastAPI service for the Unity cloud leaderboard assignment. Unity submits campaign end scores using a Firebase anonymous-auth ID token. The API verifies the token with Firebase Admin, stores each player's best qualifying score in Firestore, and returns the public top five.

The Unity integration is optional until cloud setup is complete. Local high scores continue to work when the API URL or Firebase Web API key is blank or the service is unavailable.

## Google Cloud and Firebase setup

Use the Google Cloud project already associated with the game. The class brief specifically requires the `environment=development` project tag. Cloud resources, Firebase billing confirmation, and deployment are not created by this local project change; complete these steps in the account you own and confirm any billing prompts yourself.

1. In Google Cloud Console, open **Manage Resources**, edit the game project tags, and add `environment` = `development`.
2. Open Cloud Shell and set the actual project ID:

   ```bash
   gcloud config set project YOUR_PROJECT_ID
   ```

3. Enable the APIs used by Cloud Run, Firebase anonymous sign-in, Firestore, and source deployment:

   ```bash
   gcloud services enable \
     run.googleapis.com \
     firestore.googleapis.com \
     cloudbuild.googleapis.com \
     iam.googleapis.com \
     artifactregistry.googleapis.com \
     identitytoolkit.googleapis.com \
     firebase.googleapis.com
   ```

4. Create the Firestore Native database in `us-central1` if the project does not already have a Firestore database:

   ```bash
   gcloud firestore databases create --location=us-central1 --type=firestore-native
   ```

   Firestore database location is permanent. Confirm that `us-central1` is appropriate before creating it. If a database already exists, do not create another one.

5. Give the Cloud Run runtime service account Firestore access. The assignment uses the default Compute Engine service account:

   ```bash
   PROJECT_ID="$(gcloud config get-value project)"
   PROJECT_NUMBER="$(gcloud projects describe "$PROJECT_ID" --format='value(projectNumber)')"
   RUNTIME_SA="${PROJECT_NUMBER}-compute@developer.gserviceaccount.com"
   gcloud projects add-iam-policy-binding "$PROJECT_ID" \
     --member="serviceAccount:${RUNTIME_SA}" \
     --role="roles/datastore.user"
   ```

6. In Firebase Console, add Firebase to the same Google Cloud project, enable **Authentication → Anonymous**, and register a Web app named `UnityClient`. Copy its Web API key. The key identifies the Firebase project and is used by the client for anonymous sign-in; never put a service-account JSON key in Unity or this repository. The tutorial asks you to confirm a billing plan. Review the plan and any possible charges before confirming it.

## Deploy from Cloud Shell

Upload this `LeaderboardBackend` folder to Cloud Shell, open a terminal in it, then run:

```bash
gcloud run deploy leaderboard-api \
  --source . \
  --region us-central1 \
  --allow-unauthenticated \
  --service-account="${RUNTIME_SA}"
```

Cloud Run's URL is public so the game can call the read endpoint. Score writes and name changes still require a Firebase ID token that the API verifies. Keep the service account private and grant only the required runtime role. After deployment, copy the HTTPS Service URL.

Check service health:

```bash
curl "YOUR_CLOUD_RUN_URL/healthz"
```

Expected: `{"status":"ok"}`.

## Configure Unity

Open `Assets/Resources/LeaderboardConfig.asset` in Unity and set:

- **Api Url**: the deployed Cloud Run HTTPS URL, with no trailing slash.
- **Firebase Web Api Key**: the Web API key from the registered Firebase app.
- **Game Id**: keep `coin-collector-adventure` to use this game's collection.

The manager signs in anonymously, saves the Firebase refresh token and display name in `PlayerPrefs`, refreshes expired ID tokens, and only sends a score at campaign Game Over or final Victory. This does not replace or clear the local high score. The API stores the player's best score when it is in the top five; a qualifying player can set or update a display name on the end screen.

## Verify the deployed API

Get a Firebase anonymous token (replace the key; do not commit the result):

```bash
curl -X POST "https://identitytoolkit.googleapis.com/v1/accounts:signUp?key=YOUR_WEB_API_KEY" \
  -H "Content-Type: application/json" \
  -d '{"returnSecureToken":true}'
```

Use the returned `idToken` as `YOUR_ID_TOKEN`:

```bash
curl -X POST "YOUR_CLOUD_RUN_URL/submitScore" \
  -H "Authorization: Bearer YOUR_ID_TOKEN" \
  -H "Content-Type: application/json" \
  -d '{"gameId":"coin-collector-adventure","score":500}'
```

When the score qualifies, the response includes `{"inTop5":true,...}`. Set a name:

```bash
curl -X POST "YOUR_CLOUD_RUN_URL/setDisplayName" \
  -H "Authorization: Bearer YOUR_ID_TOKEN" \
  -H "Content-Type: application/json" \
  -d '{"gameId":"coin-collector-adventure","displayName":"Sky Runner"}'
```

Read the public scores:

```bash
curl "YOUR_CLOUD_RUN_URL/leaderboard/coin-collector-adventure?limit=5"
```

The API rejects invalid Firebase tokens, invalid game IDs, unsafe names, out-of-range scores, and requests for more than 20 rows. Scores are user bests; a lower later score cannot overwrite a higher saved score.

## Local checks

With Python and the packages in `requirements.txt` installed:

```bash
python -m unittest discover -s tests -v
python -m py_compile main.py
```

The unit tests cover top-five qualification, cutoff ties, retaining an existing player's placement, and input validation. Cloud integration still requires the Google Cloud/Firebase setup above.
