#!/usr/bin/env bash
set -euo pipefail

usage() {
  echo "użycie: deploy-component.sh <tag> [korzeń]" >&2
  exit 2
}

validate_images() {
  local path=$1
  local line role project assembly base service extra
  local count=0
  while IFS= read -r line || [[ -n $line ]]; do
    line=${line%$'\r'}
    [[ -z $line ]] && continue
    read -r role project assembly base service extra <<<"$line"
    if [[ -z ${role:-} || -z ${project:-} || -z ${assembly:-} || -z ${base:-} || -z ${service:-} || -n ${extra:-} ]]; then
      echo "zła linia obrazu" >&2
      exit 1
    fi
    if [[ ! $role =~ ^[a-z][a-z0-9-]*$ || ! $service =~ ^[a-z][a-z0-9-]*$ ]]; then
      echo "zła nazwa obrazu" >&2
      exit 1
    fi
    if [[ ! $project =~ ^[A-Za-z0-9.]+$ || ! $assembly =~ ^[A-Za-z0-9.]+\.dll$ ]]; then
      echo "zła nazwa projektu" >&2
      exit 1
    fi
    if [[ ! $base =~ ^mcr\.microsoft\.com/dotnet/(aspnet|runtime):[0-9]+\.[0-9]+\.[0-9]+$ ]]; then
      echo "zły obraz bazowy" >&2
      exit 1
    fi
    if [[ $role == api && $base != mcr.microsoft.com/dotnet/aspnet:* ]]; then
      echo "api nie jest na aspnet" >&2
      exit 1
    fi
    if [[ $role != api && $base != mcr.microsoft.com/dotnet/runtime:* ]]; then
      if [[ $service != identity-relay || $base != mcr.microsoft.com/dotnet/aspnet:* ]]; then
        echo "worker nie jest na runtime" >&2
        exit 1
      fi
    fi
    count=$((count + 1))
  done <"$path"
  if [[ $count -eq 0 ]]; then
    echo "pusta lista obrazów" >&2
    exit 1
  fi
}

if [[ $# -lt 1 || $# -gt 2 ]]; then
  usage
fi

tag=$1
if [[ $# -eq 2 ]]; then
  root=$(cd -- "$2" && pwd)
else
  root=$(cd -- "$(dirname -- "$0")/../.." && pwd)
fi

pattern='^(identity|news|learning|cv|contact|gateway|web|mobile)-v[0-9]+\.[0-9]+\.[0-9]+$'
if [[ ! $tag =~ $pattern ]]; then
  echo "zły tag: ${tag}" >&2
  exit 1
fi

component=${tag%%-v*}
file=$root/.github/deploy-components.txt
if [[ ! -f $file ]]; then
  echo "brak .github/deploy-components.txt" >&2
  exit 1
fi

declare -A seen=()
matches=()
while IFS= read -r line || [[ -n $line ]]; do
  line=${line%$'\r'}
  [[ -z $line ]] && continue
  read -r name project assembly extra <<<"$line"
  if [[ -z ${name:-} || -z ${project:-} || -z ${assembly:-} || -n ${extra:-} ]]; then
    echo "zła linia komponentu" >&2
    exit 1
  fi
  if [[ ! $name =~ ^(identity|news|learning|cv|contact|gateway|web|mobile)$ ]]; then
    echo "komponent spoza słownika: ${name}" >&2
    exit 1
  fi
  if [[ $name == web ]]; then
    if [[ $project != web || $assembly != spa ]]; then
      echo "zła nazwa obrazu: ${name}" >&2
      exit 1
    fi
  elif [[ ! $project =~ ^[A-Za-z0-9.]+$ || ! $assembly =~ ^[A-Za-z0-9.]+\.dll$ ]]; then
    echo "zła nazwa obrazu: ${name}" >&2
    exit 1
  fi
  id="${name} ${project}"
  if [[ -n ${seen[$id]:-} ]]; then
    echo "powtórzony komponent: ${name}" >&2
    exit 1
  fi
  seen[$id]=1
  if [[ $name == "$component" ]]; then
    matches+=("$line")
  fi
done <"$file"

images=$root/deploy/components/${component}.txt
if [[ ${#matches[@]} -eq 0 ]]; then
  if [[ -f $images ]]; then
    echo "plik obrazów bez wpisu komponentu: ${component}" >&2
    exit 1
  fi
  printf '%s\n' "component has no image yet"
  exit 0
fi

if [[ -f $images ]]; then
  validate_images "$images"
  listed=$(printf '%s\n' "${matches[@]}" | awk '{ print $2 }' | LC_ALL=C sort | tr '\n' ' ' | sed 's/[[:space:]]*$//')
  from_file=$(awk 'NF { print $2 }' "$images" | LC_ALL=C sort | tr '\n' ' ' | sed 's/[[:space:]]*$//')
  if [[ $listed != "$from_file" ]]; then
    echo "lista projektów nie zgadza się z ${images}" >&2
    exit 1
  fi
elif [[ ${#matches[@]} -gt 1 ]]; then
  echo "komponent ${component} ma wiele projektów bez pliku" >&2
  exit 1
fi

printf '%s\n' "${matches[@]}"
