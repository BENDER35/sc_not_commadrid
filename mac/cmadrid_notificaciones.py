#!/usr/bin/env python3
"""
cmadrid-notificaciones (macOS / cross-platform Python)
Gestor de notificaciones electrónicas de la Comunidad de Madrid.

Soporta:
- Certificado digital (FNMT, Camerfirma, etc.) vía fichero P12/PFX
- DNI electrónico (DNIe) vía P12 exportado o lector compatible (mTLS con P12)
- Cl@ve PIN / Cl@ve Permanente (apertura del flujo oficial en navegador)

Uso:
  python3 cmadrid_notificaciones.py listar-certificados [--dir DIR]
  python3 cmadrid_notificaciones.py configurar --metodo cert --pfx /ruta/cert.p12
  python3 cmadrid_notificaciones.py abrir [--metodo cl@ve-pin] [--url /notificaciones-electronicas]
  python3 cmadrid_notificaciones.py comprobar --pfx /ruta/cert.p12 [--pfx-pass PASS]
  python3 cmadrid_notificaciones.py exportar --pfx /ruta/cert.p12 --salida salida.json

Notas:
- Para Cl@ve PIN/Permanente se usa el navegador (flujo oficial).
- No se almacenan contraseñas.
- Probado con Python 3.10+.
"""
from __future__ import annotations

import argparse
import getpass
import json
import os
import platform
import shutil
import ssl
import subprocess
import sys
import tempfile
import webbrowser
from dataclasses import dataclass, asdict
from datetime import datetime, timezone
from html.parser import HTMLParser
from pathlib import Path
from typing import Optional
from urllib import request, error, parse

BASE_URL = "https://sede.comunidad.madrid"
DEFAULT_PATH = "/notificaciones-electronicas"
STATE_DIR = Path.home() / ".cmadrid-notificaciones"
CONFIG_PATH = STATE_DIR / "config.json"
USER_AGENT = "cmadrid-notificaciones/1.0 (+https://github.com/BENDER35/sc_not_commadrid)"


def normalize_metodo(m: str) -> str:
    v = m.strip().lower()
    mapping = {
        "cert": "cert",
        "certificado": "cert",
        "dni": "dni",
        "dnie": "dni",
        "dni-e": "dni",
        "clave-pin": "cl@ve-pin",
        "cl@ve-pin": "cl@ve-pin",
        "clavepin": "cl@ve-pin",
        "clave-permanente": "cl@ve-permanente",
        "cl@ve-permanente": "cl@ve-permanente",
        "clavepermanente": "cl@ve-permanente",
    }
    if v not in mapping:
        raise SystemExit(f"Método no válido: {m}. Use cert|dni|cl@ve-pin|cl@ve-permanente")
    return mapping[v]


def load_config() -> dict:
    if CONFIG_PATH.exists():
        try:
            return json.loads(CONFIG_PATH.read_text(encoding="utf-8"))
        except Exception:
            return {}
    return {}


def save_config(cfg: dict) -> None:
    STATE_DIR.mkdir(parents=True, exist_ok=True)
    CONFIG_PATH.write_text(json.dumps(cfg, ensure_ascii=False, indent=2), encoding="utf-8")


def build_url(path: str) -> str:
    if path.startswith("http://") or path.startswith("https://"):
        return path
    if not path.startswith("/"):
        path = "/" + path
    return BASE_URL.rstrip("/") + path


class TitleParser(HTMLParser):
    def __init__(self) -> None:
        super().__init__()
        self.in_title = False
        self.title_parts: list[str] = []

    def handle_starttag(self, tag: str, attrs):
        if tag.lower() == "title":
            self.in_title = True

    def handle_endtag(self, tag: str):
        if tag.lower() == "title":
            self.in_title = False

    def handle_data(self, data: str):
        if self.in_title:
            self.title_parts.append(data)

    def title(self) -> str:
        return " ".join("".join(self.title_parts).split()).strip()


def extract_title(html: str) -> str:
    try:
        p = TitleParser()
        p.feed(html)
        return p.title()
    except Exception:
        return ""


