#!/bin/bash

set -e

cleanup() {
  trap - EXIT INT TERM
  if [[ -n "${backend_pid:-}" ]]; then
    kill "$backend_pid" 2>/dev/null || true
  fi
  if [[ -n "${frontend_pid:-}" ]]; then
    kill "$frontend_pid" 2>/dev/null || true
  fi
}

trap cleanup EXIT INT TERM

dotnet watch run --project Autobase.csproj --urls http://127.0.0.1:5069 &
backend_pid=$!

bun run dev:frontend &
frontend_pid=$!

while kill -0 "$backend_pid" 2>/dev/null && kill -0 "$frontend_pid" 2>/dev/null; do
  sleep 1
done
