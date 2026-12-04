#!/usr/bin/env bash
#   deploy/ci/web.sh <prepare|install|checks|tsc|build>   web in work tree ws/aot (vite writes into the server wwwroot for images)
JOB=web; . "$(dirname "$0")/common.sh"
W="$C/ws/aot/web"
case "${1:?stage}" in
  prepare) stop_all; step toolbox; toolbox; step sync; sync_ws aot ;;
  install) run -w "$W" "$IMG" sh -c 'h=$(sha256sum package-lock.json | cut -c1-16)
    [ "$(cat node_modules/.lockhash 2>/dev/null)" = "$h" ] || { npm ci --no-audit --no-fund --loglevel=error && echo "$h" > node_modules/.lockhash; }' ;;
  checks) run -w "$W" "$IMG" sh -c 'node scripts/i18n-check.mjs && node scripts/strip-comments.mjs --assert && node scripts/tasks-layout-check.mjs \
    && node scripts/email-rule-check.mjs && node scripts/tasks-perm-check.mjs' ;;
  tsc) run -w "$W" "$IMG" sh -c 'for a in admin-dashboard chat tasks landing; do npx tsc --noEmit -p apps/$a || exit 1; done' ;;
  build) run -w "$W" "$IMG" sh -c 'for a in admin-dashboard chat tasks landing; do npx vite build --config apps/$a/vite.config.ts --logLevel error || exit 1; done' ;;
  *) echo "unknown stage $1"; exit 2 ;;
esac
step done
