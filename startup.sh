#!/bin/bash

set -e

for port in 4321 5069; do
  if nc -z 127.0.0.1 "$port" >/dev/null 2>&1; then
    echo "Cannot start Autobase: port $port is already in use." >&2
    echo "Stop the existing service on that port, then run ./startup.sh again." >&2
    exit 1
  fi
done

terminate_tree() {
  local process_pid="$1"
  local child_pids
  local child_pid

  child_pids=$(pgrep -P "$process_pid" 2>/dev/null || true)
  for child_pid in $child_pids; do
    terminate_tree "$child_pid"
  done

  kill -TERM "$process_pid" 2>/dev/null || true
}

cleanup() {
  trap - EXIT INT TERM
  if [[ -n "${backend_pid:-}" ]]; then
    terminate_tree "$backend_pid"
  fi
  if [[ -n "${frontend_pid:-}" ]]; then
    terminate_tree "$frontend_pid"
  fi
  if [[ -n "${backend_pid:-}" ]]; then
    wait "$backend_pid" 2>/dev/null || true
  fi
  if [[ -n "${frontend_pid:-}" ]]; then
    wait "$frontend_pid" 2>/dev/null || true
  fi
}

trap cleanup EXIT INT TERM

dotnet watch run --project Autobase.csproj --urls http://127.0.0.1:5069 &
backend_pid=$!

sleep 3

bun run dev:frontend &
frontend_pid=$!

while kill -0 "$backend_pid" 2>/dev/null && kill -0 "$frontend_pid" 2>/dev/null; do
  sleep 1
done
