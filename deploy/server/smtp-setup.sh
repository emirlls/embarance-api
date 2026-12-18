#!/usr/bin/env bash
# Asks for the SMTP settings (the password without echo), writes them to /opt/embarance/.env and restarts the API.
# The defaults fit Resend: smtp.resend.com, port 587 (STARTTLS), user "resend", the API key as password.
# Needs an interactive terminal: ssh -t ... "sudo embarance-smtp".
set -euo pipefail

APP_DIR=/opt/embarance
ENV_FILE="$APP_DIR/.env"

[[ $EUID -eq 0 ]] || { echo "run as root (sudo)" >&2; exit 1; }
[[ -t 0 ]] || { echo "needs an interactive terminal (ssh -t)" >&2; exit 1; }

current() { grep "^$1=" "$ENV_FILE" | cut -d= -f2- || true; }
ask() { # VARIABLE PROMPT DEFAULT
  local value
  read -rp "$2 [$3]: " value
  printf -v "$1" '%s' "${value:-$3}"
}
# Values reach awk through its environment, so no character needs escaping.
update() { # KEY VALUE
  KEY="$1" VALUE="$2" awk 'BEGIN { k = ENVIRON["KEY"]; v = ENVIRON["VALUE"] }
    index($0, k "=") == 1 { print k "=" v; found = 1; next } { print }
    END { if (!found) print k "=" v }' "$ENV_FILE" > "$ENV_FILE.tmp"
  chmod 600 "$ENV_FILE.tmp"
  mv "$ENV_FILE.tmp" "$ENV_FILE"
}

ask host "SMTP host" "$(current SMTP_HOST | grep . || echo smtp.resend.com)"
ask port "SMTP port" "$(current SMTP_PORT | grep . || echo 587)"
[[ "$port" =~ ^[0-9]+$ ]] || { echo "the port must be a number" >&2; exit 1; }
ask user "SMTP user name" "$(current SMTP_USERNAME | grep . || echo resend)"
read -rsp "SMTP password / API key (hidden; empty keeps the current one): " password
echo
ask from "Sender address (on the verified domain)" "$(current MAIL_FROM_ADDRESS)"

update SMTP_HOST "$host"
update SMTP_PORT "$port"
update SMTP_USERNAME "$user"
[[ -z "$password" ]] || update SMTP_PASSWORD "$password"
update MAIL_FROM_ADDRESS "$from"
[[ -n "$(current SMTP_PASSWORD)" ]] || echo "warning: no SMTP password is set" >&2

echo "Restarting the API with the new settings..."
docker compose -f "$APP_DIR/compose.yml" --env-file "$ENV_FILE" up -d --wait --wait-timeout 180 api >/dev/null
echo "Done: $from via $host:$port as $user."
