# ShopHub v2.0.0

ShopHub je distribuirana e-commerce aplikacija razvijena kao tehnički projekt za demonstraciju mikroservisne arhitekture, Clean Architecture principa i pouzdanih poslovnih procesa između nezavisnih servisa.

Aplikacija omogućava kupovinu proizvoda i administraciju kataloga, zaliha i narudžbi. Kompletno lokalno okruženje pokreće se pomoću Docker Composea.

## Funkcionalnosti

| Kupac | Administrator |
| --- | --- |
| Registracija, prijava i korisnički profil | Upravljanje kategorijama i proizvodima |
| Pretraga, filtriranje i pregled proizvoda | Aktiviranje i deaktiviranje proizvoda |
| Upravljanje korpom | Upravljanje zalihama |
| Checkout sa simuliranim plaćanjem | Pregled narudžbi i statusa checkouta |
| Historija i detalji narudžbi | Pokretanje recovery operacija kada su dozvoljene |

## Tehnološki stack

| Oblast | Tehnologije |
| --- | --- |
| Backend | .NET 10, ASP.NET Core Minimal APIs, EF Core |
| Frontend | React, TypeScript, Vite, Material UI, TanStack Query, React Router, React Hook Form, Zod |
| Baze podataka | SQL Server, PostgreSQL (Keycloak) |
| Sigurnost | Keycloak, OpenID Connect, OAuth 2.0, PKCE, JWT, RBAC |
| API Gateway | YARP |
| Messaging | RabbitMQ, Wolverine |
| Observability | Serilog, Grafana Alloy, Loki, OpenTelemetry, Tempo, Grafana |
| API dokumentacija | OpenAPI, Scalar |
| Infrastruktura | Docker, Docker Compose, Nginx |

## Arhitektura

ShopHub se sastoji od šest poslovnih mikroservisa. Frontend pristupa poslovnim API-jima preko YARP Gatewaya, dok autentifikaciju obavlja direktno preko Keycloaka. Servisi koriste HTTP za sinhrone operacije i RabbitMQ za asinhroni checkout.

```mermaid
flowchart TB
    Web[React / Nginx] <-->|OIDC / PKCE| KC[Keycloak]
    Web -->|HTTP / JWT| GW[YARP Gateway]
    GW --> ID[Identity]
    GW --> C[Catalog]
    GW --> B[Basket]
    GW --> I[Inventory]
    GW --> O[Order]
    GW --> P[Payment]
    ID --> IDDB[(IdentityDb)]
    C --> CDB[(CatalogDb)]
    B --> BDB[(BasketDb)]
    I --> IDB[(InventoryDb)]
    O --> ODB[(OrderDb)]
    P --> PDB[(PaymentDb)]
    KC --> PG[(PostgreSQL)]
    B -->|HTTP| C
    O -->|HTTP| B
    O -->|HTTP| C
    O <-->|Commands / Events| MQ[RabbitMQ]
    I <-->|Commands / Events| MQ
    P <-->|Commands / Events| MQ
    MQ -->|OrderConfirmed| B
```

### Odgovornosti servisa

| Servis | Odgovornost |
| --- | --- |
| Identity | Korisnički profili i sinhronizacija identiteta |
| Catalog | Kategorije, proizvodi, cijene i aktivacija proizvoda |
| Basket | Korpe i stavke korpe |
| Inventory | Dostupne zalihe, rezervacija, potvrda i oslobađanje |
| Order | Narudžbe, historijski podaci i orkestracija checkout Sage |
| Payment | Simulirano plaćanje i evidencija transakcija |
| Gateway | Rutiranje, JWT validacija i autorizacija zahtjeva |

Svaki poslovni servis posjeduje vlastitu SQL Server bazu, DbContext i pristupne podatke. Lokalno se koristi jedna SQL Server instanca sa šest logički odvojenih baza. Nema direktnih međuservisnih pristupa bazama niti cross-database foreign key veza.

### Clean Architecture

Svaki poslovni mikroservis ima četiri projekta:

