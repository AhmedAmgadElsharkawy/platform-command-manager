# Architecture

PlatformCommandManager is a **microservices-based** application consisting of `PlatformService` and `CommandService`, fronted by an NGINX API gateway, with Microsoft SQL Server for persistent storage and RabbitMQ for event-driven communication between the services.

## Component Flowchart

```mermaid
flowchart LR
    Gateway["NGINX API Gateway<br/>acme.com (ingress-nginx)"]
    Platform["PlatformService<br/>REST :80 / gRPC :666"]
    Command["CommandService<br/>REST :80"]
    MSSQL[("MSSQL<br/>SQL Server Express")]
    Rabbit["RabbitMQ<br/>exchange 'trigger' (fanout)"]

    Gateway -->|"/api/platforms"| Platform
    Gateway -->|"/api/c/platforms"| Command
    Platform -->|"EF Core + Migrations (:1434)"| MSSQL
    Platform -->|"Publish Platform_Published"| Rabbit
    Rabbit -->|"Consume event"| Command
    Command -->|"gRPC GetAllPlatforms (:666) at startup"| Platform
```

## Platform Creation Flow

```mermaid
sequenceDiagram
    participant GW as NGINX API Gateway
    participant PS as PlatformService
    participant DB as MSSQL
    participant CS as CommandService
    participant RMQ as RabbitMQ

    GW->>PS: POST /api/platforms
    PS->>DB: CreatePlatform + SaveChanges
    PS->>RMQ: Publish Platform_Published
    RMQ->>CS: MessageBusSubscriber receives event
    CS->>CS: EventProcessor adds platform if ExternalID is new
    PS-->>GW: 201 Created
```

## Interactions

- **NGINX → PlatformService / CommandService:** path-based routing on `acme.com` for `/api/platforms` and `/api/c/platforms` (HTTP port `80`).
- **PlatformService → MSSQL:** EF Core with SQL Server provider (migrations applied at startup in production), reading and writing the platform catalog.
- **PlatformService → RabbitMQ → CommandService (async):** on `POST /api/platforms`, a `Platform_Published` event is published to the `trigger` fanout exchange; `CommandService` consumes it and stores the platform locally, skipping duplicates by `ExternalID`.
- **CommandService → PlatformService (gRPC):** at startup, `CommandService` calls `GetAllPlatforms` over gRPC (`:666`) to backfill platforms already present in MSSQL.
