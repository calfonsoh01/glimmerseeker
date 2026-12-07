using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

// Piezas de interfaz que se repiten: el marcador de los niveles, los huecos de la mochila...
// Lo usan los constructores de niveles, la tienda y  Herramientas > Actualizar interfaz de los niveles.
public static class ConstructorInterfaz
{
    // ---- Assets ----
    public const string IconoMonedas = "Assets/UI/Resource Vector Graphics/UI_Graphic_Resource_Coins.png";
    public const string IconoGemas = "Assets/UI/Resource Vector Graphics/UI_Graphic_Resource_Gems.png";
    // Icono de la vida: la pócima roja con amapola del pack "2D Potions&Flowers"
    public const string PocionesFlores = "Assets/2D Potions&Flowers/Sprites/M_jars.png";
    public const string DibujoVida = "M_jars_7";
    const string BotonMorado = "Assets/Buttons/PNG/7button_green_middle.png";
    public const string FondoHueco = "Assets/FantasyIconsPackFree/ItemBackgrounds/Brown.png";
    public const string RutaCatalogo = "Assets/Datos/Catalogo.asset";
    public const string IconoMochila = "Assets/Sprites/UI/Mochila.png";
    const string BotonAzul = "Assets/Buttons/PNG/5button_blue_middle.png";
    const string BotonVerde = "Assets/Buttons/PNG/6button_green_middle.png";

    public static readonly Color Dorado = new Color(1f, 0.84f, 0.32f);
    public static readonly Color Crema = new Color(1f, 0.95f, 0.82f);
    public static readonly Color MarronOscuro = new Color(0.22f, 0.13f, 0.06f);
    public static readonly Color FondoPanel = new Color(0.16f, 0.10f, 0.05f, 0.85f);

    public static Sprite S(string ruta) { return CrearNivelTutorial.CargarSprite(ruta); }