| Sloj | Odgovornost |
| --- | --- |
| API / Host | HTTP endpointi, konfiguracija i Dependency Injection |
| Application | Use caseovi, orkestracija i persistence apstrakcije |
| Domain | Entiteti, poslovna pravila i invarijante |
| Infrastructure | EF Core, repozitoriji, migracije, messaging i vanjske integracije |

```mermaid
flowchart TD
    API[API / Host] --> APP[Application]
    API --> INF[Infrastructure]
    INF --> APP
    INF --> DOM[Domain]
    APP --> DOM
```

Domain projekti nemaju projektne ni paketne zavisnosti. Application sloj definiše potrebne apstrakcije, a Infrastructure ih implementira. Namjenski Repository i Unit of Work pristupi koriste se prema potrebama pojedinačnih servisa, bez forsiranja univerzalnog generičkog repozitorija. Transakcijska koordinacija sa Wolverine Outboxom ostaje očuvana.

Gateway ostaje zaseban infrastrukturni projekt bez direktnih zavisnosti od poslovnih mikroservisa.

### Spremanje narudžbi i checkout poruka

U Order servisu `IOrderRepository` upravlja narudžbama, a `ICheckoutSagaRepository` učitava i dodaje sage. `IIntegrationEventPublisher` predaje komande i događaje Wolverine Outboxu. `IUnitOfWork.SaveAsync` poziva `SaveChangesAndFlushMessagesAsync` nakon završetka poslovne operacije.

Implementacije dijele jednu instancu `OrderSession` unutar istog DI scopea. Tako repozitoriji i izdavač poruka koriste isti `OrderDbContext` i Outbox. Promjene stanja i poruke za slanje spremaju se u istoj transakciji. Upiti za korisničke i administratorske prikaze ostaju u `IOrderReader`.

Namespace svakog servisa prati naziv projekta i putanju unutar njega. Na primjer, `CheckoutOrchestrator` se nalazi u `ShopHub.Order.Application.Features.Checkout`, a Wolverine handler u `ShopHub.Order.Infrastructure.Features.Checkout`.

### Domenska pravila

- `Basket` kontroliše izmjene stavki. Korpa može sadržavati do 50 različitih proizvoda, po 1–99 komada. Pri potvrdi narudžbe oduzimaju se kupljene količine. Promjena korpe i evidencija obrađene narudžbe spremaju se u istoj transakciji.
- `Product` provjerava naziv, opis, kategoriju, URL slike i pozitivnu cijenu prije izmjene. Katalog koristi vrijednosne objekte `Sku` za normalizovanu oznaku proizvoda i `Money` za iznose u BAM s najviše dvije decimale. Aplikacijski servis provjerava postojanje kategorije i jedinstvenost oznake.
- Izbor ishoda simuliranog plaćanja pripada aplikacijskom sloju. EF Core koristi postojeće kolone `RequestedPaymentOutcome` i `SimulateFailure` kao shadow properties. Ponovljeni pokušaji koriste isti izbor čak i nakon ponovnog učitavanja iz baze.

### Struktura repozitorija

```text
ShopHub/
├── infrastructure/
│   ├── keycloak/
│   ├── observability/
│   └── sql/
├── scripts/
├── src/
│   ├── BuildingBlocks/
│   │   ├── ShopHub.Common/
│   │   ├── ShopHub.Contracts/
│   │   ├── ShopHub.Messaging/
│   │   ├── ShopHub.Observability/
│   │   └── ShopHub.Persistence/
│   ├── Frontend/shophub-web/
│   ├── Gateway/ShopHub.Gateway/
│   └── Services/
│       ├── Identity/
│       ├── Catalog/
│       ├── Basket/
│       ├── Inventory/
│       ├── Order/
│       └── Payment/
├── tests/
│   ├── ShopHub.UnitTests/
│   ├── ShopHub.Basket.IntegrationTests/
│   ├── ShopHub.Catalog.IntegrationTests/
│   ├── ShopHub.Identity.IntegrationTests/
│   ├── ShopHub.Inventory.IntegrationTests/
│   ├── ShopHub.Order.IntegrationTests/
│   ├── ShopHub.Payment.IntegrationTests/
│   └── ShopHub.Checkout.EndToEndTests/
├── .env.example
├── docker-compose.yml
├── docker-compose.debug.yml
├── Directory.Build.props
├── Directory.Packages.props
├── global.json
└── ShopHub.slnx
```

