"""Multilingual sentence embeddings, masked mean pooling and cosine retrieval."""
import sys
from pathlib import Path
from urllib.request import urlretrieve

REPO = "Xenova/paraphrase-multilingual-MiniLM-L12-v2"
if __name__ == "__main__" and sys.argv[1:] == ["download"]:
    revision = "2c4055b12046f11709e9df2c122e59ffbdc2f900"
    for remote, local in [("tokenizer.json", "tokenizer.json"), ("onnx/model_quantized.onnx", "encoder.onnx")]:
        urlretrieve(f"https://huggingface.co/{REPO}/resolve/{revision}/{remote}", local)
    Path("revision.txt").write_text(revision)
    sys.exit()

import numpy as np
import onnxruntime as ort
from tokenizers import Tokenizer
from fastapi import FastAPI
from pydantic import BaseModel, Field

tokenizer = Tokenizer.from_file("tokenizer.json")
tokenizer.enable_truncation(max_length=96)
tokenizer.enable_padding(pad_id=1, pad_token="<pad>")
session = ort.InferenceSession("encoder.onnx", providers=["CPUExecutionProvider"])

def encode(texts):
    batch = tokenizer.encode_batch(texts)
    arrays = {k: np.array([getattr(row, field) for row in batch], dtype=np.int64)
              for k, field in [("input_ids","ids"),("attention_mask","attention_mask"),("token_type_ids","type_ids")]}
    states = session.run(None, {x.name: arrays[x.name] for x in session.get_inputs()})[0]
    pooled = (states * arrays["attention_mask"][:,:,None]).sum(1)
    return pooled / np.maximum(np.linalg.norm(pooled, axis=1, keepdims=True), 1e-8)

examples = {"route":["Where do I go next?", "Em chỉ đường đến phòng thí nghiệm được không?", "How do I activate the radio relay?"],
            "combat":["How do I survive the spider?", "Làm sao đánh bại con quái giữ cửa?", "How do I dodge the antlered boss?", "What should I do when an enemy spits acid?", "Em ơi, né mưa axit kiểu gì?"],
            "emma":["Emma, are you hurt? Where are you trapped?", "Em có an toàn không?", "How do I release my sister?"],
            "soldiers":["What happened to the soldiers?", "Tiểu đội của anh đâu rồi?", "Did anyone survive the plane crash?"]}
labels = [label for label, group in examples.items() for _ in group]
reference = encode([s for group in examples.values() for s in group])
app = FastAPI(title="B-17 Emma radio")
class Call(BaseModel):
    question: str = Field(min_length=1,max_length=300)
@app.get("/health")
def health():
    return {"model":REPO,"revision":Path("revision.txt").read_text()}
@app.post("/radio")
def receive(call: Call):
    scores = reference @ encode([call.question])[0]
    best = int(np.argmax(scores))
    return {"intent":labels[best] if scores[best] >= .36 else "clarify","similarity":float(scores[best])}
