set -euo pipefail

zap=ghcr.io/zaproxy/zaproxy:2.17.1@sha256:d0fa70b1d435b883ed66ab97f8b50a5406dc75e9fbaeef80a8884293c8f9437c
network=${NETWORK:-gestao-oficina_default}
image=${API_IMAGE:-gestao-oficina-api}
password=${SEED_PASSWORD:-Oficina@123}
target=oficina-zap-api
here=$(cd "$(dirname "$0")" && pwd)
reports=${REPORTS:-$(mktemp -d)}

mkdir -p "$reports"
chmod 777 "$reports"
cp "$here/zap-rules.tsv" "$reports/"

zap_run() {
  docker run --rm --memory 1536m --network "$network" -v "$reports:/zap/wrk:rw" "${options[@]}" "$zap" "$@"
}
options=()

cleanup() { docker rm -f "$target" > /dev/null 2>&1 || true; }
trap cleanup EXIT
cleanup

docker run -d --name "$target" --memory 512m --network "$network" \
  -e ASPNETCORE_ENVIRONMENT=Development \
  -e ConnectionStrings__Oficina="Host=db;Port=5432;Database=oficina;Username=oficina;Password=oficina" \
  -e RabbitMq__Host=rabbitmq -e RabbitMq__Username=oficina -e RabbitMq__Password=oficina \
  -e Jwt__Key=zap-scan-signing-key-0123456789-0123456789 \
  -e Seed__Password="$password" \
  -e RequestLimits__PerClientPerMinute=1000000 \
  -e RequestLimits__PerAccountPerMinute=1000000 \
  "$image" > /dev/null

for attempt in $(seq 1 60); do
  if zap_run curl -fsS "http://$target:8080/health" > /dev/null 2>&1; then break; fi
  sleep 2
done

token=$(zap_run sh -c "curl -fsS -H 'Content-Type: application/json' \
  -d '{\"email\":\"atendente@oficina.dev\",\"password\":\"$password\"}' \
  http://$target:8080/api/auth/login | python3 -c 'import json,sys; print(json.load(sys.stdin)[\"token\"])'")

status=0
zap_run zap-baseline.py -t http://web:8080 -c zap-rules.tsv -r panel.html -J panel.json | tee "$reports/panel.txt" || status=$?
options=(-e ZAP_AUTH_HEADER=Authorization -e "ZAP_AUTH_HEADER_VALUE=Bearer $token")
zap_run zap-api-scan.py -t "http://$target:8080/openapi/v1.json" -f openapi -c zap-rules.tsv -r api.html -J api.json | tee "$reports/api.txt" || status=$?

if [ -n "${GITHUB_ACTIONS:-}" ]; then
  grep -h -E '^(WARN|FAIL)-NEW: [^0-9]' "$reports"/*.txt | sed 's/^/::error title=OWASP ZAP::/' || true
fi
exit $status
