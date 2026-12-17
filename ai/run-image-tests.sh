#!/usr/bin/env sh
# Runs the whole test suite inside the service image, where the real Tesseract binary is installed.
# Usage (from ai/): sh run-image-tests.sh
set -e
docker build -q -t embarance-ai:test . >/dev/null
MSYS_NO_PATHCONV=1 docker run --rm -v "$(pwd)/tests:/service/tests:ro" -u root --entrypoint sh embarance-ai:test -c '
  apt-get update -qq >/dev/null && apt-get install -y -qq --no-install-recommends fonts-dejavu-core >/dev/null
  pip install -q --no-cache-dir "pytest>=8.3,<9" "pytest-asyncio>=0.24,<2" >/dev/null 2>&1
  cd /service && su embarance -s /bin/sh -c "python -m pytest -q -p no:cacheprovider -o asyncio_mode=auto tests"'
