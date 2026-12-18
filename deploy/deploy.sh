#!/usr/bin/env bash
# Ships Embarance to the production server from a developer machine (Git Bash on Windows, Linux or macOS).
#
#   deploy/deploy.sh setup              upload deploy/ and run server/app-setup.sh (once, and after changing it)
#   deploy/deploy.sh api                build the API and document service images on the server and restart the stack
#   deploy/deploy.sh web                build the web client here and publish it
#   deploy/deploy.sh all                api, then web (the default)
#   deploy/deploy.sh origin-cert FILE   install the Cloudflare Origin CA certificate (PEM) and reload nginx
#   deploy/deploy.sh status             containers, health and disk
#
# The working tree is shipped as it is (tracked plus untracked, non-ignored files); the image tag and the web release
# are named after the commit, with -dirty when there are uncommitted changes.
# Settings: DEPLOY_HOST (required), DEPLOY_PORT (22), DEPLOY_USER (embadmin), DEPLOY_KEY (~/.ssh/embarance_ed25519),
# DEPLOY_WEB_HOST and DEPLOY_API_HOST (first setup only), WEB_DIR (the web client checkout, ../embarance-ui).
set -euo pipefail

API_REPO="$(cd "$(dirname "$0")/.." && pwd)"
WEB_REPO="${WEB_DIR:-$API_REPO/../embarance-ui}"
HOST="${DEPLOY_HOST:?set DEPLOY_HOST to the server address}"
PORT="${DEPLOY_PORT:-22}"
USER_NAME="${DEPLOY_USER:-embadmin}"
KEY="${DEPLOY_KEY:-$HOME/.ssh/embarance_ed25519}"
# The known-hosts path is explicit: Git Bash's ssh derives its own home folder, which breaks on non-ASCII user names.
KNOWN_HOSTS=(-o UserKnownHostsFile="$HOME/.ssh/known_hosts")
SSH_OPTS=(-p "$PORT" -i "$KEY" -o IdentitiesOnly=yes -o ServerAliveInterval=30 "${KNOWN_HOSTS[@]}")

log() { printf '\n==> %s\n' "$*"; }
remote() { ssh "${SSH_OPTS[@]}" "$USER_NAME@$HOST" "$@"; }
upload() { scp -q -P "$PORT" -i "$KEY" -o IdentitiesOnly=yes "${KNOWN_HOSTS[@]}" "$1" "$USER_NAME@$HOST:$2"; }

revision() {
  local rev
  rev="$(git -C "$1" rev-parse --short=12 HEAD)"
  [[ -z "$(git -C "$1" status --porcelain)" ]] || rev="$rev-dirty"
  echo "$rev"
}

# Tracked and untracked-but-not-ignored files only, so build output and secrets never leave the machine.
pack() {
  (cd "$1" && git ls-files -z --cached --others --exclude-standard | tar --null -T - -czf "$2")
}

deploy_setup() {
  log "Uploading deploy/ and running app-setup.sh"
  local archive
  archive="$(mktemp)"
  tar -C "$API_REPO/deploy" -czf "$archive" .
  upload "$archive" /tmp/embarance-deploy.tar.gz
  rm -f "$archive"
  remote "set -e; rm -rf /tmp/embarance-deploy; mkdir -p /tmp/embarance-deploy
    tar -xzf /tmp/embarance-deploy.tar.gz -C /tmp/embarance-deploy
    sudo WEB_HOST='${DEPLOY_WEB_HOST:-}' API_HOST='${DEPLOY_API_HOST:-}' bash /tmp/embarance-deploy/server/app-setup.sh
    rm -rf /tmp/embarance-deploy /tmp/embarance-deploy.tar.gz"
}

deploy_api() {
  local tag archive
  tag="$(revision "$API_REPO")"
  log "API $tag: uploading sources"
  archive="$(mktemp)"
  pack "$API_REPO" "$archive"
  upload "$archive" "/tmp/embarance-api-$tag.tar.gz"
  rm -f "$archive"

  log "API $tag: building and starting on the server"
  remote "sudo bash -s -- '$tag'" <<'REMOTE'
set -euo pipefail
tag="$1"
app=/opt/embarance
src="$app/build/api-$tag"
compose=(docker compose -f "$app/compose.yml" --env-file "$app/.env")
rm -rf "$src" && mkdir -p "$src"
tar -xzf "/tmp/embarance-api-$tag.tar.gz" -C "$src"
rm -f "/tmp/embarance-api-$tag.tar.gz"

docker build -q -t "embarance-api:$tag" "$src" >/dev/null
docker build -q -t "embarance-ai:$tag" "$src/ai" >/dev/null
install -m 644 "$src/deploy/docker-compose.prod.yml" "$app/compose.yml"

# Migrations run on start-up and cannot be undone; keep a dump of the state before them. This script arrives on
# stdin, so nothing it starts may read stdin.
if "${compose[@]}" ps --status running --services 2>/dev/null < /dev/null | grep -qx postgres; then
  /usr/local/sbin/embarance-backup < /dev/null
fi

# The model is pulled before the stack starts (a no-op when the volume has it already).
model="$(grep '^AI_MODEL=' "$app/.env" | cut -d= -f2-)"
"${compose[@]}" up -d --wait --wait-timeout 300 ollama < /dev/null
"${compose[@]}" exec -T ollama ollama pull "${model:-qwen3:1.7b}" < /dev/null >/dev/null

previous="$(grep '^API_TAG=' "$app/.env" | cut -d= -f2-)"
sed -i "s/^API_TAG=.*/API_TAG=$tag/" "$app/.env"
if ! "${compose[@]}" up -d --remove-orphans --wait --wait-timeout 600 < /dev/null; then
  echo "the new version did not become healthy; the API log:" >&2
  "${compose[@]}" logs --tail 80 api >&2 < /dev/null
  echo "rolling back to $previous" >&2
  sed -i "s/^API_TAG=.*/API_TAG=$previous/" "$app/.env"
  "${compose[@]}" up -d --wait --wait-timeout 600 < /dev/null || true
  exit 1
fi

# Keep the three newest builds and images for rollbacks.
ls -1dt "$app"/build/api-* | tail -n +4 | xargs -r rm -rf
for image in embarance-api embarance-ai; do
  docker image ls "$image" --format '{{.Tag}}' | grep -vx "$tag" | grep -vx latest | tail -n +3 \
    | xargs -r -I{} docker image rm "$image:{}" >/dev/null || true
done
docker image prune -f >/dev/null
echo "API $tag is up: $(curl -fsS http://127.0.0.1:8080/health); ready: $(curl -s -o /dev/null -w '%{http_code}' http://127.0.0.1:8080/health/ready)"
REMOTE
}

