# Bloodwood adaptive bosses — implementation foundation

PAUSED by user direction: prioritize the B-17 environment and Emma radio route.

Status: API/container scaffold only. Not yet connected to production combat;
no trained weights included. Missing weights return HTTP 503, never fake predictions.

## Windows setup

1. Install Docker Desktop for Windows using its WSL 2 backend:
   https://docs.docker.com/desktop/setup/install/windows-install/
2. Start Docker Desktop, select Linux containers. Kubernetes and GPU are not needed.
3. In PowerShell at this folder: `docker compose up --build -d`.
4. Open http://localhost:8000/docs and GET /health.
5. Without a trained model, expect `awaiting_trained_model`.
6. Stop with `docker compose down`.

## Proposed data and model

Collect independent play sessions before training a small LSTM. A generic pretrained
LSTM is not a trained Bloodwood behaviour classifier. Split by entire session/player,
not adjacent overlapping windows. Compare with a rule baseline and report held-out
macro F1, confusion matrix, inference latency, and tactical gameplay outcomes.

Current API contract: 40 samples / 8 seconds, 6 features documented in app.py.
Future telemetry must separately record damage pressure, successful shot events,
visibility and session labels. Bump the contract before adding model features.
Export validated model as TorchScript to models/behaviour.pt, output [batch,4]
logits in label order approach, keep_distance, stationary, mixed.

## Combat implementation plan

- Explicit baseline/adaptive arena toggle for comparison.
- Gather observations only while simulation runs; reset on death/new encounter.
- Async HTTP, one request at a time, timeout/backoff and expiry of predictions.
- Keep existing cooldowns and animations. Use probabilities only for legal skills.
- Aim lead bounded by travel time and recent observed velocity; lock during windup.
- Sample lateral/intercept navigation positions, validate full NavMesh paths and
  line of sight. Replan slowly to avoid zigzag jitter.
- Sustained actual damage triggers a short lateral reposition with cooldown;
  no cancellation of committed attacks and no instantaneous bullet dodging.
- Spider rain targets escape routes aggressively; no reserved safe corridor
  (updated user preference). Keep collision and navigation constraints valid.
- Never claim the deterministic navigation/aim planner itself is Deep Learning.

Pending: Unity telemetry, model training/evaluation, tactical integration, container
build and in-game tests. Docker was not found on PATH during initial inspection.