def looks_authenticated(body: str, status: int) -> str:
    b = body.lower()
    if "cerrar sesi" in b or "mis notificaciones" in b or "mi carpeta" in b:
        return "posible/indicio"
    if status >= 200 and status < 400 and "notific" in b:
        return "no concluyente"
    return "no concluyente"


def find_pfx_files(directories: list[Path]) -> list[Path]:
    exts = {".p12", ".pfx"}
    found: list[Path] = []
    for d in directories:
        if not d.exists():
            continue
        for p in d.rglob("*"):
            if p.is_file() and p.suffix.lower() in exts:
                found.append(p)
    # dedupe
    seen = set()
    out = []
    for p in found:
        rp = str(p.resolve())
        if rp not in seen:
            seen.add(rp)
            out.append(p)
    return out


def list_certificates(args) -> int:
    dirs = []
    if args.dir:
        dirs.extend([Path(x) for x in args.dir])
    # common locations
    dirs.extend([Path.home() / "Downloads", Path.home() / "Documents", Path.home() / ".certs", Path.cwd()])
    # macOS keychain identities (best-effort)
    if platform.system() == "Darwin":
        print("=== Identidades en llavero macOS (security find-identity) ===")
        try:
            r = subprocess.run(["security", "find-identity", "-v", "-p", "codesigning"],
                               capture_output=True, text=True)
            out = (r.stdout or "").strip()
            print(out or "  (sin resultados de codesigning)")
            r2 = subprocess.run(["security", "find-identity", "-v"], capture_output=True, text=True)
            out2 = (r2.stdout or "").strip()
            print("\n--- Todas las identidades válidas ---")
            print(out2 or "  (ninguna)")
        except Exception as e:
            print(f"  No se pudo consultar el llavero: {e}")
        print()

    print("=== Ficheros de certificado (.p12/.pfx) encontrados ===")
    files = find_pfx_files(dirs)
    if not files:
        print("  (no se encontraron ficheros .p12/.pfx en ubicaciones comunes)")
        print("  Use --dir /ruta para buscar en otra carpeta.")
    else:
        for p in files[:100]:
            try:
                size = p.stat().st_size
                mtime = datetime.fromtimestamp(p.stat().st_mtime).strftime("%Y-%m-%d %H:%M")
                print(f"- {p}  ({size} bytes, modificado {mtime})")
            except Exception:
                print(f"- {p}")
        if len(files) > 100:
            print(f"  ... y {len(files)-100} más")
    print()
    print("Sugerencia: use --pfx /ruta/al/certificado.p12 con los comandos comprobar/exportar.")
    print("Para DNIe/Camerfirma/FNMT, exporte/seleccione el certificado en formato P12 cuando proceda.")
    return 0


def cmd_configurar(args) -> int:
    cfg = load_config()
    if args.metodo:
        cfg["metodo"] = normalize_metodo(args.metodo)
    if args.pfx:
        cfg["pfx"] = args.pfx
    if args.thumbprint:
        cfg["thumbprint"] = args.thumbprint
    if args.url:
        cfg["default_path"] = args.url
    if args.insecure:
        cfg["insecure"] = True
    if not any([args.metodo, args.pfx, args.thumbprint, args.url, args.insecure]):
        raise SystemExit("Nada que configurar. Use --metodo, --pfx, --thumbprint o --url.")
    save_config(cfg)
    print(f"Configuración guardada en: {CONFIG_PATH}")
    return 0


def cmd_abrir(args) -> int:
    cfg = load_config()
    metodo = normalize_metodo(args.metodo or cfg.get("metodo") or "cl@ve-permanente")
    url = build_url(args.url or cfg.get("default_path") or DEFAULT_PATH)
    print(f"Método seleccionado: {metodo}")
    print(f"Abriendo: {url}")
    opened = webbrowser.open(url)
    if not opened:
        print("No se pudo abrir el navegador automáticamente. Abra manualmente la URL.")
    if metodo in ("cl@ve-pin", "cl@ve-permanente"):
        print()
        print("Complete la autenticación en el navegador mediante " + metodo + ".")
        print("Si la sede solicita selección de método, elija " + metodo + ".")
    else:
        print()
        print("Si el navegador solicita certificado, seleccione su certificado/DNIe.")
        print("Para comprobación mTLS directa use: comprobar --pfx <cert.p12>")
    return 0


