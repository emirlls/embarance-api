#!/usr/bin/env bash
# Prepares the server to run Embarance (after bootstrap.sh). Run as root from a directory holding the contents of
# deploy/ (deploy.sh setup uploads it and runs this). Every step can run again; secrets and keys that exist are kept.
#
#   WEB_HOST, API_HOST (needed the first time)  host names of the web client and the API, for example
#                         WEB_HOST=embarance.example.com.tr API_HOST=embarance-api.example.com.tr; kept in .env.
#                         Keep both one level below the Cloudflare zone: the free edge certificate covers *.zone only.
#   /opt/embarance/.env                  generated secrets (0600); SMTP settings: sudo embarance-smtp
#   /opt/embarance/compose.yml           deploy/docker-compose.prod.yml
#   /opt/embarance/data/documents        claim documents
#   /opt/embarance/data/keys             token signing certificate and data-protection keys
#   /etc/ssl/embarance/origin.{key,csr}  key and request for the Cloudflare Origin CA certificate
#   /etc/ssl/embarance/origin.pem        that certificate (a self-signed placeholder until it is installed)
#   /var/www/embarance/current           the web client release nginx serves
set -euo pipefail

HERE="$(cd "$(dirname "$0")" && pwd)"
DEPLOY_ROOT="$(cd "$HERE/.." && pwd)"
APP_DIR=/opt/embarance
WEB_DIR=/var/www/embarance
TLS_DIR=/etc/ssl/embarance
APP_UID=1654 # the unprivileged user of the .NET runtime image

log() { printf '\n==> %s\n' "$*"; }
[[ $EUID -eq 0 ]] || { echo "run as root (sudo)" >&2; exit 1; }
# Hex only: the values end up in connection strings and command lines without quoting.
secret() { openssl rand -hex 24; }

HOST_NAME='^[a-z0-9]([a-z0-9-]*[a-z0-9])?(\.[a-z0-9]([a-z0-9-]*[a-z0-9])?)+$'
for name in WEB_HOST API_HOST; do
  if [[ -z "${!name:-}" && -f "$APP_DIR/.env" ]]; then
    printf -v "$name" '%s' "$(grep "^$name=" "$APP_DIR/.env" | cut -d= -f2- || true)"
  fi
  [[ "${!name:-}" =~ $HOST_NAME ]] \
    || { echo "set WEB_HOST and API_HOST (for example WEB_HOST=embarance.example.com.tr API_HOST=embarance-api.example.com.tr)" >&2; exit 1; }
done
[[ "$WEB_HOST" != "$API_HOST" ]] || { echo "WEB_HOST and API_HOST must differ" >&2; exit 1; }

log "Packages"
DEBIAN_FRONTEND=noninteractive apt-get -o DPkg::Lock::Timeout=600 install -y -q nginx openssl >/dev/null

log "Directories"
install -d -m 755 "$APP_DIR" "$APP_DIR/data" "$WEB_DIR" "$WEB_DIR/releases"
install -d -m 700 "$APP_DIR/backups" "$APP_DIR/build"
install -d -m 750 -o "$APP_UID" -g "$APP_UID" "$APP_DIR/data/documents" "$APP_DIR/data/keys"
install -m 644 "$DEPLOY_ROOT/docker-compose.prod.yml" "$APP_DIR/compose.yml"

log "Secrets ($APP_DIR/.env)"
if [[ ! -f "$APP_DIR/.env" ]]; then
  umask 077
  # The admin password also satisfies the identity rules (upper, lower, digit, symbol).
  cat > "$APP_DIR/.env" <<ENV
WEB_HOST=$WEB_HOST
API_HOST=$API_HOST
POSTGRES_PASSWORD=$(secret)
RABBITMQ_PASSWORD=$(secret)
OPENIDDICT_CERT_PASSWORD=$(secret)
ADMIN_EMAIL=admin@$WEB_HOST
ADMIN_PASSWORD=Em-$(openssl rand -hex 10)-X9
MAIL_FROM_ADDRESS=noreply@$WEB_HOST
SMTP_HOST=
SMTP_PORT=587
SMTP_USERNAME=
SMTP_PASSWORD=
AI_MODEL=qwen3:1.7b
AI_MODEL_THREADS=3
OLLAMA_CPUS=3
OLLAMA_MEMORY_LIMIT=3584m
API_TAG=latest
ENV
  umask 022
  echo "generated; the platform admin's first password is ADMIN_PASSWORD"
