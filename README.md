# sc_not_commadrid

Herramienta/script multiplataforma para gestionar y comprobar el acceso a **notificaciones electrónicas** y trámites relacionados de la **Comunidad de Madrid**.

Incluye versiones para:
- **Windows (.NET / C#)**: `windows-dotnet/` (CLI `cmadrid-notificaciones`)
- **macOS (Python)**: `mac/cmadrid_notificaciones.py`
- **iOS (SwiftUI)**: `ios/CMadridNotificaciones/`
- **Android (Kotlin)**: `android/`

> Proyecto comunitario/no oficial. No afiliado a la Comunidad de Madrid.

## Funcionalidades
- Selección de método de acceso:
  - **Certificado digital** (FNMT, Camerfirma u otros admitidos)
  - **DNI electrónico (DNIe)**
  - **Cl@ve PIN**
  - **Cl@ve Permanente**
- Apertura del portal oficial de notificaciones/carpeta.
- Comprobación de acceso por **mTLS** con certificado (`.p12/.pfx`) en las versiones CLI/móvil.
- Exportación de resultado a JSON.
- Configuración local de preferencias (sin guardar contraseñas).

## Estructura
```text
windows-dotnet/   # CLI .NET (Windows/Linux/macOS con .NET)
mac/              # Script Python para macOS (también usable en Linux)
ios/              # App SwiftUI
android/          # App Android Kotlin
docs/             # Guía didáctica y descripción de prestaciones (multilingüe)
scripts/          # Utilidades (mirror, empaquetado)
.github/workflows/# Mirror automático GitHub <-> GitLab
```

## Uso rápido (Windows / .NET)
```bash
cd windows-dotnet
dotnet build -c Release
dotnet run -- listar-certificados
dotnet run -- configurar --metodo cert --pfx C:\ruta\certificado.p12
dotnet run -- comprobar --pfx C:\ruta\certificado.p12
dotnet run -- abrir --metodo cl@ve-pin
dotnet run -- exportar --pfx C:\ruta\certificado.p12 --salida salida.json
```

## Uso rápido (macOS / Python)
```bash
python3 mac/cmadrid_notificaciones.py listar-certificados
python3 mac/cmadrid_notificaciones.py configurar --metodo cert --pfx ~/certificado.p12
python3 mac/cmadrid_notificaciones.py comprobar --pfx ~/certificado.p12
python3 mac/cmadrid_notificaciones.py abrir --metodo cl@ve-permanente
python3 mac/cmadrid_notificaciones.py exportar --pfx ~/certificado.p12 --salida salida.json
```

## Seguridad y privacidad
- **No almacena contraseñas** de certificados.
- La autenticación con Cl@ve se realiza en el **flujo oficial** (navegador/WebView).
- Para mTLS se usa el certificado proporcionado por el usuario.
- Revise el código antes de usarlo y ejecútelo en un equipo de confianza.

## Limitaciones reales
- La sede puede requerir pasos interactivos, redirecciones o selección adicional de certificado.
- Cl@ve PIN/Permanente no se automatiza por seguridad y por diseño del flujo oficial.
- La "comprobación" valida conectividad/autenticación mTLS y devuelve indicios; no descarga automáticamente todas las notificaciones (depende del servicio y sesión).
- DNIe en móvil/desktop depende de soporte de lector/middleware/certificado exportado.

## Documentación
- [Guía didáctica multilingüe](docs/GUIA_DIDACTICA.md)
- [Prestaciones y trámites de la Oficina de Empleo (multilingüe)](docs/OFICINA_EMPLEO_PRESTACIONES.md)

## Releases
Se incluyen artefactos en `dist/` (zip y paquetes por plataforma) mediante `scripts/package.sh`.

## Licencia
MIT (ver `LICENSE`).