Primjer strukture jednog servisa:

```text
Catalog/
├── ShopHub.Catalog/
├── ShopHub.Catalog.Application/
├── ShopHub.Catalog.Domain/
└── ShopHub.Catalog.Infrastructure/
```

BuildingBlocks biblioteke sadrže zajedničku tehničku infrastrukturu: autentifikaciju, obradu grešaka, integracijske ugovore, messaging, observability i persistence konfiguraciju.

## Distribuirani checkout

Order Service koordinira checkout pomoću orkestrirane Sage. Svaki servis izvršava vlastitu lokalnu transakciju i razmjenjuje komande i događaje preko RabbitMQ-a.

```mermaid
sequenceDiagram
    actor Customer
    participant O as Order
    participant B as Basket
    participant I as Inventory
    participant P as Payment
    Customer->>O: Checkout
    O->>B: Dohvati korpu
    O->>O: Kreiraj narudžbu i Sagu
    O-->>Customer: Narudžba kreirana
    O->>I: ReserveStock
    alt Zalihe dostupne
        I-->>O: StockReserved
        O->>P: ProcessPayment
        alt Plaćanje uspješno
            P-->>O: PaymentSucceeded
            O->>I: CommitStock
            I-->>O: StockCommitted
            O->>O: Confirmed
            O->>B: OrderConfirmed
            B->>B: Ukloni kupljene stavke
        else Plaćanje odbijeno
            P-->>O: PaymentFailed
            O->>I: ReleaseStock
            I-->>O: StockReleased
            O->>O: Cancelled
        end
    else Nedovoljno zaliha
        I-->>O: StockRejected
        O->>O: Cancelled
    end
```

Narudžbe čuvaju historijske podatke o proizvodima i cijenama. Kod neuspješnog checkouta korpa se zadržava, a rezervisane zalihe se oslobađaju kada je potrebna kompenzacija.

### Pouzdanost i recovery

- **Transactional Outbox / Inbox:** trajno spremanje i obrada poruka gdje je konfigurirano.
- **Idempotency:** zaštita od ponavljanja poslovnih efekata pri ponovnoj isporuci poruka.
- **Optimistic concurrency:** zaštita konkurentnih izmjena korpe i zaliha.
- **Duplicate checkout protection:** CheckoutId i verzija korpe sprečavaju dupliciranje aktivnih narudžbi za istu korpu.
- **Automatic recovery:** ponovno slanje komandi u fazama `AwaitingStock`, `AwaitingPayment`, `AwaitingStockCommit` i `AwaitingStockRelease`.
- Ako `StockReserved` stigne nakon otkazivanja, Order šalje `ReleaseStock` bez promjene stanja narudžbe. Inventory oslobađa rezervaciju samo jednom. Duplikati tokom plaćanja ili nakon potvrde narudžbe ne pokreću oslobađanje.
- **Manual recovery:** administrator može pokrenuti dozvoljeni retry nakon iscrpljivanja automatskih pokušaja i prelaska u prikaz *Needs review*.

### Provjera cijena i izmjena proizvoda

Uz `POST /api/orders` klijent šalje `expectedItems` sa poljima `productId`, `quantity` i `unitPrice` za svaku prikazanu stavku. Order poredi prikaz s korpom i aktuelnim cijenama iz kataloga. U slučaju neslaganja vraća HTTP 409 (`urn:shophub:checkout:items-changed`). Kupac pregleda osvježene iznose i ponovo potvrđuje kupovinu. Ponovljeni zahtjev sa istim checkout identifikatorom koristi originalni prikaz stavki.

Catalog vraća `rowVersion` u heksadecimalnom obliku. Klijent šalje tu vrijednost u tijelu PUT zahtjeva i kao parametar `?rowVersion=...` pri deaktiviranju proizvoda. Nakon HTTP 409 treba ponovo otvoriti proizvod i pregledati izmjene.

### Više narudžbi dok Payment nije dostupan

Nakon što Order vrati identifikator narudžbe, kupac može izmijeniti korpu i poslati novu narudžbu. Ako rezultat slanja nije poznat, frontend čuva originalni `CheckoutId` i stavke za sigurno ponavljanje. Ista verzija korpe ostaje zaštićena od duplog checkouta.

