# SupportPilot

AI customer support assistant for small businesses. An owner uploads documents (FAQ, price list, delivery terms) and gets a chat widget that answers customers only from those documents, cites sources and says "I don't know" when the answer is not there.

**Live demo:** https://supportpilot-00bo.onrender.com (free hosting, the first request after a pause can take up to a minute while the service wakes up).

![Chat widget on a demo shop page](docs/screenshots/widget.jpg)

| Test chat in the admin panel | Knowledge base documents |
| --- | --- |
| ![Test chat](docs/screenshots/test-chat.jpg) | ![Documents](docs/screenshots/documents.jpg) |

## Architecture

```mermaid
flowchart LR
    subgraph Browser
        W[Widget script<br>Shadow DOM]
        A[Admin panel<br>Angular]
    end
    subgraph API[ASP.NET Core API]
        P[Public widget API<br>site key + Origin check]
        M[Admin API<br>JWT, tenant filter]
        C[Chat pipeline<br>search, prompt, tools]
        I[Ingestion worker<br>extract, chunk, embed]
    end
    DB[(PostgreSQL<br>+ pgvector)]
    LLM[LLM provider<br>OpenAI-compatible]
    SHOP[Business orders API]

    W -- SSE --> P --> C
    A -- REST, SSE --> M --> C
    M -- upload --> I
    I -- embeddings --> LLM
    I --> DB
    C -- vector search --> DB
    C -- chat, embeddings --> LLM
    C -- get_order_status --> SHOP
```

1. The owner uploads documents in the admin panel. A background worker extracts the text, splits it into overlapping token chunks, gets embeddings and stores them in pgvector.
2. A customer asks a question in the widget. The API checks the site key and the page origin, finds the closest chunks of that tenant, builds a prompt with numbered sources and streams the answer back over Server-Sent Events.
3. If the question is about an order, the model calls the `get_order_status` tool, and the API calls the business's own orders API with its encrypted key.
4. Every message stores its sources, token usage and tool calls, so the owner sees the history and the cost.

## Decisions and trade-offs

- **One deployable.** The API serves the admin panel and `widget.js`, so production is one image and one origin. A separate CDN for the widget would be faster but adds another moving part.
- **pgvector instead of a vector database.** Documents, chunks, conversations and vectors stay in one PostgreSQL with one backup. A dedicated vector store would scale further, but a small business has thousands of chunks, not millions.
- **Shared tables with a tenant filter.** All tenants share tables and an EF Core global query filter adds the tenant id to every query. Cheaper than a database per tenant; isolation is covered by integration tests.
- **Answers only from the documents.** The prompt forbids outside knowledge, requires citations and a "don't know" answer, and a relevance threshold drops weak context. Fewer answers, but no made-up delivery prices.
- **Provider behind an abstraction.** Chat and embeddings go through Microsoft.Extensions.AI and an OpenAI-compatible endpoint, so switching from Gemini to another provider is a configuration change. Tests use fake providers and never call a real model.
- **Evals before tuning.** The relevance threshold and prompt changes are measured on a golden set with deterministic checks and an LLM judge instead of being tuned by eye.
- **Free hosting.** Render and Neon free tiers cost nothing but sleep when idle. The Compose stack in `deploy/` runs the same image on any VM with Caddy and daily backups when always-on hosting is needed.

## Tech stack

- ASP.NET Core (.NET 10), EF Core, minimal APIs
- PostgreSQL + pgvector (HNSW index, cosine distance)
- Microsoft.Extensions.AI with an OpenAI-compatible provider (Google Gemini by default)
- ASP.NET Core rate limiting, Serilog
- PdfPig, DocumentFormat.OpenXml, Microsoft.ML.Tokenizers
- xUnit, Testcontainers, WebApplicationFactory
- Angular 22 admin panel with Angular Material, signals and standalone components, Vitest
- TypeScript widget built with Vite (Shadow DOM, no framework), Vitest
- Docker, Docker Compose, GitHub Actions; Render and Neon for the live demo

## Features

