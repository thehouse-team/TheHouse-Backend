"""NV-27 R06: revisión diaria de señales de seguridad en Log Analytics.

Consulta las últimas 24 horas con `az rest` (OIDC, rol `Log Analytics
Reader`), escribe un resumen en GITHUB_STEP_SUMMARY y deja `alert=true` en
GITHUB_OUTPUT si alguna señal pasa su umbral. Solo maneja conteos: nunca
correos, IP, tokens ni contenido de peticiones.

  python monitor.py <workspace-customer-id>
"""
import json
import os
import shutil
import subprocess
import sys
import tempfile

WORKSPACE = sys.argv[1]

# (nombre, consulta KQL que devuelve una sola fila con `n`, umbral)
SIGNALS = [
    ("Logins fallidos (401 en /auth/login)",
     "AppRequests | where TimeGenerated > ago(24h) and Name has '/auth/login' and ResultCode == '401' | summarize n=sum(ItemCount)", 50),
    ("Peticiones limitadas (429)",
     "AppRequests | where TimeGenerated > ago(24h) and ResultCode == '429' | summarize n=sum(ItemCount)", 200),
    ("Accesos denegados (403)",
     "AppRequests | where TimeGenerated > ago(24h) and ResultCode == '403' | summarize n=sum(ItemCount)", 100),
    ("Errores del servidor (5xx)",
     "AppRequests | where TimeGenerated > ago(24h) and toint(ResultCode) >= 500 | summarize n=sum(ItemCount)", 20),
    ("Cambios de rol de staff",
     "AppTraces | where TimeGenerated > ago(24h) and (Message has 'asignado para el usuario' or Message has 'retirado para el usuario') | summarize n=count()", 0),
    ("Códigos de MFA rechazados",
     "AppTraces | where TimeGenerated > ago(24h) and Message has 'NV-27: código de MFA rechazado' | summarize n=count()", 20),
    ("Bloqueos de MFA por intentos",
     "AppTraces | where TimeGenerated > ago(24h) and Message has 'NV-27: verificación de MFA bloqueada' | summarize n=count()", 0),
    ("Bitácora con la cadena rota",
     "AppTraces | where TimeGenerated > ago(24h) and Message has 'NV-27: la cadena de la bitácora está rota' | summarize n=count()", 0),
]


def query(kql):
    fd, path = tempfile.mkstemp(suffix=".json")
    os.write(fd, json.dumps({"query": kql}).encode())
    os.close(fd)
    try:
        out = subprocess.run(
            [shutil.which("az"), "rest", "--method", "post",
             "--url", f"https://api.loganalytics.io/v1/workspaces/{WORKSPACE}/query",
             "--resource", "https://api.loganalytics.io", "--body", "@" + path],
            capture_output=True, text=True, check=False)
    finally:
        os.remove(path)
    if out.returncode != 0:
        raise RuntimeError("La consulta a Log Analytics falló (revisa el rol y el workspace).")
    rows = json.loads(out.stdout)["tables"][0]["rows"]
    return int(rows[0][0] or 0) if rows else 0


lines = ["## Monitoreo de seguridad (últimas 24 h)", "", "| Señal | Conteo | Umbral | Estado |", "| --- | --- | --- | --- |"]
alerts = []
for name, kql, threshold in SIGNALS:
    count = query(kql)
    exceeded = count > threshold
    if exceeded:
        alerts.append(f"{name}: {count} (umbral {threshold})")
    lines.append(f"| {name} | {count} | {threshold} | {'⚠️ revisar' if exceeded else '✅'} |")

lines += ["", "Runbook: `docs/seguridad/respuesta-incidentes.md`."]
summary = "\n".join(lines) + "\n"
print(summary)
with open(os.environ.get("GITHUB_STEP_SUMMARY", os.devnull), "a", encoding="utf-8") as handle:
    handle.write(summary)
with open("security-summary.md", "w", encoding="utf-8") as handle:
    handle.write(summary)
with open(os.environ.get("GITHUB_OUTPUT", os.devnull), "a", encoding="utf-8") as handle:
    handle.write(f"alert={'true' if alerts else 'false'}\n")
