# ShopHub

A distributed e-commerce application built with .NET 10, React, SQL Server, RabbitMQ, Wolverine, and Keycloak.

ShopHub is a technical assessment project designed to demonstrate practical microservice architecture, secure API access, independent data ownership, distributed business workflows, reliable asynchronous messaging, and centralized observability.

The complete application runs locally using Docker Compose.

## Project Overview

ShopHub provides a customer-facing online store and an administration panel.

Customers can browse products, manage their shopping basket, place orders, and track checkout progress. Administrators can manage product categories, products, inventory, and review customer orders.

Checkout is implemented as an asynchronous distributed workflow coordinated by an Order Service saga. Inventory reservations and simulated payment processing are handled by independent services.

The project focuses on architectural correctness, maintainability, reliability, and reproducible local development rather than production-scale infrastructure.

## Features

### Customer

- User registration and authentication through Keycloak.
- User profile management.
- Product browsing, search, filtering, and pagination.
- Product details and stock availability.
- Shopping basket management.
- Checkout with simulated payment processing.
- Order history and order details.
- Automatic checkout status updates.

### Administrator

- Role-protected administration panel.
- Category management.
- Product creation, modification, activation, and deactivation.
- Inventory management.
- Paginated customer order overview.
- Read-only order details and checkout status monitoring.

### Technical

- Six independently structured business microservices.
- Centralized API Gateway using YARP.
- OpenID Connect authentication with Authorization Code Flow and PKCE.
- JWT validation and role-based authorization.
- Database-per-service ownership.
- Asynchronous messaging using RabbitMQ and Wolverine.
- Orchestrated checkout saga.
- Durable outbox and inbox processing.
- Idempotent business operations.
- Inventory reservation and compensation.
- Optimistic concurrency control.
- Structured logging and distributed tracing.
- OpenAPI documentation and Scalar API reference.
- Docker Compose-based local environment.

## Technology Stack

| Area | Technology |
| --- | --- |
| Frontend | React, TypeScript, Vite |
| UI | Material UI |
| Server state | TanStack Query |
| Routing | React Router |
| Forms and validation | React Hook Form, Zod |
| Backend | .NET 10, ASP.NET Core Minimal APIs |
| Data access | Entity Framework Core |
| Business databases | SQL Server |
| Identity provider | Keycloak |
| Identity provider database | PostgreSQL |
| Authentication | OpenID Connect, OAuth 2.0, PKCE, JWT |
| Authorization | Role-based access control |
| API Gateway | YARP |
| Messaging | RabbitMQ, Wolverine |
| Distributed workflows | Orchestrated Saga |
| Reliability | Durable Outbox, Inbox, Idempotency |
| Structured logging | Serilog |
| Log collection and storage | Grafana Alloy, Loki |
| Distributed tracing | OpenTelemetry, Tempo |
| Visualization | Grafana |
| API documentation | OpenAPI, Scalar |
| Frontend hosting | Nginx |
| Containerization | Docker, Docker Compose |

## Architecture

ShopHub follows a microservice architecture with explicit service boundaries and independent data ownership.

The React application communicates with backend services through the API Gateway. Authentication is delegated directly to Keycloak.

Synchronous HTTP communication is used for operations requiring immediate responses. Asynchronous messaging is used for distributed checkout processing.

```mermaid
flowchart TB
    Browser[Browser]
    Frontend[React Application / Nginx]
    Keycloak[Keycloak]
    Gateway[YARP API Gateway]

    Browser --> Frontend
    Browser <-->|OIDC / PKCE| Keycloak
    Frontend -->|HTTP API / JWT| Gateway

    Gateway --> Identity[Identity Service]
    Gateway --> Catalog[Catalog Service]
    Gateway --> Basket[Basket Service]
    Gateway --> Inventory[Inventory Service]
    Gateway --> Order[Order Service]
    Gateway --> Payment[Payment Service]

    Identity --> IdentityDb[(IdentityDb)]
    Catalog --> CatalogDb[(CatalogDb)]
    Basket --> BasketDb[(BasketDb)]
    Inventory --> InventoryDb[(InventoryDb)]
    Order --> OrderDb[(OrderDb)]
    Payment --> PaymentDb[(PaymentDb)]

    Keycloak --> KeycloakDb[(PostgreSQL)]

    Basket -->|HTTP| Catalog
    Order -->|Checkout data| Basket
    Order -->|Product data| Catalog

    Order <-->|Commands and events| RabbitMQ[RabbitMQ]
    Inventory <-->|Commands and events| RabbitMQ
    Payment <-->|Commands and events| RabbitMQ
    RabbitMQ -->|Order confirmed| Basket
```

The diagram represents logical communication and ownership boundaries rather than physical deployment topology.

## Service Responsibilities

| Service | Responsibility |
| --- | --- |
| Identity Service | Application-specific user profiles and identity synchronization |
| Catalog Service | Product categories, products, prices, and product activation |
| Basket Service | Customer shopping baskets and basket items |
| Inventory Service | Available stock, stock reservations, confirmation, and release |
| Order Service | Order creation, order history, order snapshots, and checkout orchestration |
| Payment Service | Simulated payment processing and payment records |
| API Gateway | Routing, JWT validation, authorization, and API entry point |

Keycloak is responsible for credentials, authentication, user registration, and role management. The Identity Service does not store passwords or implement a separate authentication system.

The Order Service owns the distributed checkout workflow. Inventory and Payment Services own their respective business operations and persistence.

