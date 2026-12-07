using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// La tienda (escena "Tienda"). Tiene tres pestañas:
//   0 PERSONAJES        elegir skin (solo las rescatadas en los cofres; no se compran)
//   1 PÓCIMAS           se compran con monedas (o gemas) y van a la mochila
//   2 ARMAS             igual; luego se equipan desde la mochila
// A la derecha está la MOCHILA: al pulsar un hueco se puede equipar el arma o vender el objeto.
//
// Las fichas no están hechas a mano: al abrir una pestaña se copia la ficha "Plantilla"
// una vez por cada cosa. Así, si añades un objeto al Catalogo, aparece solo.
public class Tienda : MonoBehaviour
{
    [Header("Qué se vende")]
    public Catalogo catalogo;
    public SkinJugadora.Skin[] skins;
    [Tooltip("Dónde se rescata cada personaje (mismo orden que las skins). Vacío = aún no está en ningún nivel")]
    public string[] dondeSeConsigue;

    [Header("Pestañas")]
    public Image[] pestanas;              // PERSONAJES, PÓCIMAS, ARMAS
    public Transform contenedorFichas;
    public FichaTienda plantilla;

    [Header("Mochila")]
    public HuecoMochila[] huecos;
    public Text textoSeleccion;
    public Button botonEquipar;
    public Button botonVender;
    public Text textoVender;

    [Header("Monedero y mensajes")]
    public Text textoMonedas;
    public Text textoGemas;
    public Text textoMensaje;

    [Header("Dibujos")]
    public Sprite iconoMoneda;
    public Sprite iconoGema;
    public Sprite botonComprar;   // verde
    public Sprite botonUsar;      // azul
    public Sprite botonApagado;   // madera
    public Sprite pestanaElegida;
    public Sprite pestanaNormal;

    [Header("Escenas")]
    public string escenaMenu = "MenuInicio";

    int pestanaActual;
    int huecoSeleccionado = -1;
    float finMensaje;
    readonly List<GameObject> fichas = new List<GameObject>();

    void Start()
    {
        Time.timeScale = 1f;
        plantilla.gameObject.SetActive(false);

        // Cada pestaña y cada hueco llama a su función con su número
        for (int i = 0; i < pestanas.Length; i++)
        {
            int n = i; // copia para el botón (si no, todos usarían el último valor de i)
            pestanas[i].GetComponent<Button>().onClick.AddListener(() => MostrarPestana(n));
        }
        for (int i = 0; i < huecos.Length; i++)
        {
            int n = i;
            huecos[i].boton.onClick.AddListener(() => SeleccionarHueco(n));
        }
        botonEquipar.onClick.AddListener(EquiparSeleccionado);
        botonVender.onClick.AddListener(VenderSeleccionado);

        textoMensaje.text = "";
        DatosJugador.LimpiarMochila(id => catalogo.Buscar(id) != null);
        MostrarPestana(0);
    }

    void Update()
    {
        // El mensaje se borra solo después de unos segundos
        if (textoMensaje.text != "" && Time.time > finMensaje) textoMensaje.text = "";
    }

    // =====================================================================
    //  PESTAÑAS Y FICHAS
    // =====================================================================

    public void MostrarPestana(int numero)
    {
        pestanaActual = numero;
        for (int i = 0; i < pestanas.Length; i++)
            pestanas[i].sprite = i == numero ? pestanaElegida : pestanaNormal;

        // Quitamos las fichas de la pestaña anterior
        foreach (var f in fichas) Destroy(f);
        fichas.Clear();

        if (numero == 0)
        {
            for (int i = 0; i < skins.Length; i++) CrearFichaSkin(i);
        }
        else
        {
            foreach (var objeto in catalogo.objetos)
            {
                if (objeto == null) continue;
                bool esArma = objeto.EsArma;
                if ((numero == 2) == esArma) CrearFichaObjeto(objeto);
            }
        }
        ActualizarMonedero();
        ActualizarMochila();
    }

    FichaTienda NuevaFicha()
    {
        var ficha = Instantiate(plantilla, contenedorFichas);
        ficha.gameObject.SetActive(true);
        fichas.Add(ficha.gameObject);
        return ficha;
    }

    void CrearFichaSkin(int numero)
    {
        var skin = skins[numero];
        var ficha = NuevaFicha();
        ficha.icono.sprite = skin.retrato;
        ficha.nombre.text = skin.nombre;

        bool desbloqueada = DatosJugador.SkinDesbloqueada(numero);
        bool enUso = DatosJugador.SkinElegida == numero;

        if (enUso)
        {
            ficha.descripcion.text = "Es tu personaje";
            ficha.grupoPrecio.SetActive(false);
            PonerBoton(ficha, "EN USO", botonApagado, false);
        }
        else if (desbloqueada)
        {
            ficha.descripcion.text = "Desbloqueado";
            ficha.grupoPrecio.SetActive(false);
            PonerBoton(ficha, "USAR", botonUsar, true);
            ficha.boton.onClick.AddListener(() => UsarSkin(numero));
        }
        else
        {
            // Bloqueado: se ve en sombra y dice dónde se rescata
            ficha.icono.color = new Color(0.1f, 0.08f, 0.06f, 1f);
            ficha.nombre.text = "???";
            string donde = dondeSeConsigue != null && numero < dondeSeConsigue.Length ? dondeSeConsigue[numero] : "";
            ficha.descripcion.text = string.IsNullOrEmpty(donde) ? "Se rescata en un\nnivel futuro" : "Se rescata en el cofre\ndel " + donde;
            ficha.grupoPrecio.SetActive(false);
            PonerBoton(ficha, "BLOQUEADO", botonApagado, false);
        }
    }