else
  echo "kept the existing file"
fi
chmod 600 "$APP_DIR/.env"

log "Origin TLS key and certificate request"
install -d -m 755 "$TLS_DIR"
if [[ ! -f "$TLS_DIR/origin.key" ]]; then
  openssl req -new -newkey rsa:2048 -nodes -subj "/CN=$WEB_HOST" \
    -addext "subjectAltName=DNS:$WEB_HOST,DNS:$API_HOST" \
    -keyout "$TLS_DIR/origin.key" -out "$TLS_DIR/origin.csr" 2>/dev/null
fi
chmod 600 "$TLS_DIR/origin.key"
if [[ ! -f "$TLS_DIR/origin.pem" ]]; then
  # Lets nginx start before the Cloudflare certificate is installed (deploy.sh origin-cert).
  openssl x509 -req -days 30 -in "$TLS_DIR/origin.csr" -signkey "$TLS_DIR/origin.key" \
    -copy_extensions copy -out "$TLS_DIR/origin.pem" 2>/dev/null
  echo "placeholder certificate in place; create a Cloudflare Origin CA certificate for this request:"
  cat "$TLS_DIR/origin.csr"
fi

log "Web client directory"
if [[ ! -e "$WEB_DIR/current" ]]; then
  install -d -m 755 "$WEB_DIR/releases/initial"
  echo '<!doctype html><title>Embarance</title><p>Embarance is being deployed.</p>' > "$WEB_DIR/releases/initial/index.html"
  ln -sfn "$WEB_DIR/releases/initial" "$WEB_DIR/current"
fi

log "Helper commands"
install -m 755 "$HERE/cloudflare-sync.sh" /usr/local/sbin/embarance-cloudflare-sync
install -m 755 "$HERE/backup.sh" /usr/local/sbin/embarance-backup
install -m 755 "$HERE/bootstrap.sh" /usr/local/sbin/embarance-bootstrap
install -m 755 "$HERE/smtp-setup.sh" /usr/local/sbin/embarance-smtp
cat > /etc/cron.d/embarance <<'CRON'
# Daily database and document backup; weekly refresh of Cloudflare's address ranges (firewall and real client IP).
SHELL=/bin/bash
PATH=/usr/local/sbin:/usr/local/bin:/usr/sbin:/usr/bin:/sbin:/bin
30 3 * * * root /usr/local/sbin/embarance-backup >> /var/log/embarance-backup.log 2>&1
17 5 * * 1 root /usr/local/sbin/embarance-cloudflare-sync >> /var/log/embarance-cloudflare-sync.log 2>&1
CRON
chmod 644 /etc/cron.d/embarance

log "nginx ($WEB_HOST, $API_HOST)"
render() { sed -e "s/__WEB_HOST__/$WEB_HOST/g" -e "s/__API_HOST__/$API_HOST/g" "$1" > "$2"; chmod 644 "$2"; }
render "$HERE/nginx/embarance.conf" /etc/nginx/sites-available/embarance.conf
for snippet in tls web-headers api-headers proxy; do
  render "$HERE/nginx/embarance-$snippet.conf" "/etc/nginx/snippets/embarance-$snippet.conf"
done
ln -sfn /etc/nginx/sites-available/embarance.conf /etc/nginx/sites-enabled/embarance.conf
rm -f /etc/nginx/sites-enabled/default
sed -i 's/^\s*#\s*server_tokens off;/\tserver_tokens off;/' /etc/nginx/nginx.conf

log "Cloudflare ranges: firewall and real client IP"
/usr/local/sbin/embarance-cloudflare-sync

nginx -t
systemctl enable --now nginx >/dev/null
systemctl reload nginx

log "Done"
echo "Next: deploy.sh api (the first start downloads the model), deploy.sh web. E-mail: sudo embarance-smtp."
