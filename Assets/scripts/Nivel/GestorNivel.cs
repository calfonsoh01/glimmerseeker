using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// El "cerebro" del nivel: cuenta gemas y monedas, actualiza el marcador,
// hace reaparecer a la jugadora si se cae y muestra el panel de victoria.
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

    [Header("Reaparición")]
    [Tooltip("Dónde vuelve la jugadora si se cae. Los checkpoints lo van cambiando.")]
    public Transform puntoReaparicion;

    [Header("Escenas")]
    public string escenaMenu = "MenuInicio";

    int gemas, monedas;
    int totalGemas, totalMonedas;

    void Awake()
    {
        Instancia = this;
        Time.timeScale = 1f; // por si venimos de un nivel terminado (el juego estaba parado)
    }

    void Start()
    {
        if (panelVictoria != null) panelVictoria.SetActive(false);
        ActualizarMarcador();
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

    // La llama la zona de caída
    public void Reaparecer(GameObject jugadora)
    {
        jugadora.transform.position = puntoReaparicion.position;
        var rb = jugadora.GetComponent<Rigidbody2D>();
        if (rb != null) rb.linearVelocity = Vector2.zero;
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
        DatosJugador.Monedas += monedas;
        DatosJugador.Gemas += gemas;
        DatosJugador.MarcarNivelCompletado(SceneManager.GetActiveScene().name);

        panelVictoria.SetActive(true);
        if (textoResultado != null)
        {
            textoResultado.text = "Gemas: " + gemas + " / " + totalGemas + "\nMonedas: " + monedas + " / " + totalMonedas;
            if (!string.IsNullOrEmpty(mensajeExtra))
                textoResultado.text += "\n\n" + mensajeExtra;
        }

        Time.timeScale = 0f; // paramos el juego mientras se ve el panel
    }

    // ---- Botones ----
    public void Reiniciar()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void VolverAlMenu()
    {
        SceneManager.LoadScene(escenaMenu);
    }
}
