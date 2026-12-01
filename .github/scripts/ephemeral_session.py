"""NV-29 T03 (M-BE-101): sesiones de prueba para el escaneo ZAP con sesión.

    python3 ephemeral_session.py --base-url http://127.0.0.1:8080 --out zap

Solo contra la API EFÍMERA del CD (su MongoDB y su Redis son servicios del
job). Nunca contra producción: el script se niega si la URL no es local.

1. Registra una cuenta de estudiante y una de arrendador (con perfil de
   arrendador), inicia sesión y escribe sus tokens en $GITHUB_ENV como
   ZAP_STUDENT_TOKEN y ZAP_LANDLORD_TOKEN, enmascarados con ::add-mask::.
2. Escribe en OUT/openapi-session.json el OpenAPI sin las rutas que cierran o
   borran la sesión (logout y eliminación de cuenta), para que el escaneo no
   pierda su token a la mitad.

No imprime tokens, contraseñas ni correos.
"""
import argparse
import json
import os
import secrets
import sys
import urllib.error
import urllib.parse
import urllib.request

API = "/api/v1"
# Rutas que terminan la sesión del escáner; se quitan del OpenAPI del escaneo.
SESSION_ENDING = {
    ("post", "/api/v1/auth/logout"),
    ("post", "/api/v1/users/me/deletion"),
}
HEADERS = {
    "Accept": "application/json",
    "X-Forwarded-Proto": "https",
    "X-Forwarded-For": "198.51.100.20",
}


def request(base, method, path, body=None, token=None):
    headers = dict(HEADERS)
    data = None
    if body is not None:
        data = json.dumps(body).encode()
        headers["Content-Type"] = "application/json"
    if token:
        headers["Authorization"] = "Bearer " + token
    req = urllib.request.Request(base + path, data=data, method=method, headers=headers)
    try:
        with urllib.request.urlopen(req, timeout=30) as response:
            content = response.read()
            return response.status, json.loads(content) if content else None
    except urllib.error.HTTPError as error:
        return error.code, None


def session(base, role):
    email = f"zap-{role}-{secrets.token_hex(6)}@thehouse.test"
    password = secrets.token_urlsafe(18)
    status, _ = request(base, "POST", f"{API}/auth/register", {"email": email, "password": password})
    if status != 201:
        sys.exit(f"::error::No se pudo registrar la cuenta de {role} (HTTP {status}).")
    status, body = request(base, "POST", f"{API}/auth/login", {"email": email, "password": password})
    token = (body or {}).get("accessToken")
    if status != 200 or not token:
        sys.exit(f"::error::No se pudo iniciar sesión con la cuenta de {role} (HTTP {status}).")
    if role == "landlord":
        status, _ = request(base, "POST", f"{API}/landlord/profile", {
            "fullName": "Arrendador ZAP",
            "phone": "+527731230000",
            "rentalMode": "individual",
            "acceptedTermsVersion": "2026-11",
        }, token)
        if status not in (200, 201):
            sys.exit(f"::error::No se pudo crear el perfil de arrendador (HTTP {status}).")
    return token


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--base-url", required=True)
    parser.add_argument("--out", required=True)
    args = parser.parse_args()

    base = args.base_url.rstrip("/")
    host = urllib.parse.urlparse(base).hostname
    if host not in ("127.0.0.1", "localhost"):
        sys.exit("::error::El escaneo con sesión solo corre contra la API efímera local.")

    env_file = os.environ.get("GITHUB_ENV")
    if not env_file:
        sys.exit("::error::Falta GITHUB_ENV: este script corre dentro de GitHub Actions.")

    tokens = {"ZAP_STUDENT_TOKEN": session(base, "student"), "ZAP_LANDLORD_TOKEN": session(base, "landlord")}
    for value in tokens.values():
        print(f"::add-mask::{value}")
    with open(env_file, "a", encoding="utf-8") as handle:
        for name, value in tokens.items():
            handle.write(f"{name}={value}\n")

    status, openapi = request(base, "GET", "/openapi/v1.json")
    if status != 200 or not openapi:
        sys.exit(f"::error::No se pudo leer el OpenAPI de la API efímera (HTTP {status}).")
    removed = 0
    for path in list(openapi.get("paths", {})):
        for method in list(openapi["paths"][path]):
            if (method.lower(), path) in SESSION_ENDING:
                del openapi["paths"][path][method]
                removed += 1
        if not openapi["paths"][path]:
            del openapi["paths"][path]
    os.makedirs(args.out, exist_ok=True)
    with open(os.path.join(args.out, "openapi-session.json"), "w", encoding="utf-8") as handle:
        json.dump(openapi, handle)

    print(f"Sesiones listas: estudiante y arrendador. OpenAPI del escaneo sin {removed} rutas que cierran la sesión.")


if __name__ == "__main__":
    main()
