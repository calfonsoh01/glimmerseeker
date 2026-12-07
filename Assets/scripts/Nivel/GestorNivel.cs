using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// El "cerebro" del nivel: cuenta gemas y monedas, actualiza el marcador,
// hace reaparecer a la jugadora si se cae o se queda sin vida y muestra el panel de victoria.
// Hay uno solo por nivel, en el objeto "GestorNivel".
public class GestorNivel : MonoBehaviour
{
    // Para que otros scripts puedan llamarlo con GestorNivel.Instancia
    public static GestorNivel Instancia;

    [Header("Marcador")]
    public Text textoGemas;
    public Text textoMonedas;

    [Header("Panel de victoria")]
    public GameObject panelVictoria;
    public Text textoResultado;
    [Tooltip("Botón CONTINUAR: se esconde si este es el último nivel")]
    public GameObject botonSiguiente;

    [Header("Reaparición")]
    [Tooltip("Dónde vuelve la jugadora si se cae. Los checkpoints lo van cambiando.")]
    public Transform puntoReaparicion;

    [Header("Vida")]
    [Tooltip("Vida que se pierde al caer al vacío (0 = no quita vida, solo reaparece)")]
    public int danioCaida = 20;
    [Tooltip("Segundos que se ve la animación de morir antes de reaparecer")]
    public float esperaAlMorir = 1.2f;

    [Header("Escenas")]
    public string escenaMenu = "MenuInicio";

    [Header("Progreso")]
    [Tooltip("Si está marcado, al terminar se guardan las monedas, gemas y el nivel completado. Desmárcalo en el tutorial.")]
    public bool guardaProgreso = true;

    int gemas, monedas;
    int totalGemas, totalMonedas;

    // Lo recogido en este nivel (aún sin guardar). Lo usa el inventario.
    public int MonedasRecogidas { get { return monedas; } }
    public int GemasRecogidas { get { return gemas; } }

    GameObject jugadora;
    Salud saludJugadora;
    bool muriendo;

    void Awake()
    {
        Instancia = this;
        Time.timeScale = 1f; // por si venimos de un nivel terminado (el juego estaba parado)

        // Buscamos a la jugadora y nos apuntamos a su aviso de "me he quedado sin vida"
        jugadora = GameObject.FindWithTag("Player");
        if (jugadora != null)
        {
            saludJugadora = jugadora.GetComponent<Salud>();
            // Por si el prefab aún no tiene el script Salud
            if (saludJugadora == null) saludJugadora = jugadora.AddComponent<Salud>();
            saludJugadora.AlMorir += JugadoraSinVida;
        }
    }

    void Start()
    {
        if (panelVictoria != null) panelVictoria.SetActive(false);
        ActualizarMarcador();

        // Si este nivel aún no tiene barra de vida, la ponemos ahora (sin icono)
        if (FindFirstObjectByType<BarraVida>() == null)
        {
            var canvas = GameObject.Find("Interfaz");
            if (canvas != null) BarraVida.Crear(canvas.transform, null);
        }
    }

    // Cada gema o moneda se apunta aquí al empezar, así sabemos cuántas hay
    public void Registrar(TipoColeccionable tipo)
    {
        if (tipo == TipoColeccionable.Gema) totalGemas++;
        else totalMonedas++;
        ActualizarMarcador();
    }

    // La llama una gema o moneda cuando la jugadora la toca
    public void Recoger(TipoColeccionable tipo)
    {
        if (tipo == TipoColeccionable.Gema) gemas++;
        else monedas++;
        ActualizarMarcador();
    }

    void ActualizarMarcador()
    {
        if (textoGemas != null) textoGemas.text = gemas + " / " + totalGemas;
        if (textoMonedas != null) textoMonedas.text = monedas + " / " + totalMonedas;
    }

    // Lleva a la jugadora al último punto de control
    public void Reaparecer(GameObject jugadora)
    {
        jugadora.transform.position = puntoReaparicion.position;
        var rb = jugadora.GetComponent<Rigidbody2D>();
        if (rb != null) rb.linearVelocity = Vector2.zero;
    }

    // La llama la zona de caída: vuelve al punto de control y pierde algo de vida
    public void Caida(GameObject jugadora)
    {
        if (muriendo) return;
        Reaparecer(jugadora);
        var salud = jugadora.GetComponent<Salud>();
        if (salud != null) salud.RecibirDanio(danioCaida, true);
    }

    // La Salud de la jugadora avisa aquí cuando llega a 0
    void JugadoraSinVida()
    {
        if (!muriendo) StartCoroutine(MorirYReaparecer());
    }

    // Animación de morir, y vuelta al último punto de control con la vida llena
    IEnumerator MorirYReaparecer()
    {
        muriendo = true;
        var movimiento = jugadora.GetComponent<PlayerMovement>();
        if (movimiento != null) movimiento.Die();

        yield return new WaitForSeconds(esperaAlMorir);

        Reaparecer(jugadora);
        saludJugadora.Restaurar();
        if (movimiento != null) movimiento.Revivir();
        muriendo = false;
    }

    void OnDestroy()
    {
        if (saludJugadora != null) saludJugadora.AlMorir -= JugadoraSinVida;
    }

    // La llama la bandera de meta
    public void Victoria()
    {
        Victoria(null);
    }

    // Igual, pero con un mensaje extra en el panel (por ejemplo, el del cofre)
    public void Victoria(string mensajeExtra)
    {
        if (panelVictoria == null || panelVictoria.activeSelf) return;

        // Lo recogido en el nivel pasa al monedero, para gastarlo en la tienda
        if (guardaProgreso)
        {
            DatosJugador.Monedas += monedas;
            DatosJugador.Gemas += gemas;
            DatosJugador.MarcarNivelCompletado(SceneManager.GetActiveScene().name);
        }

        panelVictoria.SetActive(true);
        string siguiente = NombreSiguienteNivel();
        if (botonSiguiente != null) botonSiguiente.SetActive(siguiente != null);

        if (textoResultado != null)
        {
            textoResultado.text = "Gemas: " + gemas + " / " + totalGemas + "\nMonedas: " + monedas + " / " + totalMonedas;
            if (!string.IsNullOrEmpty(mensajeExtra))
                textoResultado.text += "\n\n" + mensajeExtra;
            if (siguiente == null && guardaProgreso)
                textoResultado.text += "\n\n¡Has superado todos los niveles!";
        }

        Time.timeScale = 0f; // paramos el juego mientras se ve el panel
    }

    // El nivel que va detrás de este en la lista de escenas (File > Build Profiles),
    // o null si no hay más niveles (la escena siguiente no empieza por "Nivel")
    public static string NombreSiguienteNivel()
    {
        int siguiente = SceneManager.GetActiveScene().buildIndex + 1;
        if (siguiente <= 0 || siguiente >= SceneManager.sceneCountInBuildSettings) return null;

        string ruta = SceneUtility.GetScenePathByBuildIndex(siguiente);
        string nombre = System.IO.Path.GetFileNameWithoutExtension(ruta);
        return nombre.StartsWith("Nivel") ? nombre : null;
    }

    // ---- Botones ----

    // Botón CONTINUAR
    public void SiguienteNivel()
    {
        string siguiente = NombreSiguienteNivel();
        if (siguiente != null) SceneManager.LoadScene(siguiente);
        else VolverAlMenu();
    }

    public void Reiniciar()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void VolverAlMenu()
    {
        SceneManager.LoadScene(escenaMenu);
    }
}
