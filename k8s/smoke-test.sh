#!/usr/bin/env bash
set -euo pipefail

web=${WEB_URL:-http://localhost:8090}
mail=${MAIL_URL:-http://localhost:8026}
password=${SEED_PASSWORD:-Oficina@123}

login() {
  curl -sf "$web/api/auth/login" -H 'Content-Type: application/json' \
    -d "{\"email\":\"$1\",\"password\":\"$password\"}" | jq -r .token
}

new_cpf() {
  local digits=() i sum check
  for i in 0 1 2 3 4 5 6 7 8; do digits+=($((RANDOM % 10))); done
  for check in 1 2; do
    sum=0
    for i in "${!digits[@]}"; do sum=$((sum + digits[i] * (${#digits[@]} + 1 - i))); done
    sum=$((sum % 11))
    digits+=($((sum < 2 ? 0 : 11 - sum)))
  done
  printf '%s' "${digits[@]}"
}

new_plate() {
  local letters=ABCDEFGHIJKLMNOPQRSTUVWXYZ
  printf '%s%s%s%d%s%d%d' "${letters:RANDOM%26:1}" "${letters:RANDOM%26:1}" "${letters:RANDOM%26:1}" $((RANDOM % 10)) "${letters:RANDOM%26:1}" $((RANDOM % 10)) $((RANDOM % 10))
}

call() {
  local token=$1 method=$2 path=$3 body=${4:-}
  curl -sf -X "$method" "$web/api$path" -H "Authorization: Bearer $token" \
    -H 'Content-Type: application/json' ${body:+-d "$body"}
}

curl -sf "$web/" | grep -q '<div id="root">'
echo "painel respondeu"

desk=$(login atendente@oficina.dev)
mech=$(login mecanico@oficina.dev)

customer=$(call "$desk" POST /customers "{\"name\":\"Paula Andrade\",\"cpf\":\"$(new_cpf)\",\"phone\":\"19987654321\",\"email\":\"paula@exemplo.com\"}" | jq -r .id)
vehicle=$(call "$desk" POST /vehicles "{\"customerId\":\"$customer\",\"plate\":\"$(new_plate)\",\"brand\":\"Fiat\",\"model\":\"Uno\",\"year\":2012}" | jq -r .id)
part=$(call "$desk" POST /parts "{\"name\":\"Óleo 5W30 1L\",\"sku\":\"SMOKE-$RANDOM$RANDOM\",\"price\":42.9,\"stock\":10}" | jq -r .id)
order=$(call "$desk" POST /service-orders "{\"vehicleId\":\"$vehicle\",\"complaint\":\"Troca de óleo\"}")
order_id=$(jq -r .id <<<"$order")
number=$(jq -r .number <<<"$order")

call "$mech" POST "/service-orders/$order_id/services" '{"description":"Troca de óleo e filtro","price":80}' >/dev/null
call "$mech" POST "/service-orders/$order_id/parts" "{\"partId\":\"$part\",\"quantity\":4}" >/dev/null
call "$mech" POST "/service-orders/$order_id/start" >/dev/null
status=$(call "$mech" POST "/service-orders/$order_id/complete" | jq -r .status)
[ "$status" = "Done" ]
echo "OS #$number concluída"

for _ in $(seq 1 30); do
  subject=$(curl -sf "$mail/api/v1/messages" | jq -r '.messages[0].Subject // empty')
  if [ "$subject" = "Seu carro está pronto! Recibo da OS #$number" ]; then
    echo "recibo chegou por e-mail"
    exit 0
  fi
  sleep 2
done

echo "o e-mail do recibo não chegou" >&2
exit 1
