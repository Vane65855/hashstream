# HashStream

Two .NET 8 services that generate SHA1 hashes, stream them through RabbitMQ, and maintain idempotent daily counts in MariaDB.

`POST /hashes` generates 40,000 random SHA1 hashes and publishes each one as its own persistent message, awaiting broker confirms. A background worker consumes the queue with four competing consumers and persists the hashes in batches. `GET /hashes` returns the number of stored hashes per day, served from a precomputed counts table rather than aggregated on the fly.

## Quick start

Requires Docker.

```
docker compose up --build
```

Then:

```
curl -X POST http://localhost:8080/hashes
curl http://localhost:8080/hashes
```

On Windows PowerShell use `curl.exe`. The RabbitMQ management UI at http://localhost:15672 (user `hashstream`, password `dev_rabbit_pw`) shows the queue draining across four consumers while the batch is processed.

| Service | Port |
|---|---|
| API | 8080 |
| Worker (health endpoints) | 8081 |
| RabbitMQ | 5672, management UI 15672 |
| MariaDB | 3306 |

Swagger UI is served at `/swagger` when the API runs in the Development environment (`dotnet run` from `HashStream.Api`); the containers run in Production.

## Endpoints

| Method | Route | Response |
|---|---|---|
| POST | `/hashes` | `202 Accepted` with `{"requested": 40000, "published": 40000, "batches": 40, "elapsedMs": 621}` |
| GET | `/hashes` | `200 OK` with `{"hashes": [{"date": "2026-07-20", "count": 5731}]}`, dates ascending |
| GET | `/health/live`, `/health/ready` | liveness and readiness, on both services |

POST answers 202 rather than 200 because the response means the broker has confirmed every message; the database rows land asynchronously as the worker consumes. POST is not idempotent by design: every call adds another full batch.

## Architecture

```mermaid
flowchart LR
  A[API] -->|"publish with confirms"| X((hashes exchange))
  X --> Q[hashes.generated]
  Q --> C1[consumer 0]
  Q --> C2[consumer 1]
  Q --> C3[consumer 2]
  Q --> C4[consumer 3]
  C1 --> DB[(MariaDB)]
  C2 --> DB
  C3 --> DB
  C4 --> DB
  Q -.->|"rejected messages"| DLQ[hashes.generated.dlq]
  A -->|"GET reads daily counts"| DB
```

| Project | Role |
|---|---|
| `HashStream.Contracts` | wire contract and broker names, no dependencies |
| `HashStream.Messaging` | connection lifetime, topology declaration, confirming publisher |
| `HashStream.Persistence` | SQL gateways and DbUp migrations |
| `HashStream.Api` | REST API: generation, parallel publishing, counts |
| `HashStream.Processor` | worker: four consumers, batched idempotent writes |
| `HashStream.UnitTests` | pure logic tests |
| `HashStream.IntegrationTests` | Testcontainers tests against real MariaDB and RabbitMQ |

## Design notes

- Delivery is at-least-once end to end; duplicates are made harmless at the database by a unique key on the digest, `INSERT IGNORE`, and counts advanced by affected rows rather than message count.
- Publisher confirms are awaited, so a completed POST means the broker holds every message.
- Each consumer and each publishing task owns its channel; channels are never shared across threads.
- Prefetch is validated at startup to be at least the batch size, since a consumer buffering toward a flush must be allowed that many unacknowledged deliveries.
- Batches flush on size, interval, or shutdown, and each committed batch is acknowledged with a single multiple-ack; a private channel makes delivery tags gapless, so the ack covers exactly the flushed batch.
- Malformed messages are rejected to the dead-letter queue immediately; transient database failures retry with jittered backoff; a batch that still fails degrades to per-message writes so one poison message cannot sink its neighbors.
- The digest is stored as `BINARY(20)` behind a surrogate key, keeping the clustered index append-only while the unique index stays half the size of a hex column.
- GET never aggregates on the fly; the per-day counts are maintained in the same transaction as the inserts and cannot drift from the rows.
- Shutdown drains and acknowledges buffered messages before closing; anything interrupted harder than that redelivers and deduplicates.
- The runtime database user has DML rights only; migrations run under a separate identity.
- Generated hashes spread their dates over the last seven days by default so a single POST demonstrates the grouped response; a spread of zero stamps everything with today.

## Configuration

All values bind through the options pattern and are validated at startup; override them via configuration or environment variables (in containers: `Generation__HashCount` and so on).

| Key | Default | Meaning |
|---|---|---|
| `Generation:HashCount` | 40000 | hashes per POST |
| `Generation:PublishBatchSize` | 1000 | hashes per publish batch |
| `Generation:PublisherParallelism` | 4 | concurrent publishing tasks |
| `Generation:DateSpreadDays` | 7 | date spread in days; 0 means always today |
| `Processor:ConsumerCount` | 4 | competing consumers |
| `Processor:BatchSize` | 200 | buffered deliveries per flush |
| `Processor:FlushIntervalMilliseconds` | 250 | interval flush period |
| `Processor:Prefetch` | 200 | unacknowledged deliveries per consumer, at least BatchSize |

Compose credentials are throwaway development values; `.env.example` lists the overridable keys.

## Tests

```
dotnet test
```

Docker must be running: the integration tests start real MariaDB and RabbitMQ instances via Testcontainers. The suite proves that duplicate deliveries count exactly once, that a poison message dead-letters without harming its batch neighbors, that shutdown drains the buffer, and that the response shapes match this document exactly.

## Stack

.NET 8, RabbitMQ.Client 7, MySqlConnector and Dapper, DbUp, Serilog, Polly, xUnit and Testcontainers.
