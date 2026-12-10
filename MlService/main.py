import os

os.environ["HF_HOME"] = r"D:\hf_cache"
os.environ["TF_USE_LEGACY_KERAS"] = "1"

import numpy as np
import tensorflow as tf
from fastapi import FastAPI, HTTPException
from pydantic import BaseModel
from transformers import AutoTokenizer, TFAutoModelForSequenceClassification

MODEL_NAME = "cristina07a/ro-document-robert-model"

app = FastAPI(title="Political AI Detector ML Service")

print(f"Se încarcă modelul {MODEL_NAME}...")
tokenizer = AutoTokenizer.from_pretrained(MODEL_NAME)
model = TFAutoModelForSequenceClassification.from_pretrained(MODEL_NAME)
print("Model încărcat! Etichete:", model.config.id2label)


class AnalyzeRequest(BaseModel):
    text: str


def split_into_chunks(text: str, max_words: int = 300) -> list[str]:
    words = text.split()
    return [
        " ".join(words[i : i + max_words])
        for i in range(0, len(words), max_words)
    ]


@app.post("/predict")
def predict(request: AnalyzeRequest):
    text = request.text.strip()
    if not text:
        raise HTTPException(status_code=400, detail="Textul nu poate fi gol.")

    chunks = split_into_chunks(text, max_words=300)
    total_probs = None

    for chunk in chunks:
        inputs = tokenizer(
            chunk,
            return_tensors="tf",
            truncation=True,
            max_length=512,
            padding=True,
        )
        logits = model(inputs, training=False).logits

        if logits.shape[-1] == 1:
            prob_1 = float(tf.math.sigmoid(logits).numpy()[0][0])
            probs = np.array([1.0 - prob_1, prob_1])
        else:
            probs = tf.nn.softmax(logits, axis=-1).numpy()[0]

        total_probs = probs if total_probs is None else total_probs + probs

    avg_probs = total_probs / len(chunks)
    id2label = model.config.id2label

    scores = {
        str(id2label.get(i, f"LABEL_{i}")): round(float(avg_probs[i]) * 100, 2)
        for i in range(len(avg_probs))
    }

    return {
        "model": MODEL_NAME,
        "chunks_analyzed": len(chunks),
        "scores": scores,
    }
