# Deployment

Production runs as one Docker Compose stack on a single Linux VM:

- `api`: the ASP.NET Core image from `ghcr.io/sayday16/supportpilot`. It also serves the admin app and `widget.js`, and applies EF Core migrations on startup.
- `db`: PostgreSQL 17 with pgvector. Not exposed outside the Docker network.
- `caddy`: reverse proxy with automatic HTTPS from Let's Encrypt.
- `backup`: `pg_dump` once a day into `./backups`, keeps the last 7 days.

## First setup

1. Install Docker Engine with the Compose plugin and open ports 80 and 443.
2. Copy this folder to the server, for example to `~/supportpilot`.
3. Create `.env` from `.env.example` and fill in the values. `DOMAIN` must point to the server's public IP.
4. Start the stack:

```bash
docker compose -f docker-compose.prod.yml pull
docker compose -f docker-compose.prod.yml up -d
```

## Update

```bash
docker compose -f docker-compose.prod.yml pull api
docker compose -f docker-compose.prod.yml up -d api
```

## Restore a backup

```bash
docker compose -f docker-compose.prod.yml exec -T db \
  pg_restore --clean --if-exists -U supportpilot -d supportpilot < backups/<file>.dump
```

## Check

```bash
curl https://$DOMAIN/health
docker compose -f docker-compose.prod.yml ps
docker compose -f docker-compose.prod.yml logs -f api
```