    void CrearFichaObjeto(Objeto objeto)
    {
        var ficha = NuevaFicha();
        ficha.icono.sprite = objeto.icono;
        ficha.nombre.text = objeto.nombre;
        ficha.descripcion.text = objeto.Efecto();
        PonerPrecio(ficha, objeto.precioMonedas, objeto.precioGemas);

        if (objeto.EsArma && DatosJugador.TieneEnMochila(objeto.id))
            PonerBoton(ficha, "YA LA TIENES", botonApagado, false);
        else
        {
            PonerBoton(ficha, "COMPRAR", botonComprar, true);
            ficha.boton.onClick.AddListener(() => Comprar(objeto));
        }
    }

    void PonerPrecio(FichaTienda ficha, int monedas, int gemas)
    {
        ficha.grupoPrecio.SetActive(true);
        bool enGemas = gemas > 0;
        ficha.iconoPrecio.sprite = enGemas ? iconoGema : iconoMoneda;
        ficha.precio.text = (enGemas ? gemas : monedas).ToString();
    }

    void PonerBoton(FichaTienda ficha, string texto, Sprite dibujo, bool activo)
    {
        ficha.textoBoton.text = texto;
        ficha.imagenBoton.sprite = dibujo;
        ficha.boton.interactable = activo;
    }

    // =====================================================================
    //  COMPRAR
    // =====================================================================

    void Comprar(Objeto objeto)
    {
        if (DatosJugador.MochilaLlena())
        {
            Mensaje("¡La mochila está llena! Vende algo primero.");
            return;
        }
        if (!DatosJugador.Pagar(objeto.precioMonedas, objeto.precioGemas))
        {
            Mensaje(objeto.precioGemas > 0 ? "No tienes gemas suficientes." : "No tienes monedas suficientes.");
            return;
        }

        DatosJugador.MeterEnMochila(objeto.id);

        // La primera arma que compras se equipa sola
        if (objeto.EsArma && DatosJugador.ArmaEquipada == "")
            DatosJugador.ArmaEquipada = objeto.id;

        Mensaje("¡Has comprado: " + objeto.nombre + "!");
        MostrarPestana(pestanaActual); // para refrescar botones y monedero
    }

    void UsarSkin(int numero)
    {
        DatosJugador.SkinElegida = numero;
        Mensaje("Ahora juegas con: " + skins[numero].nombre);
        MostrarPestana(0);
    }

    // =====================================================================
    //  MOCHILA
    // =====================================================================

    void ActualizarMochila()
    {
        var contenido = DatosJugador.Mochila();
        string arma = DatosJugador.ArmaEquipada;

        for (int i = 0; i < huecos.Length; i++)
        {
            var objeto = catalogo.Buscar(contenido[i]);
            huecos[i].Mostrar(objeto, objeto != null && objeto.id == arma, i == huecoSeleccionado);
        }

        // Info del hueco seleccionado y sus botones
        var elegido = huecoSeleccionado >= 0 ? catalogo.Buscar(contenido[huecoSeleccionado]) : null;
        if (elegido == null)
        {
            huecoSeleccionado = -1;
            textoSeleccion.text = "Pulsa un objeto de la mochila\npara equiparlo o venderlo";
            botonEquipar.gameObject.SetActive(false);
            botonVender.gameObject.SetActive(false);
            return;
        }

        textoSeleccion.text = elegido.nombre + "\n" + elegido.Efecto();
        botonEquipar.gameObject.SetActive(elegido.EsArma && elegido.id != arma);
        botonVender.gameObject.SetActive(true);
        textoVender.text = "VENDER +" + (elegido.precioGemas > 0 ? elegido.VentaGemas + " gemas" : elegido.VentaMonedas + " monedas");
    }

    void SeleccionarHueco(int numero)
    {
        // Pulsar otra vez el mismo hueco lo deselecciona
        huecoSeleccionado = huecoSeleccionado == numero ? -1 : numero;
        ActualizarMochila();
    }

    void EquiparSeleccionado()
    {
        var objeto = catalogo.Buscar(DatosJugador.Mochila()[huecoSeleccionado]);
        if (objeto == null || !objeto.EsArma) return;
        DatosJugador.ArmaEquipada = objeto.id;
        Mensaje("Llevas en la mano: " + objeto.nombre);
        ActualizarMochila();
    }

    void VenderSeleccionado()
    {
        var objeto = catalogo.Buscar(DatosJugador.SacarDeMochila(huecoSeleccionado));
        if (objeto == null) return;
        DatosJugador.Monedas += objeto.VentaMonedas;
        DatosJugador.Gemas += objeto.VentaGemas;
        huecoSeleccionado = -1;
        Mensaje("Has vendido: " + objeto.nombre);
        MostrarPestana(pestanaActual);
    }

    // =====================================================================
    //  OTROS
    // =====================================================================

    void ActualizarMonedero()
    {
        textoMonedas.text = DatosJugador.Monedas.ToString();
        textoGemas.text = DatosJugador.Gemas.ToString();
    }

    void Mensaje(string texto)
    {
        textoMensaje.text = texto;
        finMensaje = Time.time + 2.5f;
    }

    // Botón VOLVER
    public void VolverAlMenu()
    {
        SceneManager.LoadScene(escenaMenu);
    }
}
