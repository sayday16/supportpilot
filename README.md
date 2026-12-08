# SupportPilot

AI customer support assistant for small businesses. An owner uploads documents (FAQ, price list, delivery terms) and gets a chat widget that answers customers only from those documents, cites sources and says "I don't know" when the answer is not there.

> Work in progress. The project is built in stages; see the roadmap below.

## Tech stack

- ASP.NET Core (.NET 10), EF Core, minimal APIs
- PostgreSQL + pgvector (HNSW index, cosine distance)
- Microsoft.Extensions.AI with an OpenAI-compatible provider (Google Gemini by default)
- PdfPig, DocumentFormat.OpenXml, Microsoft.ML.Tokenizers
- xUnit, Testcontainers, WebApplicationFactory
- Docker Compose, GitHub Actions

## Features so far

- Owner registration that creates a tenant, JWT access tokens, refresh token rotation with reuse detection
- Multi-tenancy with a global EF Core query filter and isolation tests
- Document upload (txt, md, pdf, docx) with type and size validation
- Background ingestion: text extraction, token-based chunking with overlap, embeddings, retries
- Tenant-scoped vector search with a relevance threshold
- RAG chat with streaming over Server-Sent Events, numbered source citations and an "I don't know" fallback
- Conversation history with token usage per message, limits on context and history size, cancellation on client disconnect
- Swagger UI with bearer authorization

## Running locally

Requirements: .NET 10 SDK, Docker.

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

## Tests

```bash
dotnet test
```

Integration tests start their own PostgreSQL with pgvector through Testcontainers, so Docker must be running. They use fake embedding and chat providers and never call an external AI provider.

## Roadmap

- [x] Stage 0. Project skeleton, Docker Compose, CI
- [x] Stage 1. Auth and multi-tenancy
- [x] Stage 2. Document upload and ingestion
- [x] Stage 3. Embeddings and vector search
- [x] Stage 4. Chat with RAG and streaming
- [ ] Stage 5. Embeddable widget and site keys
- [ ] Stage 6. Angular admin panel
- [ ] Stage 7. Tool calling
- [ ] Stage 8. Reliability and security
- [ ] Stage 9. Evals
- [ ] Stage 10. Deployment
