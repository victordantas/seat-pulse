# SeatPulse

**A distributed seat reservation backend built with .NET, Hazelcast, PostgreSQL and Apache Kafka.**

SeatPulse is an engineering project designed to explore distributed systems concepts through a real-world ticket reservation scenario.

The application simulates an event ticketing platform where users browse events, temporarily reserve seats, and complete bookings under concurrent traffic.

The primary objective is to experiment with distributed state management, concurrency control, caching, messaging patterns and system reliability.

> **Project status:** Sprint 1 — Infrastructure Foundation

## Architecture

SeatPulse follows Clean Architecture principles, with a modular application structure that separates business logic from infrastructure concerns.

### High-level architecture

```mermaid
flowchart TD
    A[Clients] --> B[ASP.NET Core API]

    B --> C[Application Layer]

    C --> D[Domain Layer]
    C --> E[Infrastructure Layer]

    E --> F[Hazelcast]
    E --> G[PostgreSQL]

    E -. Future integration .-> H[Messaging Abstraction]
    H -. Future implementation .-> I[Apache Kafka]
```

### Technology stack

| Technology | Purpose |
|---|---|
| C# / .NET 10 | Backend application |
| ASP.NET Core | REST API |
| Hazelcast 5.7 | Distributed data structures, caching and coordination |
| PostgreSQL | Persistent data storage |
| Entity Framework Core | Database access |
| Apache Kafka | Future event streaming integration |
| Docker Compose | Infrastructure orchestration |
| GitHub Codespaces | Development environment |
| xUnit | Automated testing |
| k6 | Load and concurrency testing |
| OpenTelemetry | Observability |

## Project Structure

```text
SeatPulse/
│
├── .devcontainer/
│   └── devcontainer.json
│
├── .github/
│   └── workflows/
│
├── deploy/
│   └── docker-compose.yml
│
├── src/
│   ├── SeatPulse.Api/
│   ├── SeatPulse.Application/
│   ├── SeatPulse.Domain/
│   ├── SeatPulse.Infrastructure/
│   └── SeatPulse.Worker/
│
├── tests/
│   ├── SeatPulse.UnitTests/
│   ├── SeatPulse.IntegrationTests/
│   └── SeatPulse.ConcurrencyTests/
│
├── benchmarks/
│   └── SeatPulse.LoadTests/
│
├── docs/
│   ├── architecture/
│   ├── decisions/
│   └── experiments/
│
├── SeatPulse.sln
└── README.md
```

## Core Features

The project is being developed incrementally.

### 1. Temporary Seat Reservations

- Distributed seat holds using Hazelcast IMap.
- Automatic expiration using TTL.
- Atomic seat acquisition.
- Automatic release of expired reservations.

### 2. Distributed Concurrency Control

Compare different approaches to handling simultaneous reservation requests:

- Atomic IMap operations (`putIfAbsent`).
- Distributed locking using Hazelcast FencedLock.
- Hazelcast CP subsystem structures.

Evaluate consistency, throughput, latency and failure behavior.

### 3. Distributed Caching

- Event catalog caching.
- Seat-map caching.
- Cache-aside pattern.
- Cache expiration and invalidation.
- Cache performance measurements.

### 4. Event-Driven Architecture

Introduce an application-level messaging abstraction with interchangeable implementations:

- In-memory messaging.
- Hazelcast-backed messaging.
- Apache Kafka producer and consumer.

Explore the differences between distributed in-memory coordination and durable, replayable event streams.

### 5. Booking Workflow

Simulate the complete ticket reservation lifecycle:

- Temporary seat reservation.
- Checkout.
- Payment processing simulation.
- Booking confirmation.
- Ticket generation.
- Email and webhook notifications.

## Development Roadmap

| Milestone | Scope | Status |
|---|---|---|
| 1. Infrastructure Foundation | Codespaces, .NET solution, Docker, Hazelcast, PostgreSQL, health checks | In progress |
| 2. Reservation Domain | Events, seats, temporary holds and bookings | Planned |
| 3. Distributed Concurrency | Atomic operations, distributed locks and CP structures | Planned |
| 4. Distributed Caching | Event and seat-map caching | Planned |
| 5. Messaging | In-memory, Hazelcast and Kafka implementations | Planned |
| 6. Performance & Observability | Load tests, metrics, tracing and benchmarks | Planned |

## Getting Started

### Prerequisites

- GitHub account.
- GitHub Codespaces or local development environment.
- Docker and Docker Compose.
- .NET 10 SDK.

### 1. Clone the repository

```bash
git clone https://github.com/YOUR_USERNAME/SeatPulse.git

cd SeatPulse
```

### 2. Start infrastructure

```bash
docker compose -f deploy/docker-compose.yml up -d
```

This starts:

- PostgreSQL.
- Hazelcast.

### 3. Configure the application

The development configuration uses Docker Compose service names:

```json
{
  "ConnectionStrings": {
    "PostgreSQL": "Host=postgres;Port=5432;Database=seatpulse;Username=seatpulse;Password=seatpulse_dev"
  },
  "Hazelcast": {
    "Address": "hazelcast:5701"
  }
}
```

These credentials are intended exclusively for local development.

### 4. Restore dependencies

```bash
dotnet restore
```

### 5. Build the solution

```bash
dotnet build
```

### 6. Run the API

```bash
dotnet run --project src/SeatPulse.Api \
  --urls http://0.0.0.0:5000
```

### 7. Verify infrastructure connectivity

Health endpoints:

| Endpoint | Description |
|---|---|
| `GET /health` | Overall application health |
| `GET /health/live` | API liveness |
| `GET /health/ready` | Infrastructure readiness |

Temporary connectivity test endpoints:

| Endpoint | Description |
|---|---|
| `GET /debug/hazelcast` | Verify Hazelcast map operations |
| `GET /debug/postgresql` | Verify PostgreSQL connectivity |

The debug endpoints will be removed once the initial infrastructure verification is complete.

## Engineering Experiments

A key objective of SeatPulse is to document actual engineering experiments rather than simply implement technology integrations.

Planned comparisons include:

| Experiment | Approaches |
|---|---|
| Seat acquisition | Atomic IMap vs FencedLock |
| Consistency | Regular IMap vs CP structures |
| Data access | PostgreSQL vs Hazelcast caching |
| Messaging | In-memory vs Hazelcast vs Kafka |
| Reliability | Message duplication, retries and failures |
| Scalability | Single vs multiple API instances |

Benchmark reports will document:

- Infrastructure configuration.
- Concurrent users and request volume.
- Throughput.
- Average response time.
- P95 and P99 latency.
- Failure and retry rates.
- Observed consistency behavior.

Results will be based on reproducible experiments.

## Architectural Principles

The following principles guide the project:

1. PostgreSQL is the source of truth for confirmed bookings.
2. Hazelcast manages temporary distributed state, caching and coordination.
3. Distributed operations must account for concurrency and failure scenarios.
4. Application business logic must remain independent of messaging implementations.
5. Messaging consumers should support idempotent processing.
6. Database transactions and event publishing should be coordinated using the transactional outbox pattern.
7. Performance and consistency decisions should be supported by measurable experiments.

## Documentation

Architecture diagrams, technical experiments and design decisions will be maintained in the `docs/` directory.

Architecture Decision Records (ADRs) will document important engineering decisions and their trade-offs.

## License

This project is licensed under the MIT License.