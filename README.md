# 🐐 SmartFeeder Platform

[![CI](https://github.com/irfankut-maku/smart-feeder-platform/actions/workflows/ci.yml/badge.svg)](https://github.com/irfankut-maku/smart-feeder-platform/actions/workflows/ci.yml)
![.NET](https://img.shields.io/badge/.NET-11-512BD4)
![PostgreSQL](https://img.shields.io/badge/PostgreSQL-17-336791)

Backend platform for an **autonomous goat-feeding system** that decides *when* to feed by listening to the animals.

Edge devices (Raspberry Pi) classify goats' feed-demand vocalizations in real time and run the feeder on their own. This ASP.NET Core backend collects their events, streams them live to a dashboard, and lets farmers tune each device's decision parameters remotely.

> Built alongside my M.Sc. thesis in Software Engineering at Burdur Mehmet Akif Ersoy University: *a closed-loop autonomous feeding system based on bioacoustic detection of feed-demand vocalizations*.

![Live dashboard](docs/images/dashboard.png)

## Architecture

```mermaid
flowchart LR
    subgraph Barn["Barn (edge)"]
        Pi["Raspberry Pi<br/>audio model + feeder"]
        Q[("Local queue<br/>offline buffer")]
        Pi <--> Q
    end
    subgraph Cloud["Backend (this repo)"]
        API["ASP.NET Core API"]
        DB[("PostgreSQL")]
        Hub["SignalR hub"]
        API --> DB
        API --> Hub
    end
    UI["Live dashboard"]
    Pi -- "events (X-Device-Key)" --> API
    API -- "config: threshold, window, refractory" --> Pi
    Hub -- "real-time events (JWT)" --> UI
```

**Key design decision:** the feeding decision stays on the device. If the barn loses internet, animals still get fed; events are queued locally and sent in a batch when the connection returns. The backend is the monitoring, history and configuration layer, not part of the control loop.

## Features

- **Device gateway** – Raspberry Pi devices authenticate with per-device API keys (only SHA-256 hashes are stored) and post event batches of up to 500 events.
- **Remote configuration** – decision parameters from the thesis (window length, demand threshold, refractory period) are edited on the dashboard and pulled by devices.
- **Real-time dashboard** – SignalR pushes new events to every connected dashboard instantly; device online status and 24-hour counters update live.
- **Authentication** – JWT bearer tokens for users, salted password hashing, first-run registration that closes after the first account.
- **Time handling** – events keep both `occurredAt` (on the device) and `receivedAt` (on the server), stored in UTC, which allows end-to-end latency measurement.
- **Device simulator** – a dependency-free Python script that mimics the edge decision logic for demos and testing.
- **Tests** – unit tests and integration tests against a real, throwaway PostgreSQL via Testcontainers; run on every push in GitHub Actions.

## Tech stack

| Area | Technologies |
|---|---|
| Backend | C#, ASP.NET Core 11 Web API, SignalR |
| Data | PostgreSQL 17, Entity Framework Core 11 (code-first migrations) |
| Security | JWT bearer authentication, ASP.NET Core Identity password hasher, hashed device API keys |
| Testing | xUnit, WebApplicationFactory, Testcontainers |
| DevOps | Docker (multi-stage build), Docker Compose, GitHub Actions |
| API docs | OpenAPI + Scalar |
| Edge / simulation | Python (Raspberry Pi), standard library simulator |

## Project structure

```
src/
  SmartFeeder.Domain/          Entities: Herd, Device, FeedEvent, User (no external dependencies)
  SmartFeeder.Infrastructure/  EF Core DbContext, migrations, API key hashing
  SmartFeeder.Api/             Controllers, SignalR hub, JWT auth, dashboard (wwwroot)
tests/
  SmartFeeder.Tests/           Unit + integration tests (Testcontainers)
tools/
  simulator/                   Raspberry Pi device simulator
```

## Getting started

**Requirements:** .NET 11 SDK, Docker Desktop, Python 3 (for the simulator).

```bash
# 1. Start PostgreSQL
docker compose up -d

# 2. Apply migrations and run the API
dotnet tool install --global dotnet-ef
dotnet ef database update --project src/SmartFeeder.Infrastructure --startup-project src/SmartFeeder.Api
dotnet run --project src/SmartFeeder.Api
```

Open http://localhost:5192, create the first account, then add a herd and a device (API docs at http://localhost:5192/scalar). Copy the device's API key and start the simulator:

```bash
python tools/simulator/simulator.py --key <device-api-key> --demo
```

**Run everything in containers instead:**

```bash
docker compose --profile app up --build   # dashboard at http://localhost:8080
```

## Tests

```bash
dotnet test
```

Integration tests start a temporary PostgreSQL container, so Docker must be running.

## API overview

| Method | Endpoint | Auth | Purpose |
|---|---|---|---|
| POST | `/api/auth/register` | first user open, then JWT | Create account |
| POST | `/api/auth/login` | – | Get JWT |
| GET/POST/PUT/DELETE | `/api/herds` | JWT | Manage herds |
| GET/POST/DELETE | `/api/devices` | JWT | Manage devices, issue API keys |
| PUT | `/api/devices/{id}/config` | JWT | Update decision parameters |
| GET | `/api/events`, `/api/events/summary` | JWT | Recent events, 24h counters |
| POST | `/api/device/events` | `X-Device-Key` | Device posts event batch |
| GET | `/api/device/config` | `X-Device-Key` | Device pulls its parameters |
| WS | `/hubs/events` | JWT | Live event stream |

## Roadmap

- [ ] Daily farm report generated by an LLM from the day's events (Turkish)
- [ ] Multi-tenant data separation (each farmer sees only their herds)
- [ ] "Mark as false alarm" from the dashboard to collect labels for model retraining
- [ ] Public demo deployment

## Author

**İrfan Kutbay** – Computer Engineer, M.Sc. student in Software Engineering
[LinkedIn](https://www.linkedin.com/in/irfan-kutbay-891662225/)
