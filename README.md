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

Catalog, Identity, Basket, Inventory, Payment, and Order separate HTTP endpoints, use cases, domain entities, and SQL persistence into four projects per service. The unsuffixed project is the API host. Application defines the persistence interfaces, and Infrastructure implements them. For EF commands, use the service's Infrastructure project as the target and the API host as the startup project. Existing migrations live in Infrastructure.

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

### Checkout Regression Test

Run the suite against a running local Docker Compose stack:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\tests\ShopHub.Checkout.EndToEndTests\test-checkout.ps1
```

The suite uses the public HTTP entry point, creates a separate test customer, and checks successful checkout, simultaneous duplicate checkout, and stock confirmation recovery. It temporarily pauses Payment and Inventory to exercise the race and recovery paths, so run it on a dedicated local stack. The recovery check takes at least two minutes. The test account is disabled afterward, and the simulated orders remain in the local databases for inspection.

The recovery scenario verifies that Order publishes a retry while Inventory is paused, then checks confirmation and a single payment record after Inventory resumes. RabbitMQ can retain the original command during the pause.

Add `-VerifyReview` to keep Inventory paused through the automatic retry limit and exercise the admin-only retry endpoint. Under default settings, allow about nine minutes. The admin order details show **Needs review** after three automatic retries and a final two-minute wait. A manual retry keeps the automatic limit exhausted.

The successful checkout uses two products and checks that Order makes one Catalog batch request. The review scenario checks that the stalled order appears in the **Needs review** admin filter.

Add `-VerifyPhaseRecovery` to verify initial stock reservation, payment reconciliation and stock release after a declined payment. The suite checks that a repeated reservation consumes one unit, repeated payment commands call the simulator once, and stock release restores the original available quantity.

Run the domain, payment application, and Gateway configuration tests without Docker using `dotnet test tests/ShopHub.UnitTests`.

The Basket integration test exercises the confirmation handler twice with the same order ID. Set `SHOPHUB_BASKET_TEST_CONNECTION` to a SQL Server connection string for `BasketTestDb`, using a login that can apply migrations, and run `dotnet test tests/ShopHub.Basket.IntegrationTests`. For Inventory, set `SHOPHUB_INVENTORY_TEST_CONNECTION` to a connection string for `InventoryTestDb` and run `dotnet test tests/ShopHub.Inventory.IntegrationTests`.

## Authentication and Authorization

ShopHub delegates authentication to Keycloak.

The React application is configured as a public OpenID Connect client and uses Authorization Code Flow with Proof Key for Code Exchange (PKCE).

The frontend does not contain a client secret.

### Authentication Flow

```mermaid
sequenceDiagram
    actor User
    participant React
    participant Keycloak
    participant Gateway
    participant Service

    User->>React: Open protected page
    React->>Keycloak: Authorization request with PKCE
    Keycloak->>User: Login page
    User->>Keycloak: Authenticate
    Keycloak-->>React: Authorization code
    React->>Keycloak: Exchange code with PKCE verifier
    Keycloak-->>React: Access token
    React->>Gateway: API request with Bearer token
    Gateway->>Gateway: Validate JWT and authorization policy
    Gateway->>Service: Forward authenticated request
    Service->>Service: Validate JWT and service authorization
    Service-->>Gateway: Response
    Gateway-->>React: Response
