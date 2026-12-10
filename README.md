# SPM — AI-Rewritten Political Text Detection and Linguistic Analysis

A web application built with **ASP.NET Core MVC** and a **Python FastAPI** microservice to preprocess, analyze, and evaluate Romanian political texts for AI-generated or AI-rewritten content using pre-built detection agents.

## Project Overview

The project focuses on integrating and evaluating pre-built AI detection agents on Romanian political texts rather than training models from scratch. It supports single-text analysis, document uploads (`.txt`, `.docx`, `.pdf`), batch CSV evaluation with per-entity/politician AI percentage averages, methodology alignment checks (Romanian lexical markers, political domain indicators, corpus word-count range of 78–1,569 words, and 7 political topic labels), and UTF-8 (with BOM) CSV export.

## Team & Roles

- **Surdu Corina-Emanuela** — Project Manager (PM)
- **Necșulea Andrei-Mihai** — Scrum Master (SM)
- **Creac-Mare Ana-Maria** — Research / Data Specialist
- **Diaconu Ioana-Denisa** — AI / NLP Specialist
- **Onofrei Alexandru Gabriel** — AI Agent Integration & Evaluation Specialist
- **Mirea Marian-Ilarie** — Software Developer (DEV)

## Pre-Built AI Detection Agents

The FastAPI microservice integrates pre-built Romanian document detection agents hosted on Hugging Face:

- `cristina07a/ro-document-robert-model`

## Architecture & Key Features

- **Frontend & Web Logic (ASP.NET Core MVC):** Text input interface, file extraction (`.txt`, `.docx`, `.pdf`), Chart.js result visualization, methodology validation badges, batch CSV processing (`TextFieldParser`), and UTF-8 BOM CSV export.
- **Agent Microservice (Python + FastAPI):** Exposes the HTTP endpoint (`http://127.0.0.1:8000/predict`) for text classification, handling long texts via chunking and returning confidence scores for human vs. AI classification.
- **Political Corpus Dataset (`corpus_politic_final_200.csv`):** 200 original Romanian political texts across 16 public sources and 13 metadata columns (`text_id`, `source_name`, `source_url`, `publication_date`, `author_or_entity`, `political_affiliation`, `source_category`, `linguistic_style`, `topic`, `word_count`, `title`, `text`, `collection_date`).

## Quick Start

### 1. Start the FastAPI Agent Service

```bash
cd MlService
python -m venv venv
venv\Scripts\activate
pip install fastapi uvicorn transformers torch
uvicorn main:app --host 127.0.0.1 --port 8000
