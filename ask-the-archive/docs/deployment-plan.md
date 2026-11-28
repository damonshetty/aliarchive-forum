# Deployment plan (not deployed)

Nothing here has been run on the live server. It is the plan, for review.

## Shape
- One container, `ask-the-archive`, on the same Hetzner host, bound to `127.0.0.1:8090` only.
- The forum's own nginx (inside the Discourse container) proxies **`/ask-api/`** to it, so the browser only ever talks to
  the forum's origin and CSP needs no new host.
- Data: a Docker volume at `/data` holding `forum-snapshot.json` (public posts only). Not backed up; it can be rebuilt by a sync.

## Container (proposed `Dockerfile`, not yet built)
```dockerfile
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ask-the-archive/ ask-the-archive/
COPY content/ content/
RUN dotnet publish ask-the-archive/src/AliArchive.Ask.Api -c Release -o /out
FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /out .
USER app
ENV ASPNETCORE_URLS=http://0.0.0.0:8080 ASK_DATA_PATH=/data/forum-snapshot.json ASK_RESYNC_MINUTES=15
ENTRYPOINT ["dotnet", "AliArchive.Ask.Api.dll"]
```
```bash
docker run -d --name ask-the-archive --restart unless-stopped -p 127.0.0.1:8090:8080 \
  -v ask-data:/data -e ASK_FORUM_BASE=https://aliarchive.org -e ASK_WEBHOOK_SECRET_FILE=… ask-the-archive:1
```
Pass the webhook secret from a root-only file or Docker secret, never on the command line or in git.
(`ASK_WEBHOOK_SECRET_FILE` takes precedence over `ASK_WEBHOOK_SECRET`.)

## nginx (Discourse `app.yml` hook, after the existing location blocks)
```nginx
location /ask-api/ {
  proxy_pass http://172.17.0.1:8090;       # Docker bridge to the host port
  proxy_set_header X-Forwarded-For $remote_addr;
  proxy_set_header X-Forwarded-Proto $scheme;
  client_max_body_size 64k;
  proxy_read_timeout 10s;
}
```
The API trusts `X-Forwarded-For` only from loopback and 172.16.0.0/12, so per-IP rate limits see the real client.
Then rebuild with `./launcher rebuild app` (this restarts the forum for a few minutes, so plan a quiet time).

## CSP
Discourse's default CSP doesn't restrict `connect-src` (it sets script-src, object-src, base-uri and similar), and `/ask-api/` is same-origin anyway, so **no CSP change** is needed. Check the live response header once before launch: if `connect-src` is ever set, `'self'` covers it.
The component makes no third-party requests (checked in the harness). Do not add the API host to
`content_security_policy_script_src`, because the component's script is part of the theme.

## Discourse webhook
Admin → API → Webhooks → New: payload URL `https://aliarchive.org/ask-api/webhook`, content type JSON, secret = the same
secret, events **Topic** and **Post** only, "Check TLS certificate" on. Discourse signs each body with
`X-Discourse-Event-Signature: sha256=…`.

## Turning it on
1. Run the container, check `curl 127.0.0.1:8090/ask-api/health` shows posts > 0 after the first sync.
2. Add the nginx block and rebuild, then check `https://aliarchive.org/ask-api/health`.
3. Publish the privacy-notice change (`privacy-notice-draft.md`) **before** the box is visible.
4. Install `theme-components/ask-the-archive` as a component of the main theme, then add `[wrap=aa-ask][/wrap]` to one pinned topic.
5. Add the webhook and check one test edit shows up within seconds.

## Rollback
Remove the `[wrap=aa-ask]` (or disable the component), delete the webhook, remove the nginx block and rebuild, then
`docker rm -f ask-the-archive && docker volume rm ask-data`. Nothing in the forum's database changes at any step.

## Risks
- Where the proxy lives is unverified: if the host runs its own nginx in front of the Discourse container, put the block there instead, and skip the rebuild.
- The full sync makes about one request per topic every 15 minutes (≈120 now). At 1 request/second that's 2 minutes of
  light anonymous traffic. Raise `ASK_RESYNC_MINUTES` if the forum grows.
- Retrieval quality on informal posts is untested on real data (only on the synthetic snapshot and the curated corpus).
