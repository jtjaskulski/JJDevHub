#!/usr/bin/env bash
set -euo pipefail

root=$(cd -- "$(dirname -- "$0")/../.." && pwd)
component_sh=$root/.github/scripts/deploy-component.sh
matrix_sh=$root/.github/scripts/deploy-matrix.sh
version_sh=$root/.github/scripts/set-service-version.sh
verify_sh=$root/.github/scripts/verify-attestation.sh
workflow=$root/.github/workflows/deploy.yml
versions=$root/.github/workflows/versions.yml

fail() {
  echo "$1" >&2
  if [[ $# -gt 1 ]]; then
    printf '%s\n' "$2" >&2
  fi
  exit 1
}

dirs=()
cleanup() {
  if [[ ${#dirs[@]} -gt 0 ]]; then
    rm -rf -- "${dirs[@]}"
  fi
}
trap cleanup EXIT

run_script() {
  local expected=$1
  shift
  set +e
  log=$(bash "$@" 2>&1)
  code=$?
  set -e
  if [[ $code -ne $expected ]]; then
    fail "oczekiwano ${expected}, jest ${code}" "$log"
  fi
}

expect_out() {
  local expected=$1
  shift
  local actual code
  set +e
  actual=$(bash "$@" 2>&1)
  code=$?
  set -e
  if [[ $code -ne 0 ]]; then
    fail "oczekiwano kodu 0, jest ${code}" "$actual"
  fi
  if [[ $actual != "$expected" ]]; then
    fail "oczekiwano [${expected}], jest [${actual}]"
  fi
}

expect_out 'web web spa' "$component_sh" web-v0.1.0 "$root"
expect_out 'gateway JJDevHub.Gateway JJDevHub.Gateway.dll' "$component_sh" gateway-v0.1.0 "$root"
expect_out $'identity Identity.Api Identity.Api.dll\nidentity Identity.Relay Identity.Relay.dll' "$component_sh" identity-v0.1.0 "$root"
expect_out $'news News.Api News.Api.dll\nnews News.Relay News.Relay.dll\nnews News.Projector News.Projector.dll' "$component_sh" news-v0.1.0 "$root"
expect_out $'learning Learning.Api Learning.Api.dll\nlearning Learning.Relay Learning.Relay.dll\nlearning Learning.Projector Learning.Projector.dll' "$component_sh" learning-v0.1.0 "$root"
expect_out $'cv Cv.Api Cv.Api.dll\ncv Cv.Relay Cv.Relay.dll\ncv Cv.Projector Cv.Projector.dll' "$component_sh" cv-v0.1.0 "$root"
expect_out $'contact Contact.Api Contact.Api.dll\ncontact Contact.Relay Contact.Relay.dll\ncontact Contact.Projector Contact.Projector.dll\ncontact Contact.Push Contact.Push.dll' "$component_sh" contact-v0.1.0 "$root"
if ! grep -qx 'api Learning.Api Learning.Api.dll mcr.microsoft.com/dotnet/aspnet:10.0.16 learning' "$root/deploy/components/learning.txt"; then
  fail "api nie jest na aspnet"
fi
if ! grep -qx 'relay Learning.Relay Learning.Relay.dll mcr.microsoft.com/dotnet/runtime:10.0.16 learning-relay' "$root/deploy/components/learning.txt"; then
  fail "relay nie jest na runtime"
fi
if ! grep -qx 'projector Learning.Projector Learning.Projector.dll mcr.microsoft.com/dotnet/runtime:10.0.16 learning-projector' "$root/deploy/components/learning.txt"; then
  fail "projektor nie jest na runtime"
fi
if ! grep -qx 'api Cv.Api Cv.Api.dll mcr.microsoft.com/dotnet/aspnet:10.0.16 cv' "$root/deploy/components/cv.txt"; then
  fail "cv api nie jest na aspnet"
fi
if ! grep -qx 'relay Cv.Relay Cv.Relay.dll mcr.microsoft.com/dotnet/runtime:10.0.16 cv-relay' "$root/deploy/components/cv.txt"; then
  fail "cv relay nie jest na runtime"
fi
if ! grep -qx 'projector Cv.Projector Cv.Projector.dll mcr.microsoft.com/dotnet/runtime:10.0.16 cv-projector' "$root/deploy/components/cv.txt"; then
  fail "cv projektor nie jest na runtime"
fi
if ! grep -qx 'api News.Api News.Api.dll mcr.microsoft.com/dotnet/aspnet:10.0.16 news' "$root/deploy/components/news.txt"; then
  fail "news api nie jest na aspnet"
fi
if ! grep -qx 'api Identity.Api Identity.Api.dll mcr.microsoft.com/dotnet/aspnet:10.0.16 identity' "$root/deploy/components/identity.txt"; then
  fail "identity api nie jest na aspnet"
fi
if ! grep -qx 'relay Identity.Relay Identity.Relay.dll mcr.microsoft.com/dotnet/aspnet:10.0.16 identity-relay' "$root/deploy/components/identity.txt"; then
  fail "identity relay nie jest na aspnet"
fi
if ! grep -qx 'api Contact.Api Contact.Api.dll mcr.microsoft.com/dotnet/aspnet:10.0.16 contact' "$root/deploy/components/contact.txt"; then
  fail "contact api nie jest na aspnet"
fi
if ! grep -qx 'push Contact.Push Contact.Push.dll mcr.microsoft.com/dotnet/runtime:10.0.16 contact-push' "$root/deploy/components/contact.txt"; then
  fail "contact push nie jest na runtime"
fi
cv_matrix=$(bash "$matrix_sh" cv "$root/deploy/components/cv.txt")
if [[ $cv_matrix != *'"image":"jjdevhub-cv-api"'* || $cv_matrix != *'"image":"jjdevhub-cv-relay"'* || $cv_matrix != *'"image":"jjdevhub-cv-projector"'* ]]; then
  fail "macierz cv ma złą nazwę obrazu" "$cv_matrix"
fi
news_matrix=$(bash "$matrix_sh" news "$root/deploy/components/news.txt")
if [[ $news_matrix != *'"image":"jjdevhub-news"'* || $news_matrix != *'"image":"jjdevhub-news-relay"'* || $news_matrix != *'"image":"jjdevhub-news-projector"'* ]]; then
  fail "macierz news ma złą nazwę obrazu" "$news_matrix"
fi
identity_matrix=$(bash "$matrix_sh" identity "$root/deploy/components/identity.txt")
if [[ $identity_matrix != *'"image":"jjdevhub-identity"'* || $identity_matrix != *'"image":"jjdevhub-identity-relay"'* ]]; then
  fail "macierz identity ma złą nazwę obrazu" "$identity_matrix"
fi
if [[ $identity_matrix != *'"base":"mcr.microsoft.com/dotnet/aspnet:10.0.16"'*'"service":"identity-relay"'* && $identity_matrix != *'"service":"identity-relay"'*'"base":"mcr.microsoft.com/dotnet/aspnet:10.0.16"'* ]]; then
  fail "macierz identity-relay nie jest na aspnet" "$identity_matrix"
fi
contact_matrix=$(bash "$matrix_sh" contact "$root/deploy/components/contact.txt")
if [[ $contact_matrix != *'"image":"jjdevhub-contact"'* || $contact_matrix != *'"image":"jjdevhub-contact-relay"'* || $contact_matrix != *'"image":"jjdevhub-contact-projector"'* || $contact_matrix != *'"image":"jjdevhub-contact-push"'* ]]; then
  fail "macierz contact ma złą nazwę obrazu" "$contact_matrix"
fi
if [[ $cv_matrix != *'"service":"cv"'* || $cv_matrix != *'"service":"cv-relay"'* || $cv_matrix != *'"service":"cv-projector"'* ]]; then
  fail "macierz cv ma złą nazwę usługi" "$cv_matrix"
fi
run_script 1 "$component_sh" nope-v1.0.0 "$root"
run_script 1 "$component_sh" gateway-v1 "$root"
run_script 1 "$component_sh" gateway-latest "$root"

empty=$(mktemp -d)
dirs+=("$empty")
mkdir -p "$empty/.github"
: >"$empty/.github/deploy-components.txt"
expect_out 'component has no image yet' "$component_sh" gateway-v0.1.0 "$empty"

bad_line=$(mktemp -d)
dirs+=("$bad_line")
mkdir -p "$bad_line/.github"
printf '%s\n' 'gateway JJDevHub.Gateway' >"$bad_line/.github/deploy-components.txt"
run_script 1 "$component_sh" gateway-v0.1.0 "$bad_line"

duplicate=$(mktemp -d)
dirs+=("$duplicate")
mkdir -p "$duplicate/.github"
printf '%s\n' 'gateway JJDevHub.Gateway JJDevHub.Gateway.dll' 'gateway JJDevHub.Gateway JJDevHub.Gateway.dll' >"$duplicate/.github/deploy-components.txt"
run_script 1 "$component_sh" gateway-v0.1.0 "$duplicate"

multi=$(mktemp -d)
dirs+=("$multi")
mkdir -p "$multi/.github"
printf '%s\n' 'learning Learning.Api Learning.Api.dll' 'learning Learning.Relay Learning.Relay.dll' >"$multi/.github/deploy-components.txt"
run_script 1 "$component_sh" learning-v0.1.0 "$multi"

env_file=$(mktemp)
printf '%s\n' 'OTHER=kept' 'SERVICE_VERSION=old' >"$env_file"
stdout=$(bash "$version_sh" "$env_file" gateway-v0.2.0 2>"${env_file}.err")
if [[ -n $stdout ]]; then
  fail "skrypt wersji wypisał plik" "$stdout"
fi
if [[ -s ${env_file}.err ]]; then
  fail "skrypt wersji wypisał błąd" "$(cat "${env_file}.err")"
fi
if ! grep -qx 'OTHER=kept' "$env_file"; then
  fail "skrypt wersji usunął inną zmienną"
fi
if ! grep -qx 'SERVICE_VERSION=gateway-v0.2.0' "$env_file"; then
  fail "skrypt wersji nie zapisał tagu"
fi
if grep -q 'old' "$env_file"; then
  fail "skrypt wersji zostawił poprzedni tag"
fi
mode=$(stat -c '%a' "$env_file")
if [[ $mode != 600 ]]; then
  fail "plik env ma tryb ${mode}"
fi
run_script 1 "$version_sh" "$env_file" gateway-latest
rm -f "$env_file" "${env_file}.err"

python3 - "$workflow" "$versions" "$root/src/apphost/JJDevHub.AppHost/appsettings.json" <<'PY'
import pathlib
import sys

workflow = pathlib.Path(sys.argv[1]).read_text(encoding="utf-8")
versions = pathlib.Path(sys.argv[2]).read_text(encoding="utf-8")
apphost = pathlib.Path(sys.argv[3]).read_text(encoding="utf-8")

def die(message):
    raise SystemExit(message)

if "pull_request" in workflow:
    die("deploy.yml ma pull_request")
if ":latest" in workflow:
    die("deploy.yml ma latest")
if "workflow_run" in workflow:
    die("deploy.yml ma workflow_run")
if "cancel-in-progress: false" not in workflow:
    die("cancel-in-progress nie jest wyłączone")
if "cancel-in-progress: true" in workflow:
    die("cancel-in-progress jest włączone")
if "environment: production" not in workflow:
    die("brak environment production")
if "push-to-registry: true" not in workflow:
    die("atestacja nie jedzie do rejestru")
if "docker push" not in workflow:
    die("brak docker push")
if 'if docker push "$ref"' not in workflow:
    die("push do GHCR nie jest ponawiany")
if "--no-build" not in workflow:
    die("deploy buduje obraz")
if "cat /etc/jjdevhub/compose.env" in workflow or "compose.env |" in workflow:
    die("workflow drukuje compose.env")

publish = workflow.split("  deploy:\n", 1)[0]
deploy = workflow.split("  deploy:\n", 1)[1]
if "self-hosted" in publish:
    die("publish stoi na runnerze maszyny")
if "runs-on: ubuntu-latest" not in publish:
    die("publish nie jest na ubuntu-latest")
if "runs-on: [self-hosted, jjdevhub]" not in deploy:
    die("deploy nie jest na runnerze jjdevhub")
if "needs: [publish, image]" not in deploy and "needs: publish" not in deploy:
    die("deploy nie czeka na publish")
if "strategy:" not in workflow:
    die("deploy.yml nie ma macierzy")
if "fromJson" not in workflow:
    die("macierz nie jest z pliku")
if "deploy/components/" not in workflow:
    die("macierz nie czyta pliku komponentu")
for permission in ("contents: read", "packages: write", "id-token: write", "attestations: write"):
    if permission not in publish:
        die(f"publish nie ma uprawnienia {permission}")
for permission in ("contents: read", "packages: read", "id-token: write", "attestations: read"):
    if permission not in deploy:
        die(f"deploy nie ma uprawnienia {permission}")
if "packages: write" in deploy.split("permissions:", 1)[1].split("env:", 1)[0]:
    die("deploy ma zapis pakietów")
if "/packages/container/" not in workflow:
    die("brak GET pakietu")
if "/visibility" in workflow:
    die("workflow ustawia widoczność")
if "visibility=public" in workflow:
    die("workflow ustawia visibility=public")

if "uses: ./.github/workflows/deploy.yml" not in versions:
    die("versions.yml nie woła deployu")
if "workflow_run" in versions:
    die("versions.yml ma workflow_run")
if "bash tests/ci/deploy.sh" not in versions:
    die("suchy przebieg deployu nie jest w release-tags")
if "brak sprawdzenia zdrowia" in workflow:
    die("deploy.yml nie sprawdza zdrowia komponentu")
if "identity|news|learning|cv|contact" not in workflow:
    die("deploy.yml nie sprawdza wersji usług")
if "Aspire.Cli --version 17.0.2" not in workflow:
    die("deploy.yml nie instaluje Aspire.Cli 17.0.2")
if "Aspire.Cli --version 13.6.5" in workflow:
    die("deploy.yml zostawia Aspire.Cli 13.6.5")
if 'if [[ ! $TAG =~ ^(identity|news|learning|cv|contact|gateway|web|mobile)-v[0-9]+\\.[0-9]+\\.[0-9]+$ ]]; then' not in workflow:
    die("deploy.yml nie sprawdza tagu przed checkoutem")
if "pole ${COMPONENT} nie jest tagiem" not in workflow:
    die("deploy.yml nie ponawia sprawdzenia wersji")
if "group: deploy-production" not in workflow:
    die("deploy.yml nie kolejkuje produkcji")
if "jjdevhub-cv-api:dev" not in apphost:
    die("macierz cv nie zgadza się z AppHostem")
if "jjdevhub-news:dev" not in apphost:
    die("macierz news nie zgadza się z AppHostem")
if "jjdevhub-identity:dev" not in apphost:
    die("macierz identity nie zgadza się z AppHostem")
if "identity-migrate" not in apphost:
    die("AppHost nie ma identity-migrate")
if "identity-migrate" not in workflow:
    die("deploy.yml nie składa overlay identity-migrate")
if "pattern: digest-*" in workflow:
    die("deploy.yml ściąga digesty wszystkich komponentów")
if "pattern: digest-${{ env.COMPONENT }}*" not in workflow:
    die("deploy.yml nie ogranicza digestów do komponentu")
if "digest spoza komponentu" not in workflow:
    die("deploy.yml nie odrzuca digestu innego komponentu")
if "jjdevhub-contact:dev" not in apphost:
    die("macierz contact nie zgadza się z AppHostem")
if "jjdevhub-web:dev" not in apphost:
    die("macierz web nie zgadza się z AppHostem")
if "web)" not in workflow:
    die("deploy.yml nie sprawdza zdrowia webu")
if "bundle webu woła localhost" not in workflow:
    die("deploy.yml nie sprawdza bundla webu")
if "/var/lib/jjdevhub/*.image.yml" not in workflow:
    die("deploy.yml nie składa overlayów wszystkich komponentów")
if '-f "/var/lib/jjdevhub/${COMPONENT}.image.yml"' in workflow:
    die("deploy.yml składa tylko overlay bieżącego komponentu")
PY

zero=$(printf 'sha256:%064d' 0)
run_script 1 "$verify_sh" jtjaskulski gateway "$zero"
if [[ $log == *'brak gh'* || $log == *'użycie:'* || -z $log ]]; then
  fail "weryfikacja nie użyła narzędzia atestacji" "$log"
fi
run_script 2 "$verify_sh" jtjaskulski gateway not-a-digest
