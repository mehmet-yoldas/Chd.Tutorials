![Chd.Tutorials](Docs/images/banners/tutorials.gif)

<p align="center">
  <img src="Docs/images/logo.gif" alt="Project logo" width="200" />
</p>

# CHD Tutorials

[Read this page in Turkish](README.tr.md)

**Every .NET project rebuilds the same foundation before the first feature ships. CHD breaks that foundation into loosely coupled packages so your team can focus directly on the business problem. It is not an all-in-one framework — it gives you the building blocks, and you can use any single package on its own in an existing project.**

- **Speed.** The time a project spends on plumbing goes to the product. A team reaches its first working feature in days, and every later feature starts from the same head start. *For example, a message broker is one line in `Program.cs`.*
- **One way of doing things.** Caching, logging, configuration, and messaging follow the same pattern in every service. Code reviews focus on business logic, and anyone on the team can read anyone else's service. *For example, `[Cache]` looks the same on every method that uses it.*
- **Architecture you do not have to design.** Dependency injection, configuration, and background services are already decided. A new developer is productive in the first week, and a new project starts with a structure the team already trusts. *For example, every consumer is a hosted service registered the same way.*
- **Fewer production surprises.** The hard cases are handled inside the library: concurrent requests, retries, failed messages, and unsafe input. Bugs that usually appear under real load are closed before release. *For example, the same payment cannot be processed twice.*
- **Lower running cost.** Less infrastructure to install, operate, and pay for. Some capabilities run inside your application, and stored data takes less space. *For example, full-text search runs from a folder on disk.*
- **Business changes without releases.** Rules and screens that change often live in definitions. The business adapts in hours, and developers stay on new work. *For example, an approval route is edited in Designer.*

Less code to write, less code to review, and fewer places for a bug to hide: that is how CHD makes delivery faster.

## Contents

