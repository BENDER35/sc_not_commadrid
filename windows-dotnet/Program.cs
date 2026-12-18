using System.Net;
using System.Net.Http;
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.Json;

namespace ComunidadMadridNotificaciones;

internal static class Program
{
    private const string BaseUrl = "https://sede.comunidad.madrid";
    private const string NotificacionesPath = "/notificaciones-electronicas";
    private const string CarpetaCiudadanoPath = "/carpeta-ciudadano";
    private static readonly string StateDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
        ".cmadrid-notificaciones");
    private static readonly string ConfigPath = Path.Combine(StateDir, "config.json");

    private static async Task<int> Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        if (args.Length == 0 || IsHelp(args[0]))
        {
            PrintHelp();
            return 0;
        }

        try
        {
            var config = Config.Load(ConfigPath);
            var cmd = args[0].ToLowerInvariant();
            switch (cmd)
            {
                case "listar-certificados":
                    ListCertificates();
                    return 0;
                case "configurar":
                    Configure(args, config);
                    config.Save(ConfigPath);
                    Console.WriteLine("Configuración guardada en: " + ConfigPath);
                    return 0;
                case "abrir":
                    return await OpenPortalAsync(args, config);
                case "comprobar":
                    return await CheckNotificationsAsync(args, config);
                case "exportar":
                    return await ExportAsync(args, config);
                default:
                    Console.Error.WriteLine("Comando no reconocido: " + cmd);
                    PrintHelp();
                    return 2;
            }
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("Error: " + ex.Message);
            if (Environment.GetEnvironmentVariable("CMADRID_DEBUG") == "1")
                Console.Error.WriteLine(ex.ToString());
            return 1;
        }
    }

    private static bool IsHelp(string arg) =>
        arg is "-h" or "--help" or "help" or "ayuda" or "/?";

    private static void PrintHelp()
    {
        Console.WriteLine(@"cmadrid-notificaciones - Gestor de notificaciones de la Comunidad de Madrid

USO:
  cmadrid-notificaciones <comando> [opciones]

COMANDOS:
  listar-certificados
      Lista certificados disponibles en el almacén personal (Windows) y ficheros .p12/.pfx.

  configurar [opciones]
      Guarda la configuración por defecto (método de acceso, certificado, etc.).

  abrir [--metodo cert|dni|cl@ve-pin|cl@ve-permanente] [--url <ruta>]
      Abre el portal de notificaciones/carpeta en el navegador del sistema.
      Para métodos Cl@ve se abre el flujo oficial en el navegador.

  comprobar [--metodo cert|dni] [--thumbprint <hash>] [--pfx <ruta>] [--pfx-pass <pass>]
      Comprueba el acceso al buzón de notificaciones usando certificado/DNIe (mTLS).
      Requiere que el certificado esté instalado o disponible como PFX.

  exportar [--metodo cert|dni] [--thumbprint <hash>] [--pfx <ruta>] [--salida <fichero.json>]
      Exporta el resultado de la comprobación a JSON.

OPCIONES COMUNES:
  --metodo <m>        cert | dni | cl@ve-pin | cl@ve-permanente
  --thumbprint <t>    Huella SHA1 del certificado en el almacén personal
  --pfx <ruta>        Ruta a fichero .p12/.pfx (Camerfirma, FNMT, etc.)
  --pfx-pass <pass>   Contraseña del PFX (si se omite, se pedirá por consola)
  --url <ruta>        Ruta relativa en sede.comunidad.madrid (por defecto /notificaciones-electronicas)
  --salida <f>        Fichero de salida para 'exportar' (por defecto notificaciones.json)
  --insecure          No validar certificado TLS del servidor (solo pruebas)

MÉTODOS DE ACCESO SOPORTADOS:
  - Certificado digital (FNMT, Camerfirma u otros admitidos por la sede)
  - DNI electrónico (DNIe) mediante certificado del chip
  - Cl@ve PIN (apertura del flujo oficial en navegador)
  - Cl@ve Permanente (apertura del flujo oficial en navegador)

EJEMPLOS:
  cmadrid-notificaciones listar-certificados
  cmadrid-notificaciones configurar --metodo cert --thumbprint ABCD1234...
  cmadrid-notificaciones comprobar --metodo cert --pfx mi_certificado.p12
  cmadrid-notificaciones abrir --metodo cl@ve-pin
  cmadrid-notificaciones exportar --metodo dni --thumbprint ABCD1234 --salida salida.json

NOTAS:
  - Los métodos basados en certificado (cert/dni) realizan autenticación mTLS real.
  - Cl@ve PIN y Cl@ve Permanente se realizan mediante el navegador por seguridad.
  - Este tool no almacena contraseñas; la configuración solo guarda preferencias.
");
    }

    private static void Configure(string[] args, Config config)
    {
        var opts = ParseArgs(args);
        if (opts.TryGetValue("metodo", out var metodo)) config.Metodo = NormalizeMetodo(metodo);
        if (opts.TryGetValue("thumbprint", out var tp)) config.Thumbprint = tp;
        if (opts.TryGetValue("pfx", out var pfx)) config.PfxPath = pfx;
        if (opts.TryGetValue("url", out var url)) config.DefaultPath = url;
        if (opts.TryGetValue("insecure", out _)) config.Insecure = true;
        if (config.Metodo is null && config.Thumbprint is null && config.PfxPath is null)
            throw new ArgumentException("Nada que configurar. Use --metodo, --thumbprint, --pfx o --url.");
    }

    private static string NormalizeMetodo(string m)
    {
        var v = m.Trim().ToLowerInvariant();
        return v switch
        {
            "cert" or "certificado" => "cert",
            "dni" or "dnie" or "dni-e" => "dni",
            "clave-pin" or "cl@ve-pin" or "clavepin" => "cl@ve-pin",
            "clave-permanente" or "cl@ve-permanente" or "clavepermanente" => "cl@ve-permanente",
            _ => throw new ArgumentException("Método no válido: " + m)
        };
    }

    private static void ListCertificates()
    {
        Console.WriteLine("=== Certificados en almacén personal (CurrentUser\\My) ===");
        try
        {
            using var store = new X509Store(StoreName.My, StoreLocation.CurrentUser);
            store.Open(OpenFlags.ReadOnly);
            var certs = store.Certificates
                .Cast<X509Certificate2>()
                .Where(c => DateTime.Now >= c.NotBefore && DateTime.Now <= c.NotAfter)
                .OrderBy(c => c.Subject);

            var found = false;
            foreach (var c in certs)
            {
                found = true;
                PrintCert(c);
            }
            if (!found) Console.WriteLine("  (ningún certificado vigente encontrado)");
        }
        catch (Exception ex)
        {
            Console.WriteLine("  No se pudo leer el almacén: " + ex.Message);
        }

        Console.WriteLine();
        Console.WriteLine("=== Certificados en almacén personal (LocalMachine\\My) ===");
        try
        {
            using var store = new X509Store(StoreName.My, StoreLocation.LocalMachine);
            store.Open(OpenFlags.ReadOnly);
            var certs = store.Certificates
                .Cast<X509Certificate2>()
                .Where(c => DateTime.Now >= c.NotBefore && DateTime.Now <= c.NotAfter)
                .OrderBy(c => c.Subject);
            var found = false;
            foreach (var c in certs) { found = true; PrintCert(c); }
            if (!found) Console.WriteLine("  (ningún certificado vigente encontrado)");
        }
        catch (Exception ex)
        {
            Console.WriteLine("  No disponible en este entorno: " + ex.Message);
        }

        Console.WriteLine();
        Console.WriteLine("Sugerencia: para DNIe/Camerfirma/FNMT en fichero, use --pfx ruta/al/certificado.p12");
    }

    private static void PrintCert(X509Certificate2 c)
    {
        var issuer = c.Issuer;
        var tipo = GuessType(c);
        Console.WriteLine($"- Subject: {c.Subject}");
        Console.WriteLine($"  Issuer : {issuer}");
        Console.WriteLine($"  Tipo   : {tipo}");
        Console.WriteLine($"  Serial : {c.SerialNumber}");
        Console.WriteLine($"  Huella : {c.Thumbprint}");
        Console.WriteLine($"  Valido : {c.NotBefore:yyyy-MM-dd} -> {c.NotAfter:yyyy-MM-dd}");
        Console.WriteLine($"  Tiene clave privada: {(c.HasPrivateKey ? "sí" : "no")}");
    }

    private static string GuessType(X509Certificate2 c)
    {
        var hay = (c.Subject + " " + c.Issuer).ToUpperInvariant();
        if (hay.Contains("DNI") || hay.Contains("DIRECCION GENERAL DE LA POLICIA")) return "DNIe (posible)";
        if (hay.Contains("FNMT")) return "FNMT (posible)";
        if (hay.Contains("CAMERFIRMA")) return "Camerfirma (posible)";
        if (hay.Contains("ACCV")) return "ACCV (posible)";
        return "Certificado digital";
    }

    private static async Task<int> OpenPortalAsync(string[] args, Config config)
    {
        var opts = ParseArgs(args);
        var metodo = NormalizeMetodo(opts.GetValueOrDefault("metodo") ?? config.Metodo ?? "cl@ve-permanente");
        var path = opts.GetValueOrDefault("url") ?? config.DefaultPath ?? NotificacionesPath;
        var url = BuildUrl(path);

        // Para Cl@ve y como fallback útil, abrimos el navegador en la URL oficial.
        Console.WriteLine($"Método seleccionado: {metodo}");
        Console.WriteLine($"Abriendo: {url}");
        OpenBrowser(url);

        if (metodo is "cl@ve-pin" or "cl@ve-permanente")
        {
            Console.WriteLine();
            Console.WriteLine("Complete la autenticación en el navegador mediante " + metodo + ".");
            Console.WriteLine("Si la sede solicita selección de método, elija el correspondiente a " + metodo + ".");
        }
        else
        {
            Console.WriteLine();
            Console.WriteLine("Si el navegador solicita certificado, seleccione su certificado/DNIe.");
            Console.WriteLine("También puede usar 'comprobar' para validar el acceso por mTLS desde este tool.");
        }

        await Task.CompletedTask;
        return 0;
    }

    private static async Task<int> CheckNotificationsAsync(string[] args, Config config)
    {
        var opts = ParseArgs(args);
        var metodo = NormalizeMetodo(opts.GetValueOrDefault("metodo") ?? config.Metodo ?? "cert");
        if (metodo is "cl@ve-pin" or "cl@ve-permanente")
        {
            Console.WriteLine("El método " + metodo + " requiere flujo interactivo en navegador.");
            Console.WriteLine("Use: cmadrid-notificaciones abrir --metodo " + metodo);
            return 2;
        }

        using var cert = LoadCertificate(opts, config);
        var path = opts.GetValueOrDefault("url") ?? config.DefaultPath ?? NotificacionesPath;
        var url = BuildUrl(path);
        var insecure = opts.ContainsKey("insecure") || config.Insecure;

        Console.WriteLine("Comprobando acceso a: " + url);
        Console.WriteLine("Certificado: " + cert.Subject);
        Console.WriteLine("Método: " + metodo);

        var handler = new HttpClientHandler();
        handler.ClientCertificates.Add(cert);
        handler.AutomaticDecompression = DecompressionMethods.All;
        handler.SslProtocols = SslProtocols.Tls12 | SslProtocols.Tls13;
        if (insecure)
        {
            handler.ServerCertificateCustomValidationCallback = (_, _, _, _) => true;
            Console.WriteLine("AVISO: validación TLS del servidor desactivada (--insecure).");
        }

        using var client = new HttpClient(handler);
        client.Timeout = TimeSpan.FromSeconds(30);
        client.DefaultRequestHeaders.UserAgent.ParseAdd("cmadrid-notificaciones/1.0 (+https://github.com/BENDER35/sc_not_commadrid)");
        client.DefaultRequestHeaders.Accept.ParseAdd("text/html,application/xhtml+xml,application/json;q=0.9,*/*;q=0.8");

        using var response = await client.GetAsync(url);
        var body = await response.Content.ReadAsStringAsync();
        var info = new CheckResult
        {
            Url = url,
            Metodo = metodo,
            StatusCode = (int)response.StatusCode,
            Reason = response.ReasonPhrase ?? "",
            CertSubject = cert.Subject,
            CertThumbprint = cert.Thumbprint,
            CertNotAfter = cert.NotAfter.ToString("yyyy-MM-dd"),
            Timestamp = DateTimeOffset.Now.ToString("o"),
            Server = response.Headers.Server.ToString(),
            FinalUrl = response.RequestMessage?.RequestUri?.ToString() ?? url,
            BodyLength = body.Length,
            LooksAuthenticated = LooksAuthenticated(body, response),
            Title = ExtractTitle(body)
        };

        PrintResult(info);
        return info.StatusCode is >= 200 and < 400 ? 0 : 3;
    }

    private static async Task<int> ExportAsync(string[] args, Config config)
    {
        var opts = ParseArgs(args);
        var metodo = NormalizeMetodo(opts.GetValueOrDefault("metodo") ?? config.Metodo ?? "cert");
        var salida = opts.GetValueOrDefault("salida") ?? "notificaciones.json";
        if (metodo is "cl@ve-pin" or "cl@ve-permanente")
        {
            var fallback = new
            {
                ok = false,
                metodo,
                mensaje = "Cl@ve requiere flujo interactivo en navegador. Use 'abrir'.",
                url = BuildUrl(opts.GetValueOrDefault("url") ?? config.DefaultPath ?? NotificacionesPath),
                timestamp = DateTimeOffset.Now.ToString("o")
            };
            await File.WriteAllTextAsync(salida, JsonSerializer.Serialize(fallback, JsonOpts()));
            Console.WriteLine("Exportado: " + salida);
            return 2;
        }

        using var cert = LoadCertificate(opts, config);
        var path = opts.GetValueOrDefault("url") ?? config.DefaultPath ?? NotificacionesPath;
        var url = BuildUrl(path);
        var insecure = opts.ContainsKey("insecure") || config.Insecure;
        var handler = new HttpClientHandler();
        handler.ClientCertificates.Add(cert);
        handler.AutomaticDecompression = DecompressionMethods.All;
        handler.SslProtocols = SslProtocols.Tls12 | SslProtocols.Tls13;
        if (insecure) handler.ServerCertificateCustomValidationCallback = (_, _, _, _) => true;
        using var client = new HttpClient(handler);
        client.Timeout = TimeSpan.FromSeconds(30);
        client.DefaultRequestHeaders.UserAgent.ParseAdd("cmadrid-notificaciones/1.0");
        using var response = await client.GetAsync(url);
        var body = await response.Content.ReadAsStringAsync();
        var result = new CheckResult
        {
            Url = url,
            Metodo = metodo,
            StatusCode = (int)response.StatusCode,
            Reason = response.ReasonPhrase ?? "",
            CertSubject = cert.Subject,
            CertThumbprint = cert.Thumbprint,
            CertNotAfter = cert.NotAfter.ToString("yyyy-MM-dd"),
            Timestamp = DateTimeOffset.Now.ToString("o"),
            Server = response.Headers.Server.ToString(),
            FinalUrl = response.RequestMessage?.RequestUri?.ToString() ?? url,
            BodyLength = body.Length,
            LooksAuthenticated = LooksAuthenticated(body, response),
            Title = ExtractTitle(body)
        };

        await File.WriteAllTextAsync(salida, JsonSerializer.Serialize(result, JsonOpts()));
        Console.WriteLine("Exportado: " + Path.GetFullPath(salida));
        return result.StatusCode is >= 200 and < 400 ? 0 : 3;
    }

    private static JsonSerializerOptions JsonOpts() => new() { WriteIndented = true };

    private static bool LooksAuthenticated(string body, HttpResponseMessage response)
    {
        var b = body.ToLowerInvariant();
        if (b.Contains("cerrar sesi") || b.Contains("mi carpeta") || b.Contains("mis notificaciones")) return true;
        if (b.Contains("acceder") && b.Contains("certificado")) return false;
        // A 200 to a protected area is a weak but useful hint; keep conservative.
        return response.IsSuccessStatusCode && b.Contains("notific");
    }

    private static string ExtractTitle(string html)
    {
        var lower = html.ToLowerInvariant();
        var start = lower.IndexOf("<title", StringComparison.Ordinal);
        if (start < 0) return "";
        var gt = lower.IndexOf('>', start);
        var end = lower.IndexOf("</title>", gt >= 0 ? gt : start, StringComparison.Ordinal);
        if (gt < 0 || end < 0 || end <= gt) return "";
        var t = html.Substring(gt + 1, end - gt - 1).Trim();
        return WebUtility.HtmlDecode(t);
    }

    private static void PrintResult(CheckResult r)
    {
        Console.WriteLine();
        Console.WriteLine("=== Resultado ===");
        Console.WriteLine($"URL:           {r.Url}");
        Console.WriteLine($"URL final:     {r.FinalUrl}");
        Console.WriteLine($"Estado HTTP:   {r.StatusCode} {r.Reason}");
        Console.WriteLine($"Título:        {r.Title}");
        Console.WriteLine($"Servidor:      {r.Server}");
        Console.WriteLine($"Tamaño body:   {r.BodyLength}");
        Console.WriteLine($"Huella cert:   {r.CertThumbprint}");
        Console.WriteLine($"Caduca cert:   {r.CertNotAfter}");
        Console.WriteLine($"Autenticado?:  {(r.LooksAuthenticated ? "posible/indicio" : "no concluyente")}");
        Console.WriteLine($"Fecha:         {r.Timestamp}");
        Console.WriteLine();
        Console.WriteLine("Nota: la sede puede devolver una página genérica aunque la conexión mTLS sea correcta.");
        Console.WriteLine("Si ve 401/403, revise que el certificado es el correcto y está vigente.");
    }

    private static X509Certificate2 LoadCertificate(Dictionary<string, string> opts, Config config)
    {
        var pfx = opts.GetValueOrDefault("pfx") ?? config.PfxPath;
        if (!string.IsNullOrWhiteSpace(pfx))
        {
            if (!File.Exists(pfx)) throw new FileNotFoundException("No se encuentra el PFX: " + pfx);
            var pass = opts.GetValueOrDefault("pfx-pass");
            if (pass is null)
            {
                pass = PromptPassword("Contraseña del PFX (vacía si no tiene): ");
            }
            return X509CertificateLoader.LoadPkcs12(File.ReadAllBytes(pfx), pass,
                X509KeyStorageFlags.DefaultKeySet | X509KeyStorageFlags.Exportable);
        }

        var thumb = (opts.GetValueOrDefault("thumbprint") ?? config.Thumbprint)?.Replace(" ", "").ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(thumb))
            throw new ArgumentException("Indique --thumbprint o --pfx, o configure uno por defecto.");

        foreach (var loc in new[] { StoreLocation.CurrentUser, StoreLocation.LocalMachine })
        {
            using var store = new X509Store(StoreName.My, loc);
            store.Open(OpenFlags.ReadOnly);
            var matches = store.Certificates.Find(X509FindType.FindByThumbprint, thumb, validOnly: false);
            if (matches.Count > 0)
            {
                var cert = matches[0];
                if (!cert.HasPrivateKey)
                    throw new InvalidOperationException("El certificado se encontró pero no tiene clave privada accesible.");
                return cert;
            }
        }
        throw new InvalidOperationException("No se encontró certificado con huella: " + thumb);
    }

    private static string PromptPassword(string prompt)
    {
        Console.Write(prompt);
        var sb = new StringBuilder();
        while (true)
        {
            var key = Console.ReadKey(intercept: true);
            if (key.Key == ConsoleKey.Enter) break;
            if (key.Key == ConsoleKey.Backspace && sb.Length > 0) { sb.Length--; continue; }
            if (!char.IsControl(key.KeyChar)) sb.Append(key.KeyChar);
        }
        Console.WriteLine();
        return sb.ToString();
    }

    private static Dictionary<string, string> ParseArgs(string[] args)
    {
        var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        for (int i = 1; i < args.Length; i++)
        {
            var a = args[i];
            if (!a.StartsWith("--")) continue;
            var key = a.Substring(2);
            if (key is "insecure") { dict[key] = "true"; continue; }
            if (i + 1 < args.Length && !args[i + 1].StartsWith("--"))
            {
                dict[key] = args[i + 1];
                i++;
            }
            else
            {
                dict[key] = "true";
            }
        }
        return dict;
    }

    private static string BuildUrl(string path)
    {
        if (path.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
            path.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            return path;
        if (!path.StartsWith('/')) path = "/" + path;
        return BaseUrl.TrimEnd('/') + path;
    }

    private static void OpenBrowser(string url)
    {
        try
        {
            if (OperatingSystem.IsWindows())
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(url) { UseShellExecute = true });
            }
            else if (OperatingSystem.IsMacOS())
            {
                System.Diagnostics.Process.Start("open", url);
            }
            else
            {
                System.Diagnostics.Process.Start("xdg-open", url);
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine("No se pudo abrir el navegador automáticamente: " + ex.Message);
            Console.WriteLine("Abra manualmente: " + url);
        }
    }

    private sealed class CheckResult
    {
        public string Url { get; set; } = "";
        public string FinalUrl { get; set; } = "";
        public string Metodo { get; set; } = "";
        public int StatusCode { get; set; }
        public string Reason { get; set; } = "";
        public string CertSubject { get; set; } = "";
        public string CertThumbprint { get; set; } = "";
        public string CertNotAfter { get; set; } = "";
        public string Timestamp { get; set; } = "";
        public string Server { get; set; } = "";
        public int BodyLength { get; set; }
        public bool LooksAuthenticated { get; set; }
        public string Title { get; set; } = "";
    }

    private sealed class Config
    {
        public string? Metodo { get; set; }
        public string? Thumbprint { get; set; }
        public string? PfxPath { get; set; }
        public string? DefaultPath { get; set; }
        public bool Insecure { get; set; }

        public static Config Load(string path)
        {
            try
            {
                if (!File.Exists(path)) return new Config();
                var json = File.ReadAllText(path);
                return JsonSerializer.Deserialize<Config>(json) ?? new Config();
            }
            catch
            {
                return new Config();
            }
        }

        public void Save(string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, JsonSerializer.Serialize(this, JsonOpts()));
        }

        private static JsonSerializerOptions JsonOpts() => new() { WriteIndented = true };
    }
}