Svaka nova narudžba obuhvata **sve prikazane stavke**. Ako kupac prvo naruči jedan proizvod, a zatim poveća količinu na dva i ponovo naruči, potvrda obje narudžbe ukupno naplaćuje tri komada. Svaka narudžba ima svoju rezervaciju, iznos i brojač pokušaja. Potvrda oduzima kupljene količine iz trenutne korpe.

### Dozvola za naplatu i Needs review

Svaka poruka `ProcessPayment` nosi UTC rok `ChargeBefore`. Order ga računa prema preostalim automatskim pokušajima i posljednjem intervalu čekanja. Uz zadane postavke to su najviše 40 sekundi za početnu poruku, zatim 30, 20 i 10 sekundi za ponavljanja. Nakon 3/3 i posljednjeg intervala od 10 sekundi sve automatske dozvole su istekle.

Ako se Payment tada pokrene, stare poruke ne kreiraju plaćanje. U detaljima narudžbe administrator može izabrati **Retry payment**. Samo ta narudžba dobija novi interval od 10 sekundi. Ako Payment ostane ugašen, potreban je novi ručni pokušaj. Brojač automatskih pokušaja se ne resetuje. Već pokrenuta plaćanja i dalje se provjeravaju i mogu završiti potvrdom ili kompenzacijom.

Order, Payment i SQL Server trebaju usklađene satove. Ne skraćuj interval ili broj pokušaja dok postoje važeće dozvole. Ažuriraj Order i Payment zajedno jer novi Payment tretira poruke bez roka kao istekle. Simulirani provajder provjerava rok u samoj SQL naredbi za upis transakcije.

### Otkazivanje iz Needs review

Administrator šalje `POST /api/admin/orders/{id}/cancel?phase={phase}`. Order provjerava da faza i dalje odgovara prikazu i da je narudžba u stanju *Needs review*. HTTP 202 označava prihvaćen zahtjev. Konačan status je vidljiv u detaljima narudžbe.

- `AwaitingStock` otkazuje narudžbu i oslobađa eventualnu rezervaciju.
- `AwaitingPayment` trajno bilježi zahtjev za otkazivanje. Potvrđena naplata nastavlja checkout, a potvrđeno otkazivanje pokreće oslobađanje zaliha.
- `AwaitingStockRelease` već je u postupku otkazivanja. Administrator može ponoviti oslobađanje.
- `AwaitingStockCommit` znači da je naplata uspjela. Otkazivanje je blokirano jer povrat novca nije implementiran.

Prije pokretanja ažuriraj servise i frontend zajedno. Catalog i Order imaju nove migracije `ProductRowVersion` i `PaymentCancellationRequested`.

### Oporavak prekinutog plaćanja

Simulirani provajder čuva konačni ishod u tabeli `SimulatedProviderTransactions` u PaymentDb, odvojeno od ažuriranja zapisa `Payments`. Prva naplata ili otkazivanje za isti `PaymentId` određuje ishod svih narednih pokušaja. Prije pokretanja nove verzije primijeni migraciju `SimulatedProviderTransactions` (automatski u Development okruženju).

Za postojeći `Pending` zapis Payment prvo provjerava stanje kod provajdera. Ako transakcija ne postoji, može ponoviti naplatu s istim ključem do isteka roka. Jedan poziv traje najviše 5 sekundi (`PaymentProcessing:ProviderTimeout`). Za neriješen pokušaj Wolverine zakazuje dodatnu provjeru po isteku 30 sekundi od kreiranja plaćanja (`PaymentProcessing:PendingTimeout`).

Po isteku roka Payment traži otkazivanje ako transakcija još traje ili ne postoji. Potvrđena naplata nastavlja checkout. Tek potvrđeno odbijanje ili otkazivanje pokreće `PaymentFailed` i oslobađanje zaliha. Ako provajder ne može potvrditi ishod, plaćanje ostaje `Pending` za naredni automatski ili administratorski pokušaj.

