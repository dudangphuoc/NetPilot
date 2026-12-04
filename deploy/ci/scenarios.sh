#!/usr/bin/env bash
# Scenarios on Postgres AGE + Ollama bge-m3 + versitygw S3 + file sandbox, with a Copilot host on the scenario DB
# (COPILOT_SANDBOX_URL, COPILOT_PUBLIC_URL). Work tree ws/scn.
#   deploy/ci/scenarios.sh <services|build|run> <sha>
JOB=scenarios; . "$(dirname "$0")/common.sh"
SHA="${2:?commit sha}"; ID="$(printf '%s' "$SHA" | cut -c1-12)"
NET="copilot-ci-scn-$ID"; SNET="copilot-ci-scn-sandbox-$ID"
PG="copilot-ci-pg-$ID"; OL="copilot-ci-ollama-$ID"; S3="copilot-ci-s3-$ID"; SB="copilot-ci-sandbox-$ID"; HOST="copilot-ci-host-$ID"
SBIMG="copilot/ci-sandbox:$SHA"; PWF="$C/scn-$ID.pw"

case "${1:?stage}" in
  services)
    trap - EXIT; stop_all
    step toolbox; toolbox
    step "images (postgres, ollama, s3, sandbox)"
    postgres_image; pull ollama/ollama:0.9.6; pull "$VGW"
    docker build -q -t "$SBIMG" "$SRC/deploy/infra/sandbox" >/dev/null
    step "start services"
    openssl rand -hex 16 > "$PWF"; PW=$(cat "$PWF")
    docker network create "$NET" >/dev/null; docker network create --internal "$SNET" >/dev/null
    docker run -d --label "$LABEL" --name "$PG" --network "$NET" -e POSTGRES_USER=copilot -e POSTGRES_DB=copilot -e POSTGRES_PASSWORD="$PW" \
      "$REG/postgres:$PGTAG" postgres -c session_preload_libraries=age >/dev/null
    docker run -d --label "$LABEL" --name "$OL" --network "$NET" -v "$C/ollama:/root/.ollama" ollama/ollama:0.9.6 >/dev/null
    docker run -d --label "$LABEL" --name "$S3" --network "$NET" -e ROOT_ACCESS_KEY=copilotci -e ROOT_SECRET_KEY="$PW" "$VGW" posix /tmp >/dev/null
    docker run -d --label "$LABEL" --name "$SB" --network "$SNET" --read-only --tmpfs /tmp:size=256m --security-opt no-new-privileges:true \
      --cap-drop ALL --pids-limit 128 --memory 1g --cpus 1 "$SBIMG" >/dev/null
    step sync; sync_ws scn ;;
  build)
    trap - EXIT
    run --cpus=8 -w "$C/ws/scn" "$IMG" dotnet build Copilot.slnx -v q -nologo -clp:ErrorsOnly ;;
  run)
    NETS=("$NET" "$SNET"); PW=$(cat "$PWF"); rm -f "$PWF"
    step "wait postgres + ollama bge-m3"
    until docker exec "$PG" pg_isready -U copilot -d copilot >/dev/null 2>&1; do sleep 1; done
    until docker exec "$OL" ollama list >/dev/null 2>&1; do sleep 1; done
    docker exec "$OL" ollama pull bge-m3 >/dev/null
    step scenarios
    files=(-e Knowledge__EmbeddingEndpoint="http://$OL:11434/v1" -e Files__Store=s3 -e Files__S3__Endpoint="http://$S3:7070" \
      -e Files__S3__AccessKey=copilotci -e Files__S3__SecretKey="$PW")
    n=$(find "$C/ws/scn/db" -name '*.sql' -not -path '*/down/*' | wc -l)
    (
      until d=$(docker exec "$PG" psql -U copilot -d postgres -Atc "SELECT datname FROM pg_database WHERE datname LIKE 'copilot_scn_%' LIMIT 1" 2>/dev/null) \
        && [ -n "$d" ] && [ "$(docker exec "$PG" psql -U copilot -d "$d" -Atc 'SELECT count(*) FROM platform.migrations' 2>/dev/null)" = "$n" ]; do sleep 1; done
      docker run -d --label "$LABEL" --name "$HOST" --network "$NET" -v "$C:$C" -w "$C/ws/scn" "${files[@]}" \
        -e ConnectionStrings__Copilot="Host=$PG;Port=5432;Username=copilot;Password=$PW;Database=$d" -e Urls=http://0.0.0.0:8080 \
        -e Security__TokenPepper=scenario-pepper-0123456789-0123456789 -e Security__SecretKeys="1:$(openssl rand -base64 32)" \
        -e Providers__Default__Endpoint="http://$OL:11434/v1" -e Providers__Default__ApiKey=ollama -e Sandbox__Url="http://$SB:8090/" \
        "$IMG" dotnet src/Hosts/Copilot.Server/bin/Debug/net11.0/copilot-server.dll >/dev/null
      docker network connect "$SNET" "$HOST"
    ) & watcher=$!
    scn=$(docker create --rm --label "$LABEL" --cpus=4 --network "$NET" -v "$C:$C" -v "$SRC:/src:ro" -v "$AA:/aa:ro" -w "$C/ws/scn" \
      -e NUGET_PACKAGES="$C/nuget" "${files[@]}" -e COPILOT_SANDBOX_URL="http://$SB:8090/" -e COPILOT_PUBLIC_URL="http://$HOST:8080" "$IMG" \
      dotnet tools/Copilot.Scenarios/bin/Debug/net11.0/copilot-scenarios.dll /aa/Prompts \
      --pg "Host=$PG;Port=5432;Username=copilot;Password=$PW;Database=postgres")
    docker network connect "$SNET" "$scn"
    set +e; docker start -a "$scn" | grep -E '^FAIL|passed'; rc=${PIPESTATUS[0]}; set -e
    kill "$watcher" 2>/dev/null || true
    [ "$rc" = 0 ] || { docker logs "$HOST" 2>&1 | tail -30; echo "scenarios failed"; }
    stop_all; docker image rm "$SBIMG" >/dev/null 2>&1 || true
    [ "$rc" = 0 ] ;;
  cleanup)
    NETS=("$NET" "$SNET"); rm -f "$PWF"; docker image rm "$SBIMG" >/dev/null 2>&1 || true ;;
  *) echo "unknown stage $1"; exit 2 ;;
esac
step done