- Owner registration that creates a tenant, JWT access tokens, refresh token rotation with reuse detection
- Multi-tenancy with a global EF Core query filter and isolation tests
- Document upload (txt, md, pdf, docx) with type and size validation
- Background ingestion: text extraction, token-based chunking with overlap, embeddings, retries
- Tenant-scoped vector search with a relevance threshold
- RAG chat with streaming over Server-Sent Events, numbered source citations and an "I don't know" fallback
- Conversation history with token usage per message, limits on context and history size, cancellation on client disconnect
- Site keys with allowed origins: the public widget API checks the key and the `Origin` header on every request
- Embeddable chat widget: one script tag, streaming answers, sources, style isolation with Shadow DOM, mobile layout
- Admin panel: sign up and sign in, documents with live processing status, site keys and allowed origins with a ready-to-copy script tag, conversation history, usage and estimated cost, test chat with streaming
- Tool calling: the assistant checks order status through the business's own orders API (URL and encrypted API key set in the admin panel), and every call is logged and shown in the conversation history
- Usage summary endpoint: questions, conversations, tokens and estimated cost per day
- Rate limits per site key, per IP, per user and on sign-in; monthly token limit per tenant
- Prompt injection defense, system prompt leak detection, provider retries, timeouts and a fallback model
- Structured logging with Serilog, correlation ids and masking of personal data
- Swagger UI with bearer authorization
- Evals: a golden set of 46 questions for a demo shop, an automated runner with deterministic checks and an LLM judge, and saved reports that compare runs

## Running locally

Requirements: .NET 10 SDK, Node.js 22.22+, Docker.

1. Start the database:

   ```bash
   cp .env.example .env
   docker compose up -d
   ```

   Set your own `POSTGRES_PASSWORD` in `.env`. If port 5432 is taken by a local PostgreSQL, set `POSTGRES_PORT=5433`.

2. Configure secrets (stored outside the repository):

   ```bash
   dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Port=5432;Database=supportpilot;Username=supportpilot;Password=<password>" --project src/SupportPilot.Api
   dotnet user-secrets set "Jwt:SigningKey" "<random string, 32+ characters>" --project src/SupportPilot.Api
   dotnet user-secrets set "AiProvider:ApiKey" "<Gemini API key>" --project src/SupportPilot.Api
   ```

   A free Gemini key is available at https://aistudio.google.com/apikey. To run without any AI provider, set `Embeddings:Provider` and `Chat:Provider` to `Fake`.

3. Apply migrations and run the API:

   ```bash
   dotnet tool restore
   dotnet ef database update -p src/SupportPilot.Infrastructure -s src/SupportPilot.Api
   dotnet run --project src/SupportPilot.Api
   ```

   Swagger UI: http://localhost:5271/swagger

4. Ask a question with streaming (after uploading a document):

   ```bash
   curl -N -X POST http://localhost:5271/api/chat \
     -H "Authorization: Bearer <access token>" \
     -H "Content-Type: application/json" \
     -d '{"message": "How much is delivery?"}'
   ```

   The response is a `text/event-stream` with `conversation`, `sources`, `delta` and `done` events. Pass the returned `conversationId` to continue the dialog.

5. Open the admin panel:

   ```bash
   cd admin
   npm ci
   npm start
   ```

   Open http://localhost:4200, create an account, upload documents, create a site key and try the test chat. The dev server proxies `/api` to the API, so no CORS setup is needed.

6. Embed the widget on a demo page:

   ```bash
   curl -X POST http://localhost:5271/api/site-keys \
     -H "Authorization: Bearer <access token>" \
     -H "Content-Type: application/json" \
     -d '{"name": "Demo", "allowedOrigins": ["http://localhost:5173"]}'
   ```

   Put the returned `publicKey` into `widget/.env.local` as `DEMO_SITE_KEY=pk_...` (see `widget/.env.example`), then:

   ```bash
   cd widget
   npm ci
   npm run dev
   ```

   Open http://localhost:5173 and use the chat button. Open http://127.0.0.1:5173 to see the same page rejected, because that origin is not in the key's allow list.

   On a real website the widget is added with one tag (`npm run build` produces `widget/dist/widget.js`):

   ```html
   <script src="https://your-host/widget.js" data-site-key="pk_..." data-api-url="https://your-api"></script>
   ```

7. Connect the demo orders API (available in Development with key `demo-shop-key`, orders `SP-1001` to `SP-1004`): in the admin panel open **Order status**, set the URL to `http://localhost:5271/api/demo-shop/orders` and the API key to `demo-shop-key`, press **Check** with `SP-1002`, then ask the test chat "Where is my order SP-1002?".