```mermaid
flowchart TD
    A[Checkout faza čeka rezultat] --> B{Rezultat primljen?}
    B -->|Da| C[Nastavak Sage]
    B -->|Ne| D{Preostali automatski pokušaji?}
    D -->|Da| E[Retry preko Outboxa]
    E --> A
    D -->|Ne, nakon isteka čekanja| F[Needs review]
    F --> G[Dozvoljeni admin retry]
    G --> A
```

Sistem koristi eventual consistency, a ne globalnu distribuiranu transakciju. Ne garantuje exactly-once isporuku poruka; cilj je spriječiti ponavljanje poslovnih efekata u podržanim scenarijima.

## Pokretanje aplikacije

### Preduvjeti

Git, Docker sa Compose v2 i PowerShell 7. Za razvoj izvan kontejnera potrebni su .NET 10 SDK prema `global.json` i Node.js 22 LTS (22.12 ili noviji) sa npm-om.

```powershell
git clone https://github.com/ismailrascicgithub/shophub.git
cd shophub
pwsh -File scripts/initialize-local-environment.ps1
docker compose config --quiet
docker compose up -d --build
docker compose ps
```

Setup skripta kreira `.env` na osnovu `.env.example` i generiše lokalne lozinke. Postojeća konfiguracija se ne prepisuje. `.env` ne treba commitovati.

| Servis | Lokalna adresa |
| --- | --- |
| ShopHub | http://localhost:3000 |
| API Gateway | http://localhost:5000 |
| Keycloak | http://localhost:8080 |
| RabbitMQ Management | http://localhost:15672 |
| Grafana | http://localhost:3001 |

Demo korisnici su `customer.demo` i `admin.demo`. Lozinke se nalaze u lokalnom `.env` fajlu pod `KEYCLOAK_DEMO_CUSTOMER_PASSWORD` i `KEYCLOAK_DEMO_ADMIN_PASSWORD`.

Zaustavljanje okruženja uz zadržavanje trajnih volumena:

```powershell
docker compose down
```

> `docker compose down -v` briše pripadajuće volumene i podatke. Koristi ga samo za namjerni potpuni reset lokalnog okruženja.

### Lokalni razvoj

```powershell
dotnet tool restore
dotnet restore ShopHub.slnx
dotnet build ShopHub.slnx -c Release
```

Za EF Core migracije koristi Infrastructure projekt odgovarajućeg servisa kao target, a njegov API host kao startup projekt. Postojeće migracije nalaze se u Infrastructure sloju.

Za frontend razvoj:

```powershell
docker compose stop frontend
cd src/Frontend/shophub-web
npm ci
npm run dev
```

Za direktan pristup mikroservisima i njihovoj OpenAPI/Scalar dokumentaciji:

```powershell
docker compose -f docker-compose.yml -f docker-compose.debug.yml up -d --build
```

Debug portovi: Identity 5101, Catalog 5102, Basket 5103, Inventory 5104, Order 5105, Payment 5106. Primjer: http://localhost:5102/scalar/v1.

## Testiranje

GitHub Actions workflow [ShopHub CI](.github/workflows/ci.yml) pokreće se za push, pull request i ručno pokretanje. Dva posla se izvršavaju paralelno.

- Backend koristi SDK iz `global.json`, radi Release build i pokreće unit testove. Integracijski testovi koriste privremeni SQL Server 2022 sa zasebnim testnim bazama i lozinkom generisanom za to pokretanje.
- Frontend koristi Node.js 24 i pokreće lint, Vitest, produkcijski build i Playwright testove u Chromiumu.

CI ne zahtijeva lokalni `.env`. Distribuirani checkout E2E scenariji pokreću se zasebno u namjenskom Docker okruženju.

Testovi su organizovani u Unit, Integration i End-to-End cjeline.

### Frontend testovi

Iz korijenskog direktorija projekta pokreni sljedeće komande uz Node.js 24.

```powershell
cd src/Frontend/shophub-web
npm ci
npm run lint
npm test
npm run build
npx playwright install chromium --only-shell
npm run test:e2e
```

Vitest i React Testing Library provjeravaju pristup rutama, promjene količine i ponavljanje checkouta. MSW simulira HTTP odgovore za checkout. Za automatsko ponavljanje testova tokom razvoja koristi `npm run test:watch`.