```

Access tokens are managed by the frontend authentication integration and are not intentionally persisted in browser local storage.

### Keycloak Configuration

| Setting | Value |
| --- | --- |
| Realm | shophub |
| Frontend client | shophub-web |
| API audience | shophub-api |
| Local testing client | shophub-cli |
| Frontend origin | http://localhost:3000 |
| Authentication protocol | OpenID Connect |
| PKCE method | S256 |

The `shophub-cli` client supports password-based token requests for local API testing. This is a development convenience and is not intended for production use.

### Roles

| Role | Permissions |
| --- | --- |
| Anonymous | Browse public catalog and stock availability |
| Customer | Manage own profile, basket, checkout, and orders |
| Admin | Manage categories, products, inventory, and review all orders |

The Admin role includes Customer permissions through the configured composite role.

### Authorization Boundaries

Authorization is enforced at multiple levels:

1. React route protection controls access to frontend pages.
2. The API Gateway enforces route-level authorization policies.
3. Individual services validate JWTs and enforce their own policies.
4. Customer-specific operations verify resource ownership using the authenticated subject.

Frontend route protection is not treated as a security boundary.

Customer identifiers are derived from validated access tokens rather than trusted from client-supplied request bodies.

### Token Validation

Backend authentication validates:

- Token signature.
- Expected issuer.
- Expected audience.
- Token expiration.
- Required identity claims.
- Role-based authorization requirements.

The Keycloak realm configuration is imported automatically during initial environment setup.

Changes to the realm import file do not automatically replace an existing persisted realm.

## API Reference

All public business API requests are routed through the YARP API Gateway.

Base URL:

```text
http://localhost:5000
```

The containerized frontend also forwards same-origin `/api` requests through Nginx to the Gateway.

### Identity Service

| Method | Endpoint | Access |
| --- | --- | --- |
| GET | `/api/identity/me` | Customer |
| PUT | `/api/identity/me` | Customer |

The Identity Service maintains application-specific profile information associated with the authenticated Keycloak user.

### Catalog Service

| Method | Endpoint | Access |
| --- | --- | --- |
| GET | `/api/categories` | Public |
| GET | `/api/categories/{id}` | Public |
| POST | `/api/categories` | Admin |
| PUT | `/api/categories/{id}` | Admin |
| DELETE | `/api/categories/{id}` | Admin |
| GET | `/api/products` | Public |
| GET | `/api/products/{id}` | Public |
| POST | `/api/products` | Admin |
| PUT | `/api/products/{id}` | Admin |
| DELETE | `/api/products/{id}` | Admin |

Product listing supports pagination and catalog filtering.

Inactive products are excluded from the public catalog. Administrative access to inactive products requires the Admin role.

Product deletion is implemented as deactivation to preserve historical references.

### Basket Service

| Method | Endpoint | Access |
| --- | --- | --- |
| GET | `/api/basket` | Customer |
| DELETE | `/api/basket` | Customer |
| POST | `/api/basket/items` | Customer |
| PUT | `/api/basket/items/{productId}` | Customer |
| DELETE | `/api/basket/items/{productId}` | Customer |

Basket operations are scoped to the authenticated customer.

Product information and current prices are obtained from the Catalog Service. Client-supplied prices are not treated as authoritative.

### Inventory Service

| Method | Endpoint | Access |
| --- | --- | --- |
| GET | `/api/inventory` | Admin |
| GET | `/api/inventory/{productId}` | Admin |
| PUT | `/api/inventory/{productId}` | Admin |
| GET | `/api/inventory/availability/{productId}` | Public |

The Inventory Service distinguishes available stock from reserved stock.

Stock reservation, confirmation, and release are internal business operations coordinated through asynchronous messages.

These operations are not exposed as public customer endpoints.

### Order Service

| Method | Endpoint | Access |
| --- | --- | --- |
| POST | `/api/orders` | Customer |
| GET | `/api/orders` | Customer |
| GET | `/api/orders/{id}` | Customer |
| GET | `/api/admin/orders` | Admin |
| GET | `/api/admin/orders/{id}` | Admin |

Order creation starts an asynchronous checkout workflow.

Customers can access only their own orders.

Administrative order endpoints provide read-only access to customer orders without allowing manual modification of saga or payment states.

### Payment Service

| Method | Endpoint | Access |
| --- | --- | --- |
| GET | `/api/payments/order/{orderId}` | Owner or Admin |

Payment processing is triggered internally by the checkout workflow.

The application does not expose a public endpoint for manually approving or rejecting a payment.

### HTTP Response Conventions

| Status | Meaning |
| --- | --- |
| 200 OK | Successful read or update |
| 201 Created | Resource created |
| 202 Accepted | Asynchronous operation accepted, where applicable |
| 204 No Content | Successful operation without a response body |
| 400 Bad Request | Invalid request or validation failure |
| 401 Unauthorized | Missing or invalid authentication |
| 403 Forbidden | Insufficient permissions |
| 404 Not Found | Resource does not exist or is not accessible |
| 409 Conflict | Duplicate resource or concurrency conflict |
| 422 Unprocessable Entity | Business rule violation |
| 500 Internal Server Error | Unexpected server failure |
| 503 Service Unavailable | Required dependency unavailable |

Application errors use standardized Problem Details responses where applicable.

Validation errors contain field-level information. Unexpected internal errors do not expose stack traces or database details to API consumers.

### OpenAPI and Scalar

Individual services expose OpenAPI documentation and Scalar API references in the local development environment.

Start the debug Docker Compose configuration to access service documentation directly.

Example:

- Catalog OpenAPI: http://localhost:5102/openapi/v1.json
- Catalog Scalar: http://localhost:5102/scalar/v1

The same development documentation pattern applies to the other business services.

### Health Checks

Services provide health endpoints for local diagnostics.

| Endpoint | Purpose |
| --- | --- |
| `/health/live` | Application liveness |
| `/health/ready` | Configured dependency readiness checks |
| `/health` | Combined health information |

The frontend container exposes its own `/health` endpoint.

A successful liveness check does not necessarily mean that every downstream dependency or asynchronous business workflow is operational.

### Correlation IDs

HTTP requests support the `X-Correlation-Id` header.

A correlation identifier is propagated across synchronous service calls where configured and included in structured application logs.

Distributed trace identifiers provide additional request and dependency correlation.

Order identifiers are used to associate asynchronous checkout operations with their business workflow.

## Distributed Checkout

Checkout is implemented as an orchestrated saga coordinated by the Order Service.

A checkout request does not require a single distributed database transaction across the Order, Inventory, Payment, and Basket Services.

Instead, each service performs its own local business transaction and communicates the result through asynchronous messages.

### Successful Checkout

```mermaid
sequenceDiagram
    actor Customer
    participant Order as Order Service / Saga
    participant Inventory as Inventory Service
    participant Payment as Payment Service
    participant Basket as Basket Service

    Customer->>Order: Submit checkout
    Order->>Basket: Obtain checkout items
    Order->>Order: Create order and price snapshots
    Order-->>Customer: Checkout accepted

    Order->>Inventory: ReserveStock
    Inventory->>Inventory: Reserve available stock
    Inventory-->>Order: StockReserved

    Order->>Payment: ProcessPayment
    Payment->>Payment: Process simulated payment
    Payment-->>Order: PaymentSucceeded

    Order->>Inventory: CommitStock
    Inventory->>Inventory: Confirm reservation
    Inventory-->>Order: StockCommitted

    Order->>Order: Confirm order
    Order->>Basket: OrderConfirmed
    Basket->>Basket: Remove purchased items

    Customer->>Order: Retrieve order status
    Order-->>Customer: Confirmed
