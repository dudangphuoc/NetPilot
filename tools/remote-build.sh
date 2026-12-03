#!/usr/bin/env bash
set -euo pipefail
root=$(git rev-parse --show-toplevel)
ops="$root/deploy/ops.env"
[ -f "$ops" ] || ops="$(git rev-parse --path-format=absolute --git-common-dir)/../deploy/ops.env"
[ -f "$ops" ] && . "$ops"
host=${BUILD_SSH:-${INFRA_SSH:?set INFRA_SSH in deploy/ops.env}}
key=${BUILD_KEY:-${INFRA_KEY:-}}
opts=(-o ConnectTimeout=10 -o BatchMode=yes ${BUILD_SSH_OPTS:-${INFRA_SSH_OPTS:-}})
[ -n "$key" ] && opts+=(-i "$key")
name=${BUILD_NAME:-$(basename "$root")}
[ $# -gt 0 ] || { echo "usage: tools/remote-build.sh '<bash script>'  (runs in ~/w/$name on the build host)"; exit 2; }
meta=$(mktemp -d)
trap 'rm -rf "$meta"' EXIT
printf '%s\n' "$*" > "$meta/.remote-build.sh"
cd "$root"
git ls-files -co --exclude-standard -z | grep -zv '/node_modules/' | COPYFILE_DISABLE=1 tar --no-mac-metadata --no-xattrs --null -cf "$meta/src.tar" -T -
COPYFILE_DISABLE=1 tar --no-mac-metadata --no-xattrs -rf "$meta/src.tar" -C "$meta" .remote-build.sh
gzip -c "$meta/src.tar" |
  ssh "${opts[@]}" "$host" "wsl -d Ubuntu -- bash -lc 'set -e; rm -rf ~/w/.in/$name; mkdir -p ~/w/.in/$name ~/w/$name; tar -xzf - -C ~/w/.in/$name; rsync -a --delete --exclude bin/ --exclude obj/ --exclude node_modules/ --exclude dist/ ~/w/.in/$name/ ~/w/$name/; cd ~/w/$name; bash .remote-build.sh'"
