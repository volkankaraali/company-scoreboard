#!/bin/sh
# AC-8: build the web app, serve web/dist at 375 CSS pixels, measure overflow, stop the server.
set -u

ROOT=$(CDPATH= cd -- "$(dirname -- "$0")/.." && pwd)
PORT=${LAYOUT_375_PORT:-4173}
URL="http://127.0.0.1:${PORT}"
SERVER_PID=

cleanup() {
  if [ -n "${SERVER_PID}" ]; then
    kill "${SERVER_PID}" 2>/dev/null || true
    wait "${SERVER_PID}" 2>/dev/null || true
    SERVER_PID=
  fi
}

trap cleanup EXIT INT TERM

VITE_LAYOUT_PREVIEW=true npm --prefix "$ROOT/web" run build
build_code=$?
if [ "$build_code" -ne 0 ]; then
  exit "$build_code"
fi

cd "$ROOT/web" || exit 1
./node_modules/.bin/vite preview --host 127.0.0.1 --port "$PORT" --strictPort >/dev/null 2>&1 &
SERVER_PID=$!
cd "$ROOT" || exit 1

ready=0
i=0
while [ "$i" -lt 50 ]; do
  if curl -sf "$URL/" >/dev/null 2>&1; then
    ready=1
    break
  fi
  i=$((i + 1))
  sleep 0.2
done

if [ "$ready" -ne 1 ]; then
  echo "layout-375: preview server did not become ready at ${URL}" >&2
  exit 1
fi

LAYOUT_375_URL="$URL" node --experimental-strip-types "$ROOT/web/src/layout-375.check.ts"
check_code=$?
exit "$check_code"
