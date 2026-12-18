# Guía didáctica / Didactic guide (multilingüe)

Esta guía explica cómo usar el proyecto para acceder a notificaciones de la Comunidad de Madrid.

---

## Español (ES)

### ¿Qué hace esta herramienta?
Permite abrir y comprobar el acceso al buzón de notificaciones electrónicas de la Comunidad de Madrid usando:
- Certificado digital (FNMT, Camerfirma u otros admitidos)
- DNI electrónico (DNIe)
- Cl@ve PIN
- Cl@ve Permanente

### Antes de empezar
1. Ten tu método de acceso listo.
2. Si usas certificado, localiza tu fichero `.p12/.pfx` y su contraseña (o tenlo instalado en Windows).
3. Si usas DNIe, necesitas lector y drivers/middleware (o un certificado exportado compatible).
4. Para Cl@ve PIN/Permanente, necesitarás completar el acceso en el navegador.

### Windows (.NET)
1. Instala .NET SDK 10+ (o compatible).
2. Abre PowerShell en `windows-dotnet`.
3. Ejecuta:
   - `dotnet run -- listar-certificados`
   - `dotnet run -- comprobar --pfx C:\ruta\cert.p12`
   - `dotnet run -- abrir --metodo cl@ve-pin`

### macOS (Python)
1. Asegúrate de tener Python 3 y `openssl`.
2. Ejecuta:
   - `python3 mac/cmadrid_notificaciones.py listar-certificados`
   - `python3 mac/cmadrid_notificaciones.py comprobar --pfx ~/cert.p12`
   - `python3 mac/cmadrid_notificaciones.py abrir --metodo cl@ve-permanente`

### iOS / Android
- Abre el proyecto en Xcode/Android Studio.
- Selecciona método, importa el certificado si procede y pulsa "Comprobar" o "Abrir".

### Problemas comunes
- **401/403**: certificado no aceptado, caducado o no corresponde al trámite.
- **Error al leer PFX**: contraseña incorrecta o formato no válido.
- **Cl@ve**: requiere completar el proceso en navegador.

---

## English (EN)

### What this tool does
It helps you open and check access to the Community of Madrid electronic notifications mailbox using:
- Digital certificate (FNMT, Camerfirma, or other accepted ones)
- Electronic ID (DNIe)
- Cl@ve PIN
- Cl@ve Permanente

### Before you start
1. Have your access method ready.
2. For certificate access, locate your `.p12/.pfx` file and password (or install it on Windows).
3. For DNIe, you need a card reader and middleware (or a compatible exported certificate).
4. For Cl@ve PIN/Permanente, you will complete login in the browser.

### Windows (.NET)
- `dotnet run -- listar-certificados`
- `dotnet run -- comprobar --pfx C:\path\cert.p12`
- `dotnet run -- abrir --metodo cl@ve-pin`

### macOS (Python)
- `python3 mac/cmadrid_notificaciones.py listar-certificados`
- `python3 mac/cmadrid_notificaciones.py comprobar --pfx ~/cert.p12`
- `python3 mac/cmadrid_notificaciones.py abrir --metodo cl@ve-permanente`

### Common issues
- **401/403**: wrong/expired certificate or not authorized.
- **PFX read error**: wrong password or invalid file.
- **Cl@ve**: must be completed in the browser.

---

## Asturianu / Bable (AST)

### Qué fai esta ferramienta
Permite abrir y comprobar l'accesu al buzón de notificaciones electróniques de la Comunidá de Madrid con:
- Certificáu dixital (FNMT, Camerfirma u otros almitíos)
- DNI electrónicu (DNIe)
- Cl@ve PIN
- Cl@ve Permanente

### Enantes d'entamar
1. Ten preparáu'l to métodu d'accesu.
2. Si uses certificáu, alcuentra'l `.p12/.pfx` y la contraseña.
3. Si uses DNIe, precises llector y controladores.
4. Pa Cl@ve, vas completar l'accesu nel navegador.

### Comandos
- Windows: `dotnet run -- comprobar --pfx C:\ruta\cert.p12`
- macOS: `python3 mac/cmadrid_notificaciones.py comprobar --pfx ~/cert.p12`

---

## Andalûh / Andaluz (AND)

### ¿Qué hase esta herramienta?
Te deja abrî y comprobâ el aççeso ar buzón de notificaçionê eletrónica de la Comunidá de Madrî usando:
- Çertificao dihitâ (FNMT, Camerfirma u otrô âmmiîtîh)
- DNI eletrónico (DNIe)
- Cl@ve PIN
- Cl@ve Permanente

### Ante de empegâ
1. Ten a mano tu método de aççeso.
2. Si usâ çertificao, localîça er fichero `.p12/.pfx` y la contraseña.
3. Si usâ DNIe, neçesitâ lêttô y drivers.
4. Con Cl@ve, termina er proçeso en er navegadô.

### Comandos
- Windows: `dotnet run -- abrir --metodo cl@ve-pin`
- macOS: `python3 mac/cmadrid_notificaciones.py abrir --metodo cl@ve-permanente`

