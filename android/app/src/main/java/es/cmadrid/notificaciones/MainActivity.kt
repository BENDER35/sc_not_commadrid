package es.cmadrid.notificaciones

import android.content.Intent
import android.net.Uri
import android.os.Bundle
import android.provider.OpenableColumns
import android.widget.ArrayAdapter
import android.widget.Button
import android.widget.EditText
import android.widget.Spinner
import android.widget.TextView
import androidx.activity.result.contract.ActivityResultContracts
import androidx.appcompat.app.AppCompatActivity
import okhttp3.OkHttpClient
import okhttp3.Request
import java.io.InputStream
import java.security.KeyStore
import java.security.SecureRandom
import java.util.concurrent.Executors
import javax.net.ssl.KeyManagerFactory
import javax.net.ssl.SSLContext
import javax.net.ssl.TrustManagerFactory
import javax.net.ssl.X509TrustManager

class MainActivity : AppCompatActivity() {

    private var pfxUri: Uri? = null
    private val executor = Executors.newSingleThreadExecutor()

    private val pickPfx = registerForActivityResult(ActivityResultContracts.OpenDocument()) { uri ->
        if (uri != null) {
            contentResolver.takePersistableUriPermission(uri, Intent.FLAG_GRANT_READ_URI_PERMISSION)
            pfxUri = uri
            findViewById<TextView>(R.id.txtPfx).text = "Certificado: ${displayName(uri)}"
        }
    }

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        setContentView(R.layout.activity_main)

        val spinner = findViewById<Spinner>(R.id.spinnerMetodo)
        val metodos = listOf(
            "Certificado digital (FNMT/Camerfirma)",
            "DNI electrónico (DNIe)",
            "Cl@ve PIN",
            "Cl@ve Permanente"
        )
        spinner.adapter = ArrayAdapter(this, android.R.layout.simple_spinner_dropdown_item, metodos)

        val urlEdit = findViewById<EditText>(R.id.editUrl)
        val passEdit = findViewById<EditText>(R.id.editPassword)
        val resultView = findViewById<TextView>(R.id.txtResultado)

        findViewById<Button>(R.id.btnSeleccionarPfx).setOnClickListener {
            pickPfx.launch(arrayOf("application/x-pkcs12", "application/octet-stream", "*/*"))
        }

        findViewById<Button>(R.id.btnAbrir).setOnClickListener {
            val url = urlEdit.text.toString().trim().ifEmpty { DEFAULT_URL }
            startActivity(Intent(Intent.ACTION_VIEW, Uri.parse(url)))
            resultView.text = "Abriendo en navegador: $url\nComplete el acceso con el método seleccionado (${spinner.selectedItem})."
        }

        findViewById<Button>(R.id.btnComprobar).setOnClickListener {
            val metodo = spinner.selectedItem.toString()
            val url = urlEdit.text.toString().trim().ifEmpty { DEFAULT_URL }
            if (metodo.contains("Cl@ve")) {
                resultView.text = "Cl@ve requiere flujo interactivo en navegador. Use 'Abrir en navegador'."
                return@setOnClickListener
            }
            val uri = pfxUri
            if (uri == null) {
                resultView.text = "Seleccione un certificado .p12/.pfx primero."
                return@setOnClickListener
            }
            val password = passEdit.text.toString().toCharArray()
            resultView.text = "Comprobando acceso a $url ..."

            executor.execute {
                val text = try {
                    checkWithPfx(url, uri, password)
                } catch (e: Exception) {
                    "Error: ${e.message}\n${e.javaClass.simpleName}"
                } finally {
                    password.fill('\u0000')
                }
                runOnUiThread { resultView.text = text }
            }
        }
    }

    private fun checkWithPfx(url: String, uri: Uri, password: CharArray): String {
        val keyStore = KeyStore.getInstance("PKCS12")
        contentResolver.openInputStream(uri).use { input: InputStream? ->
            requireNotNull(input) { "No se pudo abrir el fichero de certificado." }
            keyStore.load(input, password)
        }

        val kmf = KeyManagerFactory.getInstance(KeyManagerFactory.getDefaultAlgorithm())
        kmf.init(keyStore, password)

        val tmf = TrustManagerFactory.getInstance(TrustManagerFactory.getDefaultAlgorithm())
        tmf.init(null as KeyStore?)
        val trustManager = tmf.trustManagers.filterIsInstance<X509TrustManager>().first()

        val sslContext = SSLContext.getInstance("TLS")
        sslContext.init(kmf.keyManagers, arrayOf(trustManager), SecureRandom())

        val client = OkHttpClient.Builder()
            .sslSocketFactory(sslContext.socketFactory, trustManager)
            .followRedirects(true)
            .followSslRedirects(true)
            .build()

        val request = Request.Builder()
            .url(url)
            .header("User-Agent", "cmadrid-notificaciones-android/1.0")
            .header("Accept", "text/html,application/xhtml+xml,application/json;q=0.9,*/*;q=0.8")
            .get()
            .build()

        client.newCall(request).execute().use { resp ->
            val body = resp.body?.string().orEmpty()
            val title = Regex("(?is)<title[^>]*>(.*?)</title>").find(body)?.groupValues?.get(1)?.trim().orEmpty()
            val hint = when {
                body.contains("cerrar sesi", true) || body.contains("mis notificaciones", true) -> "posible/indicio"
                body.contains("notific", true) -> "no concluyente"
                else -> "no concluyente"
            }
            return buildString {
                appendLine("URL: $url")
                appendLine("URL final: ${resp.request.url}")
                appendLine("Estado HTTP: ${resp.code} ${resp.message}")
                appendLine("Título: $title")
                appendLine("Servidor: ${resp.header("Server").orEmpty()}")
                appendLine("Tamaño body: ${body.length}")
                appendLine("Autenticado?: $hint")
                appendLine()
                appendLine("Nota: la sede puede devolver página genérica aunque mTLS sea correcto. Revise 401/403.")
            }
        }
    }

    private fun displayName(uri: Uri): String {
        contentResolver.query(uri, null, null, null, null)?.use { cursor ->
            val idx = cursor.getColumnIndex(OpenableColumns.DISPLAY_NAME)
            if (idx >= 0 && cursor.moveToFirst()) return cursor.getString(idx)
        }
        return uri.lastPathSegment ?: uri.toString()
    }

    companion object {
        private const val DEFAULT_URL = "https://sede.comunidad.madrid/notificaciones-electronicas"
    }
}