- [Demo Applications & Performance Tests](#demos-benchmarks)
  - [What each benchmark measures](#benchmark-measures)
  - [What does this repository demonstrate?](#repository-demonstrates)
- [Start with a working demo](#start-with-a-working-demo)
- [Demo Information](#demo-information)
- [Recommended learning path](#recommended-learning-path)
- [Run the projects](#run-the-projects)
- [Libraries and use cases](#libraries-and-use-cases)
- [License](#license)

<details>
<summary><h2><a id="demos-benchmarks"><img src="Docs/images/expand-plus.svg" width="18" height="18" alt="+"></a> Demo Applications &amp; Performance Tests</h2></summary>

<blockquote>

This training is demo applications and benchmark tests. `Chd.Tutorials.Launcher` opens both. Set it as the startup project and press F5.

**Demo applications, menu 1–12.** A screen and an API. You do the business task, then read the code that did it.

**Benchmarks, menu B1–B8.** The same libraries under load. Each run opens its Grafana dashboard at http://localhost:3347 (`admin` / `admin`). Until the first numbers arrive, the top line names the measurement. How to read the charts is at the bottom of that dashboard. When the monitoring stack is set up, either by a benchmark run in `Chd.LoadTests` or by `Executables/start-monitoring.bat` (`.sh`), you are asked for the dashboard language: English (default, press Enter) or Turkce.

<details>
<summary><h3><a id="benchmark-measures"><img src="Docs/images/expand-plus.svg" width="18" height="18" alt="+"></a> What each benchmark measures</h3></summary>

<blockquote>

| Menu | What runs | What it compares | How to read a number |
|---|---|---|---|
| **B1** Lock | 60 seconds. Each call takes a Redis lock, waits 50 ms, and releases it. Four calls have their own lock. Four calls share one lock. | **Own key:** each call has its own door and waits for nobody. **Shared key:** one door. The others wait outside. The work is the same 50 ms. | **3** on shared/own means the shared lock took about three times as long. **0.05** seconds is 50 ms. |
| **B2** Idempotency | 60 seconds, 8 calls at a time. The same payment number is sent again. The first call does 30 ms of work and writes "done" in Redis. Later calls read that record and skip the work. | One workload. Two libraries are not side by side. | The call count climbs as calls finish. **p50** is a typical call, **p95** a slow one. **0.04** seconds is 40 ms. The work itself is 30 ms. |
| **B3** Saga | 2 minutes, 10 orders at once. Each order writes three steps to Redis: reserve stock (20 ms), take payment (30 ms), open shipment (25 ms). | One workload. The chart is one order from the first step to the last. | The three steps are **0.075** seconds. Time above that is the Redis record. |
| **B4** Mixed | 3 minutes. Lock, repeated payment, and saga run at the same time. | How fast each stays while the other two are also running. This run has no shared lock. | The shared-key line stays empty. That is this test. |
| **B5** Lock, idempotency, saga, and mixed | Those four run one after another. About 10 minutes. Mapping and logging are not included. | A timeline. One test finishes, its line flattens, and the next test's line rises. | The lock section uses the B1 reading. Payment and saga sections fill when those tests start. |
| **B6** Mapping | The same 1,000 order rows are copied by both libraries. Price, tax, discount, and Active/Passive use the same formula. The run is 20 seconds at 1 copy, 20 at 2, and 20 at 4. | **CHD:** the copy is generated when the project builds. **AutoMapper:** the copy is done at runtime. The higher line copies more rows per second. | A slowdown of **2** means AutoMapper took about twice as long on a slow row. A batch number is the slow 1,000-row copy, in seconds. The smaller number is faster. |
| **B7** Logging | The same two methods run for 60 seconds: one adds two numbers, one throws. Both libraries write the same fields to separate files. The run is 20 seconds at 1 copy, 20 at 2, and 20 at 4. | **Castle** builds the full interceptor injection. **CHD** is the `[Logged]` attribute on the method and `UseLogger` in setup. No injection. Castle is a little slower. | A Castle/CHD ratio of **1.5** means Castle took about 50% longer on a slow call. **entry** is the log at method start. **exception** is the log when the method throws. |
| **B8** Mediator | Both libraries run 1,000 `Send` calls and 1,000 `Publish` calls per batch for 60 seconds, with no pipeline behaviors. The run is 20 seconds at 1 copy, 20 at 2, and 20 at 4. | **CHD** generates the handler dispatch and DI registration at build time. **MediatR** resolves handlers at runtime with reflection. | A MediatR/CHD ratio of **2** means MediatR took about twice as long on a slow call. The allocation chart shows bytes allocated per call. |

</blockquote>

</details>

<details>
<summary><h3><a id="repository-demonstrates"><img src="Docs/images/expand-plus.svg" width="18" height="18" alt="+"></a> What does this repository demonstrate?</h3></summary>

<blockquote>

| Business need | CHD solution | Working example |
|---|---|---|
| Prevent conflicting operations across multiple instances | Redis-based distributed lock, idempotency, and saga coordination | Stock, payment, and order scenarios |
| Remove repetitive DTO/entity conversion code | Compile-time generated, strongly typed C# mappings | POS models and mapping benchmark |
| Apply logging and caching consistently | Attribute-based cross-cutting concerns | Product API operations |
| Version database structure and seed data | C# migrations with explicit `Up` and `Down` methods | POS PostgreSQL schema and sample data |
| Change approval processes without redeploying code | Stored workflow definitions with guards and actions | Purchase approval demo |
| Produce consistent CRUD screens quickly | C# metadata consumed by an API and React UI | POS administration panel |
| Store files and deliver images at the right size and weight | S3-compatible storage with stream-based image processing on upload and on read | Object storage |
| Keep evolving data without migrations | A shared MongoDB connection with `IMongoDatabase` ready for dependency injection | NoSQL notes |
| Respond quickly while follow-up work runs elsewhere | Kafka publishing with hosted consumers, and typed RabbitMQ queues | MessageBrokers |
| Show changes on every screen the moment they happen | A configured WebSocket server with broadcast and server push | WebSocket room |
| Full-text search over your own content without running a search cluster | An embedded Lucene index on disk, written and searched in one call each | Book search |
| Collect sensor readings without installing a broker | An MQTT broker and subscriber that start with the application | Climate sensor |
| Decide who can open a page | A token from the identity server, with the role carried on it | Chd Identity Server |

</blockquote>

</details>

</blockquote>

</details>

## Start with a working demo

Demos are menu 1–12. Benchmarks are B1–B8, in the table above. The easiest way to open either one is `Chd.Tutorials.Launcher`:

1. Start Docker Desktop for **Workflow After**, **Chd Auto UI**, **Object storage**, **NoSQL notes**, **MessageBrokers**, **Chd Identity Server**, and **Distributed Coordination**. **Workflow Before** uses SQLite and does not require Docker. **WebSocket room**, **Book search**, and **Climate sensor** do not require Docker.
2. In Visual Studio, set `Chd.Tutorials.Launcher` as the startup project.
3. Press F5 and choose a demo from the menu.
4. Try the user-facing flow first, then inspect the API and source code behind the decision.

<details>
<summary><h2><a id="demo-information"><img src="Docs/images/expand-plus.svg" width="18" height="18" alt="+"></a> Demo Information</h2></summary>

<blockquote>

Set `Chd.Tutorials.Launcher` as the startup project and press **F5**, then choose the menu number shown under each demo.


<details>
<summary><h3><a id="demo-1-chd-auto-ui"><img src="Docs/images/expand-plus.svg" width="18" height="18" alt="+"></a> 1. Chd Auto UI</h3></summary>

<blockquote>

A point-of-sale application with product, category, customer, supplier, sales, and stock movement screens. Every form and grid comes from attributes on a C# class: the API publishes that description and one React package draws it.

**How to run:** menu **1**. Screen http://localhost:4000/, API http://localhost:5218/, data in `chd_pos`. Docker Desktop must be running. [POS walkthrough](AutoUI/Chd.Pos.Api/README.md).

**What you gain:**

- A new screen is a C# class with a few [Chd.AutoUI](https://www.nuget.org/packages/Chd.AutoUI) attributes, so your time goes to the data and the process instead of page layout.
- Every module gets the same form and grid, drawn by one React package, [qp-auto-ui-react](https://www.npmjs.com/package/qp-auto-ui-react).
- The same application shows [Chd.Mapping.Roslyn](https://www.nuget.org/packages/Chd.Mapping.Roslyn) (DTO and entity assignments generated when the project builds), [Chd.Logging](https://www.nuget.org/packages/Chd.Logging), [Chd.Caching](https://www.nuget.org/packages/Chd.Caching), and [Chd.Migrations](https://www.nuget.org/packages/Chd.Migrations) working together.

</blockquote>

</details>

<details>
<summary><h3><a id="demo-2-3-workflow"><img src="Docs/images/expand-plus.svg" width="18" height="18" alt="+"></a> 2–3. Workflow: purchase approval</h3></summary>

<blockquote>

The same purchase-request screens, built twice. A request passes through IT security, the department manager, finance, compliance, and the general manager, and the next approver depends on the amount, department, category, urgency, and whether the purchase is international.

**How to run:** open the two menu options and compare them.

- **Before Chd.Workflow Implementation (traditional approach):** menu **2**. The next approval step is decided by C# conditions in `Route`, in the API source code. Screen http://localhost:3337/, API http://localhost:3336/, standalone SQLite database. Docker is not required.
- **After Chd.Workflow Implementation:** menu **3**. The next approval step comes from a [Chd.Workflow](https://www.nuget.org/packages/Chd.Workflow) definition stored in the database, which an authorized user can change in Designer. Screen http://localhost:3339/, API http://localhost:3338/, data in `chd_purchasing_workflow`. Docker Desktop must be running.

**What you gain:**

- The approval route is a drawing in Designer. Changing a routing rule needs no code update and no new release.
- A request already on the path keeps its own copy of the route, and a new request starts on the new one.
- The service only names the action (submit, approve, reject, revise). The engine takes the matching transition, runs the guard and the handler, and writes a history row.

Read the [Chd.Workflow guide](./Docs/Chd.Workflow.md) and the [Before/After code comparison](./Docs/Chd.Workflow.Purchasing.md) for the details.

</blockquote>

</details>

<details>
<summary><h3><a id="demo-4-object-storage"><img src="Docs/images/expand-plus.svg" width="18" height="18" alt="+"></a> 4. Object storage</h3></summary>

<blockquote>

Photos, videos, and files go to S3-compatible MinIO through [Chd.Min.IO](https://www.nuget.org/packages/Chd.Min.IO). Images are processed on the upload stream: format, size limit, and dimensions, with resizing on read.

**How to run:** menu **4**. Screen http://localhost:3349/, API http://localhost:3348/, pictures and videos stored in MinIO on port 3340, MinIO console http://localhost:3341/ (`minioadmin` / `minioadmin`, bucket `gallery`). Docker Desktop must be running. [Object storage walkthrough](ObjectStorage/Chd.Gallery.Api/README.md).

**What you gain:**

- Images are stored in their final form, so storage stays lean and pages load fast, and your team writes no imaging code.
- One stored original serves any size or aspect ratio on read.
- A screenshot saved as PNG without transparency is stored as JPEG, and PNG is kept only where transparency is real. The stored size on the card shows the saving.
- A replaced file keeps its previous version, a deleted file stays recoverable, and the same calls can write to a local file server folder.

</blockquote>

</details>

<details>
<summary><h3><a id="demo-5-nosql-notes"><img src="Docs/images/expand-plus.svg" width="18" height="18" alt="+"></a> 5. NoSQL notes</h3></summary>

<blockquote>

A notes screen on MongoDB through [Chd.Mongo.Client](https://www.nuget.org/packages/Chd.Mongo.Client). The controller receives `IMongoDatabase` through dependency injection and works with the full driver API.

**How to run:** menu **5**. Screen http://localhost:3351/, API http://localhost:3350/, MongoDB on port 3342 (`mongoadmin` / `mongoadmin`, database `notes`). Docker Desktop must be running. [Notes walkthrough](NoSql/Chd.Notes.Api/README.md).

**What you gain:**

- One call, `AddMongoDB()`, reads the `MongoDB` section and registers a shared client and `IMongoDatabase`.
- Filters, projections, and every other driver feature stay available, because you work with the driver itself.
- New fields appear on a document the moment you add them to the class, so no migration is needed.

</blockquote>

</details>

<details>
<summary><h3><a id="demo-6-messagebrokers"><img src="Docs/images/expand-plus.svg" width="18" height="18" alt="+"></a> 6. MessageBrokers</h3></summary>

<blockquote>

Work is handed to Kafka and RabbitMQ with [Chd.Kafka](https://www.nuget.org/packages/Chd.Kafka) and [Chd.MQ](https://www.nuget.org/packages/Chd.MQ). The API returns at once, and each note appears on the screen when its consumer receives it.

**How to run:** menu **6**. Screen http://localhost:3353/, API http://localhost:3352/, Kafka on port 3343, RabbitMQ on port 3344 (`rabbitadmin` / `rabbitadmin`, management http://localhost:3345/). Docker Desktop must be running. [MessageBrokers walkthrough](MessageBrokers/Chd.Dispatch.Api/README.md).

**What you gain:**

- The user gets a quick answer while follow-up work runs elsewhere.
- Kafka and RabbitMQ are set up the same way: one producer registration and one typed consumer registration, and publishing is one call.
- A consumer receives the message already deserialized in `HandleAsync`. A failing message is retried and can be moved to a dead-letter topic or queue.

</blockquote>

</details>

<details>
<summary><h3><a id="demo-7-websocket-room"><img src="Docs/images/expand-plus.svg" width="18" height="18" alt="+"></a> 7. WebSocket room</h3></summary>

<blockquote>

Two clients stay connected, every message reaches both, and the API can push an announcement on its own. It uses [Chd.Web.Socket](https://www.nuget.org/packages/Chd.Web.Socket).

**How to run:** menu **7**. Screen http://localhost:3355/, API http://localhost:3354/, socket `ws://localhost:6502/room`. Docker is not required. [Room walkthrough](Socket/Chd.Room.Api/README.md).

**What you gain:**

- A real-time server from one registration, `AddWebSocketServices<T>()`, configured from the `WebSocketConfig` section.
- `OnOpen`, `OnMessage`, and `OnClose` hooks, with broadcast to every open connection.
- Server push with `BroadcastMessage`, so the API can notify every screen without waiting for a request.

</blockquote>

</details>

<details>
<summary><h3><a id="demo-8-book-search"><img src="Docs/images/expand-plus.svg" width="18" height="18" alt="+"></a> 8. Book search</h3></summary>

<blockquote>

Full-text search over fifteen hadith books, eight Turkish and seven English, using [Chd.ElasticSearch](https://www.nuget.org/packages/Chd.ElasticSearch). The books are downloaded with live progress, indexed page by page with Lucene on disk, and every page that contains the word is found with its book name and page number.

**How to run:** menu **8**. Screen http://localhost:3357/, API http://localhost:3356/, Lucene indexes in `Search/Chd.Books.Api/data`. Docker is not required. [Book search walkthrough](Search/Chd.Books.Api/README.md).

**What you gain:**

- Search without a search cluster: the index is a folder on disk.
- Each language is indexed and searched with its own analyzer.
- You index a class and query it in one call each, and the results can be browsed page by page.

</blockquote>

</details>

<details>
<summary><h3><a id="demo-9-climate-sensor"><img src="Docs/images/expand-plus.svg" width="18" height="18" alt="+"></a> 9. Climate sensor</h3></summary>

<blockquote>

A simulated room sensor publishes temperature and humidity, and the screen draws each reading on a thermometer and a humidity drop and as text. It uses [Chd.MQTT](https://www.nuget.org/packages/Chd.MQTT).

**How to run:** menu **9**. Screen http://localhost:3359/, API http://localhost:3358/, broker localhost:3360 (`sensor` / `sensor`). Docker is not required. The sensor sends every 5 seconds, and you can change the interval on the screen. [Climate sensor walkthrough](Mqtt/Chd.Climate.Api/README.md).

**What you gain:**

- The MQTT broker and the subscriber start with your application, so a sensor can publish straight into your process.
- One registration, `AddMQTTServer<ClimateHandler, MQTTServerServiceBase>("sensors/room")`, sets up both.
- Your handler receives every message as plain text and decides what to do with it.

</blockquote>

</details>

<details>
<summary><h3><a id="demo-10-identity-server-symmetric"><img src="Docs/images/expand-plus.svg" width="18" height="18" alt="+"></a> 10. Chd Identity Server (symmetric)</h3></summary>

<blockquote>

Users, roles, and applications are edited in `service_authorization_db`. The office screen asks the identity API for a token and opens Orders, Payroll, Supplies, and Notices according to the role on that token. It uses [Chd.Security](https://www.nuget.org/packages/Chd.Security) and [Chd.Migrations](https://www.nuget.org/packages/Chd.Migrations).

**How to run:** menu **10**. Tables http://localhost:3365/, identity API http://localhost:3364/, office screen http://localhost:3363/. The password matches the name. Accounts are `admin`, `selman`, `selim`, `taha`, and `munibe`, application `Office`. Docker Desktop must be running. [Chd Identity Server walkthrough](Security/Chd.Identity.Api/README.md).

**What you gain:**

- A JWT from one registration: the office API needs a single `UseJwtTokenAuthorization` line.
- The role travels on the token, so each page reads it and decides what the user can open.
- The schema and the starting rows are migrations, so the database is created the same way every time.

</blockquote>

</details>

<details>
<summary><h3><a id="demo-11-identity-server-asymmetric"><img src="Docs/images/expand-plus.svg" width="18" height="18" alt="+"></a> 11. Chd Identity Server (asymmetric RSA)</h3></summary>

<blockquote>

The same screens, with a different way of trusting the token. The identity API signs it with an RSA private key, and the office API checks it with the public key only. It uses [Chd.Security](https://www.nuget.org/packages/Chd.Security) and [Chd.Migrations](https://www.nuget.org/packages/Chd.Migrations).

**How to run:** menu **11**. Tables http://localhost:3365/, identity API http://localhost:3367/, office screen http://localhost:3363/, office API http://localhost:3368/. The screens use the same addresses as menu 10, so run one of the two at a time. Docker Desktop must be running. [Asymmetric identity walkthrough](Security/Chd.Identity.Asymmetric.Api/README.md) and [asymmetric office walkthrough](Security/Chd.Office.Asymmetric.Api/README.md).

**What you gain:**

- The service that validates tokens never holds the private key. Only the public key is given to it.
- The office code stays the same single line, `builder.Services.UseJwtTokenAuthorization(builder.Configuration);`, and only the `Jwt` section changes to `"Mode": "Asymmetric"`.
- Several services can validate the same tokens without being able to issue them.

</blockquote>

</details>

<details>
<summary><h3><a id="demo-12-distributed-coordination"><img src="Docs/images/expand-plus.svg" width="18" height="18" alt="+"></a> 12. Distributed Coordination</h3></summary>

<blockquote>

One screen exercises all three Redis primitives in [Chd.Coordination](https://www.nuget.org/packages/Chd.Coordination): concurrent buyers competing for the last item in stock under a distributed lock, duplicate payment requests sharing an idempotency key, and a three-step order saga whose completed steps compensate in reverse order when a later step fails.

**How to run:** menu **12**. Screen http://localhost:3371/, API http://localhost:3370/, Redis localhost:3334. Docker Desktop must be running; the launcher starts Redis if it is not up. [Distributed Coordination walkthrough](Coordination/Chd.Checkout.Api/README.md).

**What you gain:**

- Concurrent requests on the same stock key serialize on Redis so stock never goes negative.
- Duplicate or retried payment calls with the same key execute once and return the same receipt.
- Registering compensations with `saga.Step(name, action, compensate)` rolls back completed steps in reverse order when a later step throws.

</blockquote>

</details>

</blockquote>

</details>

## Recommended learning path

Demos:

1. Compare **Workflow Before** and **Workflow After**. One approval route lives in code. The other is edited in Designer.
2. Open **Chd Auto UI** and follow caching, logging, migrations, and the generated screen together.
3. Open one integration demo: object storage, notes, message brokers, the socket room, book search, the climate sensor, or Chd Identity Server.

Benchmarks:

1. Run **B1**. The same 50 ms of work is timed with a private lock and with one shared lock.
2. Run **B2** and **B3** to see a repeated payment and a three-step order on their own.
3. Run **B6**, **B7**, and **B8** to see CHD against AutoMapper, Castle, and MediatR.

## Run the projects

The demos and the launcher target .NET 10, so install the .NET 10 SDK first.

In Visual Studio, right-click `Chd.Tutorials.Launcher`, choose **Set as Startup Project**, and press F5.

| Startup project | Purpose |
|---|---|
| `Chd.Tutorials.Launcher` | **Launching Demos** (1–12) or **Benchmarks** (B1–B8). Grafana: http://localhost:3347 (`admin` / `admin`). |

Docker Desktop must be running for the PostgreSQL-based demos. The launcher creates PostgreSQL on port 3333 and creates missing databases during startup. The POS demo also starts Redis on port 3334 and sends Graylog events to port 3335.

Coordination and the load-test project use the same Redis, on port 3334.

<details>
<summary><h2><a id="libraries-and-use-cases"><img src="Docs/images/expand-plus.svg" width="18" height="18" alt="+"></a> Libraries and use cases</h2></summary>

<blockquote>

| Library | Primary benefit | Working scenario |
|---|---|---|
| [Chd.Coordination](https://www.nuget.org/packages/Chd.Coordination) | Prevent duplicate or concurrent work in distributed systems | [Orders, stock, and payments](Coordination/README.md) |
| [Chd.Mapping.Roslyn](https://www.nuget.org/packages/Chd.Mapping.Roslyn) | Generate DTO/entity assignments at compile time; no IMapper/profile setup for the generated conversion | [POS API and mapping load test](AutoUI/Chd.Pos.Api/README.md) |
| [Chd.Mediator.Roslyn](https://www.nuget.org/packages/Chd.Mediator.Roslyn) | Compile-time, zero-reflection `Send`, `Publish`, and pipeline behaviors; Native AOT compatible, MIT-licensed MediatR alternative | [Mediator demo and B8 benchmark](Mediator/ChdRoslynMediator.Demo/README.md) |
| [Chd.Logging](https://www.nuget.org/packages/Chd.Logging) | Record method inputs, results, and duration with one attribute | [POS product operations](AutoUI/Chd.Pos.Api/README.md) |
| [Chd.Caching](https://www.nuget.org/packages/Chd.Caching) | Cache method results in Redis and invalidate them through named keys | [Product lists](AutoUI/Chd.Pos.Api/README.md) |
| [Chd.Migrations](https://www.nuget.org/packages/Chd.Migrations) | Version database schemas and seed data in C# | [POS PostgreSQL setup](AutoUI/Chd.Pos.Api/README.md) |
| [Chd.Workflow](https://www.nuget.org/packages/Chd.Workflow) | Replace hard-coded approval branches with a stored, editable definition | [Purchase approval process](Docs/Chd.Workflow.Purchasing.md) |
| [Chd.AutoUI](https://www.nuget.org/packages/Chd.AutoUI) | Generate consistent forms and grids from one metadata model | [POS and CRUD administration screens](AutoUI/Chd.Pos.Api/README.md) |
| [Chd.Min.IO](https://www.nuget.org/packages/Chd.Min.IO) | S3-compatible storage with built-in image processing on the upload stream; one-line setup, no extra packages | [Object storage](ObjectStorage/Chd.Gallery.Api/README.md) |
| [Chd.Mongo.Client](https://www.nuget.org/packages/Chd.Mongo.Client) | A shared, correctly scoped MongoDB connection from configuration, with `IMongoDatabase` injected where you need it | [NoSQL notes](NoSql/Chd.Notes.Api/README.md) |
| [Chd.Kafka](https://www.nuget.org/packages/Chd.Kafka) | JSON publishing in one call and typed consumers that run as hosted services, with retries and a dead-letter topic | [MessageBrokers](MessageBrokers/Chd.Dispatch.Api/README.md) |
| [Chd.MQ](https://www.nuget.org/packages/Chd.MQ) | Typed RabbitMQ producers and consumers with the same setup as Chd.Kafka, with retries and a dead-letter queue | [MessageBrokers](MessageBrokers/Chd.Dispatch.Api/README.md) |
| [Chd.Web.Socket](https://www.nuget.org/packages/Chd.Web.Socket) | A WebSocket server from configuration, with lifecycle hooks, broadcast, and server push | [WebSocket room](Socket/Chd.Room.Api/README.md) |
| [Chd.ElasticSearch](https://www.nuget.org/packages/Chd.ElasticSearch) | Embedded full-text search: index any class and query it in one call, with no search server | [Book search](Search/Chd.Books.Api/README.md) |
| [Chd.MQTT](https://www.nuget.org/packages/Chd.MQTT) | An MQTT broker and subscriber that start with the application, so a sensor can publish straight into your process | [Climate sensor](Mqtt/Chd.Climate.Api/README.md) |
| [Chd.Security](https://www.nuget.org/packages/Chd.Security) | JWT from one registration. The role travels on the token, and a page reads it. | [Chd Identity Server](Security/Chd.Identity.Api/README.md) |

<details>
<summary><h3><a id="chdcoordination"><img src="Docs/images/expand-plus.svg" width="18" height="18" alt="+"></a> Chd.Coordination</h3></summary>

<blockquote>

Add the package, then register it once. After that, inject `ICoordinator`.

```csharp
services.AddCoordination(opt =>
{
    opt.RedisConnectionString = "localhost:3334";
});
```

**Lock.** One key has one holder. A second caller with that key waits until the first call finishes or the TTL ends. Different keys do not wait for each other.

```csharp
await coordinator.Lock.RunAsync(
    key: "inventory:product-123",
    ttl: TimeSpan.FromSeconds(10),
    async ct => await UpdateStock(ct));
```

**Idempotency.** The same key runs the body once. A retry inside the TTL returns without running the body again.

```csharp
await coordinator.Idempotency.RunAsync(
    key: "payment:456",
    ttl: TimeSpan.FromMinutes(10),
    async () => await ProcessPayment());
```

**Saga.** A long job is a list of named steps. The names are what you read back when the job stops halfway.

```csharp
await coordinator.Saga.RunAsync("order:789", async saga =>
{
    await saga.Step("reserve", async () => await Reserve());
    await saga.Step("charge", async () => await Charge());
    await saga.Step("ship", async () => await Ship());
});
```

Open the console and pick a lesson from the menu. The choices are lock, idempotency, saga, and one scenario that uses all three.

```bash
cd Coordination/Chd.Coordination.Tutorials
dotnet run
```

To try all three primitives from a browser instead, start `Chd.Tutorials.Launcher` and choose **12. Distributed Coordination** (http://localhost:3371).

The same calls are covered by `dotnet test` in `Chd.UnitTest`. Run the [English coordination examples](./Coordination/README.md) to try the library.

**Working examples:**

- [Distributed Coordination web demo: lock, idempotency, and saga compensation](./Coordination/Chd.Checkout.Api/README.md)
- [Coordination console tutorials: lock, idempotency, saga and combined scenarios](./Coordination/README.md#chdcoordination-in-this-demo)
- [Benchmarks B1 to B5](#benchmark-measures) run the same calls under load
- [Chd.UnitTest](./Benchmarks/Chd.UnitTest/README.md) tests them

</blockquote>

</details>

<details>
<summary><h3><a id="chdmappingroslyn"><img src="Docs/images/expand-plus.svg" width="18" height="18" alt="+"></a> Chd.Mapping.Roslyn</h3></summary>

<blockquote>

[Chd.Mapping.Roslyn](https://www.nuget.org/packages/Chd.Mapping.Roslyn) maps two objects. Mark the DTO with `[MapTo]` and declare that DTO as `partial`; the target entity does not have to be `partial`. The build generates an implicit conversion in each direction, so you can assign one object to the other.

```bash
dotnet add package Chd.Mapping.Roslyn
```

The copy used to be a list of properties.

```csharp
var product = new Product
{
    Name = dto.Name,
    Price = dto.Price,
    Barcode = dto.Barcode
};

var back = new ProductDto
{
    Name = product.Name,
    Price = product.Price,
    Barcode = product.Barcode
};
```

The generated assignment copies same-named properties. If a `[MapProperty]` expression refers to a source member that does not exist, the generator reports the error during the build.

```csharp
using Chd.Mapping.Abstractions;

[MapTo(typeof(Product))]
public partial class ProductDto
{
    public string Name { get; set; }
    public decimal Price { get; set; }
    public string? Barcode { get; set; }
}

public partial class Product
{
    public string Name { get; set; }
    public decimal Price { get; set; }
    public string? Barcode { get; set; }
}

Product product = dto;
ProductDto back = product;
```

The POS sample does this in `Chd.Pos.Api`. `Product product = dto` creates the row. `ProductDto dto = product` fills the screen. A field that exists only on the DTO, such as `CategoryName`, is set on the next line.

The build generates these operators as ordinary C#; the application calls them directly. You maintain neither a second set of property assignments nor a runtime mapper profile for this conversion. Generator-detectable mapping mistakes stop the build, and the generated assignments are available to inspect and debug. For a realistic batch comparison, run option 6 in `Chd.LoadTests`; it maps 1,000 objects with both libraries and reports latency in Grafana (http://localhost:3347, `admin` / `admin`). The small BenchmarkDotNet copy test and the load test measure different work, so use the [comparison guide](./Docs/Chd.Mapping.Comparison.md) to choose and interpret them.

A calculated field is one expression. `[MapProperty("Price * (Tax + 100) / 100 - Discount")]` with `Price = 100`, `Tax = 18`, and `Discount = 2` is `116`.

For installation, collection mapping, and compiler diagnostics, see the [Chd.Mapping guide](./Docs/Chd.Mapping.md). The AutoMapper measurements and comparison are covered separately in the [English comparison](./Docs/Chd.Mapping.Comparison.md).

Run the measured sample in Release:

```bash
cd Benchmarks/Chd.Mapping.Bechmark
dotnet run -c Release
```

**Working examples:**

- [POS: Chd.Mapping.Roslyn in this demo](./AutoUI/Chd.Pos.Api/README.md#chdmappingroslyn-in-this-demo)
- [Benchmark B6](#benchmark-measures) and the [mapping benchmark report](./Benchmarks/Chd.Mapping.Bechmark/README.md) compare it with AutoMapper

</blockquote>

</details>

<details>
<summary><h3><a id="chdmediatorroslyn"><img src="Docs/images/expand-plus.svg" width="18" height="18" alt="+"></a> Chd.Mediator.Roslyn</h3></summary>

<blockquote>

`Chd.Mediator.Roslyn` generates handler dispatch and DI registration at build time with zero reflection. It is Native AOT compatible and MIT-licensed.

```csharp
services.AddChdMediator();

var product = await mediator.Send(new GetProductQuery(1));
await mediator.Publish(new OrderCreatedNotification(1001, 2, 3));
```

The interfaces (`IRequest<T>`, `IRequestHandler<,>`, `INotification`, `IPipelineBehavior<,>`, `IMediator`) match MediatR, so migrating mostly means changing `using MediatR;` to `using Chd.Mediator;`. Registering two handlers for the same request fails the build with `CHDM001` instead of failing at runtime.

- [ChdRoslynMediator.Demo](./Mediator/ChdRoslynMediator.Demo/README.md) runs all scenarios and a side-by-side comparison with MediatR
- [Benchmark B8](#benchmark-measures) compares `Send` and `Publish` latency and allocations with MediatR in Grafana

</blockquote>

</details>

<details>
<summary><h3><a id="chdlogging"><img src="Docs/images/expand-plus.svg" width="18" height="18" alt="+"></a> Chd.Logging</h3></summary>

<blockquote>

[Chd.Logging](https://www.nuget.org/packages/Chd.Logging) writes a method call to a file and to Graylog. You mark the method with `[Logged]`. The build adds the log. One attribute is the whole call.

```bash
dotnet add package Chd.Logging
```

```csharp
[Logged]
public async Task<ActionResult<List<ProductDto>>> GetAll()
{
    var products = await _context.Products.ToListAsync();
    return Ok(products);
}
```

Call `app.UseLogger()` once after the app is built. `LogConfig` names the application, the file, and the Graylog address. In this sample the file is `logs/chd-pos.txt` and Graylog is `localhost:3335`.

The log entry contains the method name, arguments, result, and elapsed time. The instrumentation is applied at build time, reducing repeated logging calls to a single attribute.

The POS sample puts `[Logged]` on the product actions.

**Working examples:**

- [POS: Chd.Logging in this demo](./AutoUI/Chd.Pos.Api/README.md#chdlogging-in-this-demo)
- [Benchmark B7](#benchmark-measures) compares `[Logged]` with Castle

</blockquote>

</details>

<details>
<summary><h3><a id="chdcaching"><img src="Docs/images/expand-plus.svg" width="18" height="18" alt="+"></a> Chd.Caching</h3></summary>

<blockquote>

[Chd.Caching](https://www.nuget.org/packages/Chd.Caching) stores a method result in Redis. The next call with the same key returns the stored result.

```bash
dotnet add package Chd.Caching
```

```csharp
[Cache(30, "products")]
public async Task<List<ProductDto>> GetAll()

[UnCache("products")]
public async Task<IActionResult> Update(int id, ProductDto dto)
```

Call `app.UseRedis()` once. This sample uses Redis at `localhost:3334`. A miss runs the method and stores the result for 30 seconds. A hit returns that result. Create, update, and delete clear the `products` key.

The POS sample caches the product list this way.

**Working example:** [POS: Chd.Caching in this demo](./AutoUI/Chd.Pos.Api/README.md#chdcaching-in-this-demo)

</blockquote>

</details>

<details>
<summary><h3><a id="chdmigrations"><img src="Docs/images/expand-plus.svg" width="18" height="18" alt="+"></a> Chd.Migrations</h3></summary>

<blockquote>

[Chd.Migrations](https://www.nuget.org/packages/Chd.Migrations) versions the database in C#. `Up` applies a change. `Down` removes it. The same classes run on PostgreSQL, SQL Server, Oracle, and SQLite.

Schema changes start at 1. Data changes start at 1000000.

```bash
dotnet add package Chd.Migrations
```

```csharp
[Migration(1, "Mehmet Yoldaş")]
public class SchemaChanges1 : Migration
{
    public override void Up()
    {
        Create.Table("Products")
            .WithColumn("Id").AsInt32().PrimaryKey().Identity()
            .WithColumn("Name").AsString(100).NotNullable();
    }

    public override void Down()
    {
        Delete.Table("Products");
    }
}

[Migration(1000000, "Mehmet Yoldaş")]
public class DataChanges1 : Migration
{
    public override void Up()
    {
        Insert.IntoTable("Products").Row(new { Name = "Türk Kahvesi" });
    }

    public override void Down()
    {
        Delete.FromTable("Products").Row(new { Name = "Türk Kahvesi" });
    }
}
```

Register the assembly once.

```csharp
builder.Services.AddMigration<Program>(DatabaseType.PostgreSQL, "DefaultConnection");
```

This sample's PostgreSQL listens on port 3333. `SchemaChanges1` creates the tables. `DataChanges1` inserts Türk Kahvesi, Çay, and Defter. Its version is 1000000.

**Working examples:**

- [POS: Chd.Migrations in this demo](./AutoUI/Chd.Pos.Api/README.md#chdmigrations-in-this-demo)
- [Chd Identity Server (symmetric): Chd.Migrations in this demo](./Security/Chd.Identity.Api/README.md#chdmigrations-in-this-demo)
- [Chd Identity Server (asymmetric RSA): Chd.Migrations in this demo](./Security/Chd.Identity.Asymmetric.Api/README.md#chdmigrations-in-this-demo)

</blockquote>

</details>

<details>
<summary><h3><a id="chdworkflow"><img src="Docs/images/expand-plus.svg" width="18" height="18" alt="+"></a> Chd.Workflow</h3></summary>

<blockquote>

[Chd.Workflow](https://www.nuget.org/packages/Chd.Workflow) stores the drawn tree and, on each running request, the copy of that tree from the moment the request opened. The service names an action. The engine takes the matching transition, runs the guard, and runs the handler. The general manager changes the path in Designer. Save writes the database. A request already on the path keeps its own copy.

For the general benefits and operating model, read the [Chd.Workflow guide](./Docs/Chd.Workflow.md). For the code-level comparison of the same purchase flow, see the [English Before/After comparison](./Docs/Chd.Workflow.Purchasing.md). Menu 2 is `Chd.Purchasing`: `Route` chooses the next status. Menu 3 is `Chd.Purchasing.Workflow`: the same screens, and the stored tree chooses the step. Choose General Manager and open Designer.

**Working example:** [How the After demo uses Chd.Workflow](./Docs/Chd.Workflow.Purchasing.md#how-the-after-demo-uses-chdworkflow) (menu 3)

</blockquote>

</details>

<details>
<summary><h3><a id="chdautoui"><img src="Docs/images/expand-plus.svg" width="18" height="18" alt="+"></a> Chd.AutoUI</h3></summary>

<blockquote>

In a company project the first job is the process: how the work moves, and whether the data stays consistent. The small choices on a screen matter less. Chd.AutoUI is built for that. You describe the screen in C#. A plain form and grid come out, and every module gets that same screen. The time that would go into each page stays on the data and on the code around it.

Attributes on the class say which fields are on the form and which columns are on the grid. The API publishes that description. One React package draws it.

```csharp
[AutoCRUD(Title = "Products", Route = "/products")]
[CreatePermission("Admin", "Manager")]
[UpdatePermission("Admin", "Editor")]
[DeletePermission("Admin")]
public class ProductDto
{
    [GridColumn(Order = 1)]
    [FormField(Label = "Product Name", Type = FieldType.Text, Required = true)]
    public string Name { get; set; }
}
```

Sign-in is `AuthenticationTokenProvider`. It implements `IUserTokenProvider`. Password `test` is accepted. `Admin` receives User and Admin, `Manager` receives User and Manager, and `User` receives User.

```csharp
using Chd.AutoUI.Extensions;
using Chd.Security.DTOs;
using Chd.Security.Models;

class AuthenticationTokenProvider : IUserTokenProvider
{
    public Task<UserDTO?> GetUserTokenInfoAsync(UserModel userDTO)
    {
        var userResultDto = new UserDTO { Roles = new(), UserName = userDTO.UserName, ExpirationSecond = 50000000 };
        if (userDTO.Password != "test")
            return Task.FromResult<UserDTO?>(null);

        switch (userDTO.UserName)
        {
            case "Admin":
                userResultDto.Roles.AddRange(new List<string> { "User", "Admin" });
                break;
            case "Manager":
                userResultDto.Roles.AddRange(new List<string> { "User", "Manager" });
                break;
            case "User":
                userResultDto.Roles.AddRange(new List<string> { "User" });
                break;
        }

        return Task.FromResult<UserDTO?>(userResultDto);
    }
}
```

Register that class with the assembly that contains the DTOs.

```csharp
var app = builder.UseAutoUI<AuthenticationTokenProvider>(typeof(ProductDto).Assembly);
```

The React package is [qp-auto-ui-react](https://www.npmjs.com/package/qp-auto-ui-react). The NuGet package is [Chd.AutoUI](https://www.nuget.org/packages/Chd.AutoUI).

Set `Chd.Tutorials.Launcher` as the startup project, press F5, and choose Chd Auto UI. The screen opens at http://localhost:4000.

For the full POS sample, see the [English guide](./AutoUI/Chd.Pos.Api/README.md).

**Working example:** [POS: Chd.AutoUI in this demo](./AutoUI/Chd.Pos.Api/README.md#chdautoui-in-this-demo)

</blockquote>

</details>

<details>
<summary><h3><a id="chdminio"><img src="Docs/images/expand-plus.svg" width="18" height="18" alt="+"></a> Chd.Min.IO</h3></summary>

<blockquote>

[Chd.Min.IO](https://www.nuget.org/packages/Chd.Min.IO) turns any .NET application into a media platform with one line of setup. It speaks the Amazon S3 protocol and carries everything it needs inside the package: the MinIO SDK for storage and Magick.NET for imaging. Every image is shaped on the upload stream, in memory, and written straight to the bucket in its final form. Your storage stays lean, your pages load fast, and your team writes no imaging code at all.

`app.UseMinIO()` reads the `Minio` section and the architecture is ready: client lifetime, bucket, and content types are handled for you. From then on, `FileUtils` and `ImageUtils` are one call away, wherever you need them.

**Why teams choose it**

- **Up to ten times less storage and bandwidth, automatically.** Phone screenshots and exported graphics often arrive as PNG files that carry no transparency at all, and such a file can weigh up to ten times its JPEG equivalent. In automatic mode the library inspects each image, keeps PNG only where transparency is real, and stores everything else as JPEG. Every upload lands at the right weight with zero configuration.
- **A guaranteed size ceiling.** Give a kilobyte limit and the image is scaled down step by step until it fits. A 6 MB camera photo becomes a few hundred kilobytes before it ever touches the bucket. JPEG, GIF, and BMP stay under 2 MB by default.
- **Exact dimensions in the same call.** Width, height, percentage, density, and bit depth, with the aspect ratio preserved or a fixed frame enforced. Product cards, avatars, and banners come out uniform from the first upload.
- **One original, every size on demand.** `ImageUtils.Get` serves the stored image at 50%, at 320×180, at `16/9`, or as a perfect square. Thumbnail jobs, resize workers, and duplicate copies disappear from the project.
- **Stream processing for lower memory and latency.** Images are transformed on the incoming stream and uploaded directly, so the server keeps no temporary files and makes no second pass.
- **Changes you can undo.** `Update` archives the previous version under `updated/`, `Delete` moves the object to `deleted/`, and `Remove` erases it for good. A wrong replacement is one restore away.
- **Clean, safe file names.** Turkish and special characters are normalized, long names are trimmed to 80 characters, and the extension is always kept, so every object has a URL-friendly key.
- **Any S3 target, plus a file server.** Self-hosted MinIO, any S3-compatible service, or a local folder and network share through the same calls. SSL and certificate validation are set in configuration.

Menu 4 opens object storage at http://localhost:3349/. Upload a phone photo with a kilobyte limit, compare the stored size with the original, then open it at 50% and at 16:9. Each button and the call behind it are listed in the [walkthrough](./ObjectStorage/Chd.Gallery.Api/README.md).

**Working example:** [Object storage: what the screen runs](./ObjectStorage/Chd.Gallery.Api/README.md#what-the-screen-runs)

</blockquote>

</details>

<details>
<summary><h3><a id="chdmongoclient"><img src="Docs/images/expand-plus.svg" width="18" height="18" alt="+"></a> Chd.Mongo.Client</h3></summary>

<blockquote>

[Chd.Mongo.Client](https://www.nuget.org/packages/Chd.Mongo.Client) gets an application onto MongoDB in one line and keeps it fast under load. `AddMongoDB()` reads the `MongoDB` section, builds the connection string, and registers a single shared `MongoClient` with its `IMongoDatabase`. The MongoDB driver and its compression libraries ship inside the package.

**Why teams choose it**

- **Production-grade connections from day one.** One shared client means one shared connection pool, the lifetime the MongoDB driver recommends. Traffic spikes reuse warm connections, and the database is spared the connection storms that per-request clients cause.
- **Credentials live in configuration.** Host, port, user, password, and database come from `appsettings`, so the same build runs on every environment and no connection string is ever written in code.
- **Built for dependency injection.** `IMongoDatabase` is in the container from the first line of `Program.cs`. Controllers and services ask for it in their constructor, and tests replace it with a mock just as easily.
- **The full power of the driver.** `database.GetCollection<Note>(nameof(Note))` returns `IMongoCollection<T>`, so filters, projections, indexes, transactions, and aggregation work exactly as the official documentation shows. Your team keeps everything it already knows.
- **Ship new fields the same day.** Add a property to the class and the document carries it from the next write. Product changes reach production with no migration and no downtime.
- **Reachable outside the container too.** Static code such as console tools and legacy helpers reaches the same shared connection through `ConnectionManager`.

Menu 5 opens the notes screen at http://localhost:3351/. Save a note, edit it, and delete it; every call runs on the `IMongoDatabase` the controller received through its constructor. The setup is in the [notes walkthrough](./NoSql/Chd.Notes.Api/README.md).

**Working example:** [NoSQL notes: what the screen runs](./NoSql/Chd.Notes.Api/README.md#what-the-screen-runs)

</blockquote>

</details>

<details>
<summary><h3><a id="chdkafka"><img src="Docs/images/expand-plus.svg" width="18" height="18" alt="+"></a> Chd.Kafka</h3></summary>

<blockquote>

[Chd.Kafka](https://www.nuget.org/packages/Chd.Kafka) makes your endpoints answer in milliseconds. E-mail, stock updates, indexing, and every other follow-up step move onto a Kafka topic with two registrations, and the user gets a response as soon as the event is published. Confluent.Kafka ships inside the package, and both sides read the `Kafka` section.

**Why teams choose it**

- **Response time drops to the cost of one publish.** `IKafkaProducer.PublishAsync(topic, value)` serializes any object to JSON and hands it to Kafka. The slowest step in the chain stops setting the speed of your checkout page.
- **A consumer is a single method.** `AddKafkaConsumer<TConsumer, TMessage>(topic)` runs the consumer as a hosted service, started and stopped with the application. You derive from `KafkaConsumerBase<TMessage>`, write `HandleAsync`, and receive the message already deserialized.
- **Retries and a dead-letter topic.** If `HandleAsync` throws, the message is retried (`MaxRetries`, 3 by default). If it still fails, it is published to `DeadLetterTopic`, so one bad message never blocks the ones behind it. Each message is handled in its own DI scope, so `DbContext` or `ILogger` can be injected in the constructor.
- **Every event is waiting when the consumer arrives.** Kafka retains the messages, and a new consumer starts from the earliest one. Deploy the worker after the API, restart it during a release, and it picks up everything that was published.
- **Zero serialization code.** Objects go out as JSON and arrive as JSON. Producer and consumer share a contract with no custom serializers to maintain.

Menu 6 opens MessageBrokers at http://localhost:3353/. Send a note through the Kafka column and watch it appear the moment the hosted consumer receives it. The producer and consumer setup is in the [MessageBrokers walkthrough](./MessageBrokers/Chd.Dispatch.Api/README.md).

**Working example:** [MessageBrokers: Chd.Kafka in this demo](./MessageBrokers/Chd.Dispatch.Api/README.md#chdkafka-in-this-demo)

</blockquote>

</details>

<details>
<summary><h3><a id="chdmq"><img src="Docs/images/expand-plus.svg" width="18" height="18" alt="+"></a> Chd.MQ</h3></summary>

<blockquote>

[Chd.MQ](https://www.nuget.org/packages/Chd.MQ) gives RabbitMQ a typed, safe, and short API. Receipts, warehouse slips, and deferred file processing go to a queue in one line and run on a worker while the application responds. RabbitMQ.Client ships inside the package, and the connection comes from the `MQ` section.

**Why teams choose it**

- **No job is lost to a failure.** A message is acknowledged only after `HandleAsync` completes. If processing throws, it is retried (`MaxRetries`, 3 by default) and can then be moved to `DeadLetterQueue`. A crash in the middle of a receipt leaves the receipt waiting for the next attempt.
- **Your own types end to end.** `IMQProducer.PublishAsync` publishes the object and `MQConsumerBase<TMessage>` receives it as `TMessage`. Channels, byte arrays, and JSON plumbing stay inside the library.
- **Send in one line.** `MQUtils.PublishAsync(queue, value)` publishes to any queue with nothing to register, perfect for console apps and the first job in a new service.
- **The same setup as Kafka.** `AddMQProducer()` and `AddMQConsumer<TConsumer, TMessage>(queue)` mirror the Kafka registrations, so switching brokers does not change how your code is organized.
- **Queues and exchanges on your terms.** Name the queue per call or publish through an exchange, with retry on failed sends.
- **Built for throughput.** Consumers run as hosted services with asynchronous dispatch, so workers process messages with async code end to end.

Menu 6 opens MessageBrokers at http://localhost:3353/. Send the same note through Kafka and through RabbitMQ. Each column fills only when that broker's consumer has received the note, so the screen shows real delivery. The three send paths are in the [MessageBrokers walkthrough](./MessageBrokers/Chd.Dispatch.Api/README.md).

**Working example:** [MessageBrokers: Chd.MQ in this demo](./MessageBrokers/Chd.Dispatch.Api/README.md#chdmq-in-this-demo)

</blockquote>

</details>

<details>
<summary><h3><a id="chdwebsocket"><img src="Docs/images/expand-plus.svg" width="18" height="18" alt="+"></a> Chd.Web.Socket</h3></summary>

<blockquote>

[Chd.Web.Socket](https://www.nuget.org/packages/Chd.Web.Socket) makes every screen live with one registration. Order boards, support desks, and price tickers show a change the instant it happens, and the server speaks to every connected client whenever it has news. websocket-sharp ships inside the package, and the socket server runs on its own port beside the API.

**Why teams choose it**

- **Instant updates, a fraction of the traffic.** One open connection per client replaces the polling timer. The server stops answering thousands of "anything new?" requests, and users see changes in real time.
- **A real-time server in one line.** `AddWebSocketServices<T>()` reads `WebSocketConfig` (address, port, endpoint) and starts with the application. Handshake, sessions, and framing are handled for you.
- **Every screen shows the same truth.** Each message is broadcast to all connected clients, the sender included, so what a user sees on their own screen is exactly what everyone else received.
- **Push from anywhere in the backend.** Inject `WebSocketClient` and call `BroadcastMessage` from a controller, a background job, or a message consumer. A price change or a new order reaches every screen at once.
- **Know who is online.** Each client connects with a `token`, and `OnOpen`, `OnMessage`, and `OnClose` give you the full lifecycle to build presence, auditing, or rooms.
- **A contract any client can speak.** Messages are plain `{ ClientId, Data }` JSON, ready for browsers, mobile apps, and desktop clients alike.

Menu 7 opens the room at http://localhost:3355/, socket `ws://localhost:6502/room`. Connect Ada and Can, send from one desk, and watch the line arrive on both. Then announce from the API. Docker is not required. The screen is explained in the [room walkthrough](./Socket/Chd.Room.Api/README.md).

**Working example:** [WebSocket room: Chd.Web.Socket in this demo](./Socket/Chd.Room.Api/README.md#chdwebsocket-in-this-demo)

</blockquote>

</details>

<details>
<summary><h3><a id="chdelasticsearch"><img src="Docs/images/expand-plus.svg" width="18" height="18" alt="+"></a> Chd.ElasticSearch</h3></summary>

<blockquote>

[Chd.ElasticSearch](https://www.nuget.org/packages/Chd.ElasticSearch) puts a full-text search engine inside your application. Lucene.Net, the engine behind Elasticsearch-style search, ships in the package together with its analyzers and query parser. The index lives in a folder on disk, so search works without a cluster, a JVM, a container, or a monthly bill.

Setup is a folder path. `new Indexer(path)` is the whole configuration, and from there one call writes the index and one call searches it.

**Why teams choose it**

- **Zero infrastructure.** The engine runs in your process and the index is a folder. Deploy the application and search is deployed with it, on a server, a desktop, or a single container.
- **Index any class as it is.** `WriteIndex(items, deleteAll)` turns every public property into a searchable, stored field. Prefix a property with `_` to keep it as an exact key. No mapping file, no schema, no attributes.
- **Typed search in one line.** `Search<BookPage>(text, page => page.Text)` names the field with a lambda, so a renamed property is a compile error and never a silent empty result.
- **Results ready to display.** Every hit carries all stored fields and its score. The result list renders straight from the index, with no second trip to the database.
- **Turkish and English built in.** Pass `SearchLanguage.Turkish` to `WriteIndex` and `Search`, and the index lowercases with Turkish rules: `ilim` finds *İlim*, `ışık` finds *Işık*, and words such as *ve* and *bir* stay out of the index. `SearchLanguage.English` drops English stop words. Existing calls keep working; the language is an overload.
- **Word forms found automatically.** Each search matches by prefix, so `namaz` also finds *namazı*, *namazını*, and *namazda*.
- **Safe with raw user input.** Search text is escaped before it reaches the query parser; quotes, colons, and brackets typed by users never break the query.
- **Rebuild or append.** `deleteAll: true` rebuilds an index from scratch; `false` adds new records to the existing one. Large sources can be indexed in batches with progress.
- **Survives restarts.** The index stays on disk and is searchable the moment the application starts again.

Menu 8 opens the book search at http://localhost:3357/. Index fifteen collections in Turkish and English, more than 6,500 pages and 66,000 hadiths, choose the search language, then search for a word and move through the pages. Every button and the call behind it are in the [book search walkthrough](./Search/Chd.Books.Api/README.md).

**Working example:** [Book search: what the screen runs](./Search/Chd.Books.Api/README.md#what-the-screen-runs)

</blockquote>

</details>

<details>
<summary><h3><a id="chdmqtt"><img src="Docs/images/expand-plus.svg" width="18" height="18" alt="+"></a> Chd.MQTT</h3></summary>

<blockquote>

[Chd.MQTT](https://www.nuget.org/packages/Chd.MQTT) puts a small MQTT broker inside your application. MQTTnet ships in the package. A sensor publishes a reading, and a handler in the same process receives it. There is no Mosquitto to install, no container to keep alive, and no second service to deploy.

Setup is the `MQTT` section of `appsettings.json` — host, port, username, password — and one registration line.

**Why teams choose it**

- **The broker ships with the application.** `AddMQTTServer<ClimateHandler, MQTTServerServiceBase>("sensors/room")` starts the broker on the configured port and subscribes to that topic. Deploy the application and the broker is deployed with it.
- **A reading arrives in one method.** Subclass `MQTTClientServiceBase`. The handler is created through dependency injection with the topic, so its constructor can also take other registered services, and `ApplicationMessageReceivedAsync` is called with the payload of every message on it.
- **Credentials stay in configuration.** Host, port, username, and password are read from `appsettings.json`. The sensor connects with the same values the broker checks.
- **Any device can publish.** A sensor, a second service, or an MQTT desktop client that speaks the topic can feed the same handler.
- **The interval belongs to the device.** The simulator publishes on its own timer. Changing it does not restart the broker or the subscriber.

Menu 9 opens the climate sensor at http://localhost:3359/. A room sensor publishes temperature and humidity every 5 seconds. Watch the thermometer and the humidity drop update, read the same numbers as text, and change the interval. Every call is in the [climate sensor walkthrough](./Mqtt/Chd.Climate.Api/README.md).

**Working example:** [Climate sensor: what the screen runs](./Mqtt/Chd.Climate.Api/README.md#what-the-screen-runs)

</blockquote>

</details>

<details>
<summary><h3><a id="chdsecurity"><img src="Docs/images/expand-plus.svg" width="18" height="18" alt="+"></a> Chd.Security</h3></summary>

<blockquote>

[Chd.Security](https://www.nuget.org/packages/Chd.Security) turns on JWT with one registration. The identity API looks the user up in `service_authorization_db` and calls `BuildToken`. The role is a claim on the token. The office screen sends that token back and reads the roles on it.

The `Jwt` section holds the key, the issuer, and the audience. `UseJwtTokenAuthorization` reads it. The identity API and the office API share the same section, so the office API accepts the token the identity API signed.

```csharp
builder.Services.UseJwtTokenAuthorization(builder.Configuration);
```

`AddMigration` applies the identity migrations on the first start and writes `admin`, `selman`, `selim`, `taha`, and `munibe`, the roles Orders, Payroll, Supplies, Notices, and Reader, and the application `Office`.

Menu 10 opens the tables at http://localhost:3365/. Sign in on the office screen at http://localhost:3363/ as `taha` / `taha`, application `Office`, and add a supply row. Sign in as `selman` / `selman` and the other pages stay closed. Add a role on the Chd Identity Server, then sign in again. Every call is in the [Chd Identity Server walkthrough](./Security/Chd.Identity.Api/README.md).

**Working examples:**

- [Chd Identity Server (symmetric): Chd.Security in this demo](./Security/Chd.Identity.Api/README.md#chdsecurity-in-this-demo)
- [Chd Identity Server (asymmetric RSA): Chd.Security in this demo](./Security/Chd.Identity.Asymmetric.Api/README.md#chdsecurity-in-this-demo)
- [Office API: what the API runs](./Security/Chd.Office.Api/README.md#what-the-api-runs)
- [Office API (asymmetric RSA): Chd.Security in this demo](./Security/Chd.Office.Asymmetric.Api/README.md#chdsecurity-in-this-demo)
- [POS: Chd.Security in this demo](./AutoUI/Chd.Pos.Api/README.md#chdsecurity-in-this-demo), reached through Chd.AutoUI

</blockquote>

</details>

</blockquote>

</details>

## License

MIT. See [LICENSE](LICENSE).
