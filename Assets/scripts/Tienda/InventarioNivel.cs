using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// El inventario dentro de los niveles.
// Se abre con el botón de la mochila (arriba a la derecha) o con la tecla I / Tab,
// y mientras está abierto el juego está en PAUSA.
// Enseña las monedas y gemas, los 6 huecos de la mochila y el arma que llevas.
// Al pulsar un hueco se puede USAR (pócima) o EQUIPAR (arma).
// Se cierra con el botón CERRAR, con I / Tab o con Escape.
public class InventarioNivel : MonoBehaviour
{
    public Catalogo catalogo;
    public GameObject panel;           // el velo oscuro con la caja (se enciende y apaga)
    public MochilaNivel mochilaRapida; // la barra de abajo, para que se actualice también

    [Header("Dentro del panel")]
    public HuecoMochila[] huecos;
    public Text textoMonedas;
    public Text textoGemas;
    public Text textoSeleccion;
    public Text textoArma;
    public Button botonUsar;
    public Text textoUsar;

    public bool Abierto { get { return panel != null && panel.activeSelf; } }

    int seleccionado = -1;
    Salud salud;

    void Start()
    {
        var jugadora = GameObject.FindWithTag("Player");
        if (jugadora != null) salud = jugadora.GetComponent<Salud>();

        for (int i = 0; i < huecos.Length; i++)
        {
            int n = i; // copia para el botón
            huecos[i].boton.onClick.AddListener(() => Seleccionar(n));
        }
        botonUsar.onClick.AddListener(UsarSeleccionado);
        panel.SetActive(false);
    }

    void Update()
    {
        var teclado = Keyboard.current;
        if (teclado == null) return;

        bool tecla = teclado.iKey.wasPressedThisFrame || teclado.tabKey.wasPressedThisFrame;
        if (Abierto && (tecla || teclado.escapeKey.wasPressedThisFrame)) Cerrar();
        else if (!Abierto && tecla) Abrir();
    }

    // Botón de la mochila
    public void Abrir()
    {
        if (Abierto) { Cerrar(); return; }
        if (Time.timeScale == 0f) return; // el panel de victoria ya ha parado el juego
        if (salud != null && salud.EstaMuerta) return;

        Time.timeScale = 0f; // PAUSA
        seleccionado = -1;
        panel.SetActive(true);
        Actualizar();
    }

    // Botón CERRAR
    public void Cerrar()
    {
        panel.SetActive(false);
        Time.timeScale = 1f;
        // Soltamos el botón pulsado para que la barra espaciadora no lo vuelva a pulsar
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        if (mochilaRapida != null) mochilaRapida.Actualizar();
    }

    void Seleccionar(int hueco)
    {
        seleccionado = seleccionado == hueco ? -1 : hueco;
        Actualizar();
    }

    void UsarSeleccionado()
    {
        if (seleccionado < 0) return;
        var objeto = catalogo.Buscar(DatosJugador.Mochila()[seleccionado]);
        if (objeto == null) return;

        if (objeto.EsArma)
        {
            DatosJugador.ArmaEquipada = objeto.id;
        }
        else if (salud != null && salud.CurarPorcentaje(objeto.curacion))
        {
            DatosJugador.SacarDeMochila(seleccionado);
            seleccionado = -1;
        }
        else
        {
            textoSeleccion.text = "¡Ya tienes la vida llena!";
            return;
        }
        Actualizar();
    }

    void Actualizar()
    {
        // Monedero: lo guardado + lo recogido en este nivel (se guarda al terminarlo)
        var gestor = GestorNivel.Instancia;
        int monedasNivel = gestor != null ? gestor.MonedasRecogidas : 0;
        int gemasNivel = gestor != null ? gestor.GemasRecogidas : 0;
        textoMonedas.text = DatosJugador.Monedas + (monedasNivel > 0 ? "  <color=#9BE36B>+" + monedasNivel + "</color>" : "");
        textoGemas.text = DatosJugador.Gemas + (gemasNivel > 0 ? "  <color=#9BE36B>+" + gemasNivel + "</color>" : "");

        // Huecos
        var contenido = DatosJugador.Mochila();
        string arma = DatosJugador.ArmaEquipada;
        for (int i = 0; i < huecos.Length; i++)
        {
            var o = catalogo.Buscar(contenido[i]);
            huecos[i].Mostrar(o, o != null && o.id == arma, i == seleccionado);
        }

        var armaObjeto = catalogo.Buscar(arma);
        textoArma.text = "En la mano: " + (armaObjeto != null ? armaObjeto.nombre : "nada");

        // Lo que está seleccionado
        var elegido = seleccionado >= 0 ? catalogo.Buscar(contenido[seleccionado]) : null;
        if (elegido == null)
        {
            seleccionado = -1;
            textoSeleccion.text = "Pulsa un objeto para usarlo";
            botonUsar.gameObject.SetActive(false);
            return;
        }
        textoSeleccion.text = elegido.nombre + "  ·  " + elegido.Efecto();
        botonUsar.gameObject.SetActive(!(elegido.EsArma && elegido.id == arma));
        textoUsar.text = elegido.EsArma ? "EQUIPAR" : "USAR";
    }
}
