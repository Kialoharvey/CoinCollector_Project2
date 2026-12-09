"""Cloud Run API for the Coin Collector Adventure leaderboard."""

import re
from typing import Optional

import firebase_admin
from fastapi import Depends, FastAPI, Header, HTTPException, Query
from fastapi.middleware.cors import CORSMiddleware
from firebase_admin import auth, credentials
from google.cloud import firestore
from pydantic import BaseModel, Field


app = FastAPI(title="Coin Collector Leaderboard API", version="1.0.0")
app.add_middleware(
    CORSMiddleware,
    allow_origins=["*"],
    allow_methods=["GET", "POST", "OPTIONS"],
    allow_headers=["Authorization", "Content-Type"],
)

_db = None
GAME_ID_PATTERN = re.compile(r"^[a-z0-9][a-z0-9_-]{0,63}$")
DISPLAY_NAME_PATTERN = re.compile(r"^[\w -]{1,24}$", re.UNICODE)


class ScoreSubmission(BaseModel):
    gameId: str = Field(min_length=1, max_length=64)
    score: int = Field(ge=0, le=1_000_000_000)


class NameSubmission(BaseModel):
    gameId: str = Field(min_length=1, max_length=64)
    displayName: str = Field(min_length=1, max_length=24)


def validate_game_id(game_id: str) -> str:
    if not GAME_ID_PATTERN.fullmatch(game_id):
        raise HTTPException(status_code=400, detail="Invalid gameId")
    return game_id


def clean_display_name(display_name: str) -> str:
    cleaned = " ".join(display_name.strip().split())
    if not cleaned or not DISPLAY_NAME_PATTERN.fullmatch(cleaned):
        raise HTTPException(
            status_code=400,
            detail="Display name must be 1–24 letters, numbers, spaces, underscores, or hyphens",
        )
    return cleaned


def qualifies_for_top_five(score: int, user_id: str, top_docs: list) -> bool:
    """Return whether a candidate keeps or enters the current public top five."""
    if any(document.id == user_id for document in top_docs):
        return True
    if len(top_docs) < 5:
        return True
    lowest_score = min(int(document.get("score") or 0) for document in top_docs)
    return score > lowest_score


def get_firestore_client():
    global _db
    if _db is None:
        if not firebase_admin._apps:
            firebase_admin.initialize_app(credentials.ApplicationDefault())
        _db = firestore.Client()
    return _db


def verify_token(authorization: Optional[str] = Header(default=None)) -> str:
    if not authorization or not authorization.startswith("Bearer "):
        raise HTTPException(status_code=401, detail="Bearer token required")
    token = authorization[len("Bearer "):].strip()
    if not token:
        raise HTTPException(status_code=401, detail="Bearer token required")
    try:
        decoded = auth.verify_id_token(token)
        return decoded["uid"]
    except Exception as error:
        raise HTTPException(status_code=401, detail="Invalid or expired Firebase ID token") from error


@app.get("/healthz")
def health_check():
    return {"status": "ok"}


@app.get("/leaderboard/{game_id}")
def get_leaderboard(game_id: str, limit: int = Query(default=5, ge=1, le=20)):
    safe_game_id = validate_game_id(game_id)
    scores = (
        get_firestore_client()
        .collection("games")
        .document(safe_game_id)
        .collection("scores")
        .order_by("score", direction=firestore.Query.DESCENDING)
        .limit(limit)
        .stream()
    )
    return [
        {
            "displayName": document.get("displayName") or "Anonymous",
            "score": int(document.get("score") or 0),
        }
        for document in scores
    ]


@app.post("/submitScore")
def submit_score(submission: ScoreSubmission, user_id: str = Depends(verify_token)):
    game_id = validate_game_id(submission.gameId)
    db = get_firestore_client()
    scores_ref = db.collection("games").document(game_id).collection("scores")
    user_score_ref = scores_ref.document(user_id)
    top_query = scores_ref.order_by("score", direction=firestore.Query.DESCENDING).limit(5)
    transaction = db.transaction()

    @firestore.transactional
    def update_score(transaction):
        existing_snapshot = user_score_ref.get(transaction=transaction)
        existing_data = existing_snapshot.to_dict() or {} if existing_snapshot.exists else {}
        best_score = max(int(existing_data.get("score") or 0), submission.score)
        top_docs = list(transaction.get(top_query))

        if not qualifies_for_top_five(best_score, user_id, top_docs):
            return False, best_score

        transaction.set(
            user_score_ref,
            {
                "score": best_score,
                "displayName": existing_data.get("displayName") or "Anonymous",
                "timestamp": firestore.SERVER_TIMESTAMP,
            },
            merge=True,
        )
        return True, best_score

    in_top_five, best_score = update_score(transaction)
    return {"inTop5": in_top_five, "bestScore": best_score}


@app.post("/setDisplayName")
def set_display_name(submission: NameSubmission, user_id: str = Depends(verify_token)):
    game_id = validate_game_id(submission.gameId)
    display_name = clean_display_name(submission.displayName)
    score_ref = (
        get_firestore_client()
        .collection("games")
        .document(game_id)
        .collection("scores")
        .document(user_id)
    )
    score_snapshot = score_ref.get()
    if not score_snapshot.exists:
        raise HTTPException(status_code=404, detail="Submit a qualifying score before setting a name")
    score_ref.set({"displayName": display_name}, merge=True)
    return {"success": True}
