FROM ubuntu:24.04

# Resolve the course acronym and application dll name
ENV DEBIAN_FRONTEND=noninteractive
ARG COURSE_ACRONYM=pi
ENV COURSE_ACRONYM=${COURSE_ACRONYM}
ARG APP_DLL_NAME=Events.MVC.dll
ENV APP_DLL_NAME=${APP_DLL_NAME}

# Install ssh, nginx, supervisor, incron, .NET, ...
RUN apt-get update && apt-get install -y \
    ca-certificates \
    openssl \
    incron \
    wget \
    gnupg \
    && wget https://packages.microsoft.com/config/ubuntu/24.04/packages-microsoft-prod.deb -O /tmp/packages-microsoft-prod.deb \
    && dpkg -i /tmp/packages-microsoft-prod.deb \
    && rm /tmp/packages-microsoft-prod.deb \
    && apt-get update && apt-get install -y \
    openssh-server \
    nginx \
    supervisor \
    passwd \
    locales \
    less \
    acl \
    aspnetcore-runtime-10.0 \
    && rm -rf /var/lib/apt/lists/*

# Set locales
RUN locale-gen hr_HR.UTF-8
ENV LANG=hr_HR.UTF-8
ENV LC_ALL=hr_HR.UTF-8

# Create directories for SSH, incron, Nginx, build artifacts, and application folders
RUN mkdir -p \
    /var/run/sshd \
    /var/spool/incron \
    /etc/nginx/ssl \
    /opt/build \
    /var/www/${COURSE_ACRONYM}

# Set SSH authentication and generate host keys
RUN sed -i 's/^#\?PasswordAuthentication.*/PasswordAuthentication yes/' /etc/ssh/sshd_config && \
    sed -i 's/^#\?PermitRootLogin.*/PermitRootLogin no/' /etc/ssh/sshd_config && \
    sed -i 's/^#\?UsePAM.*/UsePAM yes/' /etc/ssh/sshd_config

RUN rm -f /etc/ssh/ssh_host_* && ssh-keygen -A

# Copy required files to the image
COPY nginx-main.conf /etc/nginx/nginx.conf
COPY supervisord.conf /etc/supervisor/conf.d/supervisord.conf
COPY docker-entrypoint.sh /usr/local/bin/docker-entrypoint.sh
COPY restart-or-start-service.sh /usr/local/bin/${COURSE_ACRONYM}-restart-or-start-service
COPY passwords.txt /opt/build/passwords.txt

# Generate a self-signed certificate (local simulation only; no private key is stored in the repository)
RUN openssl req -x509 -nodes -newkey rsa:2048 -days 825 \
    -subj "/CN=localhost" -addext "subjectAltName=DNS:localhost,IP:127.0.0.1" \
    -keyout /etc/nginx/ssl/server.key -out /etc/nginx/ssl/server.crt

# Set file permissions
RUN chmod 600 /etc/nginx/ssl/server.key && \
    chmod 644 /etc/nginx/ssl/server.crt && \
    chmod 755 /usr/local/bin/docker-entrypoint.sh && \
    chmod 755 /usr/local/bin/${COURSE_ACRONYM}-restart-or-start-service

RUN bash -euxo pipefail <<'EOF'
PASSWORD_FILE="/opt/build/passwords.txt"
INCRON_TABLE="/var/spool/incron/root"
APP_ROOT="/var/www/${COURSE_ACRONYM}"
NGINX_CONF="/etc/nginx/sites-available/${COURSE_ACRONYM}.conf"
SUPERVISOR_APPS="/etc/supervisor/conf.d/${COURSE_ACRONYM}-apps.conf"
RESTART_HELPER="/usr/local/bin/${COURSE_ACRONYM}-restart-or-start-service"
USER_PREFIX="${COURSE_ACRONYM}"

# Create empty supervisor and incron configuration files
: > "$SUPERVISOR_APPS"
: > "$INCRON_TABLE"
printf 'root\n' > /etc/incron.allow
chmod 600 "$INCRON_TABLE"

# Validate the password file
if [[ ! -f "$PASSWORD_FILE" ]]; then
  echo "ERROR: Password file not found: $PASSWORD_FILE"
  exit 1
fi

USER_COUNT=$(grep -cve '^[[:space:]]*$' "$PASSWORD_FILE")

