#!/usr/bin/env bash
# NV-29 T03 (M-BE-101): un escaneo ZAP activo con la sesión de un rol.
#
#   ZAP_IMAGE=… ZAP_TOKEN=… bash zap_session_scan.sh student|landlord
#
# - Solo contra la API efímera (127.0.0.1:8080). El encabezado Authorization
#   solo se agrega a peticiones a ese origen (regla del Replacer con `url`).
# - Máximo 10 minutos de escaneo activo: el access token dura 15.
# - Quita el token de los reportes antes de subirlos.
# - Falla si ZAP no termina (error técnico, distinto de un hallazgo) o si el
#   gate encuentra alertas High no exceptuadas en .zap/rules.tsv.
set -uo pipefail

role="${1:?rol requerido: student o landlord}"
: "${ZAP_IMAGE:?falta ZAP_IMAGE}"
: "${ZAP_TOKEN:?falta ZAP_TOKEN: corre antes ephemeral_session.py}"

chmod -R 777 zap
replacer="-config replacer.full_list(0).description=xfp -config replacer.full_list(0).enabled=true -config replacer.full_list(0).matchtype=REQ_HEADER -config replacer.full_list(0).matchstr=X-Forwarded-Proto -config replacer.full_list(0).regex=false -config replacer.full_list(0).replacement=https"
replacer+=" -config replacer.full_list(1).description=xff -config replacer.full_list(1).enabled=true -config replacer.full_list(1).matchtype=REQ_HEADER -config replacer.full_list(1).matchstr=X-Forwarded-For -config replacer.full_list(1).regex=false -config replacer.full_list(1).replacement=198.51.100.10"
replacer+=" -config replacer.full_list(2).description=auth -config replacer.full_list(2).enabled=true -config replacer.full_list(2).url=^http://127\\.0\\.0\\.1:8080/.* -config replacer.full_list(2).matchtype=REQ_HEADER -config replacer.full_list(2).matchstr=Authorization -config replacer.full_list(2).regex=false -config replacer.full_list(2).replacement=Bearer ${ZAP_TOKEN}"

docker run --rm --network host -v "$PWD/zap:/zap/wrk:rw" "$ZAP_IMAGE" \
  zap-api-scan.py -t /zap/wrk/openapi-session.json -f openapi -O http://127.0.0.1:8080 \
  -c rules.tsv -J "zap-api-$role.json" -r "zap-api-$role.html" -I \
  -z "-config scanner.maxScanDurationInMins=10 $replacer"
code=$?

for report in "zap/zap-api-$role.json" "zap/zap-api-$role.html"; do
  if [ -f "$report" ]; then
    python3 - "$report" <<'PY'
import os, sys
path, token = sys.argv[1], os.environ["ZAP_TOKEN"]
with open(path, encoding="utf-8", errors="replace") as handle:
    text = handle.read()
with open(path, "w", encoding="utf-8") as handle:
    handle.write(text.replace(token, "<token>"))
PY
  fi
done

if [ "$code" -ge 3 ]; then
  echo "::error::ZAP con sesión de $role no pudo completar el escaneo (código $code). Un error del escáner no equivale a cero hallazgos."
  exit 1
fi
python3 .github/scripts/zap_gate.py "zap/zap-api-$role.json" "ZAP API scan con sesión de $role (entorno efímero)"
