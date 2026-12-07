using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Controla los botones de la pantalla de inicio.
// Va en el objeto "GestorMenu" de la escena MenuInicio.
public class MenuPrincipal : MonoBehaviour
{
    [Header("Escenas (nombres EXACTOS, y tienen que estar en la lista de escenas)")]
    public string escenaTutorial = "Nivel0_Tutorial";
    public string escenaTienda = "Tienda";

    [Tooltip("Los niveles de la partida, EN ORDEN. Cuando crees el nivel 2, añádelo aquí detrás.")]
    public string[] niveles = { "Nivel1_Bosque", "Nivel2_Islas" };

    [Header("Interfaz")]
    [Tooltip("Panel con las instrucciones (se abre con el botón ?)")]
    public GameObject panelAyuda;

    [Tooltip("Texto bajo el botón JUGAR que muestra el progreso guardado")]
    public Text textoProgreso;

    void Start()
    {
        // Al empezar, el panel de ayuda está cerrado
        if (panelAyuda != null) panelAyuda.SetActive(false);
        MostrarProgreso();
    }

    // Botón JUGAR: la partida de verdad. Sigue por el primer nivel que no se haya superado.
    public void Jugar()
    {
        if (niveles.Length == 0) return;
        int posicion = DatosJugador.PosicionNivelActual(niveles);
        SceneManager.LoadScene(niveles[posicion]);
    }

    // Botón TUTORIAL: para practicar (no cuenta para la partida)
    public void JugarTutorial()
    {
        SceneManager.LoadScene(escenaTutorial);
    }

    // Botón TIENDA
    public void AbrirTienda()
    {
        SceneManager.LoadScene(escenaTienda);
    }

    // Ej.: "Nivel 1  ·  35 monedas  ·  4 gemas"
    void MostrarProgreso()
    {
        if (textoProgreso == null || niveles.Length == 0) return;

        int nivel = DatosJugador.PosicionNivelActual(niveles) + 1;
        textoProgreso.text = "Nivel " + nivel + "   ·   " + DatosJugador.Monedas + " monedas   ·   " + DatosJugador.Gemas + " gemas";
    }

    // Botón ?
    public void AbrirAyuda()
    {
        panelAyuda.SetActive(true);
    }

    // Botón ✓ del panel de ayuda
    public void CerrarAyuda()
    {
        panelAyuda.SetActive(false);
    }

    // Botón SALIR
    public void Salir()
    {
        Debug.Log("Saliendo del juego...");
        Application.Quit();

#if UNITY_EDITOR
        // En el editor Application.Quit() no hace nada, así que paramos el Play
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}
