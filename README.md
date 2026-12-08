# SupportPilot

AI customer support assistant for small businesses. An owner uploads documents (FAQ, price list, delivery terms) and gets a chat widget that answers customers only from those documents, cites sources and says "I don't know" when the answer is not there.

> Work in progress. The project is built in stages; see the roadmap below.

## Tech stack

- ASP.NET Core (.NET 10), EF Core, minimal APIs
- PostgreSQL + pgvector (HNSW index, cosine distance)
- Microsoft.Extensions.AI with an OpenAI-compatible provider (Google Gemini by default)
- PdfPig, DocumentFormat.OpenXml, Microsoft.ML.Tokenizers
- xUnit, Testcontainers, WebApplicationFactory
- Angular 22 admin panel with Angular Material, signals and standalone components, Vitest
- TypeScript widget built with Vite (Shadow DOM, no framework), Vitest
- Docker Compose, GitHub Actions

## Features so far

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
- Swagger UI with bearer authorization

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

## Admin panel design

- Access token is kept only in memory; the refresh token is in `localStorage` so a page reload keeps the session. An HTTP interceptor adds the bearer token, and on a 401 it refreshes once (concurrent requests share one refresh) and retries; if the refresh fails, the owner is sent to the sign-in page.
- The trade-off: a refresh token in `localStorage` is readable by scripts if the panel ever had an XSS hole. An `HttpOnly` cookie is the stricter option and can replace it later without changing the pages.
- The test chat uses `fetch` with a streamed body instead of `EventSource`, because `EventSource` cannot send a POST body or an `Authorization` header.
- Estimated cost uses the paid-tier price of the chat model from the `Usage` settings, even when the free tier is used, so the owner sees what traffic would cost.
- The script tag on the site keys page uses `admin/src/app/app-settings.ts` for the widget and API URLs. They point to localhost until deployment.

## Widget security model

- The site key is public by design. It only identifies the tenant for the chat and config endpoints and grants no access to the admin API.
- Every widget request must come from an origin listed for the key. CORS answers preflight requests for any origin, and the server rejects disallowed origins with 403, so the rule is enforced in one place.
- The `Origin` check stops other websites from embedding the widget in a browser. It does not stop scripts that fake the header, which is why rate limits and token quotas per key follow in stage 8.
- Each visitor gets a random id stored in `localStorage`. A conversation can be continued only with the same site key and visitor id.
- Answers are rendered as text, never as HTML.

## Tests

```bash
dotnet test
```

Integration tests start their own PostgreSQL with pgvector through Testcontainers, so Docker must be running. They use fake embedding and chat providers and never call an external AI provider.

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
- [ ] Stage 8. Reliability and security
- [ ] Stage 9. Evals
- [ ] Stage 10. Deployment