```

The Order Service stores product and price snapshots when the order is created.

Historical orders therefore remain independent of subsequent catalog price changes.

The sequence diagram illustrates the logical business workflow. Asynchronous commands and events are transported through RabbitMQ.

### Insufficient Stock

```mermaid
sequenceDiagram
    actor Customer
    participant Order as Order Service / Saga
    participant Inventory as Inventory Service

    Customer->>Order: Submit checkout
    Order->>Inventory: ReserveStock
    Inventory->>Inventory: Validate requested quantities
    Inventory-->>Order: StockRejected
    Order->>Order: Cancel order
    Customer->>Order: Retrieve order status
    Order-->>Customer: Cancelled
```

Inventory reservation is performed atomically for the requested order items.

If the reservation cannot be completed, payment processing is not started.

### Failed Payment and Compensation

```mermaid
sequenceDiagram
    actor Customer
    participant Order as Order Service / Saga
    participant Inventory as Inventory Service
    participant Payment as Payment Service

    Customer->>Order: Submit checkout

    Order->>Inventory: ReserveStock
    Inventory-->>Order: StockReserved

    Order->>Payment: ProcessPayment
    Payment-->>Order: PaymentFailed

    Order->>Order: Begin compensation
    Order->>Inventory: ReleaseStock
    Inventory->>Inventory: Restore available quantity
    Inventory-->>Order: StockReleased

    Order->>Order: Cancel order

    Customer->>Order: Retrieve order status
    Order-->>Customer: Cancelled
