#!/usr/bin/env bash
set -euo pipefail
ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
PASS=0
FAIL=0

run() {
  local name="$1"; shift
  if "$@" >/tmp/test_out.txt 2>&1; then
    echo "[PASS] $name"
    PASS=$((PASS+1))
  else
    echo "[FAIL] $name"
    echo "--- output ---"
    tail -40 /tmp/test_out.txt || true
    FAIL=$((FAIL+1))
  fi
}

run "python syntax" python3 -m py_compile "$ROOT/mac/cmadrid_notificaciones.py"
run "python help" python3 "$ROOT/mac/cmadrid_notificaciones.py" --help
run "python listar" python3 "$ROOT/mac/cmadrid_notificaciones.py" listar-certificados --dir /nonexistent

# export for clave returns exit 2 by design (interactive flow required) but must create JSON
name="python export clave"
if python3 "$ROOT/mac/cmadrid_notificaciones.py" exportar --metodo cl@ve-permanente --salida /tmp/cmadrid_test_out.json >/tmp/test_out.txt 2>&1; then
  echo "[PASS] $name"
  PASS=$((PASS+1))
else
  code=$?
  if [ "$code" -eq 2 ] && [ -f /tmp/cmadrid_test_out.json ]; then
    echo "[PASS] $name (expected exit 2)"
    PASS=$((PASS+1))
  else
    echo "[FAIL] $name (exit $code)"
    tail -40 /tmp/test_out.txt || true
    FAIL=$((FAIL+1))
  fi
fi

run "python export json exists" test -f /tmp/cmadrid_test_out.json
run "dotnet build" dotnet build "$ROOT/windows-dotnet/ComunidadMadridNotificaciones.csproj" -c Release
run "dotnet help" dotnet run --project "$ROOT/windows-dotnet/ComunidadMadridNotificaciones.csproj" -c Release -- --help
run "dotnet listar" dotnet run --project "$ROOT/windows-dotnet/ComunidadMadridNotificaciones.csproj" -c Release -- listar-certificados

echo "===="
echo "Passed: $PASS  Failed: $FAIL"
if [ "$FAIL" -ne 0 ]; then exit 1; fi
