FROM python:3.11-slim
WORKDIR /srv
RUN pip install --no-cache-dir fastapi==0.115.12 uvicorn==0.34.2 httpx==0.28.1
COPY web_rooms.py .
COPY game ./game
COPY web-data.sha256 .
RUN cat game/Build/Web.data.gz.part-* > game/Build/Web.data.gz \
    && sha256sum -c web-data.sha256 \
    && rm game/Build/Web.data.gz.part-*
ENV GAME_WEB_DIR=/srv/game
USER 65534
CMD ["sh", "-ec", ": \"${EMMA_SERVICE:?Set EMMA_SERVICE to the private cloud Emma service URL}\"; exec uvicorn web_rooms:app --host 0.0.0.0 --port \"${PORT:-10000}\" --workers 1 --no-access-log"]
