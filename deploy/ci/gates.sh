#!/usr/bin/env bash
#   deploy/ci/gates.sh <prepare|build|codegate|buf>   dotnet build, CodeGate, buf lint in work tree ws/dbg
JOB=gates; . "$(dirname "$0")/common.sh"
case "${1:?stage}" in
  prepare) stop_all; step toolbox; toolbox; step sync; sync_ws dbg ;;
  build) run --cpus=8 -w "$C/ws/dbg" "$IMG" dotnet build Copilot.slnx -v q -nologo -clp:ErrorsOnly ;;
  codegate) run -w "$C/ws/dbg" "$IMG" dotnet tools/Copilot.CodeGate/bin/Debug/net11.0/copilot-codegate.dll . ;;
  buf) run -w "$C/ws/dbg/proto" "$IMG" buf lint ;;
  *) echo "unknown stage $1"; exit 2 ;;
esac
step done
