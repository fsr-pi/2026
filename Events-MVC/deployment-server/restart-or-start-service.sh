#!/usr/bin/env bash

set -euo pipefail

if [[ $# -ne 1 ]]; then
  echo "Usage: $0 <user-number>" >&2
  exit 64
fi

num="$1"
course_acronym="${COURSE_ACRONYM:-pi}"
program_name="kestrel-${course_acronym}-${num}"

status_output="$(supervisorctl status "$program_name" || true)"
if [[ "$status_output" == *"RUNNING"* || "$status_output" == *"STARTING"* ]]; then
  supervisorctl restart "$program_name"
else
  supervisorctl start "$program_name"
fi
