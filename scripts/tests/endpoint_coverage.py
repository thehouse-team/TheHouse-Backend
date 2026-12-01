"""NV-28 T04 (M-BE-100): reporte «endpoint → pruebas de integración».

Uso (desde la raíz del repositorio):

    # PowerShell
    $env:ENDPOINT_HITS = "$PWD\\endpoint-hits.txt"
    dotnet test TheHouse.IntegrationTests -c Release
    Remove-Item Env:ENDPOINT_HITS
    python scripts/tests/endpoint_coverage.py endpoint-hits.txt

    # bash
    ENDPOINT_HITS="$PWD/endpoint-hits.txt" dotnet test TheHouse.IntegrationTests -c Release
    python scripts/tests/endpoint_coverage.py endpoint-hits.txt

Compara el registro de peticiones de las pruebas (EndpointCoverageRecorder)
con el OpenAPI que deja la prueba EndpointCoverageReportTests y lista:

- endpoints sin ninguna prueba de integración;
- endpoints sin camino exitoso (2xx o 304);
- endpoints sin caso negativo (400, 401, 403, 404, 409, 413, 415, 422 o 429),
  salvo los públicos por diseño de PUBLIC_WITHOUT_NEGATIVE.

Sale con 1 si hay algún hueco y con 0 si no hay ninguno. Solo usa la
biblioteca estándar de Python.
"""
import json
import re
import sys
from collections import defaultdict

NEGATIVE = {400, 401, 403, 404, 409, 413, 415, 422, 429}
# Públicos por diseño: no tienen una entrada que se pueda rechazar.
PUBLIC_WITHOUT_NEGATIVE = {
    ("GET", "/api/v1/legal"),
    ("GET", "/health/live"),
    ("GET", "/health/ready"),
}


def normalize(path):
    # /api/v1/rooms/{roomId:regex(...)} y /API/V1/ROOMS/{id}/ → /api/v1/rooms/{}
    return re.sub(r"\{[^}]*\}", "{}", "/" + path.strip("/").lower())


def main(hits_path):
    with open(hits_path + ".openapi.json", encoding="utf-8") as handle:
        paths = json.load(handle)["paths"]
    endpoints = sorted(
        (method.upper(), path)
        for path, operations in paths.items()
        for method in operations
        if method.lower() in {"get", "post", "put", "patch", "delete"}
    )

    codes = defaultdict(set)
    with open(hits_path, encoding="utf-8") as handle:
        for line in handle:
            parts = line.split()
            if len(parts) == 3:
                method, route, status = parts
                codes[(method.upper(), normalize(route))].add(int(status))

    untested, no_success, no_negative = [], [], []
    for method, path in endpoints:
        seen = codes.get((method, normalize(path)), set())
        label = f"{method} {path}"
        if not seen:
            untested.append(label)
            continue
        if not any(200 <= code < 300 or code == 304 for code in seen):
            no_success.append(f"{label} {sorted(seen)}")
        if not seen & NEGATIVE and (method, path) not in PUBLIC_WITHOUT_NEGATIVE:
            no_negative.append(f"{label} {sorted(seen)}")

    print(f"Endpoints en el OpenAPI: {len(endpoints)}")
    print(f"Con prueba de integración: {len(endpoints) - len(untested)}")
    for title, items in (("Sin prueba", untested), ("Sin camino exitoso", no_success), ("Sin caso negativo", no_negative)):
        print(f"\n{title}: {len(items)}")
        for item in items:
            print(f"  - {item}")

    gaps = len(untested) + len(no_success) + len(no_negative)
    print(f"\nResultado: {'PASS' if gaps == 0 else 'FAIL'} ({gaps} huecos)")
    return 0 if gaps == 0 else 1


if __name__ == "__main__":
    if len(sys.argv) != 2:
        print(__doc__)
        sys.exit(2)
    sys.exit(main(sys.argv[1]))
