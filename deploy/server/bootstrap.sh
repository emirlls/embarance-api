#!/usr/bin/env bash
# Hardens a fresh Ubuntu 24.04 server for Embarance. Run as root, in two phases:
#
#   base      updates, timezone, swap, admin user (gets root's SSH keys, passwordless sudo), firewall (keeps the
#             SSH port sshd really listens on open), fail2ban, automatic security updates, Docker.
#             Root and password logins still work afterwards.
#   lockdown  SSH: keys only, no root login, only the admin user. The SSH port is not changed. Run it only after
#             `ssh -p PORT <ADMIN_USER>@<server> sudo true` works from a new terminal.
#   status    prints what is in place.
#
#   ssh -p PORT root@SERVER 'bash -s -- base' < deploy/server/bootstrap.sh
#   ssh -p PORT ADMIN@SERVER 'sudo bash -s -- lockdown' < deploy/server/bootstrap.sh
#
# Settings: ADMIN_USER (embadmin), TIMEZONE (Europe/Istanbul), SWAP_SIZE (4G; 0 skips), SSH_PORT (detected).
# Every step can run again safely.
set -euo pipefail

ADMIN_USER="${ADMIN_USER:-embadmin}"
TIMEZONE="${TIMEZONE:-Europe/Istanbul}"
SWAP_SIZE="${SWAP_SIZE:-4G}"
SSHD_DROPIN=/etc/ssh/sshd_config.d/00-embarance.conf
APT_OPTS=(-y -q -o DPkg::Lock::Timeout=600 -o Dpkg::Options::=--force-confdef -o Dpkg::Options::=--force-confold)

log() { printf '\n==> %s\n' "$*"; }
fail() { printf '\nERROR: %s\n' "$*" >&2; exit 1; }
require_root() { [[ $EUID -eq 0 ]] || fail "run as root (or with sudo)"; }
apt_install() { DEBIAN_FRONTEND=noninteractive apt-get "${APT_OPTS[@]}" install "$@"; }

# Every port sshd may listen on: this session's, the sshd configuration's and the systemd socket's. Providers often
# move SSH off 22, so the firewall never assumes it.
ssh_ports() {
  if [[ -n "${SSH_PORT:-}" ]]; then echo "$SSH_PORT"; return; fi
  {
    [[ -n "${SSH_CONNECTION:-}" ]] && awk '{print $4}' <<<"$SSH_CONNECTION"
    sshd -T 2>/dev/null | awk '$1 == "port" {print $2}'
    if systemctl is-active --quiet ssh.socket 2>/dev/null; then
      systemctl show -p Listen --value ssh.socket | grep -oE '[0-9]+ \(Stream\)' | awk '{print $1}'
    fi
  } | { grep -E '^[0-9]+$' || true; } | sort -un | tr '\n' ' ' | sed 's/ $//'
}

setup_swap() {
  if [[ "$SWAP_SIZE" == 0 ]]; then log "Swap: skipped"; return; fi
  local existing
  existing="$(swapon --show=NAME --noheadings | grep -vx /swapfile | paste -sd ' ' || true)"
  if [[ -n "$existing" ]]; then
    log "Swap: keeping the provider's $existing"
  else
    log "Swap: $SWAP_SIZE"
    if ! swapon --show=NAME --noheadings | grep -qx /swapfile; then
      [[ -f /swapfile ]] || fallocate -l "$SWAP_SIZE" /swapfile
      chmod 600 /swapfile
      mkswap /swapfile >/dev/null
      swapon /swapfile
    fi
    grep -q '^/swapfile ' /etc/fstab || echo '/swapfile none swap sw 0 0' >> /etc/fstab
  fi
  # RAM first; swap only guards against out-of-memory kills while the model runs.
  echo 'vm.swappiness=10' > /etc/sysctl.d/99-embarance.conf
  sysctl -q -p /etc/sysctl.d/99-embarance.conf
}