if [[ "$USER_COUNT" -lt 1 || "$USER_COUNT" -gt 99 ]]; then
  echo "ERROR: The number of users must be between 1 and 99"
  exit 1
fi

# Create static part of the nginx configuration
cat > "$NGINX_CONF" <<'NGINX'
server {
    listen 80 default_server;
    listen [::]:80 default_server;
    server_name _;
    return 301 https://$host$request_uri;
}

server {
    listen 443 ssl default_server;
    listen [::]:443 ssl default_server;
    server_name _;

    ssl_certificate     /etc/nginx/ssl/server.crt;
    ssl_certificate_key /etc/nginx/ssl/server.key;

    ssl_session_timeout 1d;
    ssl_session_cache shared:SSL:10m;
    ssl_protocols TLSv1.2 TLSv1.3;
    ssl_prefer_server_ciphers off;
NGINX


i=0
while IFS= read -r password || [[ -n "$password" ]]; do
  clean_password="$(printf '%s' "$password" | tr -d '\r')"

  if [[ -z "${clean_password//[[:space:]]/}" ]]; then
    continue
  fi

  i=$((i+1))
  num=$(printf "%02d" "$i")
  username="${USER_PREFIX}${num}"
  app_dir="${APP_ROOT}/${num}"
  port="5${num}00"

  # Create a user account and its application directory
  useradd -M -s /bin/bash "$username"
  echo "${username}:${clean_password}" | chpasswd

  mkdir -p "$app_dir"
  touch "$app_dir/restart_required.txt"

  # Set ownership and permissions on the application directory
  chown -R "${username}:${username}" "$app_dir"
  chmod -R 770 "$app_dir"
  chown "${username}:${username}" "$app_dir/restart_required.txt"
  # Append a reverse-proxy location to the nginx configuration
  cat >> "$NGINX_CONF" <<NGINX

    location /${COURSE_ACRONYM}/${num}/ {
         proxy_pass         http://localhost:${port}/${COURSE_ACRONYM}/${num}/;
         proxy_http_version 1.1;
         proxy_set_header   Upgrade \$http_upgrade;
         proxy_set_header   Connection keep-alive;
         proxy_set_header   Host \$host;
         proxy_cache_bypass \$http_upgrade;
         proxy_set_header   X-Forwarded-For \$proxy_add_x_forwarded_for;
         proxy_set_header   X-Forwarded-Proto \$scheme;
    }
NGINX

  # Append a process definition to the supervisor
  cat >> "$SUPERVISOR_APPS" <<SUPERVISOR

[program:kestrel-${COURSE_ACRONYM}-${num}]
directory=${app_dir}
command=/usr/bin/dotnet ${app_dir}/${APP_DLL_NAME}
autostart=false
autorestart=true
startsecs=5
stopsignal=INT
user=www-data
environment=ASPNETCORE_ENVIRONMENT="Production",DOTNET_PRINT_TELEMETRY_MESSAGE="false",DOTNET_SKIP_FIRST_TIME_EXPERIENCE="1",HOME="/tmp",DOTNET_CLI_HOME="/tmp/.dotnet"
stdout_logfile=/var/log/supervisor/kestrel-${COURSE_ACRONYM}-${num}.log
stderr_logfile=/var/log/supervisor/kestrel-${COURSE_ACRONYM}-${num}-error.log

SUPERVISOR

  # Append a restart rule to the incron
  printf '%s %s %s\n' \
    "${app_dir}/restart_required.txt" \
    "IN_MODIFY" \
    "${RESTART_HELPER} ${num}" >> "$INCRON_TABLE"

done < "$PASSWORD_FILE"

cat >> "$NGINX_CONF" <<'NGINX'
}
NGINX

ln -sf "/etc/nginx/sites-available/${COURSE_ACRONYM}.conf" "/etc/nginx/sites-enabled/${COURSE_ACRONYM}.conf"
rm -f /etc/nginx/sites-enabled/default

# Validate the nginx configuration
mkdir -p /var/log/supervisor
nginx -t

# Remove temporary build files and password data
rm -f "$PASSWORD_FILE"
rm -rf /opt/build
EOF

# Expose ports 22, 80, and 443
EXPOSE 22 80 443

# Set the entrypoint script and start supervisord by default
ENTRYPOINT ["/usr/local/bin/docker-entrypoint.sh"]
CMD ["/usr/bin/supervisord", "-c", "/etc/supervisor/conf.d/supervisord.conf"]
