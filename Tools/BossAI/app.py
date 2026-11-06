"""Inference only: absent weights must never masquerade as a trained model."""
from pathlib import Path
import math
import torch
from fastapi import FastAPI, HTTPException
from pydantic import BaseModel, Field

app = FastAPI(title="Bloodwood Boss Behaviour", version="0.1")
MODEL = Path("/models/behaviour.pt")
LABELS = ["approach", "keep_distance", "stationary", "mixed"]
# Input contract: 40 samples at 5 Hz, each with 6 normalized features.
# distance/30, speed/8, stationary seconds/8, radial velocity/8,
# turn angle/180, shots in sample/5. Clamp each to [-1, 1].
model = torch.jit.load(str(MODEL), map_location="cpu").eval() if MODEL.exists() else None

class Window(BaseModel):
    samples: list[list[float]] = Field(min_length=40, max_length=40)

@app.get("/health")
def health():
    return {"status": "ready" if model is not None else "awaiting_trained_model", "model_ready": model is not None}

@app.post("/predict")
def predict(window: Window):
    if any(len(row) != 6 or any(not math.isfinite(v) or abs(v)>1 for v in row) for row in window.samples):
        raise HTTPException(422, "Expected 40 x 6 finite normalized features")
    if model is None:
        raise HTTPException(503, "No trained model installed; use Unity baseline")
    with torch.inference_mode():
        logits = model(torch.tensor([window.samples], dtype=torch.float32))
        if logits.shape != (1, 4) or not torch.isfinite(logits).all():
            raise HTTPException(500, "Invalid model output")
        probabilities = logits.softmax(-1)[0]
        index = int(probabilities.argmax())
    return {"style": LABELS[index], "confidence": float(probabilities[index]), "source": "trained_model"}