setup_admin_user() {
  log "Admin user: $ADMIN_USER"
  id "$ADMIN_USER" &>/dev/null || adduser --disabled-password --gecos "" "$ADMIN_USER"
  usermod -aG sudo "$ADMIN_USER"
  local keys="/home/$ADMIN_USER/.ssh/authorized_keys"
  install -d -m 700 -o "$ADMIN_USER" -g "$ADMIN_USER" "/home/$ADMIN_USER/.ssh"
  # Merge, never replace, so keys added later survive a re-run. Keys pasted from Windows may end in CR.
  {
    cat /root/.ssh/authorized_keys
    if [[ -f "$keys" ]]; then cat "$keys"; fi
  } | tr -d '\r' | grep -v '^[[:space:]]*$' | sort -u > "$keys.new"
  install -m 600 -o "$ADMIN_USER" -g "$ADMIN_USER" "$keys.new" "$keys"
  rm -f "$keys.new"
  # The account has no password (keys only), so sudo cannot ask for one.
  echo "$ADMIN_USER ALL=(ALL) NOPASSWD:ALL" > "/etc/sudoers.d/90-$ADMIN_USER"
  chmod 440 "/etc/sudoers.d/90-$ADMIN_USER"
  visudo -cqf "/etc/sudoers.d/90-$ADMIN_USER" || fail "invalid sudoers file"
}