def build_ssl_context(pfx_path: Optional[str], pfx_pass: Optional[str], insecure: bool) -> ssl.SSLContext:
    # We need to use the PFX for client auth. Python's ssl doesn't load PFX directly.
    # We convert to temp PEM files using openssl if available.
    ctx = ssl.create_default_context()
    if insecure:
        ctx.check_hostname = False
        ctx.verify_mode = ssl.CERT_NONE
    if not pfx_path:
        return ctx

    openssl = shutil.which("openssl")
    if not openssl:
        raise SystemExit(
            "Se requiere 'openssl' para usar certificados P12/PFX en esta versión Python. "
            "Instale openssl o use la versión .NET en Windows."
        )

    pfx = Path(pfx_path)
    if not pfx.exists():
        raise SystemExit(f"No se encuentra el fichero PFX: {pfx}")

    if pfx_pass is None:
        pfx_pass = getpass.getpass("Contraseña del PFX (vacía si no tiene): ")

    tmpdir = Path(tempfile.mkdtemp(prefix="cmadrid-"))
    cert_pem = tmpdir / "cert.pem"
    key_pem = tmpdir / "key.pem"
    try:
        # extract cert
        cmd_cert = [openssl, "pkcs12", "-in", str(pfx), "-clcerts", "-nokeys", "-out", str(cert_pem),
                    "-passin", "pass:" + pfx_pass]
        # extract key
        cmd_key = [openssl, "pkcs12", "-in", str(pfx), "-nocerts", "-nodes", "-out", str(key_pem),
                   "-passin", "pass:" + pfx_pass]
        r1 = subprocess.run(cmd_cert, capture_output=True, text=True)
        if r1.returncode != 0:
            # try with legacy provider for older certs
            cmd_cert += ["-legacy"]
            r1 = subprocess.run(cmd_cert, capture_output=True, text=True)
        if r1.returncode != 0:
            raise SystemExit(f"No se pudo leer el certificado PFX: {r1.stderr.strip()}")

        r2 = subprocess.run(cmd_key, capture_output=True, text=True)
        if r2.returncode != 0:
            cmd_key += ["-legacy"]
            r2 = subprocess.run(cmd_key, capture_output=True, text=True)
        if r2.returncode != 0:
            raise SystemExit(f"No se pudo leer la clave privada del PFX: {r2.stderr.strip()}")

        ctx.load_cert_chain(certfile=str(cert_pem), keyfile=str(key_pem))
        return ctx
    finally:
        # Best-effort cleanup of temp key material
        for f in (cert_pem, key_pem):
            try:
                if f.exists():
                    f.write_text("")
                    f.unlink()
            except Exception:
                pass
        try:
            tmpdir.rmdir()
        except Exception:
            pass


def do_check(args) -> dict:
    cfg = load_config()
    metodo = normalize_metodo(args.metodo or cfg.get("metodo") or "cert")
    if metodo in ("cl@ve-pin", "cl@ve-permanente"):
        return {
            "ok": False,
            "metodo": metodo,
            "mensaje": "Cl@ve requiere flujo interactivo en navegador. Use 'abrir'.",
            "url": build_url(args.url or cfg.get("default_path") or DEFAULT_PATH),
            "timestamp": datetime.now(timezone.utc).isoformat(),
        }

    pfx = args.pfx or cfg.get("pfx")
    if not pfx:
        raise SystemExit("Indique --pfx /ruta/certificado.p12 (o configure con 'configurar --pfx ...').")
    url = build_url(args.url or cfg.get("default_path") or DEFAULT_PATH)
    insecure = bool(args.insecure or cfg.get("insecure"))

    ctx = build_ssl_context(pfx, args.pfx_pass, insecure)
    req = request.Request(url, headers={"User-Agent": USER_AGENT, "Accept": "text/html,application/xhtml+xml,application/json;q=0.9,*/*;q=0.8"})
    status = 0
    reason = ""
    body = ""
    final_url = url
    server = ""
    try:
        with request.urlopen(req, context=ctx, timeout=30) as resp:
            status = resp.status
            reason = resp.reason or ""
            final_url = resp.geturl()
            server = resp.headers.get("Server", "")
            raw = resp.read(1024 * 1024)
            body = raw.decode("utf-8", errors="replace")
    except error.HTTPError as e:
        status = e.code
        reason = e.reason or ""
        server = e.headers.get("Server", "") if e.headers else ""
        try:
            body = e.read(1024 * 1024).decode("utf-8", errors="replace")
        except Exception:
            body = ""
        final_url = getattr(e, "url", url)
    except Exception as e:
        return {
            "ok": False,
            "metodo": metodo,
            "url": url,
            "error": str(e),
            "timestamp": datetime.now(timezone.utc).isoformat(),
        }

    title = extract_title(body)
    return {
        "ok": 200 <= status < 400,
        "url": url,
        "finalUrl": final_url,
        "metodo": metodo,
        "statusCode": status,
        "reason": reason,
        "title": title,
        "server": server,
        "bodyLength": len(body),
        "looksAuthenticated": looks_authenticated(body, status),
        "timestamp": datetime.now(timezone.utc).isoformat(),
        "note": "La sede puede devolver una página genérica aunque la conexión mTLS sea correcta. Revise 401/403."
    }


