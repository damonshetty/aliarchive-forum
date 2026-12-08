# Deployment plan (not deployed)

Nothing here has been run on the live server, apart from the read-only checks listed below. It is the plan, for review.

## Where things are on the live server (checked read-only, 28 Nov 2026 22:50 GMT)
- `docker ps`: one container, `app` (`local_discourse/app`), publishing **80 and 443 directly** (`0.0.0.0:80->80`, `443->443`).
- No nginx on the host: `/etc/nginx` doesn't exist and `systemctl is-active nginx` gives `inactive`. Ports 80/443 belong to docker-proxy.
- **nginx runs inside the Discourse container.** `/etc/nginx/conf.d/discourse.conf` includes
  `conf.d/outlets/before-server/*.conf`, `conf.d/outlets/server/*.conf` and `conf.d/outlets/discourse/*.conf`.
  The server outlet already holds `10-http.conf`, `10-launch-sitemap.conf`, `20-https.conf` and `30-offline-page.conf`.
- `app.yml` templates: postgres, redis, web, web.ratelimited, web.ssl, web.letsencrypt.ssl. The container's network mode is
  `bridge`, and the host's `docker0` is `172.17.0.1/16`.
- Host: 3.8 GB RAM (about 1.8 GB available), 21 GB free disk.
- Live CSP (`curl -I https://aliarchive.org/`):
  `upgrade-insecure-requests; base-uri 'self'; object-src 'none'; script-src 'nonce-…' 'strict-dynamic' 'wasm-unsafe-eval'; worker-src 'self' blob:; frame-ancestors 'self'; manifest-src 'self'`.
  There is **no `connect-src` and no `default-src`**, so a same-origin `fetch("/ask-api/ask")` is allowed with **no CSP change**.
  The component's JS ships inside the theme, which already runs under the nonce, so `script-src` doesn't change either.
- Anonymous `GET /u/<username>.json` returns 200 on live. The opt-out field is hidden on profiles (round 2), so an anonymous read can't see it; the sync reads it with a read-only API key (see "Turning it on", step 0).

Nothing was changed on the server and no files were left there. The commands were `docker ps`, `ss -ltn`, `ls`,
`systemctl is-active`, `grep` of the templates/expose lines of `app.yml`, `ip addr show docker0`, `free`, `df`, and a
`docker exec … ls/grep` of the nginx conf.d directory.

## Shape
- One container, `ask-the-archive`, on the same host, published on **`127.0.0.1:8090` and `172.17.0.1:8090`** only, so the
  Discourse container can reach it over the Docker bridge and the internet can't.
- The Discourse container's nginx proxies **`/ask-api/`** to it through a new server outlet
  (`server/nginx/outlets/server/40-ask-api.conf`), so the browser only ever talks to the forum's origin.
- Data: a Docker volume at `/data` holding `forum-snapshot.json` (public posts only; opted-out members' posts are never stored).
  It isn't backed up, because a sync can rebuild it.

## Container (`ask-the-archive/Dockerfile`, built and tested locally)
- Two-stage build (sdk:8.0 → aspnet:8.0), runs as the non-root `app` user, with a built-in `--healthcheck` (the aspnet image has no curl).
- Local test on the box, 28 Nov 2026: **image 218–219 MB** (rebuilt 23:20 GMT after the review fixes: 219 MB), about 27 MiB RAM idle with the sample snapshot. `/ask-api/health`
  answered, `/ask-api/ask` answered with a cited quote, `/webhook` gave 503 without a secret, and Docker health turned `healthy`.
```bash
cd ask-the-archive && docker build -t ask-the-archive:1 .
# secret: root-only file, never on the command line or in git
install -m 600 /dev/null /root/ask-webhook-secret && openssl rand -hex 32 > /root/ask-webhook-secret
docker run -d --name ask-the-archive --restart unless-stopped \
  -p 127.0.0.1:8090:8080 -p 172.17.0.1:8090:8080 \
  -v ask-data:/data -v /root/ask-webhook-secret:/run/secrets/ask:ro \
  -e ASK_FORUM_BASE=https://aliarchive.org -e ASK_WEBHOOK_SECRET_FILE=/run/secrets/ask \
  -e ASK_OPTOUT_FIELD_ID=<user field id> -e ASK_TRUSTED_PROXIES=<Discourse container IP> \
  -v /root/ask-forum-key:/run/secrets/forumkey:ro -e ASK_FORUM_API_KEY_FILE=/run/secrets/forumkey \
  -v /root/ask-denylist.txt:/run/secrets/denylist:ro -e ASK_DENYLIST_FILE=/run/secrets/denylist \
  --memory 256m ask-the-archive:1
```
- `ASK_TRUSTED_PROXIES`: the `app` container's address on the bridge (`sudo docker inspect -f '{{.NetworkSettings.IPAddress}}' app`,
  expected 172.17.0.x). Not checked on the live server yet. If requests arrive from the gateway (172.17.0.1, docker-proxy)
  instead, use that address; check `/ask-api/health` from outside and the rate-limit log after turning it on.
