using UnityEngine;
using UnityEngine.SceneManagement;

// Controla los botones de la pantalla de inicio.
// Va en el objeto "GestorMenu" de la escena MenuInicio.
public class MenuPrincipal : MonoBehaviour
{
    [Tooltip("Nombre EXACTO de la escena donde empieza el juego (tiene que estar en la lista de escenas).")]
    public string escenaJuego = "SampleScene";

    [Tooltip("Panel con las instrucciones (se abre con el botón ?)")]
    public GameObject panelAyuda;

    void Start()
    {
        // Al empezar, el panel de ayuda está cerrado
        if (panelAyuda != null) panelAyuda.SetActive(false);
    }

    // Botón JUGAR
    public void Jugar()
    {
        SceneManager.LoadScene(escenaJuego);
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
