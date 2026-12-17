# Embarance – Claim Operations Platform (API + local AI)

Embarance is a multi-tenant B2B SaaS platform for insurers' claim operations. A claim file collects documents such as the accident report, vehicle registration, driver's licence, policy and invoices. Embarance reads them, extracts fields such as plate, dates, amounts and policy number, and shows each value with the page and the exact text it was read from. It flags missing documents and values that differ between documents. A person always makes the final call: every field is approved, corrected or rejected, and every inconsistency is confirmed or closed as a false alarm.

This repository contains the **.NET API** and the **Python document processing service**. The web client lives in [embarance-ui](https://github.com/emirlls/embarance-ui).

![Dashboard](.github/assets/dashboard.png)

## Screens

The screenshots use demo data.

| Claim overview | Document review |
|---|---|
| ![Claim overview with sourced incident summary](.github/assets/claim-overview.png) | ![Document viewer with read fields and their confidence](.github/assets/document-review.png) |
| **Inconsistencies between documents** | **Review queue** |
| ![Values that differ between documents, with source quotes](.github/assets/inconsistencies.png) | ![Review queue ordered by severity and SLA](.github/assets/review-queue.png) |

## What it does

- **Claims:** claim files with status, priority, assignee and SLA; tasks, notes, a timeline and a change history.
- **Documents:** upload with file type and size checks, versions, document type classification, text extraction and OCR.
- **Field extraction:** each value comes with its page and quote; values whose quote cannot be found in the text are marked unverified.
- **Checks:** required documents and fields per organization, missing document detection, and rules that compare values across documents.
- **Human review:** approve, correct or reject fields; confirm inconsistencies or close them as false alarms with a reason.
- **Organizations and members:** visitors can open their own organization (a platform setting, on by default). Accounts sign in with a user name or e-mail alone and can belong to several organizations with a role in each: admin, claims manager, claims adjuster, document operator or auditor.
- **Audit:** request log and change history for auditors, with personal values such as national ID numbers masked.
- **Reports:** dashboard of open claims, reviews, missing and failed documents and SLA; a pilot report of processing times and quality rates.
- **Local AI only:** documents are processed on your own server with a local model (Ollama, `qwen3:1.7b` by default). No data is sent to an outside service.

## Tech stack

| Area | Technology |
|---|---|
| API | .NET 10, ABP Framework 10.3, layered modular monolith (DDD) |
| Data | PostgreSQL 17, EF Core, disk-based document storage |
| Identity | OpenIddict, ABP multi-tenancy (organization = tenant), role-based permissions |
| Messaging | RabbitMQ background jobs with retries |
| AI service | Python, FastAPI, Tesseract OCR, Ollama (local LLM) |
| Operations | Docker Compose, health checks, Prometheus metrics, JSON logs, backup and restore scripts |
| Tests | xUnit domain and application tests, pytest for the AI service |

## Quick start

```powershell
Copy-Item .env.example .env   # set POSTGRES_PASSWORD, RABBITMQ_PASSWORD, OPENIDDICT_CERTIFICATE_PASSPHRASE and SEED_ADMIN_PASSWORD
docker compose up -d --build
curl http://127.0.0.1:5090/health/ready
```

The first start downloads the language model, applies the database migrations and creates the platform admin (user name `admin`, password from `SEED_ADMIN_PASSWORD`). Then start the [web client](https://github.com/emirlls/embarance-ui) and open your organization from its sign-up page.

Tests:

```powershell
dotnet test Embarance.slnx
cd ai; python -m pytest
```

## Repository layout

```text
host/Embarance.HttpApi.Host/   single host: identity, multi-tenancy, migrations, seed, health checks
src/Embarance.*                Domain.Shared, Domain, Application(.Contracts), EntityFrameworkCore, HttpApi
test/Embarance.*               TestBase, Domain.Tests, Application.Tests
ai/                            FastAPI document processing service (text, OCR, classification, extraction, summary)
scripts/                       backup, restore, security scan and pilot acceptance scripts
```

All demo and test data is synthetic. `.env` and other secrets are never committed.

## License

[Apache License 2.0](LICENSE)
