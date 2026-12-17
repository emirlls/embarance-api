#!/usr/bin/env bash
# Checks the dependencies for known vulnerabilities: NuGet packages (direct and transitive) of every .NET project and
# the Python packages the processing service image installs. Exits non-zero when any is found.
# Usage (from the repository root): scripts/security-scan.sh
set -uo pipefail
found=0

echo "NuGet packages"
dotnet restore Embarance.slnx >/dev/null
nuget="$(dotnet list Embarance.slnx package --vulnerable --include-transitive 2>&1)"
echo "$nuget" | grep -E "^\s*>|has the following vulnerable" || true
if echo "$nuget" | grep -q "has the following vulnerable"; then found=1; else echo "  none known"; fi

echo "Python packages (processing service)"
MSYS_NO_PATHCONV=1 docker run --rm -v "$(pwd)/ai:/src:ro" python:3.12-slim sh -c \
  'pip install -q --no-cache-dir pip-audit >/dev/null 2>&1 && cd /tmp && cp -r /src svc && pip-audit --progress-spinner off svc' \
  || found=1

[ "$found" -eq 0 ] && echo "No known vulnerabilities." || echo "Known vulnerabilities found (see above)."
exit "$found"