setup_firewall() {
  local ports current
  ports="$(ssh_ports)"
  [[ -n "$ports" ]] || fail "could not detect the SSH port; set SSH_PORT and run again"
  if [[ -n "${SSH_CONNECTION:-}" ]]; then
    current="$(awk '{print $4}' <<<"$SSH_CONNECTION")"
    [[ " $ports " == *" $current "* ]] || fail "this session's port $current is not in [$ports]; leaving the firewall off"
  fi

  log "Firewall (ufw): SSH on $ports, HTTP, HTTPS"
  ufw default deny incoming >/dev/null
  ufw default allow outgoing >/dev/null
  for port in $ports; do ufw allow "$port/tcp" comment 'SSH' >/dev/null; done
  ufw allow 80/tcp >/dev/null
  ufw allow 443/tcp >/dev/null
  ufw --force enable >/dev/null

  log "fail2ban (SSH on $ports)"
  cat > /etc/fail2ban/jail.d/embarance-sshd.local <<EOF
[sshd]
enabled  = true
port     = ${ports// /,}
backend  = systemd
maxretry = 5
findtime = 10m
bantime  = 1h
EOF
  systemctl enable --now fail2ban >/dev/null
  systemctl restart fail2ban
}

setup_updates() {
  log "Automatic security updates"
  cat > /etc/apt/apt.conf.d/20auto-upgrades <<'EOF'
APT::Periodic::Update-Package-Lists "1";
APT::Periodic::Unattended-Upgrade "1";
APT::Periodic::AutocleanInterval "7";
EOF
  # Kernel and libc fixes need a reboot: at night rather than never. Containers come back on their own.
  cat > /etc/apt/apt.conf.d/52embarance-unattended <<'EOF'
Unattended-Upgrade::Automatic-Reboot "true";
Unattended-Upgrade::Automatic-Reboot-Time "04:30";
Unattended-Upgrade::Remove-Unused-Dependencies "true";
EOF
  systemctl enable --now unattended-upgrades >/dev/null
}

setup_docker() {
  log "Docker Engine + Compose (official repository)"
  if ! command -v docker >/dev/null; then
    install -m 0755 -d /etc/apt/keyrings
    curl -fsSL https://download.docker.com/linux/ubuntu/gpg -o /etc/apt/keyrings/docker.asc
    chmod a+r /etc/apt/keyrings/docker.asc
    # shellcheck source=/dev/null
    . /etc/os-release
    echo "deb [arch=$(dpkg --print-architecture) signed-by=/etc/apt/keyrings/docker.asc] https://download.docker.com/linux/ubuntu ${VERSION_CODENAME} stable" \
      > /etc/apt/sources.list.d/docker.list
    apt-get -o DPkg::Lock::Timeout=600 update -q
    apt_install docker-ce docker-ce-cli containerd.io docker-buildx-plugin docker-compose-plugin
  fi
  # Capped container logs cannot fill the disk; containers keep running while dockerd restarts.
  install -d -m 755 /etc/docker
  cat > /etc/docker/daemon.json <<'EOF'
{
  "log-driver": "json-file",
  "log-opts": { "max-size": "10m", "max-file": "3" },
  "live-restore": true
}
EOF
  systemctl enable docker >/dev/null
  systemctl restart docker
  usermod -aG docker "$ADMIN_USER"
}

phase_base() {
  require_root
  # shellcheck source=/dev/null
  . /etc/os-release
  [[ "${ID:-}" == ubuntu ]] || fail "Ubuntu expected, found ${ID:-unknown}"
  [[ -s /root/.ssh/authorized_keys ]] || fail "/root/.ssh/authorized_keys is empty; add your SSH key first"

  log "System updates"
  apt-get -o DPkg::Lock::Timeout=600 update -q
  DEBIAN_FRONTEND=noninteractive apt-get "${APT_OPTS[@]}" upgrade
  apt_install ca-certificates curl gnupg ufw fail2ban python3-systemd unattended-upgrades

  log "Timezone: $TIMEZONE"
  timedatectl set-timezone "$TIMEZONE"

  setup_swap
  setup_admin_user
  setup_firewall
  setup_updates
  setup_docker

  log "Done. From a NEW terminal check  ssh $ADMIN_USER@<server> sudo true  and then run the lockdown phase."
  print_status
}

phase_lockdown() {
  require_root
  [[ -s "/home/$ADMIN_USER/.ssh/authorized_keys" ]] || fail "$ADMIN_USER has no SSH keys; run the base phase first"
  id -nG "$ADMIN_USER" | grep -qw sudo || fail "$ADMIN_USER is not in the sudo group"

  log "SSH: keys only, no root login, only $ADMIN_USER"
  # sshd takes the first value it reads; 00- sorts before cloud-init's 50-cloud-init.conf.
  cat > "$SSHD_DROPIN" <<EOF
PermitRootLogin no
PasswordAuthentication no
KbdInteractiveAuthentication no
PubkeyAuthentication yes
AuthenticationMethods publickey
MaxAuthTries 3
X11Forwarding no
AllowUsers $ADMIN_USER
EOF
  chmod 644 "$SSHD_DROPIN"
  if ! sshd -t; then
    rm -f "$SSHD_DROPIN"
    fail "sshd rejected the configuration; nothing changed"
  fi
  systemctl reload-or-restart ssh
  log "Done. Open sessions stay connected; new logins need $ADMIN_USER and a key."
  print_status
}

print_status() {
  log "Status"
  # shellcheck source=/dev/null
  . /etc/os-release
  echo "OS:          ${PRETTY_NAME}"
  echo "Timezone:    $(timedatectl show -p Timezone --value)"
  echo "Swap:        $(swapon --show=NAME,SIZE --noheadings | tr '\n' ' ')"
  echo "Admin user:  $(id "$ADMIN_USER" 2>/dev/null || echo missing)"
  echo "SSH ports:   $(ssh_ports)"
  echo "SSH:         $(sshd -T 2>/dev/null | grep -E '^(permitrootlogin|passwordauthentication|allowusers) ' | tr '\n' ' ')"
  echo "Firewall:    $(ufw status | head -1)"
  echo "fail2ban:    $(systemctl is-active fail2ban)"
  echo "Auto update: $(systemctl is-active unattended-upgrades)"
  echo "Docker:      $(docker --version 2>/dev/null || echo missing); $(docker compose version 2>/dev/null || echo 'compose missing')"
}

case "${1:-}" in
  base) phase_base ;;
  lockdown) phase_lockdown ;;
  status) require_root; print_status ;;
  *) echo "usage: $0 base|lockdown|status" >&2; exit 2 ;;
esac