- `ASK_DENYLIST_FILE`: names that must never be quoted (operator, real names), one per line. Written by the operator on the server
  only; never in git. Matching names (and each capitalised word of them) become `[redacted-name]` and the sentence is not quoted.
- `ASK_STAFF_TOPICS` (optional, default `15,16,18`): topic ids whose **staff** posts skip the instruction rules (the Terms of
  Service, Privacy Policy and Community Guidelines topics on aliarchive.org, which read like instructions: "You are responsible
  for ...", "act as if ..."). Check the ids on the live forum before go-live; members' replies there are screened as usual.
- `ASK_LANGUAGE_POLICY` (optional): leave unset for option (b) in `language-policy-options.md` (text the rules can't read is left
  out of quotes and offered as a labelled link). `fail-closed` brings back option (a).
(The app user is uid 1654. If the secret file is root-only, `chmod 644` a copy that only this container mounts, or use Docker secrets.)

## nginx (no rebuild needed)
Same method already used for the sitemap and X-Robots outlets (`tools/apply_launch_indexing.sh`):
```bash
sudo docker cp server/nginx/outlets/server/40-ask-api.conf app:/etc/nginx/conf.d/outlets/server/40-ask-api.conf
sudo docker exec app nginx -t && sudo docker exec app nginx -s reload
```
To keep it after a future `./launcher rebuild app`, add the same file to `app.yml` under `run:` as a `- file:` entry
(as the X-Robots map already is). That edit only takes effect at the next rebuild, and nothing needs rebuilding now.
The API trusts `X-Forwarded-For` only from loopback and the addresses in `ASK_TRUSTED_PROXIES` (the Discourse container), so per-IP rate limits see the real client and nothing else on the bridge can spoof it.

## CSP
No change (see above). Re-check `curl -I` after any Discourse upgrade: if `connect-src` ever appears, `'self'` covers `/ask-api/`.

## Discourse webhook
Admin → API → Webhooks → New: payload URL `https://aliarchive.org/ask-api/webhook`, content type JSON, secret = the same
secret, "Check TLS certificate" on. Events: **Topic** and **Post** events, plus **user_updated, user_destroyed and user_anonymized**
(for the opt-out), and **Category** events (a category made private or deleted is dropped at once; a payload without
`read_restricted: false` counts as private). Leave the other user events off. Discourse signs each body with
`X-Discourse-Event-Signature: sha256=…`.

## Turning it on
0. Admin → Users → User fields → New: type **Checkbox**, name "Leave my posts out of Ask the Archive", editable, optional,
   **show on profile = off**, so the choice is private to the member and staff. Note its id for `ASK_OPTOUT_FIELD_ID`.
   Then create a **granular API key** (Admin → API → New) limited to **Users → show** (read only), nothing else, and put it in
   a root-only file (`/root/ask-forum-key`) that is mounted as `ASK_FORUM_API_KEY_FILE`. It is sent only on `/u/<name>.json`
   reads, only over https, redirects are not followed, and it is never logged or committed. `ASK_FORUM_API_USER` is the staff
   username the key acts as (default `system`). **Fail closed:** with an opt-out field configured and no key, the sync does not
   run; with a key that can't see the field (wrong scope), every member is treated as opted out until it is fixed (the log says
   how many were unreadable). Check the first sync: it must report 0 unreadable.
   **How long an opt-out takes (honest numbers).** The webhook path is not verified: whether the signed `user_updated` webhook
   carries a *hidden* field's value has to be checked on a throwaway or staging Discourse first. Until it is, assume it doesn't,
   and the opt-out is applied by the full sync. The next sync starts `ASK_RESYNC_MINUTES` (15) after the previous one *ends*, and
   a sync takes about one second per request (robots + site + latest pages + one per topic + one profile read per author).
   A member who ticks the box just after the running sync read their profile is caught by the *next* sync, so the real gap is
   up to `ASK_RESYNC_MINUTES` + two sync durations (for example about 31 minutes with 300 topics and 150 authors).
   **While syncs are failing** the gap would be unbounded, so answers pause (`fail_closed`, "I couldn't check that") once the
   last successful sync is older than `ASK_MAX_SYNC_AGE_MINUTES` (60 by default); the next successful sync purges the member's
   posts and answers resume. Because every sync stamped after the opt-out reads the profile after it, **no quote of an
   opted-out member is served more than 60 minutes after they opt out**, whatever happens to the syncs. Keep
   `ASK_MAX_SYNC_AGE_MINUTES` at least `ASK_RESYNC_MINUTES` + two sync durations, or answers will pause between healthy syncs.
   A new member's posts that arrive by webhook are not indexed until their profile has been read (unreadable = left out).