```

A failed payment triggers compensation of the completed inventory reservation.

The customer basket is preserved when checkout fails.

### Order Lifecycle

The order lifecycle represents checkout progress from creation through inventory reservation, payment processing, and final confirmation or cancellation.

```mermaid
flowchart TD
    Pending[Pending]
    Reserved[Stock Reserved]
    Processing[Payment Processing]
    Paid[Payment Succeeded]
    Confirmed[Confirmed]
    Rejected[Stock Rejected]
    Failed[Payment Failed]
    Compensation[Compensating]
    Cancelled[Cancelled]

    Pending --> Reserved
    Pending --> Rejected
    Reserved --> Processing
    Processing --> Paid
    Processing --> Failed
    Paid --> Confirmed
    Rejected --> Cancelled
    Failed --> Compensation
    Compensation --> Cancelled
```

This diagram describes logical workflow stages. Internal saga states and externally exposed order statuses are not necessarily identical.

The frontend retrieves the current order status while asynchronous processing is in progress.

### Inventory Reservation

Inventory distinguishes between available and reserved quantities.

Example:

| Operation | Available | Reserved |
| --- | ---: | ---: |
| Initial stock | 10 | 0 |
| Reserve 2 units | 8 | 2 |
| Confirm reservation | 8 | 0 |

For a failed checkout:

| Operation | Available | Reserved |
| --- | ---: | ---: |
| Initial stock | 10 | 0 |
| Reserve 2 units | 8 | 2 |
| Release reservation | 10 | 0 |

Inventory operations use local persistence and concurrency control to protect stock invariants and prevent overselling.

Administrative stock updates do not directly modify active reservations.

## Reliability and Consistency

### Durable Outbox

A business state change and its corresponding outgoing message must be coordinated through durable local persistence.

The outbox pattern prevents a successful local database update from being silently separated from the publication of its associated business message.

Wolverine provides durable messaging infrastructure for configured service operations.

### Durable Inbox

Incoming messages are processed through durable messaging infrastructure where configured.

Inbox persistence supports message recovery and duplicate detection.

Transport-level duplicate detection does not replace business-level idempotency.

### Idempotency

Distributed messaging may deliver the same message more than once.

Business operations are designed to tolerate repeated delivery without applying the same business effect repeatedly.

Examples include:

- Reserving stock for the same order.
- Confirming an existing reservation.
- Releasing an existing reservation.
- Processing a payment associated with an existing order.
- Applying repeated checkout workflow events.
- Removing purchased basket items after order confirmation.

The system does not claim exactly-once message delivery.

The goal is effectively-once business effects for supported duplicate-processing scenarios.

### Optimistic Concurrency

Concurrent modifications are controlled through database constraints and optimistic concurrency mechanisms.

Inventory reservation must not allow stock quantities to become negative.

Basket and inventory mutations must account for concurrent updates.

Concurrency conflicts are handled through the appropriate retry or conflict-response behavior for the operation.

### Eventual Consistency

ShopHub uses eventual consistency across service boundaries.

An accepted checkout request does not imply that the order has already been confirmed.

The Order Service records the progress of the distributed workflow, and the frontend displays the current state.

A successful order and its associated basket update may become visible at slightly different times.

### Retries and Failed Messages

Transient infrastructure failures are handled through configured messaging retries and durable persistence.

Business failures, such as insufficient stock or rejected payment, are represented as workflow outcomes rather than treated as indefinitely retryable infrastructure exceptions.

Messages that cannot be processed successfully require operational investigation through the configured failed-message handling infrastructure.

The project does not provide a dedicated administration UI for replaying failed messages.

## Observability

ShopHub includes centralized structured logging and distributed tracing.

### Observability Architecture

```mermaid
flowchart LR
    Services[Gateway and Microservices]
    Logs[Serilog JSON Logs]
    Alloy[Grafana Alloy]
    Loki[Loki]
    Collector[OpenTelemetry Collector]
    Tempo[Tempo]
    Grafana[Grafana]

    Services --> Logs
    Logs --> Alloy
    Alloy --> Loki
    Services -->|OTLP traces| Collector
    Collector --> Tempo
    Loki --> Grafana
    Tempo --> Grafana
