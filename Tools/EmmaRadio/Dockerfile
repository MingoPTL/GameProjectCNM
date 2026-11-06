FROM python:3.11-slim
WORKDIR /radio
RUN pip install --no-cache-dir numpy==1.26.4 onnxruntime==1.20.1 tokenizers==0.20.3 fastapi==0.115.12 uvicorn==0.34.2
COPY radio.py .
RUN python radio.py download
USER 65534
CMD ["uvicorn","radio:app","--host","0.0.0.0","--port","8017"]
