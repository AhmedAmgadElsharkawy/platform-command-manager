# PlatformCommandManager

PlatformCommandManager is a **microservices-based** distributed application for managing platforms and their commands. It consists of two independently deployed ASP.NET Core services — `PlatformService` (the platform catalog, backed by SQL Server) and `CommandService` (commands grouped by platform) — that synchronize data through REST, gRPC and RabbitMQ events, and are containerized with Docker and orchestrated on Kubernetes.

## Table of Contents

- [Architecture](#architecture)
- [Prerequisites](#prerequisites)
- [Installation](#installation)
- [API Endpoints & Ports](#api-endpoints--ports)
- [Features](#features)
- [Tech Stack](#tech-stack)

## Architecture

This project uses a microservices architecture with an NGINX API gateway, two ASP.NET Core services (`PlatformService` and `CommandService`), an MSSQL database, and RabbitMQ for async messaging.

**[View the full System Architecture & Diagrams](./ARCHITECTURE.md)**

## Prerequisites

- **.NET 10 SDK**

- **Docker**

- **Kubernetes cluster with `kubectl` configured**

## Installation

1. **Clone the repository:**

   ```bash
   git clone https://github.com/AhmedAmgadElsharkawy/platform-command-manager.git
   cd platform-command-manager
   ```

2. **Install `ingress-nginx` ingress controller**
   ```bash
   # use the following for docker desktop deployment
   kubectl apply -f https://raw.githubusercontent.com/kubernetes/ingress-nginx/controller-v1.15.1/deploy/static/provider/cloud/deploy.yaml
   ```
   For other cluster providers, use the corresponding manifest from the [ingress-nginx documentation](https://kubernetes.github.io/ingress-nginx/deploy/).

3. **Add the mssql password to the K8S secrets**
   ```bash
   kubectl create secret generic mssql --from-literal=SA_PASSWORD='<your_password>'
   ```
   Use the same password in the connection string in step 4.

4. **Add production services settings**
   - Add `CommandService/appsettings.Production.json`:
        ```json
            {
                "RabbitMQHost": "rabbitmq-clusterip-srv",
                "RabbitMQPort": "5672",
                "GrpcPlatform" : "http://platforms-clusterip-srv:666"
            }
        ```
   - Add `PlatformService/appsettings.Production.json`:
        ```json
        {
            "CommandService": "http://commands-clusterip-srv:80/api/c/platforms/",
            "ConnectionStrings": {
                "PlatformsConn": "Server=mssql-clusterip-srv,1434;Initial Catalog=platformsdb;User ID=sa;Password=<your_password>;TrustServerCertificate=True;"
            },
            "RabbitMQHost": "rabbitmq-clusterip-srv",
            "RabbitMQPort": "5672",
            "Kestrel": {
                "Endpoints": {
                    "Grpc": {
                        "Protocols": "Http2",
                        "Url": "http://0.0.0.0:666"
                    },
                    "webApi": {
                        "Protocols": "Http1",
                        "Url": "http://0.0.0.0:80"
                    }
                }
            }
        }
        ```
     Replace `<your_password>` with the value used in step 3. Note that `mssql-clusterip-srv` exposes SQL Server on port **1434** (see `K8S/mssql-plat-depl.yaml`).

5. **Add host entry for `acme.com`**
   - The Ingress routes on host `acme.com`; point it to your ingress controller IP (`127.0.0.1` on Docker Desktop) by adding it to your hosts file before testing through the Ingress.

6. **Apply K8S manifests**
   ```bash
   kubectl apply -f K8S
   ```

   Check that all pods are running with `kubectl get pods`. You can then reach the APIs through the Ingress at `http://acme.com/api/platforms` and `http://acme.com/api/c/platforms`, directly via the NodePort service on port `31878`, or inspect RabbitMQ through the `rabbitmq-loadbalancer` service on port `15672`.

## API Endpoints & Ports

### Ports

| Service | Local (Development) | Kubernetes (Production) |
|---|---|---|
| PlatformService REST | `http://localhost:5035` | Ingress `http://acme.com/api/platforms` |
| CommandService REST | `http://localhost:5059`  | Ingress `http://acme.com/api/c/platforms`|
| RabbitMQ Management UI | `localhost:15672` | `LoadBalancer :15672` |

### REST Endpoints

| Service | Method & Route | Description |
|---|---|---|
| PlatformService | `GET /api/platforms` | List all platforms |
| PlatformService | `GET /api/platforms/{id}` | Get platform by ID |
| PlatformService | `POST /api/platforms` | Create a platform (`name`, `publisher`, `cost`) |
| PlatformService | `GET /protos/platforms.proto` | Serve the gRPC proto contract (direct service access only) |
| CommandService | `GET /api/c/platforms` | List synced platforms |
| CommandService | `POST /api/c/platforms` | Inbound connectivity test |
| CommandService | `GET /api/c/platforms/{platformId}/commands` | List commands for a platform |
| CommandService | `GET /api/c/platforms/{platformId}/commands/{commandId}` | Get a command by ID |
| CommandService | `POST /api/c/platforms/{platformId}/commands` | Create a command (`howTo`, `commandLine`) |

## Features

- **Platform management API (`PlatformService`)** — list, get by ID and create platforms using DTOs, AutoMapper and an EF Core repository.

- **Command management API (`CommandService`)** — list, get by ID and create commands scoped to a platform.

- **Asynchronous event-driven messaging (RabbitMQ)** — `PlatformService` publishes a `Platform_Published` event to the `trigger` fanout exchange; `CommandService` consumes it and syncs the platform locally.

- **gRPC service-to-service integration** — `PlatformService` hosts `GrpcPlatform.GetAllPlatforms` and exposes `/protos/platforms.proto`.

- **Kubernetes-ready deployment** — Deployments for both APIs, SQL Server Express and RabbitMQ; ClusterIP, NodePort and LoadBalancer Services; `ingress-nginx` path-based routing; a PersistentVolumeClaim for SQL Server data.

## Tech Stack

- **Backend:** .NET 10 (ASP.NET Core Web API), Entity Framework Core 10

- **Database:** Microsoft SQL Server (MSSQL)

- **Messaging & Communication:** RabbitMQ, gRPC / Protocol Buffers, REST / HTTP

- **Infrastructure:** Docker, Kubernetes