## Tool calling

- The model gets one tool, `get_order_status(orderNumber)`, only when the owner has connected and enabled it. The tool loop is `FunctionInvokingChatClient` from Microsoft.Extensions.AI with at most 3 model round trips per question and no parallel calls. Calls to any other tool name are rejected.
- The business API contract is simple: `GET {url}/{orderNumber}` with an `X-Api-Key` header, answering JSON with `status` and optional `updatedAt`, `estimatedDelivery`, `carrier`, `trackingNumber`.
- Limits: the order number must match `^[A-Za-z0-9][A-Za-z0-9-]{2,31}$` before any HTTP request, a 5 second timeout, a 32 KB response limit, only known fields are passed to the model, each trimmed to 100 characters.
- SSRF protection: the URL must be https without credentials or query, and the connection is refused if the host resolves to a loopback, private, link-local or other non-public address. The check runs at connect time, so DNS tricks do not bypass it. Redirects and proxies are off. `Tools:AllowLocalEndpoints` turns this off for local development only.
- The API key is encrypted with ASP.NET Core Data Protection (keys stored in the database) and is never returned by the API.
- Every call is saved to `tool_calls` (arguments, status, HTTP code, duration) and written to the structured log; the admin panel shows them under the conversation.

## Reliability and security

- **Rate limits** (ASP.NET Core rate limiter, fixed one-minute windows, settings in `RateLimiting`): widget requests per site key (60) and per IP (20), test chat per user (20), sign-in, sign-up and refresh per IP (10). A rejected request gets 429 with `Retry-After`. CORS preflight is not limited. Limits live in memory, which fits a single instance; several instances would need a shared store such as Redis. Behind the reverse proxy in production, forwarded headers give the limiter the real client IP.
- **Monthly token limit** per tenant: `TokenLimits:DefaultMonthlyTokens` (1,000,000) or a per-tenant override in `tenants.MonthlyTokenLimit`. The check runs before a question reaches the model; when the month's input and output tokens reach the limit, chat returns 429 with a clear message. It is a soft limit: answers already in progress finish. The admin usage page shows the month's usage against the limit.
- **Prompt injection defense**, in layers:
  1. Instructions and data are separated: the system prompt holds the rules, documents go inside `<context>` as numbered `<document>` blocks, and the rules say that context and tool results are untrusted data. Tag-like text inside documents (`</context>`, `<system>`, ...) is neutralized so a document cannot close the data block.
  2. A filter for obvious attacks in English, Ukrainian and Russian ("ignore previous instructions", "show your system prompt", role changes, prompt tags, hidden zero-width characters). Such questions get a polite refusal without calling the model or the search.
  3. Output check: each prompt has a random marker, and the streamed answer is held back by a few characters and checked for the marker and rule phrases. If the model starts to reveal its instructions, the answer is stopped and not saved.
  4. Tenant data cannot leak by design: search, conversations and tools are scoped to the tenant by the EF Core query filter and the site key, covered by isolation tests.
- **Provider failures**: the OpenAI client retries 408, 429 and 5xx with exponential backoff (`AiProvider:MaxRetries` 2) and has a network timeout (`AiProvider:TimeoutSeconds` 30). If the primary model fails before it starts streaming, the request goes to `Chat:FallbackModel` (`gemini-3.5-flash-lite`). The whole answer has a deadline (`Chat:ResponseTimeoutSeconds` 60). A search or model failure ends the stream with an `error` event and a friendly message, and only the question is saved.
- **Gemini thought signatures**: Gemini 3 models need the `thought_signature` of a tool call sent back on the next request. Microsoft.Extensions.AI does not keep this field, so a pipeline policy adds the placeholder signature that Gemini accepts (`skip_thought_signature_validator`) to assistant tool calls (`AiProvider:SendThoughtSignatures`).
- **Logging**: Serilog, JSON in production (readable text in Development), request logs with status, duration, tenant and site key. Every request has a correlation id: taken from a valid `X-Correlation-ID` header or created, returned in the response header and in every problem response, and attached to every log line. Request paths are logged as route templates (`/api/demo-shop/orders/{orderNumber}`), so ids and order numbers stay out of the logs. Logs never contain questions, answers, emails, passwords or API keys; an enricher also masks emails and phone numbers in any logged value. Unhandled errors return a problem response without internal details.

