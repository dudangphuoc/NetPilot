#!/usr/bin/env bash
# AOT publish (server, CLI) + JIT (MAF runner, connector) from work tree ws/aot (web output of web.sh) → images.
#   deploy/ci/images.sh <publish|build|smoke|push> <sha>
JOB=images; . "$(dirname "$0")/common.sh"
SHA="${2:?commit sha}"
case "${1:?stage}" in
  publish)
    stop_all; step toolbox; toolbox
    step publish
    run --cpus=8 -w "$C/ws/aot" "$IMG" sh -c "rm -rf $C/out && \
      dotnet publish src/Hosts/Copilot.Server -c Release -r linux-x64 -o $C/out/server -v q -nologo -clp:ErrorsOnly && \
      dotnet publish tools/Copilot.Cli -c Release -r linux-x64 -o $C/out/cli -v q -nologo -clp:ErrorsOnly && \
      dotnet publish src/Hosts/Copilot.Connector -c Release -r linux-x64 --self-contained false -o $C/out/connector -v q -nologo -clp:ErrorsOnly && \
      dotnet publish src/Hosts/Copilot.MafRunner -c Release -o $C/out/runner -v q -nologo -clp:ErrorsOnly && \
      dotnet publish samples/Copilot.MafAgents.Samples -c Release -o $C/out/samples -v q -nologo -clp:ErrorsOnly && \
      rm -rf $C/ctx && mkdir -p $C/ctx/node/out $C/ctx/runner/runner/plugins $C/ctx/connector/native $C/ctx/connector/app && \
      rsync -a --exclude 'copilot-connector*' --exclude 'Copilot.Contracts*' $C/out/connector/ $C/ctx/connector/native/ && \
      cp -p $C/out/connector/copilot-connector* $C/out/connector/Copilot.Contracts* $C/ctx/connector/app/ && \
      cp $C/out/server/copilot-server $C/out/server/*.json $C/ctx/node/out/ && cp -r $C/out/server/wwwroot $C/ctx/node/out/ && \
      cp $C/out/cli/copilot $C/ctx/node/out/ && cp -r /src/db $C/ctx/node/out/db && cp /src/deploy/node/node-entry.sh $C/ctx/node/ && \
      cp -r $C/out/runner/. $C/ctx/runner/runner/ && cp $C/out/samples/Copilot.MafAgents.Samples.dll $C/out/samples/Handlebars.dll $C/ctx/runner/runner/plugins/" ;;
  build)
    pids=()
    docker build -q -f "$SRC/deploy/node/node.Dockerfile" -t "$REG/node:$SHA" "$C/ctx/node" >/dev/null & pids+=($!)
    docker build -q -f "$SRC/deploy/node/runner.Dockerfile" -t "$REG/maf-runner:$SHA" "$C/ctx/runner" >/dev/null & pids+=($!)
    docker build -q -t "$REG/sandbox:$SHA" "$SRC/deploy/infra/sandbox" >/dev/null & pids+=($!)
    docker build -q -f "$SRC/deploy/node/connector.Dockerfile" -t "$REG/connector:$SHA" "$C/ctx/connector" >/dev/null & pids+=($!)
    for p in "${pids[@]}"; do wait "$p"; done ;;
  smoke)
    # The connector must load the native Copilot runtime (a missing library only shows at start).
    KC=$(docker run -d --label "$LABEL" -e Connector__Token=ci "$REG/connector:$SHA")
    for _ in $(seq 60); do docker logs "$KC" 2>&1 | grep -q "Copilot runtime started" && break; sleep 1; done
    docker logs "$KC" 2>&1 | grep -q "Copilot runtime started" || { docker logs "$KC" 2>&1 | tail -20; echo "connector did not start"; exit 1; } ;;
  push)
    postgres_image
    pids=(); for i in node maf-runner sandbox connector; do docker push -q "$REG/$i:$SHA" >/dev/null & pids+=($!); done
    docker manifest inspect "$REG/postgres:$PGTAG" >/dev/null 2>&1 || { docker push -q "$REG/postgres:$PGTAG" >/dev/null & pids+=($!); }
    for p in "${pids[@]}"; do wait "$p"; done ;;
  *) echo "unknown stage $1"; exit 2 ;;
esac
step done
