import SwiftUI
import UniformTypeIdentifiers

struct ContentView: View {
    @State private var metodo: String = "Certificado digital (FNMT/Camerfirma)"
    @State private var url: String = "https://sede.comunidad.madrid/notificaciones-electronicas"
    @State private var pfxURL: URL?
    @State private var pfxPassword: String = ""
    @State private var resultado: String = "Resultado aparecerá aquí."
    @State private var showingImporter = false
    @State private var isLoading = false

    private let metodos = [
        "Certificado digital (FNMT/Camerfirma)",
        "DNI electrónico (DNIe)",
        "Cl@ve PIN",
        "Cl@ve Permanente"
    ]

    var body: some View {
        NavigationView {
            Form {
                Section(header: Text("Método de acceso")) {
                    Picker("Método", selection: $metodo) {
                        ForEach(metodos, id: \.self) { m in Text(m) }
                    }
                }

                Section(header: Text("Sede")) {
                    TextField("URL", text: $url)
                        .textInputAutocapitalization(.never)
                        .keyboardType(.URL)
                }

                Section(header: Text("Certificado (para cert/DNIe)")) {
                    Button("Seleccionar certificado (.p12/.pfx)") { showingImporter = true }
                    Text(pfxURL?.lastPathComponent ?? "Ningún certificado seleccionado")
                        .font(.footnote)
                        .foregroundColor(.secondary)
                    SecureField("Contraseña del certificado", text: $pfxPassword)
                }

                Section(header: Text("Acciones")) {
                    Button("Abrir en navegador (Cl@ve / portal)") {
                        if let u = URL(string: url) {
                            UIApplication.shared.open(u)
                            resultado = "Abriendo en navegador: \(url)\nComplete el acceso con \(metodo)."
                        } else {
                            resultado = "URL no válida."
                        }
                    }

                    Button(isLoading ? "Comprobando..." : "Comprobar con certificado (mTLS)") {
                        comprobar()
                    }
                    .disabled(isLoading)
                }

                Section(header: Text("Resultado")) {
                    Text(resultado)
                        .font(.footnote)
                        .textSelection(.enabled)
                }
            }
            .navigationTitle("CMadrid Notificaciones")
            .fileImporter(isPresented: $showingImporter, allowedContentTypes: [UTType.pkcs12, UTType.data]) { result in
                switch result {
                case .success(let u):
                    _ = u.startAccessingSecurityScopedResource()
                    pfxURL = u
                case .failure(let e):
                    resultado = "No se pudo seleccionar el certificado: \(e.localizedDescription)"
                }
            }
        }
    }

    private func comprobar() {
        if metodo.contains("Cl@ve") {
            resultado = "Cl@ve requiere flujo interactivo en navegador. Use 'Abrir en navegador'."
            return
        }
        guard let pfxURL = pfxURL else {
            resultado = "Seleccione un certificado .p12/.pfx primero."
            return
        }
        guard let target = URL(string: url) else {
            resultado = "URL no válida."
            return
        }
        isLoading = true
        resultado = "Comprobando acceso a \(url) ..."

        Task {
            do {
                let text = try await checkMTLS(url: target, pfxURL: pfxURL, password: pfxPassword)
                await MainActor.run { resultado = text; isLoading = false }
            } catch {
                await MainActor.run { resultado = "Error: \(error.localizedDescription)"; isLoading = false }
            }
        }
    }
}

private func checkMTLS(url: URL, pfxURL: URL, password: String) async throws -> String {
    let data = try Data(contentsOf: pfxURL)
    let options: [String: Any] = [kSecImportExportPassphrase as String: password]
    var items: CFArray?
    let status = SecPKCS12Import(data as CFData, options as CFDictionary, &items)
    guard status == errSecSuccess else {
        throw NSError(domain: "CMadrid", code: Int(status), userInfo: [NSLocalizedDescriptionKey: "No se pudo importar el P12 (código \(status)). Compruebe la contraseña."])
    }
    guard let array = items as? [[String: Any]], let first = array.first else {
        throw NSError(domain: "CMadrid", code: -1, userInfo: [NSLocalizedDescriptionKey: "El P12 no contiene identidades."])
    }
    let secIdentity = first[kSecImportItemIdentity as String] as! SecIdentity
    var cert: SecCertificate?
    SecIdentityCopyCertificate(secIdentity, &cert)

    let delegate = MTLSDelegate(identity: secIdentity, cert: cert)
    let session = URLSession(configuration: .ephemeral, delegate: delegate, delegateQueue: nil)
    var req = URLRequest(url: url)
    req.httpMethod = "GET"
    req.setValue("cmadrid-notificaciones-ios/1.0", forHTTPHeaderField: "User-Agent")
    req.setValue("text/html,application/xhtml+xml,application/json;q=0.9,*/*;q=0.8", forHTTPHeaderField: "Accept")

    let (bodyData, resp) = try await session.data(for: req)
    let http = resp as? HTTPURLResponse
    let body = String(data: bodyData, encoding: .utf8) ?? String(data: bodyData, encoding: .isoLatin1) ?? ""
    let title = extractTitle(body)
    let hint = (body.lowercased().contains("cerrar sesi") || body.lowercased().contains("mis notificaciones")) ? "posible/indicio" : "no concluyente"
    return """
    URL: \(url.absoluteString)
    URL final: \(http?.url?.absoluteString ?? url.absoluteString)
    Estado HTTP: \(http?.statusCode ?? 0)
    Título: \(title)
    Tamaño body: \(body.count)
    Autenticado?: \(hint)

    Nota: la sede puede devolver página genérica aunque mTLS sea correcto. Revise 401/403.
    """
}

private func extractTitle(_ html: String) -> String {
    guard let r1 = html.range(of: "<title", options: .caseInsensitive),
          let gt = html[r1.lowerBound...].firstIndex(of: ">"),
          let r2 = html[gt...].range(of: "</title>", options: .caseInsensitive) else { return "" }
    let raw = String(html[html.index(after: gt)..<r2.lowerBound])
    return raw.trimmingCharacters(in: .whitespacesAndNewlines)
}

final class MTLSDelegate: NSObject, URLSessionDelegate {
    let identity: SecIdentity
    let cert: SecCertificate?

    init(identity: SecIdentity, cert: SecCertificate?) {
        self.identity = identity
        self.cert = cert
    }

    func urlSession(_ session: URLSession, didReceive challenge: URLAuthenticationChallenge,
                    completionHandler: @escaping (URLSession.AuthChallengeDisposition, URLCredential?) -> Void) {
        if challenge.protectionSpace.authenticationMethod == NSURLAuthenticationMethodClientCertificate {
            let credential = URLCredential(identity: identity, certificates: cert.map { [$0] }, persistence: .forSession)
            completionHandler(.useCredential, credential)
            return
        }
        completionHandler(.performDefaultHandling, nil)
    }
}