```

### Structured Logging

Application services use Serilog to produce structured JSON logs.

Depending on the operation, log records include:

- Service name.
- Environment.
- Timestamp.
- Log level.
- Message.
- Correlation identifier.
- Trace identifier.
- Span identifier.
- HTTP request metadata.
- Order identifier for relevant business operations.

Passwords, access tokens, payment credentials, and unnecessary personal information must not be included in application logs.

### Centralized Logs

Grafana Alloy collects application container logs and forwards them to Loki.

Grafana provides centralized log exploration and application dashboards.

Open Grafana:

http://localhost:3001

Credentials are configured in the local `.env` file.

Select the ShopHub Loki datasource in Grafana Explore.

All application logs:

```logql
{project="shophub"}
```

Order Service logs:

```logql
{project="shophub", service="order"} | json
```

Inventory Service logs:

```logql
{project="shophub", service="inventory"} | json
```

HTTP server errors:

```logql
{project="shophub"}
| json
| EventType="HttpRequestCompleted"
| StatusCode >= 500
```

Search for a specific correlation identifier:

```logql
{project="shophub"}
| json
| CorrelationId="REPLACE_WITH_CORRELATION_ID"
```

### Distributed Tracing

OpenTelemetry collects configured application traces, including HTTP requests, outbound HTTP calls, and database operations.

Traces are exported through the OpenTelemetry Collector to Tempo.

Grafana provides trace exploration and navigation between correlated logs and traces.

Asynchronous checkout operations can also be investigated using their business order identifiers and the messaging trace context available in the configured instrumentation.

### Dashboard

The provisioned ShopHub dashboard provides an overview of application activity, request latency, server errors, and structured application logs.

The dashboard is intended for local development and technical assessment.

It is not a complete production monitoring or alerting platform.

### RabbitMQ Management

RabbitMQ Management is available at:

http://localhost:15672

The management interface can be used to inspect queues, exchanges, bindings, message activity, and broker connectivity.

Credentials are configured in the local `.env` file.


## Design Decisions

### Microservices Instead of a Single Application

The project uses microservices to demonstrate independent service responsibilities, data ownership, distributed communication, and distributed workflow coordination.

For a smaller commercial application, a modular monolith could provide a simpler operational model.

The microservice architecture was selected here because distributed system behavior is a primary objective of the technical assessment.

### Database per Service

Each service owns its persistence model and database.

This prevents direct cross-service database dependencies and makes service boundaries explicit.

A single SQL Server instance is used locally to reduce infrastructure requirements without introducing shared business database ownership.

### Minimal APIs

ASP.NET Core Minimal APIs provide a lightweight HTTP API implementation.

Endpoints are organized by feature to keep request handling, validation, and business operations close to their corresponding functionality.

The project avoids unnecessary architectural layers where they do not provide meaningful separation.

### External Identity Provider

Keycloak handles authentication, credentials, user registration, and role management.

This avoids implementing custom password storage, token issuance, and authentication protocols within business services.

The Identity Service stores only application-specific user information.

### Direct SPA Authentication

The React application authenticates directly with Keycloak using Authorization Code Flow with PKCE.

A Backend for Frontend was not introduced.

The selected approach reduces the number of application components and is appropriate for the local assessment scope.

A production deployment would require a separate evaluation of browser token exposure, session management, and the potential benefits of a BFF.

### API Gateway

YARP provides a centralized entry point for frontend API requests.

It handles routing and route-level authorization without becoming responsible for business logic.

Individual services retain their own authentication and authorization enforcement.

### Orchestrated Saga

Checkout involves multiple services with independent persistence.

An orchestrated saga provides explicit workflow ownership, visible state transitions, and controlled compensation.

The Order Service coordinates the workflow while Inventory and Payment Services remain responsible for their own operations.

### Reliable Asynchronous Messaging

RabbitMQ provides asynchronous message transport.

Wolverine provides message handling and configured durable messaging infrastructure.

Outbox, inbox, idempotency, and concurrency controls address common distributed messaging failure scenarios.

These mechanisms do not eliminate every possible failure mode and require correct configuration and operational monitoring.

### Simulated Payments

Payment processing is simulated to demonstrate successful and failed checkout workflows without introducing external payment provider dependencies.

The application does not process real payment cards, financial transactions, or payment credentials.

### Centralized Observability

Structured logs and distributed traces make cross-service interactions easier to investigate.

The observability stack is included in the local environment so that architectural behavior can be demonstrated directly.

## Known Limitations

ShopHub is a technical assessment project and is not intended to be deployed unchanged as a production e-commerce platform.

Current limitations include:

- Payment processing is simulated.
- Business databases share a single local SQL Server instance.
- Infrastructure is configured for local development.
- Local communication uses HTTP rather than a complete production TLS configuration.
- Keycloak uses development-oriented configuration and demonstration accounts.
- A password-based CLI client is enabled for local API testing.
- Secrets are managed through local environment configuration rather than a production secret manager.
- No production deployment or cloud infrastructure is provided.
- No Kubernetes configuration is included.
- No CI/CD pipeline is included.
- No dedicated automated browser end-to-end test suite is included.
- No load or capacity testing has been performed.
- No high-availability database or message broker configuration is provided.
- No dedicated administrative failed-message replay interface is provided.
- The observability environment is intended for development and assessment.
- Shipping, taxation, discounts, refunds, and external fulfillment integrations are outside the project scope.
- Product images are referenced through URLs rather than managed through a dedicated media storage service.

The system uses eventual consistency. Temporary differences between service states are expected while asynchronous workflows are being processed.

Unexpected failures beyond the implemented retry and compensation scenarios may require manual investigation and operational recovery.

## Future Improvements

Potential improvements for a production-oriented version include:

- Integration with a real payment provider.
- Payment reconciliation and refund workflows.
- Production-grade secret management.
- HTTPS and hardened identity provider configuration.
- Automated CI/CD pipelines.
- Infrastructure as Code.
- Automated browser end-to-end testing.
- Additional integration and contract testing.
- Load testing and capacity planning.
- High-availability infrastructure.
- Improved operational recovery and failed-message management.
- Distributed metrics, service-level objectives, and alerting.
- Product image storage and content delivery.
- Shipping, tax, and fulfillment integrations.
- Production security review and threat modeling.

These improvements are intentionally outside the current technical assessment scope.

## Development History

ShopHub was developed incrementally through feature branches and Conventional Commits.

The development process progressed from infrastructure and service foundations to business features, distributed checkout, customer-facing functionality, administration, and final documentation.

Git history preserves the individual implementation steps.

## Conclusion

ShopHub demonstrates a complete local e-commerce workflow across independently structured services.

The project combines secure authentication, explicit data ownership, synchronous APIs, asynchronous messaging, distributed workflow coordination, compensation, and centralized observability.

The implementation prioritizes understandable architectural boundaries and practical distributed system behavior within the scope of a technical assessment.