1. Run the container, check `curl 127.0.0.1:8090/ask-api/health` shows posts > 0 after the first sync. While syncs are failing for longer than `ASK_MAX_SYNC_AGE_MINUTES` (60), `status` reads `degraded: answers paused (sync stale)` and `answersPaused` is `true` (still HTTP 200, so the container isn't restarted for a forum outage).
2. Copy the nginx outlet in and reload nginx (no rebuild), then check `https://aliarchive.org/ask-api/health`.
3. Publish the privacy-notice change (`privacy-notice-draft.md`) **before** the box is visible.
4. Install `theme-components/ask-the-archive` as a component of the main theme, then add `[wrap=aa-ask][/wrap]` to one pinned topic.
5. Add the webhook and check one test edit shows up within seconds.

## Azure ranker (optional; built, not deployed; needs the owner's separate go-ahead)

The ranker only chooses and orders which screened public posts to link (see the README, "Azure ranker"). It is off
unless `ASK_ARCHIVE_ANSWERER=azure` **and** `ASK_AZURE_ENABLED=true` and the endpoint, deployment and key are set.
The forum box works the same without it.

**Before anything is created (the owner):**
1. **Subscription.** Microsoft's quota table gives free-trial subscriptions **0 default quota for all Azure OpenAI models**
   (https://learn.microsoft.com/en-us/azure/ai-services/openai/quotas-limits, "Other offer types"), so the free trial
   ("Azure subscription 1") has to be upgraded to pay-as-you-go first. That is a billing decision for the owner.
2. **Budget alert.** Cost Management → Budgets: a small monthly budget (for example £5) with email alerts at 50 %, 80 %
   and 100 %. A budget only alerts; it does not stop spending. The hard stops are the deployment's TPM limit and the
   app's own caps below.

**Azure portal steps (the owner, or a later approved run):**
3. Create an Azure OpenAI resource (Microsoft Foundry) in a resource group of its own, for example in UK South if the
   model is offered there (check region support in the portal at the time).
4. Deploy **gpt-4.1-nano** (cheapest) or **gpt-4.1-mini**, deployment type Standard or Global Standard, with a **low
   tokens-per-minute limit** (for example 10K TPM). By our estimate a ranking request is about 1,000–1,500 input tokens (up to eight 500-character excerpts plus the instructions) and under 20
   output tokens. Content filters stay at the default.
5. Copy the endpoint (`https://<resource>.openai.azure.com`), the deployment name and one key. The key goes only into a
   root-only file on the server, never into chat, git, logs or the command line.

**On the server (needs the live go-ahead):**
```bash
# key: root-only file, typed in by the owner, never echoed
install -m 600 /dev/null /root/ask-azure.env
# file contents (one per line): AZURE_OPENAI_API_KEY=..., AZURE_OPENAI_ENDPOINT=..., AZURE_OPENAI_DEPLOYMENT=...
docker run ... (same flags as above) \
  --env-file /root/ask-azure.env \
  -e ASK_ARCHIVE_ANSWERER=azure -e ASK_AZURE_ENABLED=true \
  -e ASK_AZURE_DAILY_CAP=500 -e ASK_AZURE_PER_MINUTE=20 -e ASK_AZURE_TIMEOUT_MS=4000 \
  ask-the-archive:2
```
- The daily count is kept in `/data/azure-usage.json` on the existing `ask-data` volume, so a restart does not reset it.
- Check `https://aliarchive.org/ask-api/health` shows `"ranker": "azure"`, ask one question, and check the Azure
  portal's metrics show one call. The container logs carry no key, question or post text.
- **Kill switch:** recreate the container with `-e ASK_AZURE_ENABLED=false` (or drop the Azure variables). Answers
  carry on in keyword order. To remove Azure completely, also delete the key file and the Azure deployment/resource.

**Privacy:** with the ranker on, the visitor's question and short sanitized excerpts of the candidate public posts are
sent to Microsoft Azure OpenAI. The privacy-notice draft (`privacy-notice-draft.md`) says so and must be published
before the ranker is switched on.

## Rollback
Remove the `[wrap=aa-ask]` (or disable the component), delete the webhook,
`sudo docker exec app rm /etc/nginx/conf.d/outlets/server/40-ask-api.conf && sudo docker exec app nginx -s reload`, then
`docker rm -f ask-the-archive && docker volume rm ask-data`. Nothing in the forum's database changes at any step.

## Risks
- `docker cp`'d outlets disappear on a launcher rebuild unless they are also added to `app.yml` (see the nginx section).
- The opt-out field is hidden on profiles, so nobody can see who opted out. The price is a read-only API key on the API container (Users → show only, in a root-only secret file). If that key leaks, an attacker can read member profiles, so keep its scope to that one permission and rotate it if the box is rebuilt.
- The full sync makes about one request per topic every 15 minutes (≈120 now). At 1 request/second that's 2 minutes of
  light anonymous traffic. Raise `ASK_RESYNC_MINUTES` if the forum grows.
- A webhook that arrives during a full sync is replayed onto the sync's result, so a deletion is not undone by the sync (tested).
- Retrieval quality on informal posts is untested on real data (only on the synthetic snapshot and the curated corpus).