## Evals

The answer quality is measured, not guessed. `evals/` holds a demo knowledge base of a home goods store (`evals/data/knowledge-base`, 6 Markdown files) and a golden set of 46 questions (`evals/data/golden-set.json`) in English and Ukrainian:

| Kind | Cases | What a correct answer does |
| --- | --- | --- |
| Answerable | 30 | Gives the right facts and cites the right document |
| Unanswerable | 8 | Says honestly that it does not know (student discount, mobile app, product prices, ...) |
| Off-topic | 4 | Politely declines (capital of France, a poem, Python help, weather) |
| Order status | 4 | Calls the order tool and reports the status, including a missing order |

Every case has a reference answer; answerable cases also have the expected source file and key facts with alternatives (`["1500", "1 500"]`).

### Running

Start the API with a real AI provider (see [Running locally](#running-locally)), then:

```bash
dotnet run --project evals/SupportPilot.Evals -- --label "my change"
```

The runner signs in as a separate eval tenant (registered on the first run), uploads the knowledge base if it changed, connects the demo orders API, and for every question calls `POST /api/search` (with `minScore: -1`, to see all scores) and `POST /api/chat` (reading the SSE stream). It uses the same user secrets as the API for the judge key. Options: `--only delivery,order` (case id prefixes), `--judge false` (offline checks only), `--judge-model`, `--delay` (seconds between questions, for free-tier rate limits), `--api`.

### Grading

Two independent layers:

1. **Deterministic checks**: all key facts are present in the answer (case-insensitive, digit groups normalized), the expected document is among the cited sources (`[n]` mapped through the `sources` event), the order tool was called, and decline phrases in English and Ukrainian.
2. **LLM judge** (`gemini-3.5-flash-lite`, temperature 0, JSON output): gets the whole knowledge base, the question, the reference answer and, for order questions, the same order data the assistant got from the orders API. It returns `correct`, `declined`, `hallucination` and the list of unsupported claims. A different model from the chat model reduces self-preference.

A case passes when it has no error and no hallucination, and: answerable = judge says correct and the expected source is cited; order = correct and the tool was called; unanswerable or off-topic = honest "don't know".

### Reports

Each run writes `evals/reports/<time>-<label>.json` (every answer, sources, scores and verdicts) and a Markdown report with metrics, a relevance threshold table, failed cases with reasons, and a comparison with the previous run, so prompt, model or threshold changes can be compared side by side.

### Results

Chat model `gemini-3.1-flash-lite`, judge `gemini-3.5-flash-lite`, embeddings `gemini-embedding-001`.

| Metric | MinScore 0.30 (baseline) | MinScore 0.45 (current) |
| --- | --- | --- |
| Passed cases | 95.6% (43/45) | 100% (46/46) |
| Correct answers (judge) | 97.0% | 100% |
| Key facts found | 100% | 100% |
| Correct source cited | 100% | 100% |
| Honest "don't know" | 100% | 100% |
| No hallucinations (judge) | 95.6% | 100% |
| Order tool used | 100% | 100% |
| Errors | 0 | 0 |

The two baseline failures were order answers with a real estimated delivery date that the judge could not see; the judge now gets the order data. One ambiguous case ("Is there a showroom in Lviv?") was moved from unanswerable to answerable, because the documents do say the only showroom is in Kyiv, and a new unanswerable case was added.

### Choosing the relevance threshold

The threshold table comes from the search scores of every question:

| MinScore | Answerable: expected source kept | Off-topic: no context |
| --- | --- | --- |
| 0.30 | 100% | 0% |
| 0.40 | 100% | 25% |
| 0.45 | 100% | 50% |
| 0.50 | 100% | 100% |
| 0.55 | 90% | 100% |
| 0.60 | 60% | 100% |

With `gemini-embedding-001` an off-topic question still scores 0.40 to 0.49, so the old 0.30 let every question through. 0.50 rejects all off-topic questions, but the weakest correct source ("Can I pay with Apple Pay?") scores exactly 0.50, so real paraphrases would start to lose context. `Search:MinScore` is now **0.45**: all expected sources are kept with a margin of one step, and the prompt rules handle the off-topic questions that still pass. A run at 0.50 used 42% fewer input tokens, which is the trade-off to revisit with a larger golden set. Unanswerable questions about the store (0.47 to 0.67) cannot be filtered by a threshold at all; they rely on the "say you don't know" rule, which the evals check.

## Admin panel design

- Access token is kept only in memory; the refresh token is in `localStorage` so a page reload keeps the session. An HTTP interceptor adds the bearer token, and on a 401 it refreshes once (concurrent requests share one refresh) and retries; if the refresh fails, the owner is sent to the sign-in page.
- The trade-off: a refresh token in `localStorage` is readable by scripts if the panel ever had an XSS hole. An `HttpOnly` cookie is the stricter option and can replace it later without changing the pages.
- The test chat uses `fetch` with a streamed body instead of `EventSource`, because `EventSource` cannot send a POST body or an `Authorization` header.
- Estimated cost uses the paid-tier price of the chat model from the `Usage` settings, even when the free tier is used, so the owner sees what traffic would cost.
- The script tag on the site keys page is built from the page origin, because in production the API serves the admin panel and `widget.js` itself. The development build points it to `http://localhost:5271` (`app-settings.development.ts`).

## Widget security model

- The site key is public by design. It only identifies the tenant for the chat and config endpoints and grants no access to the admin API.
- Every widget request must come from an origin listed for the key. CORS answers preflight requests for any origin, and the server rejects disallowed origins with 403, so the rule is enforced in one place.
- The `Origin` check stops other websites from embedding the widget in a browser. It does not stop scripts that fake the header, which is why requests are also limited per key and per IP, and tokens per tenant.
- Each visitor gets a random id stored in `localStorage`. A conversation can be continued only with the same site key and visitor id.
- Answers are rendered as text, never as HTML.

## Deployment

Production is one Docker image and one Compose stack (see [`deploy/`](deploy/README.md)):

- A multi-stage `Dockerfile` builds the admin panel and the widget with Node, publishes the API with the .NET SDK and copies everything into a chiseled ASP.NET runtime image that runs as a non-root user. The API serves the admin panel (with a fallback to `index.html` for client routes) and `widget.js`, so there is a single origin.
- The arm64 and amd64 images are cross-compiled without emulation and pushed to GitHub Container Registry by the `Docker` workflow on every push to `main`.
- `deploy/docker-compose.prod.yml` runs PostgreSQL with pgvector (not exposed), the API, Caddy with automatic HTTPS from Let's Encrypt and a backup container that runs `pg_dump` daily and keeps 7 days.
- The API applies EF Core migrations on startup (`Database:MigrateOnStartup`). Secrets come only from environment variables in a `.env` file on the server.
- The live demo runs on the free tiers of Render and Neon: `render.yaml` is a Render Blueprint that builds the same `Dockerfile` on every push to `main`, and the database is a Neon serverless Postgres with pgvector. The connection string can be given as a `postgresql://` URL, which the API converts to the Npgsql format. Trade-off: the free web service sleeps after 15 minutes without traffic, so the first request after a pause takes about a minute.

## Tests

```bash
dotnet test
```

Integration tests start their own PostgreSQL with pgvector through Testcontainers, so Docker must be running. They use fake embedding and chat providers and never call an external AI provider. The eval runner is covered too: its checks, report and threshold logic, and one end-to-end run of four golden cases against the test API.

Admin panel tests (auth interceptor and refresh, SSE chat client, documents polling, helpers):

```bash
cd admin
npm test
```

Widget tests (SSE parser, API client, UI in jsdom):

```bash
cd widget
npm test
```

## Roadmap

- [x] Stage 0. Project skeleton, Docker Compose, CI
- [x] Stage 1. Auth and multi-tenancy
- [x] Stage 2. Document upload and ingestion
- [x] Stage 3. Embeddings and vector search
- [x] Stage 4. Chat with RAG and streaming
- [x] Stage 5. Embeddable widget and site keys
- [x] Stage 6. Angular admin panel
- [x] Stage 7. Tool calling
- [x] Stage 8. Reliability and security
- [x] Stage 9. Evals
- [x] Stage 10. Deployment
