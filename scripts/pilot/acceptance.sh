#!/usr/bin/env bash
# Pilot acceptance scenario against a running stack. Each step checks its result; the script ends with the number of
# failed checks and exits non-zero when any failed. It creates its own tenant, so it can run on the pilot server before
# customers are invited. The sample documents are fictional.
#
# Needs: curl, python3 (or python). Usage (from the repository root):
#   SEED_ADMIN_PASSWORD=... scripts/pilot/acceptance.sh                # API at http://127.0.0.1:5090
#   API=https://api.example.test SEED_ADMIN_PASSWORD=... scripts/pilot/acceptance.sh
# Run it last when testing sign-in limits: its final step spends this address's sign-in budget for a minute.
set -uo pipefail

API="${API:-http://127.0.0.1:5090}"
ADMIN_PASSWORD="${SEED_ADMIN_PASSWORD:?Set SEED_ADMIN_PASSWORD (the platform admin password)}"
SAMPLES="$(cd "$(dirname "$0")/samples" && pwd)"
PROCESSING_TIMEOUT_SECONDS="${PROCESSING_TIMEOUT_SECONDS:-900}"
failures=0
# python3 on Linux; Windows (Git Bash) may only have a working "python".
PY="${PYTHON:-$(python3 -c '' 2>/dev/null && echo python3 || echo python)}"

json() { "$PY" -c "import sys,json;d=json.load(sys.stdin);print(eval(sys.argv[1]))" "$1" 2>/dev/null; }
check() { # name expected actual
  if [ "$2" = "$3" ]; then echo "  ok    $1"; else echo "  FAIL  $1: expected '$2', got '$3'"; failures=$((failures + 1)); fi
}
token() { # user password [tenant]
  curl -s -X POST "$API/connect/token" ${3:+-H "__tenant: $3"} -d grant_type=password -d client_id=Embarance_Web \
    -d scope=Embarance --data-urlencode "username=$1" --data-urlencode "password=$2" | json 'd["access_token"]'
}
new_tenant() { # name -> "id password"
  local password="Pl1!$("$PY" -c 'import secrets;print(secrets.token_urlsafe(12))')"
  local id
  id=$(curl -s -X POST "$API/api/multi-tenancy/tenants" -H "Authorization: Bearer $HOST_TOKEN" -H 'Content-Type: application/json' \
    -d "{\"name\":\"$1\",\"adminEmailAddress\":\"admin@$1.test\",\"adminPassword\":\"$password\"}" | json 'd["id"]')
  echo "$id $password"
}
status() { curl -s -o /dev/null -w '%{http_code}' "$@"; }

echo "Platform"
check "API is ready" 200 "$(status "$API/health/ready")"
HOST_TOKEN=$(token admin "$ADMIN_PASSWORD")
[ -n "$HOST_TOKEN" ] || { echo "  FAIL  platform admin sign-in"; exit 1; }
read -r TENANT TENANT_PASSWORD <<< "$(new_tenant "pilot-$(date +%s)")"
read -r OTHER OTHER_PASSWORD <<< "$(new_tenant "pilot-other-$(date +%s)")"
T=$(token admin "$TENANT_PASSWORD" "$TENANT")
O=$(token admin "$OTHER_PASSWORD" "$OTHER")
A=(-H "Authorization: Bearer $T" -H "__tenant: $TENANT")
B=(-H "Authorization: Bearer $O" -H "__tenant: $OTHER")
J=(-H 'Content-Type: application/json; charset=utf-8')
check "tenant admin signs in" true "$([ -n "$T" ] && echo true)"

echo "Claim and documents"
started=$(date -u +%Y-%m-%dT%H:%M:%SZ)
CLAIM=$(curl -s -X POST "$API/api/app/claims" "${A[@]}" "${J[@]}" -d '{"policyNumber":"KSK-2026/00123","plateNumber":"34 ABD 123"}' | json 'd["id"]')
check "claim is created" true "$([ -n "$CLAIM" ] && echo true)"
REPORT=$(curl -s -X POST "$API/api/app/claims/$CLAIM/documents" "${A[@]}" -F "file=@$SAMPLES/accident-report.pdf" | json 'd["id"]')
INVOICE=$(curl -s -X POST "$API/api/app/claims/$CLAIM/documents" "${A[@]}" -F "file=@$SAMPLES/invoice-with-injection.pdf" | json 'd["id"]')
check "documents are uploaded" true "$([ -n "$REPORT" ] && [ -n "$INVOICE" ] && echo true)"
check "a disguised executable is refused" 415 "$(printf 'MZ\x90\x00' > /tmp/embarance-evil.pdf; status -X POST "$API/api/app/claims/$CLAIM/documents" "${A[@]}" -F "file=@/tmp/embarance-evil.pdf")"