Playwright pokreće zaseban Vite server na `127.0.0.1:4173`. Testovi u pregledniku simuliraju Keycloak i API, uključujući osvježavanje korpe nakon potvrde stare narudžbe. SQL testovi u `ShopHub.Basket.IntegrationTests` provjeravaju očuvanje stavki i verzije u bazi. Za provjeru stvarnih servisa koristi distribuirane checkout testove.

Početna stranica se učitava odmah. Katalog, korpa, checkout, profil, narudžbe i administratorske stranice učitavaju se tek pri otvaranju odgovarajuće rute. Za poređenje veličine početnog JavaScripta uključi i datoteke navedene u `modulepreload` oznakama u `dist/index.html`.

### Unit i Integration testovi

Unit testovi ne zahtijevaju pokrenut Docker:

```powershell
dotnet test tests/ShopHub.UnitTests -c Release
```

Integration testovi koriste stvarni SQL Server i namjenske testne baze. Uz pokrenut lokalni SQL Server, iz root direktorija izvrši:

```powershell
$sqlPassword = ((Get-Content .env | Where-Object { $_ -match '^SQL_SERVER_PASSWORD=' }) -split '=', 2)[1]
$sqlPort = ((Get-Content .env | Where-Object { $_ -match '^SQL_SERVER_PORT=' }) -split '=', 2)[1]
$env:SHOPHUB_INVENTORY_TEST_CONNECTION = "Server=tcp:127.0.0.1,$sqlPort;Database=InventoryTestDb;User Id=sa;Password=$sqlPassword;TrustServerCertificate=True"
$env:SHOPHUB_BASKET_TEST_CONNECTION = "Server=tcp:127.0.0.1,$sqlPort;Database=BasketTestDb;User Id=sa;Password=$sqlPassword;TrustServerCertificate=True"
$env:SHOPHUB_PAYMENT_TEST_CONNECTION = "Server=tcp:127.0.0.1,$sqlPort;Database=PaymentTestDb;User Id=sa;Password=$sqlPassword;TrustServerCertificate=True"
$env:SHOPHUB_CATALOG_TEST_CONNECTION = "Server=tcp:127.0.0.1,$sqlPort;Database=CatalogTestDb;User Id=sa;Password=$sqlPassword;TrustServerCertificate=True"
$env:SHOPHUB_IDENTITY_TEST_CONNECTION = "Server=tcp:127.0.0.1,$sqlPort;Database=IdentityTestDb;User Id=sa;Password=$sqlPassword;TrustServerCertificate=True"
$env:SHOPHUB_ORDER_TEST_CONNECTION = "Server=tcp:127.0.0.1,$sqlPort;Database=OrderTestDb;User Id=sa;Password=$sqlPassword;TrustServerCertificate=True"
dotnet test ShopHub.slnx -c Release
```

Koristi isključivo namjenske testne baze jer testovi mogu mijenjati ili ponovo kreirati njihove podatke.

Order testovi koriste SQL Server i lokalne Wolverine redove za provjeru Outboxa. Basket i Catalog odgovore simuliraju testni klijenti. Za provjeru komunikacije preko RabbitMQ-a koristi end-to-end testove.

### End-to-End checkout testovi

Uz pokrenuto namjensko lokalno Docker okruženje:

```powershell
.\scripts\test-checkout.ps1
```

Prošireni scenariji:

```powershell
.\scripts\test-checkout.ps1 -VerifyReview -VerifyPhaseRecovery
```

Skripta provjerava uspješan checkout, konkurentne zahtjeve, zaštitu od duplikata, recovery rezervacije, plaćanja i zaliha te administratorski retry. Uz oba prekidača dodatno zaustavlja Payment, kreira tri verzije korpe i čeka da sve tri narudžbe dođu u Needs review. Nakon pokretanja provjerava da nema novih naplata, ponavlja samo drugu narudžbu i otkazuje preostale dvije. Prošireni testovi mogu trajati više minuta. Skripta privremeno pauzira servise i ostavlja testne narudžbe u lokalnim bazama. Ne pokretati je u produkciji.

## Sigurnost

