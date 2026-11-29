#!/usr/bin/env bash
# Fill this server's values into the committed server config, so the
# placeholders never reach the server. Output goes to server/rendered/
# (gitignored). Install from there, never from server/ directly.
#
#   SERVER_IP=<IPv4> ALIARCHIVE_DEVELOPER_EMAILS=<a@x,b@y> \
#   [LETSENCRYPT_EMAIL=<address>] tools/render_server_config.sh
#
# The values are in the local private notes, not in git. The script
# refuses to finish if a placeholder it owns is still in the output.
set -euo pipefail
cd "$(dirname "$0")/.."
: "${SERVER_IP:?set SERVER_IP to the server IPv4 (see the local private notes)}"
: "${ALIARCHIVE_DEVELOPER_EMAILS:?set ALIARCHIVE_DEVELOPER_EMAILS to the Discourse developer email(s), comma-separated}"
ip_rx='^((25[0-5]|2[0-4][0-9]|1?[0-9]?[0-9])\.){3}(25[0-5]|2[0-4][0-9]|1?[0-9]?[0-9])$'
mail_rx='^[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}$'
[[ $SERVER_IP =~ $ip_rx ]] || { echo "Refusing: SERVER_IP is not an IPv4 address" >&2; exit 1; }
IFS=',' read -ra mails <<< "$ALIARCHIVE_DEVELOPER_EMAILS"
for m in "${mails[@]}"; do [[ $m =~ $mail_rx ]] || { echo "Refusing: '$m' in ALIARCHIVE_DEVELOPER_EMAILS is not an email address" >&2; exit 1; }; done
if [[ -n ${LETSENCRYPT_EMAIL:-} && ! $LETSENCRYPT_EMAIL =~ $mail_rx ]]; then echo "Refusing: LETSENCRYPT_EMAIL is not an email address" >&2; exit 1; fi
dashed=${SERVER_IP//./-}
out=server/rendered
mkdir -p "$out/nginx/outlets/server"
render() {
  sed -e "s|SERVER_IP_DASHED|$dashed|g" \
      -e "s|\[DEVELOPER_EMAILS\]|$ALIARCHIVE_DEVELOPER_EMAILS|g" \
      ${LETSENCRYPT_EMAIL:+-e "s|\[LETSENCRYPT_EMAIL\]|$LETSENCRYPT_EMAIL|g"} "$1" > "$2"
}
render server/app.yml.template "$out/app.yml"
for f in server/nginx/outlets/server/*.conf; do render "$f" "$out/nginx/outlets/server/$(basename "$f")"; done
if grep -rnE 'SERVER_IP_DASHED|\[DEVELOPER_EMAILS\]' "$out"; then
  echo "Refusing: a placeholder is still in $out (listed above)" >&2; rm -rf "$out"; exit 1
fi
if grep -q '\[LETSENCRYPT_EMAIL\]' "$out/app.yml"; then
  echo "Note: LETSENCRYPT_EMAIL not set; [LETSENCRYPT_EMAIL] is left in $out/app.yml for you to fill in." >&2
fi
echo "Rendered into $out/ (gitignored). Other [PLACEHOLDER] values such as SMTP are still filled in by hand on the server."