    // Panel con esquinas redondeadas (el dibujo "UISprite" que trae Unity)
    public static Image Panel(string nombre, Transform padre, Color color, float grosorBorde)
    {
        var img = CrearNivelTutorial.CrearImagen(nombre, padre, AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd"));
        img.type = Image.Type.Sliced;
        img.color = color;
        if (grosorBorde > 0) CrearNivelTutorial.Borde(img.gameObject, Crema, grosorBorde);
        return img;
    }

    // Coloca un RectTransform con la esquina de arriba a la izquierda en "posicion" (dentro de su padre)
    public static void ArribaIzquierda(RectTransform r, Vector2 posicion, Vector2 tamano)
    {
        r.anchorMin = r.anchorMax = new Vector2(0, 1);
        r.pivot = new Vector2(0, 1);
        r.anchoredPosition = posicion;
        r.sizeDelta = tamano;
    }

    public static Image Icono(string nombre, Transform padre, Sprite sprite, Vector2 posicion, float tamano)
    {
        var img = CrearNivelTutorial.CrearImagen(nombre, padre, sprite);
        img.preserveAspect = true;
        img.raycastTarget = false;
        ArribaIzquierda(img.rectTransform, posicion, new Vector2(tamano, tamano));
        return img;
    }

    public static Catalogo CargarCatalogo()
    {
        var catalogo = AssetDatabase.LoadAssetAtPath<Catalogo>(RutaCatalogo);
        if (catalogo == null) catalogo = CrearTienda.CrearCatalogo();
        return catalogo;
    }

    // =====================================================================
    //  MARCADOR DE LOS NIVELES
    // =====================================================================
    //   ┌──────────────────────────────┐
    //   │ 🧪 [████████ 80/100 ]        │   arriba a la izquierda
    //   │ 🪙 12 / 30     💎 2 / 5      │
    //   └──────────────────────────────┘
    //   [1][2][3][4][5][6]                abajo a la izquierda (la mochila)
//   + el botón de la mochila arriba a la derecha, que abre el inventario
    public static void Marcador(Transform canvas, GestorNivel gestor)
    {
        // ---- Panel de arriba: vida, monedas y gemas ----
        var panel = Panel("Marcador", canvas, FondoPanel, 2f);
        panel.raycastTarget = false;
        ArribaIzquierda(panel.rectTransform, new Vector2(24, -24), new Vector2(350, 112));
        var p = panel.transform;

        Icono("IconoVida", p, ConstructorNivel.SpriteDe(PocionesFlores, DibujoVida), new Vector2(12, -10), 42);
        var zonaBarra = new GameObject("BarraVida", typeof(RectTransform)).GetComponent<RectTransform>();
        zonaBarra.SetParent(p, false);
        ArribaIzquierda(zonaBarra, new Vector2(60, -17), new Vector2(274, 28));
        BarraVida.CrearBarra(zonaBarra, 18);

        Icono("IconoMonedas", p, S(IconoMonedas), new Vector2(14, -62), 38);
        gestor.textoMonedas = Contador("TextoMonedas", p, new Vector2(58, -62));

        Icono("IconoGemas", p, S(IconoGemas), new Vector2(184, -62), 38);
        gestor.textoGemas = Contador("TextoGemas", p, new Vector2(226, -62));

        // ---- Mochila abajo a la izquierda ----
        const float hueco = 62f, separacion = 8f, margen = 10f;
        int n = DatosJugador.TamanoMochila;
        var barra = Panel("Mochila", canvas, FondoPanel, 2f);
        var rb = barra.rectTransform;
        rb.anchorMin = rb.anchorMax = rb.pivot = Vector2.zero;
        rb.anchoredPosition = new Vector2(24, 24);
        rb.sizeDelta = new Vector2(n * hueco + (n - 1) * separacion + margen * 2, hueco + margen * 2);

        var mochila = barra.gameObject.AddComponent<MochilaNivel>();
        mochila.catalogo = CargarCatalogo();
        mochila.huecos = new HuecoMochila[n];
        for (int i = 0; i < n; i++)
        {
            mochila.huecos[i] = Hueco("Hueco" + (i + 1), barra.transform, hueco, (i + 1).ToString());
            ArribaIzquierda((RectTransform)mochila.huecos[i].transform,
                new Vector2(margen + i * (hueco + separacion), -margen), new Vector2(hueco, hueco));
        }

        // Todo por detrás del panel de victoria
        var victoria = canvas.Find("PanelVictoria");
        if (victoria != null)
        {
            panel.transform.SetSiblingIndex(victoria.GetSiblingIndex());
            barra.transform.SetSiblingIndex(victoria.GetSiblingIndex());
        }

        // Botón de la mochila y el inventario (pausa)
        Inventario(canvas, mochila);

        // Botón CONTINUAR en el panel de victoria
        BotonContinuar(canvas, gestor);
    }

    // =====================================================================
    //  PANEL DE VICTORIA: [REPETIR] [CONTINUAR] [MENÚ]
    // =====================================================================
    public static void BotonContinuar(Transform canvas, GestorNivel gestor)
    {
        var caja = canvas.Find("PanelVictoria/Caja");
        if (caja == null)
        {
            Debug.LogWarning("No encuentro PanelVictoria/Caja para poner el botón CONTINUAR");
            return;
        }

        // Si ya estaba (al usar otra vez la herramienta), lo quitamos y lo hacemos de nuevo
        var viejo = caja.Find("BotonContinuar");
        if (viejo != null) Object.DestroyImmediate(viejo.gameObject);

        var repetir = caja.Find("BotonRepetir");
        var menu = caja.Find("BotonMenuVictoria");
        float anchoCaja = ((RectTransform)caja).sizeDelta.x;
        float y = repetir != null ? ((RectTransform)repetir).anchoredPosition.y : -250f;

        // Tres botones del mismo tamaño, repartidos a lo ancho de la caja
        float hueco = anchoCaja / 3f;
        var tamano = new Vector2(Mathf.Min(360f, hueco - 30f), 0f);
        tamano.y = tamano.x * 0.43f;

        if (repetir != null)
        {
            var r = (RectTransform)repetir;
            r.sizeDelta = tamano;
            r.anchoredPosition = new Vector2(-hueco, y);
            repetir.GetComponent<Image>().sprite = S(BotonMorado);
        }
        if (menu != null)
        {
            var r = (RectTransform)menu;
            r.sizeDelta = tamano;
            r.anchoredPosition = new Vector2(hueco, y);
        }

        var continuar = CrearNivelTutorial.CrearBotonSprite("BotonContinuar", caja, S(BotonVerde), tamano, new Vector2(0, y), "CONTINUAR", 44);
        UnityEditor.Events.UnityEventTools.AddPersistentListener(continuar.onClick, gestor.SiguienteNivel);
        gestor.botonSiguiente = continuar.gameObject;
    }

    // =====================================================================
    //  INVENTARIO (botón de la mochila + panel que pausa el juego)
    // =====================================================================
    //   Botón arriba a la derecha, al lado del de menú.
    //   ┌─────────────── MOCHILA ───────────────┐
    //   │          Juego en pausa               │
    //   │      🪙 35 +5          💎 3           │
    //   │  [1] [2] [3] [4] [5] [6]              │
    //   │   Pócima roja · Recupera 60% de vida  │
    //   │       [ USAR ]     [ CERRAR ]         │
    //   │         En la mano: Hacha             │
    //   └───────────────────────────────────────┘
    public static void Inventario(Transform canvas, MochilaNivel mochilaRapida)
    {
        var inventario = new GameObject("Inventario", typeof(RectTransform)).AddComponent<InventarioNivel>();
        inventario.transform.SetParent(canvas, false);
        CrearNivelTutorial.Estirar((RectTransform)inventario.transform);
        inventario.catalogo = CargarCatalogo();
        inventario.mochilaRapida = mochilaRapida;

        // Botón con el dibujo de la mochila (a la izquierda del botón de menú)
        var abrir = CrearNivelTutorial.CrearBotonSprite("BotonMochila", inventario.transform, S(IconoMochila), new Vector2(110, 110), Vector2.zero, null, 0);
        var ra = abrir.GetComponent<RectTransform>();
        ra.anchorMin = ra.anchorMax = new Vector2(1, 1);
        ra.anchoredPosition = new Vector2(-215, -90);
        UnityEditor.Events.UnityEventTools.AddPersistentListener(abrir.onClick, inventario.Abrir);

        var tecla = CrearNivelTutorial.CrearTexto("Tecla", abrir.transform, "I", 24, Crema);
        var rt = tecla.rectTransform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1, 0);
        rt.anchoredPosition = new Vector2(2, -2);
        rt.sizeDelta = new Vector2(30, 30);
        CrearNivelTutorial.Borde(tecla.gameObject, MarronOscuro, 2);

        // Velo oscuro (tapa todo y no deja pulsar lo de detrás)
        var velo = CrearNivelTutorial.CrearImagen("PanelInventario", inventario.transform, null);
        CrearNivelTutorial.Estirar(velo.rectTransform);
        velo.color = new Color(0, 0, 0, 0.6f);
        inventario.panel = velo.gameObject;

        var caja = Panel("Caja", velo.transform, new Color(0.45f, 0.28f, 0.14f), 5f);
        caja.rectTransform.sizeDelta = new Vector2(1000, 720);
        var c = caja.transform;

        var icono = CrearNivelTutorial.CrearImagen("Icono", c, S(IconoMochila));
        icono.preserveAspect = true;
        icono.raycastTarget = false;
        icono.rectTransform.sizeDelta = new Vector2(90, 90);
        icono.rectTransform.anchoredPosition = new Vector2(-190, 290);
        var titulo = Texto("Titulo", c, "MOCHILA", 64, Dorado, new Vector2(40, 290), new Vector2(400, 90));
        CrearNivelTutorial.Borde(titulo.gameObject, MarronOscuro, 4);
        var pausa = Texto("Pausa", c, "Juego en pausa", 26, Crema, new Vector2(0, 230), new Vector2(500, 36));
        pausa.fontStyle = FontStyle.Italic;

        // Monedas y gemas
        Icono("IconoMonedas", c, S(IconoMonedas), Vector2.zero, 56);
        CentrarIcono(c.Find("IconoMonedas"), new Vector2(-260, 155));
        inventario.textoMonedas = Texto("TextoMonedas", c, "0", 40, Color.white, new Vector2(-120, 155), new Vector2(220, 60));
        inventario.textoMonedas.alignment = TextAnchor.MiddleLeft;
        CrearNivelTutorial.Borde(inventario.textoMonedas.gameObject, MarronOscuro, 3);

        Icono("IconoGemas", c, S(IconoGemas), Vector2.zero, 56);
        CentrarIcono(c.Find("IconoGemas"), new Vector2(110, 155));
        inventario.textoGemas = Texto("TextoGemas", c, "0", 40, Color.white, new Vector2(250, 155), new Vector2(220, 60));
        inventario.textoGemas.alignment = TextAnchor.MiddleLeft;
        CrearNivelTutorial.Borde(inventario.textoGemas.gameObject, MarronOscuro, 3);

        // Los 6 huecos
        int n = DatosJugador.TamanoMochila;
        const float tam = 120f, sep = 20f;
        float inicio = -(n * tam + (n - 1) * sep) / 2f + tam / 2f;
        inventario.huecos = new HuecoMochila[n];
        for (int i = 0; i < n; i++)
        {
            var h = Hueco("Hueco" + (i + 1), c, tam, (i + 1).ToString());
            h.GetComponent<RectTransform>().anchoredPosition = new Vector2(inicio + i * (tam + sep), 20);
            inventario.huecos[i] = h;
        }

        inventario.textoSeleccion = Texto("Seleccion", c, "", 30, Crema, new Vector2(0, -95), new Vector2(900, 50));
        CrearNivelTutorial.Borde(inventario.textoSeleccion.gameObject, MarronOscuro, 2);

        inventario.botonUsar = CrearNivelTutorial.CrearBotonSprite("BotonUsar", c, S(BotonAzul), new Vector2(300, 110), new Vector2(-175, -200), "USAR", 44);
        inventario.textoUsar = inventario.botonUsar.GetComponentInChildren<Text>();
        var cerrar = CrearNivelTutorial.CrearBotonSprite("BotonCerrar", c, S(BotonVerde), new Vector2(300, 110), new Vector2(175, -200), "CERRAR", 44);
        UnityEditor.Events.UnityEventTools.AddPersistentListener(cerrar.onClick, inventario.Cerrar);

        inventario.textoArma = Texto("Arma", c, "En la mano: nada", 28, Dorado, new Vector2(0, -300), new Vector2(800, 44));
        CrearNivelTutorial.Borde(inventario.textoArma.gameObject, MarronOscuro, 2);

        velo.gameObject.SetActive(false);

        // Por detrás del panel de victoria
        var victoria = canvas.Find("PanelVictoria");
        if (victoria != null) inventario.transform.SetSiblingIndex(victoria.GetSiblingIndex());
    }

