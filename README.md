# tsp

[![CI](https://github.com/kusl/tsp/actions/workflows/ci.yml/badge.svg)](https://github.com/kusl/tsp/actions/workflows/ci.yml)
[![Release](https://github.com/kusl/tsp/actions/workflows/release.yml/badge.svg)](https://github.com/kusl/tsp/actions/workflows/release.yml)
[![License: AGPL v3](https://img.shields.io/badge/License-AGPL_v3-blue.svg)](LICENSE.txt)

A Traveling Salesman Problem solver for the command line, written in C# 15 on .NET 11 and shipped as a single Native AOT binary.

It generates a problem (random, circle or grid layouts), solves it with one of four algorithms and prints the route, or benchmarks every algorithm against the same problem.

## Quick start

Install the latest release on Linux (x64 or arm64):

```bash
curl -fsSL https://raw.githubusercontent.com/kusl/tsp/master/scripts/install.sh | sudo bash
kusl-tsp benchmark --cities 30 --seed 42
```

The installer verifies the binary against the release `SHA256SUMS`, installs it to `/opt/kusl-tsp/tsp` and links it as `/usr/local/bin/kusl-tsp`. To install without root, choose your own locations:

```bash
curl -fsSL https://raw.githubusercontent.com/kusl/tsp/master/scripts/install.sh \
    | TSP_INSTALL_DIR="$HOME/.local/share/kusl-tsp" TSP_LINK_PATH="$HOME/.local/bin/kusl-tsp" bash
```

Binaries for Linux, macOS and Windows are attached to the [releases](https://github.com/kusl/tsp/releases).

Or run it in a container with Podman:

```bash
podman build --file Containerfile --tag localhost/tsp .
podman run --rm localhost/tsp solve --cities 20 --algorithm genetic --plot
```

The image is built on `mcr.microsoft.com/dotnet/sdk:11.0-resolute-aot` and runs on `mcr.microsoft.com/dotnet/runtime-deps:11.0-resolute-chiseled` (Ubuntu 26.04, no shell, non-root).

## Usage

```text
tsp solve      [--cities N] [--pattern random|circle|grid] [--seed S] [--algorithm KEY] [--route] [--plot]
tsp benchmark  [--cities N] [--pattern random|circle|grid] [--seed S] [--algorithm KEY ...]
tsp algorithms
tsp --help | --version
```

Running `tsp` (or the container image) without a command prints the help and exits with code 1.

| Option | Default | Description |
|---|---|---|
| `-n`, `--cities` | `20` | Number of cities, 2 to 5000 |
| `-p`, `--pattern` | `random` | City layout |
| `-s`, `--seed` | random | Seed for reproducible layouts and solver runs |
| `-a`, `--algorithm` | `two-opt` (solve), all (benchmark) | Algorithm key, see below |
| `--route` | off | Print the whole route instead of the first ten stops |
| `--plot` | off | Draw the route as an ASCII plot |

Pattern and algorithm names are case-insensitive.

Example:

```text
$ tsp benchmark --cities 25 --seed 42
Benchmark of 4 algorithms on 25 cities

Rank  Algorithm                  Distance   vs best   Time (ms)
---------------------------------------------------------------
1     Simulated Annealing          397.30    0.00 %        33.2
2     2-Opt                        413.20    4.00 %         0.5
3     Genetic Algorithm            414.67    4.37 %         9.9
4     Nearest Neighbor             429.83    8.19 %         1.3

Best: Simulated Annealing (397.30)
```

Times depend on the machine.

## Algorithms

| Key | Algorithm | Cost | Notes |
|---|---|---|---|
| `nearest-neighbor` | Nearest Neighbor | O(n²) | Greedy construction, deterministic |
| `two-opt` | 2-Opt | O(n²) per pass | Starts from Nearest Neighbor, reverses segments until no improving move remains |
| `simulated-annealing` | Simulated Annealing | O(steps × iterations) | Random 2-opt moves with a geometric cooling schedule |
| `genetic` | Genetic Algorithm | O(generations × population × n) | Tournament selection, order crossover, inversion mutation, elitism, early stop on stagnation |

Every solver starts from city 0, honours cancellation (Ctrl+C exits with code 130) and is reproducible when a seed is given. 2-Opt, Simulated Annealing and the Genetic Algorithm are seeded with the Nearest Neighbor tour, so they never return anything longer than it.

## Development

Requirements: the .NET 11 SDK (`sudo dnf install dotnet-sdk-11.0` on Fedora). Optional: `clang zlib-ng-compat-devel` for Native AOT, `podman` for the container image, `ShellCheck` for script linting.

Everything runs through bash scripts in `scripts/`, which need no execute bit. One command runs the whole pipeline locally:

```bash
time bash scripts/ci.sh
```

| Script | Purpose |
|---|---|
| `ci.sh` | Lint, build, test, smoke test, run, publish, container and export, in that order. Accepts `--clean`, `--skip-publish`, `--skip-container`, `--skip-export` |
| `lint.sh` | `bash -n` and ShellCheck over every script |
| `build.sh` | Restore and build the solution in Release |
| `test.sh` | Run every test project on Microsoft Testing Platform with Cobertura coverage into `artifacts/test-results`, under a run-wide timeout (`TSP_TEST_TIMEOUT`, default `10m`) |
| `smoke.sh` | Exercise the CLI end to end; pass a command (a binary or `podman run --rm image`) to smoke test something else |
| `run.sh` | Run the CLI; defaults to `benchmark --cities 25 --pattern random --seed 42` |
| `publish.sh [rid]` | Native AOT publish to `artifacts/release/tsp-<rid>` and smoke test it when it runs on this machine |
| `container.sh` | Build the `Containerfile` with Podman (or Docker) and smoke test the image |
| `export.sh` | Write every tracked source file to `docs/llm/dump.txt` |
| `install.sh` | Install the latest release binary |
| `version.sh` | Print the version derived from the commit date and count |
| `checksums.sh [dir]` | Write `SHA256SUMS` for release binaries |

The GitHub workflows only call these scripts, so a green local `ci.sh` means a green CI.

## Releases

Every push to `master` that changes more than documentation is built, tested and published as a GitHub release. Both macOS binaries are built on one runner.

A release waits until GitHub provides a runner for every platform. If no macOS runner is available, cancel the waiting run, because releases run one at a time, and start one without macOS binaries:

```bash
gh run cancel <run-id>
gh workflow run release.yml --field skip_macos=true
```

The same option is under **Actions > Release > Run workflow**. Running the workflow again without it on the same commit adds the macOS binaries to that release.

## Layout

```text
src/TravelingSalesman.Core      Domain model, solvers, generators and benchmark runner (no dependencies)
src/TravelingSalesman.Cli       The tsp command line, built on System.CommandLine
tests/TravelingSalesman.Core.Tests   xUnit v3 unit tests
tests/TravelingSalesman.Cli.Tests    xUnit v3 tests that run the CLI in-process
tests/TravelingSalesman.Specs        Reqnroll scenarios on xUnit v3
scripts/                        Build, test, release and maintenance scripts
```

Design notes:

- `ITspSolver` is the only abstraction the CLI and benchmark depend on. Algorithms register in `SolverCatalog`; adding one does not touch any command.
- Solvers work on index permutations over a precomputed `DistanceMatrix`, report progress through `IProgress<SolverProgress>` and keep no state between calls.
- `Tour` and `TspProblem` validate their input and are immutable.
- Time is measured through `TimeProvider`, so benchmarks are testable.
- Options are validated records using `field` accessors. Formatting and argument guards use extension members.
- The build uses `tsp.slnx`, central package management, `UseArtifactsOutput`, `TreatWarningsAsErrors` and the latest .NET 11 analyzers. `global.json` pins the .NET 11 SDK band and opts `dotnet test` into Microsoft Testing Platform.

## License

[GNU Affero General Public License v3.0](LICENSE.txt).

This project includes code written with the help of large language models, including Claude. All of it is reviewed and covered by tests.
