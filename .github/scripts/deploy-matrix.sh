#!/usr/bin/env bash
set -euo pipefail

usage() {
  echo "użycie: deploy-matrix.sh <komponent> <plik>|--single <projekt> <zestaw>" >&2
  exit 2
}

if [[ $# -lt 2 || $# -gt 4 ]]; then
  usage
fi

component=$1
if [[ ! $component =~ ^(identity|news|learning|cv|contact|gateway|web|mobile)$ ]]; then
  echo "komponent spoza słownika: ${component}" >&2
  exit 1
fi

if [[ $2 == --single ]]; then
  if [[ $# -ne 4 ]]; then
    usage
  fi
  project=$3
  assembly=$4
  python3 - "$component" "$project" "$assembly" <<'PY'
import json
import sys

component, project, assembly = sys.argv[1:]
print(json.dumps([{
    "role": "",
    "project": project,
    "assembly": assembly,
    "base": "",
    "service": component,
    "image": f"jjdevhub-{component}",
}], separators=(",", ":")))
PY
  exit 0
fi

if [[ $# -ne 2 ]]; then
  usage
fi

python3 - "$component" "$2" <<'PY'
import json
import pathlib
import re
import sys

component, path = sys.argv[1:]

def image_name(component, role):
    if role == "api" and component not in {"learning", "cv"}:
        return f"jjdevhub-{component}"
    return f"jjdevhub-{component}-{role}"

role_re = re.compile(r"^[a-z][a-z0-9-]*$")
project_re = re.compile(r"^[A-Za-z0-9.]+$")
assembly_re = re.compile(r"^[A-Za-z0-9.]+\.dll$")
base_re = re.compile(r"^mcr\.microsoft\.com/dotnet/(aspnet|runtime):[0-9]+\.[0-9]+\.[0-9]+$")
rows = []
for raw in pathlib.Path(path).read_text(encoding="utf-8").splitlines():
    line = raw.strip()
    if not line:
        continue
    parts = line.split()
    if len(parts) != 5:
        raise SystemExit("zła linia obrazu")
    role, project, assembly, base, service = parts
    if role_re.fullmatch(role) is None or role_re.fullmatch(service) is None:
        raise SystemExit("zła nazwa obrazu")
    if project_re.fullmatch(project) is None or assembly_re.fullmatch(assembly) is None:
        raise SystemExit("zła nazwa projektu")
    if base_re.fullmatch(base) is None:
        raise SystemExit("zły obraz bazowy")
    if role == "api" and "/dotnet/aspnet:" not in base:
        raise SystemExit("api nie jest na aspnet")
    if role != "api" and "/dotnet/runtime:" not in base:
        if service != "identity-relay" or "/dotnet/aspnet:" not in base:
            raise SystemExit("worker nie jest na runtime")
    rows.append(
        {
            "role": role,
            "project": project,
            "assembly": assembly,
            "base": base,
            "service": service,
            "image": image_name(component, role),
        }
    )
if not rows:
    raise SystemExit("pusta lista obrazów")
print(json.dumps(rows, separators=(",", ":")))
PY
