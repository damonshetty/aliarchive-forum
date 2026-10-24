# Ali Archive – local Discourse

- URL: http://localhost:8080 (bound to 127.0.0.1 only on the box)
- Discourse 2026.10.0-latest.1, official discourse_docker standalone container (`/var/discourse`, config `containers/app.yml`)
- Docker 26.1.5 (Debian docker.io). The box has no systemd, so dockerd is started by hand.
- Admin: damon_admin (password is in admin-credentials.txt, chmod 600)
- Email: not configured (DISCOURSE_SKIP_EMAIL_SETUP=1, dummy SMTP). Users are activated through the console.
- Data: /var/discourse/shared/standalone

## Start / stop
    sudo sh -c 'pgrep dockerd || nohup dockerd >/tmp/dockerd.log 2>&1 &'
    cd /var/discourse && sudo ./launcher start app     # stop: sudo ./launcher stop app
    sudo ./launcher enter app                           # shell inside the container
    sudo ./launcher rebuild app --skip-prereqs          # after editing app.yml (~15 min)

## Going live later
Edit app.yml: DISCOURSE_HOSTNAME=forum.aliarchive.org, ports 80/443, enable the letsencrypt template, add real SMTP, then rebuild.
To move it to a server, back up from the admin panel and restore on the new server.

## Production server (Hetzner Cloud)
- Server: aliarchive-forum, type cx23 (2 vCPU shared x86, 4 GB RAM, 40 GB disk), nbg1, Ubuntu 24.04
- Price shown by the API: EUR 5.49/month net, EUR 6.588 gross (excludes IPv4/backups)
- IPv4 <server-ipv4> · IPv6 <server-ipv6>
- SSH: `ssh -i ssh/id_ed25519 <admin-user>@<server-ipv4>` (key-only, root login disabled, sudo user `<admin-user>`)
- Hardening: Hetzner firewall `<hetzner-firewall-name>` + ufw (22/80/443 only), unattended-upgrades, fail2ban, 2 GB swap (see cloud-init.yml)
- Docker installed; discourse_docker cloned at /var/discourse; containers/app.yml prepared (template: server/app.yml.template, SMTP placeholders)
- Local backup copied to /var/discourse/shared/standalone/backups/default/ali-archive-2026-10-24-062900-*.tar.gz

### Go-live steps
1. Decide on the host (aliarchive.org or forum.aliarchive.org). At 123 Reg, add an A record for it pointing to <server-ipv4> (and an AAAA record pointing to <server-ipv6>).
2. Fill in real SMTP details and set DISCOURSE_HOSTNAME / LETSENCRYPT_ACCOUNT_EMAIL in /var/discourse/containers/app.yml.
3. `cd /var/discourse && sudo ./launcher rebuild app`
4. Enable restore, then restore the backup: `sudo ./launcher enter app` -> `discourse enable_restore && discourse restore <file>.tar.gz`. Afterwards run `rake posts:rebake` if the URL changed.
5. Keep allow_index_in_robots_txt=false (it is in the backup) until the legal review is done.

## Live preview (before DNS)
- https://<server-ip-dashed>.sslip.io (Let's Encrypt HTTPS; sslip.io resolves to <server-ipv4>)
- Local backup restored on 2026-10-24 (categories, legal topics, footer component, damon_admin)
- noindex (allow_index_in_robots_txt=false, X-Robots-Tag noindex), login_required off, must_approve_users on
- Switching to the real domain: add the 123 Reg A record, set DISCOURSE_HOSTNAME in app.yml, `sudo ./launcher rebuild app`,
  then in the container: `rake posts:remap["<server-ip-dashed>.sslip.io","aliarchive.org"]` (or the forum. host) and `rake posts:rebake`
