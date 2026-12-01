"""NV-29 T03 (M-BE-101): sesión de prueba para un escaneo ZAP con sesión.

    python3 ephemeral_session.py --base-url http://127.0.0.1:8080 --role student --out zap
    python3 ephemeral_session.py --base-url http://127.0.0.1:8080 --role landlord --out zap

Solo contra la API EFÍMERA del CD (su MongoDB y su Redis son servicios del
job). Se niega a correr si la URL no es local.

Se llama justo antes de cada escaneo: el access token dura 15 minutos, así que
cada rol obtiene el suyo en el momento y no se reutilizan entre roles.

1. Registra una cuenta sintética del rol (el arrendador con su perfil), inicia
   sesión y comprueba que la sesión funciona de verdad: sin token la ruta
   protegida responde 401 y con el token responde 200. Si no, falla: el
   escaneo nunca sigue como si fuera anónimo.
2. Escribe el token en $GITHUB_ENV como ZAP_TOKEN, enmascarado.
3. Escribe OUT/openapi-session.json sin las rutas que cierran o borran la
   sesión (logout y eliminación de cuenta), para que el escaneo no pierda su
   token a la mitad.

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
SESSION_ENDING = {
    ("post", "/api/v1/auth/logout"),
    ("post", "/api/v1/users/me/deletion"),
}
# Ruta protegida que confirma la sesión de cada rol.
CHECK = {"student": f"{API}/users/me", "landlord": f"{API}/landlord/profile"}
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
    print(f"::add-mask::{token}")
    if role == "landlord":
        status, _ = request(base, "POST", f"{API}/landlord/profile", {
            "fullName": "Arrendador ZAP",
            "phone": "+527731230000",
            "rentalMode": "individual",
            "acceptedTermsVersion": "2026-11",
        }, token)
        if status not in (200, 201):
            sys.exit(f"::error::No se pudo crear el perfil de arrendador (HTTP {status}).")

    anonymous, _ = request(base, "GET", CHECK[role])
    authorized, _ = request(base, "GET", CHECK[role], token=token)
    if anonymous != 401 or authorized != 200:
        sys.exit(f"::error::La sesión de {role} no es efectiva (sin token HTTP {anonymous}, con token HTTP {authorized}).")
    return token


def write_openapi(base, out):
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
    # El escaneo solo puede ir a la API efímera: sin `servers` externos.
    openapi["servers"] = [{"url": base}]
    os.makedirs(out, exist_ok=True)
    with open(os.path.join(out, "openapi-session.json"), "w", encoding="utf-8") as handle:
        json.dump(openapi, handle)
    return removed


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--base-url", required=True)
    parser.add_argument("--role", choices=sorted(CHECK), required=True)
    parser.add_argument("--out", required=True)
    args = parser.parse_args()

    base = args.base_url.rstrip("/")
    if urllib.parse.urlparse(base).hostname not in ("127.0.0.1", "localhost"):
        sys.exit("::error::El escaneo con sesión solo corre contra la API efímera local.")
    env_file = os.environ.get("GITHUB_ENV")
    if not env_file:
        sys.exit("::error::Falta GITHUB_ENV: este script corre dentro de GitHub Actions.")

    token = session(base, args.role)
    with open(env_file, "a", encoding="utf-8") as handle:
        handle.write(f"ZAP_TOKEN={token}\n")
    removed = write_openapi(base, args.out)
    print(f"Sesión de {args.role} lista y comprobada (401 sin token, 200 con token). OpenAPI sin {removed} rutas que cierran la sesión.")


if __name__ == "__main__":
    main()