    static void CentrarIcono(Transform icono, Vector2 posicion)
    {
        var r = (RectTransform)icono;
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.5f);
        r.anchoredPosition = posicion;
    }

    static Text Texto(string nombre, Transform padre, string contenido, int tamano, Color color, Vector2 posicion, Vector2 caja)
    {
        var t = CrearNivelTutorial.CrearTexto(nombre, padre, contenido, tamano, color);
        t.rectTransform.anchoredPosition = posicion;
        t.rectTransform.sizeDelta = caja;
        return t;
    }

    static Text Contador(string nombre, Transform padre, Vector2 posicion)
    {
        var t = CrearNivelTutorial.CrearTexto(nombre, padre, "0 / 0", 26, Color.white);
        t.alignment = TextAnchor.MiddleLeft;
        ArribaIzquierda(t.rectTransform, posicion, new Vector2(120, 38));
        CrearNivelTutorial.Borde(t.gameObject, MarronOscuro, 2);
        return t;
    }

    // =====================================================================
    //  HUECO DE LA MOCHILA
    // =====================================================================

    // "numero" es el texto pequeño de la esquina (la tecla), o null para no ponerlo
    public static HuecoMochila Hueco(string nombre, Transform padre, float tamano, string numero)
    {
        var fondo = CrearNivelTutorial.CrearImagen(nombre, padre, S(FondoHueco));
        fondo.rectTransform.sizeDelta = new Vector2(tamano, tamano);
        var marco = fondo.gameObject.AddComponent<Outline>();
        marco.effectColor = MarronOscuro;
        marco.effectDistance = new Vector2(2, -2);
        var boton = fondo.gameObject.AddComponent<Button>();

        var icono = CrearNivelTutorial.CrearImagen("Icono", fondo.transform, null);
        icono.preserveAspect = true;
        icono.raycastTarget = false;
        CrearNivelTutorial.Estirar(icono.rectTransform);
        float m = tamano * 0.12f;
        icono.rectTransform.offsetMin = new Vector2(m, m);
        icono.rectTransform.offsetMax = new Vector2(-m, -m);
        icono.enabled = false;

        Text texto = null;
        if (!string.IsNullOrEmpty(numero))
        {
            texto = CrearNivelTutorial.CrearTexto("Tecla", fondo.transform, numero, Mathf.RoundToInt(tamano * 0.28f), Crema);
            var r = texto.rectTransform;
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(1, 0);
            r.anchoredPosition = new Vector2(-3, 1);
            r.sizeDelta = new Vector2(tamano * 0.35f, tamano * 0.35f);
            texto.alignment = TextAnchor.LowerRight;
            CrearNivelTutorial.Borde(texto.gameObject, MarronOscuro, 1.5f);
        }

        var h = fondo.gameObject.AddComponent<HuecoMochila>();
        h.fondo = fondo;
        h.icono = icono;
        h.marco = marco;
        h.numero = texto;
        h.boton = boton;
        return h;
    }
}