Keycloak upravlja autentifikacijom, registracijom, korisničkim podacima za prijavu i ulogama. React koristi Authorization Code Flow sa PKCE bez client secreta. Gateway i pojedinačni servisi validiraju JWT i primjenjuju autorizacijske politike.

| Uloga | Pristup |
| --- | --- |
| Anonymous | Javni katalog i dostupnost proizvoda |
| Customer | Vlastiti profil, korpa, checkout i narudžbe |
| Admin | Upravljanje katalogom i zalihama, pregled narudžbi i dozvoljeni recovery |

Pristup korisničkim resursima provjerava se na backendu. Frontend zaštita ruta nije sigurnosna granica. Lokalni `shophub-cli` klijent namijenjen je testiranju API-ja, ne produkciji.

## API pregled

Base URL: `http://localhost:5000`. Svi poslovni API zahtjevi prolaze kroz Gateway.

| Servis | Endpointi | Pristup |
| --- | --- | --- |
| Identity | `GET, PUT /api/identity/me` | Customer |
| Catalog | `GET /api/categories`, `GET /api/categories/{id}`, `GET /api/products`, `GET /api/products/{id}` | Public |
| Catalog | `POST /api/categories`, `PUT, DELETE /api/categories/{id}`, `POST /api/products`, `PUT, DELETE /api/products/{id}` | Admin |
| Catalog | `GET /api/admin/products`, `GET /api/admin/products/{id}` | Admin |
| Basket | `GET, DELETE /api/basket`, `POST /api/basket/items`, `PUT, DELETE /api/basket/items/{productId}` | Customer |
| Inventory | `GET /api/inventory`, `GET, PUT /api/inventory/{productId}` | Admin |
| Inventory | `GET /api/inventory/availability/{productId}` | Public |
| Order | `GET, POST /api/orders`, `GET /api/orders/{id}` | Customer |
| Order | `GET /api/admin/orders`, `GET /api/admin/orders/{id}` | Admin |
| Order | `POST /api/admin/orders/{id}/cancel?phase={phase}` | Admin |
| Order | `POST /api/admin/orders/{id}/retry-checkout/{phase}`, `POST /api/admin/orders/{id}/retry-stock-commit` | Admin |
| Payment | `GET /api/payments/order/{orderId}` | Owner ili Admin |

API koristi standardne HTTP statusne kodove i Problem Details odgovore gdje je primjenjivo. Detaljni ugovori dostupni su kroz OpenAPI i Scalar u debug okruženju.

## Observability

```mermaid
flowchart LR
    S[Gateway i mikroservisi] -->|Serilog JSON| A[Grafana Alloy]
    A --> L[Loki]
    S -->|OTLP traces| O[OpenTelemetry Collector]
    O --> T[Tempo]
    L --> G[Grafana]
    T --> G
```

Grafana omogućava pregled logova, distribuiranih traceova i lokalnog ShopHub dashboarda. Correlation ID i identifikator narudžbe pomažu u praćenju zahtjeva i checkout procesa kroz više servisa.

```powershell
docker compose logs --tail=100
docker compose exec rabbitmq rabbitmqctl list_queues name messages_ready messages_unacknowledged consumers
```

Servisi izlažu health endpointe `/health/live`, `/health/ready` i `/health` za lokalnu dijagnostiku.

## Ograničenja i budući razvoj

ShopHub je namijenjen tehničkoj demonstraciji i lokalnom razvoju, a ne neposrednom produkcijskom korištenju.

- Plaćanje je simulirano. Integracija stvarnog provajdera zahtijeva podršku za idempotentnu naplatu, provjeru statusa i sigurno otkazivanje.
- Infrastruktura koristi lokalnu konfiguraciju, HTTP i jednu SQL Server instancu.
- Produkcijski TLS, upravljanje tajnama, visoka dostupnost, CI/CD i load testing nisu obuhvaćeni trenutnim opsegom.
- Automatizovani browser E2E testovi nisu dio postojeće testne strukture.
- Dostava, porezi, popusti, povrati novca i vanjske fulfillment integracije nisu implementirani.

Verzija 2.0.0 stavlja fokus na jasne arhitektonske granice, održivost koda, pouzdanost distribuiranog checkouta i automatizovano testiranje postojećih funkcionalnosti.