## Database Architecture

Each business service owns its own logical SQL Server database.

| Service | Database |
| --- | --- |
| Identity | IdentityDb |
| Catalog | CatalogDb |
| Basket | BasketDb |
| Inventory | InventoryDb |
| Order | OrderDb |
| Payment | PaymentDb |

For local development, all six business databases are hosted within a single SQL Server instance.

Each service uses its own database credentials and Entity Framework Core context.

The following ownership rules apply:

- A service accesses only its own database.
- Cross-database foreign keys are not used.
- Cross-service data is exchanged through HTTP contracts or asynchronous messages.
- Identifiers from other services are stored as external references.
- Historical order data contains product and price snapshots.
- Database schema changes are managed through Entity Framework Core migrations.

Keycloak uses a separate PostgreSQL database.

## Repository Structure

```text
ShopHub/
├── .config/
├── infrastructure/
│   ├── keycloak/
│   ├── observability/
│   └── sql/
├── scripts/
├── src/
│   ├── BuildingBlocks/
│   ├── Frontend/
│   │   └── shophub-web/
│   ├── Gateway/
│   │   └── ShopHub.Gateway/
│   └── Services/
│       ├── Identity/
│       ├── Catalog/
│       ├── Basket/
│       ├── Inventory/
│       ├── Order/
│       └── Payment/
├── .env.example
├── docker-compose.yml
├── docker-compose.debug.yml
├── Directory.Build.props
├── Directory.Packages.props
├── global.json
├── ShopHub.slnx
└── README.md
```

The repository uses a monorepo structure to simplify local development, shared infrastructure management, and coordinated changes across services.

Business logic and persistence remain separated by service boundaries.

## Getting Started

### Prerequisites

To run the complete application using containers:

- Git
- Docker with Docker Compose v2
- PowerShell 7 for the provided setup script

For development outside containers:

- .NET 10 SDK compatible with `global.json`
- Node.js 22 LTS, version 22.12 or later
- npm

A machine with sufficient memory for SQL Server, Keycloak, RabbitMQ, the application services, and the observability stack is recommended.

### 1. Clone the Repository

Clone this repository using its GitHub clone URL and open the repository root.

```bash
git clone <repository-url> ShopHub
cd ShopHub
```

### 2. Initialize Local Configuration

Run the local environment initialization script:

```powershell
pwsh -File scripts/initialize-local-environment.ps1
```

The script creates a local `.env` file using `.env.example` and generates development passwords.

Existing configuration is not overwritten.

Alternatively, copy `.env.example` to `.env` and replace all password placeholders manually.

The `.env` file contains local credentials and must not be committed.

### 3. Start the Application

```bash
docker compose config --quiet
docker compose up -d --build
```

The first startup may take several minutes because container images must be downloaded, databases initialized, migrations applied, and infrastructure services started.

Check container status:

```bash
docker compose ps
```

Inspect application logs if necessary:

```bash
docker compose logs --tail=100
```

### 4. Open ShopHub

Open:

http://localhost:3000

### Local Service URLs

| Service | URL |
| --- | --- |
| ShopHub Web | http://localhost:3000 |
| API Gateway | http://localhost:5000 |
| Keycloak | http://localhost:8080 |
| RabbitMQ Management | http://localhost:15672 |
| Grafana | http://localhost:3001 |

The business microservices are available internally through the Docker network.

### Demonstration Accounts

The Keycloak realm configuration provides two local demonstration accounts.

| Username | Role |
| --- | --- |
| customer.demo | Customer |
| admin.demo | Admin, Customer |

Passwords are configured through the local `.env` file:

- `KEYCLOAK_DEMO_CUSTOMER_PASSWORD`
- `KEYCLOAK_DEMO_ADMIN_PASSWORD`

The Keycloak administration account is configured separately.

The demonstration accounts are intended exclusively for local development and assessment.

### Stop the Application

```bash
docker compose down
```

Persistent volumes are retained.

To start the existing environment again:

```bash
docker compose up -d
```

### Reset Local Data

Warning: the following command permanently removes the Docker Compose volumes associated with this project, including business databases, identity data, broker data, and observability data.

```bash
docker compose down -v
```

Use this command only when a complete local reset is intended.

Recreate the environment afterward:

```bash
docker compose up -d --build
```

## Local Development

### Backend

Restore the local .NET tools:

```bash
dotnet tool restore
```

Restore and build the solution:

```bash
dotnet restore
dotnet build ShopHub.slnx -c Release
```

When running services outside Docker, configure their database connections through .NET User Secrets or environment variables.

Docker service names are available only inside the Docker network. Host-based development must use the corresponding localhost endpoints.

### Frontend

Stop the frontend container before starting the Vite development server:

```bash
docker compose stop frontend
```

Install dependencies and start the development server:

```bash
cd src/Frontend/shophub-web
npm ci
npm run dev
```

The frontend is available at http://localhost:3000.

Vite forwards API requests to the locally running API Gateway.

### Direct Service Access

For debugging individual microservices:

```bash
docker compose -f docker-compose.yml -f docker-compose.debug.yml up -d --build
```

| Service | Debug Port |
| --- | --- |
| Identity | 5101 |
| Catalog | 5102 |
| Basket | 5103 |
| Inventory | 5104 |
| Order | 5105 |
| Payment | 5106 |

The debug configuration is intended for local development only.

Return to the standard configuration using:

```bash
docker compose -f docker-compose.yml up -d --force-recreate
```