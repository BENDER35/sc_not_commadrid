# Android (Kotlin) - Comunidad de Madrid Notificaciones

Esta carpeta contiene una app Android (Kotlin) mínima para:
- Abrir la sede de notificaciones de la Comunidad de Madrid.
- Seleccionar método de acceso (certificado/DNIe, Cl@ve PIN, Cl@ve Permanente).
- Comprobar acceso con certificado cliente (PKCS#12) usando mTLS.

## Compilación
Abrir `android/` en Android Studio (Giraffe+), sincronizar Gradle y ejecutar.

## Notas
- Cl@ve PIN/Permanente se completa en el navegador/WebView mediante el flujo oficial.
- Para certificado/DNIe, importe un `.p12/.pfx` válido (FNMT/Camerfirma) o use el certificado instalado según soporte del dispositivo.
