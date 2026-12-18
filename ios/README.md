# iOS (SwiftUI) - Comunidad de Madrid Notificaciones

Esta carpeta contiene una app iOS (SwiftUI) mínima para:
- Abrir la sede de notificaciones de la Comunidad de Madrid.
- Elegir método de acceso (certificado/DNIe, Cl@ve PIN, Cl@ve Permanente).
- Comprobar acceso con certificado cliente (PKCS#12) usando mTLS.

## Compilación
Abrir `ios/CMadridNotificaciones/CMadridNotificaciones.xcodeproj` o crear un proyecto en Xcode y copiar los ficheros `Sources/`.

## Notas
- Cl@ve PIN/Permanente se realiza en Safari/WebView mediante flujo oficial.
- Para certificado/DNIe, importe un `.p12/.pfx` y proporcione la contraseña.