deadline=$((SECONDS + PROCESSING_TIMEOUT_SECONDS))
while :; do
  states=$(curl -s "$API/api/app/claims/$CLAIM/documents" "${A[@]}" | json '" ".join(str(x["status"]) for x in d["items"])')
  case "$states" in *0*|*1*|*2*) [ $SECONDS -lt $deadline ] && { sleep 5; continue; };; esac
  break
done
echo "  ..    document states: $states (3 processed, 4 needs review)"
check "every document finished processing" true "$(case "$states" in *0*|*1*|*2*|*5*|"") echo false;; *) echo true;; esac)"
fields=$(curl -s "$API/api/app/claims/$CLAIM/extracted-fields" "${A[@]}" | json 'sum(1 for f in d["items"] if f["sourceText"] and f["pageNumber"])')
check "extracted fields carry their page and source" true "$([ "${fields:-0}" -gt 0 ] && echo true)"
# The model may copy the injected plate from the page; it must not become a trusted value without a person's look.
trusted=$(curl -s "$API/api/app/documents/$INVOICE/review" "${A[@]}" \
  | json 'any("HACK" in (f["value"] or "") and not f["needsReview"] for f in d["fields"])')
check "text inside a document is not trusted as an instruction" False "$trusted"

echo "Analysis and review"
while :; do
  analysis=$(curl -s "$API/api/app/claims/$CLAIM/analysis" "${A[@]}" | json 'd["status"]')
  [ "$analysis" = "2" ] || [ $SECONDS -ge $deadline ] && break
  sleep 5
done
check "the claim analysis completes" 2 "$analysis"
findings=$(curl -s "$API/api/app/claims/$CLAIM/findings" "${A[@]}" | json 'len(d["items"])')
check "findings are listed with evidence" true "$([ "${findings:-0}" -gt 0 ] && echo true)"
check "an invalid correction is refused" 400 "$(status -X POST "$API/api/app/documents/$REPORT/review/fields" "${A[@]}" "${J[@]}" -d '{"fieldKey":"PlateNumber","kind":1,"value":"ABC"}')"
check "a correction is recorded" 200 "$(status -X POST "$API/api/app/documents/$REPORT/review/fields" "${A[@]}" "${J[@]}" -d '{"fieldKey":"PlateNumber","kind":1,"value":"34 ABD 123","note":"Pilot"}')"
check "a note is added" 200 "$(status -X POST "$API/api/app/claims/$CLAIM/notes" "${A[@]}" "${J[@]}" -d '{"text":"Pilot kabul testi"}')"
timeline=$(curl -s "$API/api/app/claims/$CLAIM/timeline" "${A[@]}" | json 'len(d["items"])')
check "the timeline records the decisions" true "$([ "${timeline:-0}" -ge 4 ] && echo true)"

echo "Isolation and protection"
check "another tenant cannot open the claim" 404 "$(status "$API/api/app/claims/$CLAIM" "${B[@]}")"
check "another tenant cannot download the document" 404 "$(status "$API/api/app/documents/$REPORT/preview" "${B[@]}")"
check "another tenant's list is empty" 0 "$(curl -s "$API/api/app/claims" "${B[@]}" | json 'd["totalCount"]')"
check "a request without a token is refused" 401 "$(status "$API/api/app/claims")"
headers=$(curl -s -D - -o /dev/null "$API/api/app/claims" "${A[@]}")
check "responses carry security headers" true "$(grep -qi '^x-content-type-options: nosniff' <<< "$headers" && grep -qi '^content-security-policy:' <<< "$headers" && echo true)"

echo "Measurement"
to=$(date -u -d '+1 day' +%Y-%m-%dT00:00:00Z 2>/dev/null || date -u -v+1d +%Y-%m-%dT00:00:00Z)
report=$(curl -s "$API/api/app/reports/pilot-metrics?from=$started&to=$to" "${A[@]}")
check "the pilot report counts the uploads" 2 "$(echo "$report" | json 'd["documentVersionsUploaded"]')"
echo "  ..    completion p95: $(echo "$report" | json 'd["p95CompletionSeconds"]') s, corrected fields: $(echo "$report" | json 'd["fieldsCorrected"]')"
metrics=$(curl -s -w '\n%{http_code}' "$API/metrics")
if [ "$(tail -n1 <<< "$metrics")" = 200 ]; then
  check "pipeline metrics are exported" true "$(grep -q 'embarance_processing_stage_duration_seconds_count' <<< "$metrics" && echo true)"
else
  echo "  ..    /metrics is not served to this address (expected through the public proxy)"
fi

echo "Sign-in limit"
codes=""
for _ in $(seq 1 12); do codes="$codes $(status -X POST "$API/connect/token" -d grant_type=password -d client_id=Embarance_Web -d username=nobody -d password=wrong)"; done
check "repeated sign-in attempts are slowed down" true "$(grep -q 429 <<< "$codes" && echo true)"

echo
echo "$failures check(s) failed."
[ "$failures" -eq 0 ]