deploy_web() {
  local tag archive api_host
  tag="$(revision "$WEB_REPO")"
  api_host="$(remote "sudo grep '^API_HOST=' /opt/embarance/.env | cut -d= -f2-")"
  [[ -n "$api_host" ]] || { echo "API_HOST is missing on the server; run deploy.sh setup first" >&2; exit 1; }

  log "Web $tag: building for https://$api_host"
  (cd "$WEB_REPO" && npm ci --no-audit --no-fund && VITE_API_URL="https://$api_host" npm run build)

  log "Web $tag: publishing"
  archive="$(mktemp)"
  tar -C "$WEB_REPO/dist" -czf "$archive" .
  upload "$archive" "/tmp/embarance-web-$tag.tar.gz"
  rm -f "$archive"
  remote "sudo bash -s -- '$tag'" <<'REMOTE'
set -euo pipefail
tag="$1"
web=/var/www/embarance
release="$web/releases/$tag"
rm -rf "$release" && mkdir -p "$release"
tar -xzf "/tmp/embarance-web-$tag.tar.gz" -C "$release"
rm -f "/tmp/embarance-web-$tag.tar.gz"
# Tabs opened before this deploy still run the older build and load its page chunks lazily; keep the chunks of the
# last 30 days next to the new ones (names carry a content hash, so they never clash; -p keeps their age).
mkdir -p "$release/assets"
for old in "$web"/releases/*/assets; do
  [ "$old" = "$release/assets" ] && continue
  find "$old" -type f -mtime -30 -exec cp -p --update=none -t "$release/assets" {} +
done
chmod -R a+rX "$release"
# Swap the symlink in one rename so no request sees a half-published release.
ln -sfn "$release" "$web/current.new" && mv -T "$web/current.new" "$web/current"
ls -1dt "$web"/releases/* | tail -n +6 | xargs -r rm -rf
echo "web $tag is live"
REMOTE
}

deploy_origin_cert() {
  local file="${1:?usage: deploy.sh origin-cert FILE}"
  grep -q 'BEGIN CERTIFICATE' "$file" || { echo "$file is not a PEM certificate" >&2; exit 1; }
  upload "$file" /tmp/embarance-origin.pem
  remote 'set -e
    key=/etc/ssl/embarance/origin.key
    # The certificate must belong to the key made on the server.
    if [ "$(sudo openssl x509 -noout -pubkey -in /tmp/embarance-origin.pem | sha256sum)" != "$(sudo openssl pkey -pubout -in $key | sha256sum)" ]; then
      echo "the certificate does not match the server key (was it made from origin.csr?)" >&2; rm -f /tmp/embarance-origin.pem; exit 1
    fi
    sudo install -m 644 /tmp/embarance-origin.pem /etc/ssl/embarance/origin.pem
    rm -f /tmp/embarance-origin.pem
    sudo nginx -t && sudo systemctl reload nginx
    sudo openssl x509 -noout -subject -issuer -enddate -in /etc/ssl/embarance/origin.pem'
}

deploy_status() {
  remote 'sudo docker compose -f /opt/embarance/compose.yml --env-file /opt/embarance/.env ps
    echo; echo "health: $(curl -fsS http://127.0.0.1:8080/health || echo unreachable)"
    echo "ready:  $(curl -s -o /dev/null -w "%{http_code}" http://127.0.0.1:8080/health/ready)"
    echo "web:    $(readlink /var/www/embarance/current)"
    echo; free -h | head -2; df -h / | tail -1'
}

case "${1:-all}" in
  setup) deploy_setup ;;
  api) deploy_api ;;
  web) deploy_web ;;
  all) deploy_api; deploy_web ;;
  origin-cert) deploy_origin_cert "${2:-}" ;;
  status) deploy_status ;;
  *) sed -n '2,16p' "$0" >&2; exit 2 ;;
esac
