#!/usr/bin/env bash
source "$(dirname "${BASH_SOURCE[0]}")/lib.sh"

require_dotnet

if [ "$#" -eq 0 ]; then
    set -- benchmark --cities 25 --pattern random --seed 42
fi

log_step "tsp $*"
tsp_cli "$@"
