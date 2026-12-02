#!/usr/bin/env bash
source "$(dirname "${BASH_SOURCE[0]}")/lib.sh"

require_dotnet

results="$TSP_ARTIFACTS/test-results"
timeout="${TSP_TEST_TIMEOUT:-10m}"
rm -rf "$results"

log_step "Testing $TSP_CONFIGURATION (run timeout $timeout)"
dotnet test \
    --solution "$TSP_SOLUTION" \
    --configuration "$TSP_CONFIGURATION" \
    --no-build \
    --timeout "$timeout" \
    --results-directory "$results" \
    --coverage \
    --coverage-output-format cobertura \
    "$@"

log_info "Test results and coverage: $results"