---

## Valencià (VAL)

### Què fa esta eina?
Permet obrir i comprovar l'accés al bústia de notificacions electròniques de la Comunitat de Madrid amb:
- Certificat digital (FNMT, Camerfirma o altres admesos)
- DNI electrònic (DNIe)
- Cl@ve PIN
- Cl@ve Permanent

### Abans de començar
1. Tin preparat el teu mètode d'accés.
2. Si uses certificat, localitza el `.p12/.pfx` i la contrasenya.
3. Si uses DNIe, necessites lector i controladors.
4. Amb Cl@ve, completaràs l'accés al navegador.

### Comandaments
- Windows: `dotnet run -- comprobar --pfx C:\ruta\cert.p12`
- macOS: `python3 mac/cmadrid_notificaciones.py comprobar --pfx ~/cert.p12`

---

## Euskara (EU)

### Zer egiten du tresna honek?
Madrilgo Erkidegoko jakinarazpen elektronikoen sarrerara sarbidea ireki eta egiaztatzen laguntzen du:
- Ziurtagiri digitala (FNMT, Camerfirma edo onartutako beste batzuk)
- DNI elektronikoa (DNIe)
- Cl@ve PIN
- Cl@ve Iraunkorra

### Hasi aurretik
1. Prest izan sarbide metodoa.
2. Ziurtagiria erabiliz gero, kokatu `.p12/.pfx` fitxategia eta pasahitza.
3. DNIe erabiltzeko, irakurgailua eta kontrolatzaileak behar dituzu.
4. Cl@ve erabiltzean, nabigatzailean amaituko duzu saioa.

### Aginduak
- Windows: `dotnet run -- comprobar --pfx C:\ruta\cert.p12`
- macOS: `python3 mac/cmadrid_notificaciones.py comprobar --pfx ~/cert.p12`

---

## Deutsch (DE)

### Was macht dieses Tool?
Es hilft beim Öffnen und Prüfen des Zugriffs auf das elektronische Benachrichtigungspostfach der Comunidad de Madrid mit:
- Digitalem Zertifikat (FNMT, Camerfirma oder andere akzeptierte)
- Elektronischem Personalausweis (DNIe)
- Cl@ve PIN
- Cl@ve Permanente

### Vor dem Start
1. Halten Sie Ihre Zugriffsmethode bereit.
2. Für Zertifikate: `.p12/.pfx`-Datei und Passwort bereithalten.
3. Für DNIe: Kartenleser und Middleware erforderlich.
4. Bei Cl@ve erfolgt die Anmeldung im Browser.

### Befehle
- Windows: `dotnet run -- comprobar --pfx C:\Pfad\cert.p12`
- macOS: `python3 mac/cmadrid_notificaciones.py comprobar --pfx ~/cert.p12`

---

## العربية المغربية (الدارجة) (ARY)

### شنو كدير هاد الأداة؟
كاتعاونك تفتح وتختبر الدخول لبريد الإشعارات الإلكترونية ديال Comunidad de Madrid باستعمال:
- الشهادة الرقمية (FNMT ولا Camerfirma ولا شواهد مقبولة أخرى)
- البطاقة الوطنية الإلكترونية DNIe
- Cl@ve PIN
- Cl@ve Permanente

### قبل ما تبدا
1. حضّر طريقة الدخول ديالك.
2. إلا كنتي كتستعمل شهادة، خصك ملف `.p12/.pfx` وكلمة السر.
3. إلا كنتي كتستعمل DNIe خصك قارئ البطاقة والبرامج ديالو.
4. إلا كنتي كتستعمل Cl@ve غادي تكمل الدخول فالمتصفح.

### أوامر
- Windows: `dotnet run -- comprobar --pfx C:\ruta\cert.p12`
- macOS: `python3 mac/cmadrid_notificaciones.py comprobar --pfx ~/cert.p12`

---

## العربية الفصحى (AR)

### ما وظيفة هذه الأداة؟
تساعدك على فتح صندوق الإشعارات الإلكترونية لمجتمع مدريد والتحقق من إمكانية الوصول إليه باستخدام:
- شهادة رقمية (FNMT أو Camerfirma أو غيرها من الشهادات المقبولة)
- بطاقة الهوية الإلكترونية DNIe
- Cl@ve PIN
- Cl@ve Permanente

### قبل البدء
1. جهّز وسيلة الدخول الخاصة بك.
2. إذا كنت تستخدم شهادة رقمية، فاحفظ ملف `.p12/.pfx` وكلمة المرور.
3. إذا كنت تستخدم DNIe، فستحتاج إلى قارئ بطاقة والبرامج الوسيطة.
4. بالنسبة إلى Cl@ve، يتم إكمال تسجيل الدخول عبر المتصفح.

### أوامر
- Windows: `dotnet run -- comprobar --pfx C:\ruta\cert.p12`
- macOS: `python3 mac/cmadrid_notificaciones.py comprobar --pfx ~/cert.p12`
