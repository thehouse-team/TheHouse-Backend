"""NV-29 T02 (M-BE-101): compara los conteos del respaldo con los restaurados.

    python3 backup_verify.py DUMP_LOG MONGO_CONTAINER_ID DATABASE

- DUMP_LOG: stderr de mongodump («done dumping db.coleccion (N documents)»).
- MONGO_CONTAINER_ID: contenedor del servicio mongo del job, donde ya se
  restauró el respaldo.

Sale con 1 si no hay colecciones o si algún conteo no coincide. Solo imprime
totales: nunca nombres de colecciones ni documentos.
"""
import json
import re
import subprocess
import sys

DONE = re.compile(r"done dumping (?P<db>[^.\s]+)\.(?P<coll>\S+) \((?P<count>\d+) documents?\)")


def dumped_counts(log_path, database):
    counts = {}
    with open(log_path, encoding="utf-8", errors="replace") as handle:
        for line in handle:
            match = DONE.search(line)
            if match and match.group("db") == database:
                counts[match.group("coll")] = int(match.group("count"))
    return counts


def restored_counts(container, database):
    script = (
        f"const d = db.getSiblingDB({json.dumps(database)});"
        "const out = {};"
        "d.getCollectionNames().forEach(c => { out[c] = d.getCollection(c).countDocuments({}); });"
        "print(JSON.stringify(out));"
    )
    output = subprocess.run(
        ["docker", "exec", container, "mongosh", "--quiet", "--eval", script],
        check=True, capture_output=True, text=True,
    ).stdout.strip().splitlines()[-1]
    return json.loads(output)


def main(log_path, container, database):
    dumped = dumped_counts(log_path, database)
    restored = restored_counts(container, database)
    if not dumped:
        print("::error::El log de mongodump no tiene colecciones: el respaldo está vacío o el log cambió de formato.")
        return 1

    mismatched = sum(1 for name, count in dumped.items() if restored.get(name) != count)
    missing = len(set(dumped) - set(restored))
    print(f"Colecciones respaldadas: {len(dumped)}; restauradas: {len(restored)}")
    print(f"Documentos respaldados: {sum(dumped.values())}; restaurados: {sum(restored.get(name, 0) for name in dumped)}")
    if mismatched or missing:
        print(f"::error::{mismatched} colecciones con conteos distintos ({missing} sin restaurar). No se sube el respaldo.")
        return 1

    print("Conteos iguales en todas las colecciones: el respaldo se puede restaurar.")
    return 0


if __name__ == "__main__":
    if len(sys.argv) != 4:
        print(__doc__)
        sys.exit(2)
    sys.exit(main(*sys.argv[1:]))