def cmd_comprobar(args) -> int:
    result = do_check(args)
    print()
    print("=== Resultado ===")
    for k in ["url", "finalUrl", "metodo", "statusCode", "reason", "title", "server", "bodyLength", "looksAuthenticated", "timestamp", "note", "mensaje", "error"]:
        if k in result:
            print(f"{k}: {result[k]}")
    return 0 if result.get("ok") else (2 if result.get("metodo", "").startswith("cl@ve") else 3)


def cmd_exportar(args) -> int:
    result = do_check(args)
    salida = args.salida or "notificaciones.json"
    Path(salida).write_text(json.dumps(result, ensure_ascii=False, indent=2), encoding="utf-8")
    print(f"Exportado: {Path(salida).resolve()}")
    return 0 if result.get("ok") else (2 if result.get("metodo", "").startswith("cl@ve") else 3)


def build_parser() -> argparse.ArgumentParser:
    p = argparse.ArgumentParser(prog="cmadrid-notificaciones", description="Gestor de notificaciones de la Comunidad de Madrid (macOS/Python)")
    sub = p.add_subparsers(dest="cmd", required=True)

    p_list = sub.add_parser("listar-certificados", help="Lista certificados/identidades")
    p_list.add_argument("--dir", action="append", help="Directorio adicional donde buscar .p12/.pfx")
    p_list.set_defaults(func=list_certificates)

    p_cfg = sub.add_parser("configurar", help="Guarda configuración por defecto")
    p_cfg.add_argument("--metodo")
    p_cfg.add_argument("--pfx")
    p_cfg.add_argument("--thumbprint")
    p_cfg.add_argument("--url")
    p_cfg.add_argument("--insecure", action="store_true")
    p_cfg.set_defaults(func=cmd_configurar)

    p_open = sub.add_parser("abrir", help="Abre el portal en el navegador")
    p_open.add_argument("--metodo")
    p_open.add_argument("--url")
    p_open.set_defaults(func=cmd_abrir)

    p_chk = sub.add_parser("comprobar", help="Comprueba acceso por mTLS con PFX")
    p_chk.add_argument("--metodo")
    p_chk.add_argument("--pfx")
    p_chk.add_argument("--pfx-pass")
    p_chk.add_argument("--url")
    p_chk.add_argument("--insecure", action="store_true")
    p_chk.set_defaults(func=cmd_comprobar)

    p_exp = sub.add_parser("exportar", help="Exporta resultado a JSON")
    p_exp.add_argument("--metodo")
    p_exp.add_argument("--pfx")
    p_exp.add_argument("--pfx-pass")
    p_exp.add_argument("--url")
    p_exp.add_argument("--salida")
    p_exp.add_argument("--insecure", action="store_true")
    p_exp.set_defaults(func=cmd_exportar)

    return p


def main() -> int:
    parser = build_parser()
    args = parser.parse_args()
    return args.func(args)


if __name__ == "__main__":
    try:
        raise SystemExit(main())
    except KeyboardInterrupt:
        print("\nInterrumpido.")
        raise SystemExit(130)
