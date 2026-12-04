#!/usr/bin/env bash

set -euo pipefail

apps_root="/var/www/${COURSE_ACRONYM:-pi}"
course_acronym="${COURSE_ACRONYM:-pi}"

if [[ -d "$apps_root" ]]; then
  for app_dir in "$apps_root"/*; do
    [[ -d "$app_dir" ]] || continue
    app_num="$(basename "$app_dir")"
    app_user="${course_acronym}${app_num}"

    setfacl -m "u:${app_user}:rwx,u:www-data:rwx" "$app_dir"
    setfacl -d -m "u:${app_user}:rwx,u:www-data:rwx" "$app_dir"
  done
fi

exec "$@"
