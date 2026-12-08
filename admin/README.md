# SupportPilot admin panel

Angular admin panel for business owners: sign in, upload documents, manage site keys and allowed origins, copy the widget script tag, review conversations and usage, and try the assistant in a test chat.

## Run locally

Start the API first (see the root README), then:

```bash
npm install
npm start
```

Open http://localhost:4200. In development the Angular dev server proxies `/api` to the API on http://localhost:5271 (`proxy.conf.json`), so the browser talks to one origin and no CORS setup is needed.

## Checks

```bash
npm test
npm run format:check
npm run build
```
