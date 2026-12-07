using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Herramienta de editor: crea la tienda.
// Menú:  Herramientas > Crear Tienda
//
// Hace tres cosas:
//   1. Los objetos que se venden (Assets/Datos/Objetos) y el Catalogo con todos ellos.
//      Si ya existen, NO los toca: así no se pierden los cambios que hagas en el Inspector.
//   2. La escena "Tienda" (pestañas, fichas, mochila y monedero).
//   3. El botón TIENDA en la pantalla de inicio.
public static class CrearTienda
{
    const string RutaEscena = "Assets/Scenes/Tienda.unity";
    const string RutaMenu = "Assets/Scenes/MenuInicio.unity";
    const string CarpetaDatos = "Assets/Datos";
    const string CarpetaObjetos = "Assets/Datos/Objetos";

    // ---- Assets ----
    const string Iconos = "Assets/FantasyIconsPackFree/Icons/";
    const string Pociones = "Assets/2D Potions&Flowers/Sprites/";
    const string RutaFondo = "Assets/Chibi Monster Free (Unique Skill Animated Prefab with SFX)/Demo/Art/BG.png";
    const string BotonMadera = "Assets/Buttons/PNG/4button_green_middle.png";   // madera sola
    const string BotonAzul = "Assets/Buttons/PNG/5button_blue_middle.png";
    const string BotonVerde = "Assets/Buttons/PNG/6button_green_middle.png";
    const string BotonMorado = "Assets/Buttons/PNG/7button_green_middle.png";
    const string BotonRojo = "Assets/Buttons/PNG/8Button_Midl_Red.png";

    static Color Dorado { get { return ConstructorInterfaz.Dorado; } }
    static Color Crema { get { return ConstructorInterfaz.Crema; } }
    static Color MarronOscuro { get { return ConstructorInterfaz.MarronOscuro; } }

    [MenuItem("Herramientas/Crear Tienda")]
    public static void Crear()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (File.Exists(RutaEscena) && !EditorUtility.DisplayDialog("Tienda",
                "Ya existe la escena Tienda. ¿Quieres sustituirla por una nueva?\n(Los objetos y el catálogo no se tocan.)",
                "Sí, sustituir", "Cancelar"))
            return;

        var skins = CrearSkins.Crear();
        if (skins == null) return;
        var catalogo = CrearCatalogo();

        CrearEscena(catalogo, skins);
        AnadirBotonAlMenu();

        EditorSceneManager.OpenScene(RutaEscena, OpenSceneMode.Single);
        EditorUtility.DisplayDialog("Tienda",
            "¡Listo! Se ha creado:\n\n" +
            "  · La escena Tienda\n" +
            "  · Los objetos en " + CarpetaObjetos + "\n" +
            "  · El botón TIENDA en la pantalla de inicio\n\n" +
            "Los precios y lo que cura o daña cada cosa se cambian en el Inspector, " +
            "seleccionando el objeto en " + CarpetaObjetos + ".", "Vale");
    }

    // =====================================================================
    //  1. OBJETOS Y CATÁLOGO
    // =====================================================================

    public static Catalogo CrearCatalogo()
    {
        if (!AssetDatabase.IsValidFolder(CarpetaDatos)) AssetDatabase.CreateFolder("Assets", "Datos");
        if (!AssetDatabase.IsValidFolder(CarpetaObjetos)) AssetDatabase.CreateFolder(CarpetaDatos, "Objetos");

        var lista = new List<Objeto>
        {
            //            id               nombre              tipo                icono                                                    monedas gemas cura daño
            // ---- Pócimas (las del pack "2D Potions&Flowers" con flores) ----
            Obj("pocion_nenufar", "Pócima de nenúfar", TipoObjeto.Pocion, Flor("M_jars_0"), 20, 0,  15, 0),
            Obj("pocion_narciso", "Pócima de narciso", TipoObjeto.Pocion, Flor("M_jars_4"), 35, 0,  25, 0),
            Obj("pocion_anemona", "Pócima de anémona", TipoObjeto.Pocion, Flor("M_jars_6"), 55, 0,  40, 0),
            Obj("pocion_peonia",  "Pócima de peonía",  TipoObjeto.Pocion, Flor("M_jars_5"), 85, 0,  60, 0),
            Obj("pocion_lirio",   "Pócima de lirio",   TipoObjeto.Pocion, Flor("M_jars_1"),  0, 5,  80, 0),
            Obj("elixir_amapola", "Elixir de amapola", TipoObjeto.Pocion, Flor("M_jars_7"),  0, 8, 100, 0),
            // ---- Armas ----
            Obj("cuchillo",       "Cuchillo",         TipoObjeto.Arma,   Png(Iconos + "MeleeWeapon1H/HunterKnife [Paint].png"),       25, 0, 0, 10),
            Obj("hacha",          "Hacha",            TipoObjeto.Arma,   Png(Iconos + "MeleeWeapon1H/WoodcutterAxe.png"),             50, 0, 0, 20),
            Obj("martillo",       "Martillo",         TipoObjeto.Arma,   Png(Iconos + "MeleeWeapon1H/WarHammer.png"),                 80, 0, 0, 30),
            Obj("espada",         "Espada",           TipoObjeto.Arma,   Png(Iconos + "MeleeWeapon1H/SharpenedInfantrySword.png"),     0, 8, 0, 40),
        };

        string rutaCatalogo = ConstructorInterfaz.RutaCatalogo;
        var catalogo = AssetDatabase.LoadAssetAtPath<Catalogo>(rutaCatalogo);
        if (catalogo == null)
        {
            catalogo = ScriptableObject.CreateInstance<Catalogo>();
            catalogo.objetos = new Objeto[0];
            AssetDatabase.CreateAsset(catalogo, rutaCatalogo);
        }

        // Borramos lo que ya no se vende (la comida y las pócimas sin flor)
        foreach (string id in Retirados)
        {
            string ruta = CarpetaObjetos + "/" + id + ".asset";
            if (AssetDatabase.LoadAssetAtPath<Objeto>(ruta) != null) AssetDatabase.DeleteAsset(ruta);
        }

        // El catálogo: primero los de la lista (en ese orden) y detrás los que hayas añadido tú
        var objetos = new List<Objeto>(lista);
        foreach (var o in catalogo.objetos ?? new Objeto[0])
            if (o != null && !objetos.Contains(o)) objetos.Add(o);
        catalogo.objetos = objetos.ToArray();

        EditorUtility.SetDirty(catalogo);
        AssetDatabase.SaveAssets();
        return catalogo;
    }

    // Crea el archivo del objeto, o devuelve el que ya había (sin cambiarlo)
    static Objeto Obj(string id, string nombre, TipoObjeto tipo, Sprite icono, int monedas, int gemas, int cura, int danio)
    {
        string ruta = CarpetaObjetos + "/" + id + ".asset";
        var existente = AssetDatabase.LoadAssetAtPath<Objeto>(ruta);
        if (existente != null) return existente;

        var o = ScriptableObject.CreateInstance<Objeto>();
        o.id = id;
        o.nombre = nombre;
        o.tipo = tipo;
        o.icono = icono;
        o.precioMonedas = monedas;
        o.precioGemas = gemas;
        o.curacion = cura;
        o.danio = danio;
        AssetDatabase.CreateAsset(o, ruta);
        return o;
    }

    static Sprite Png(string ruta) { return CrearNivelTutorial.CargarSprite(ruta); }
    static Sprite Flor(string dibujo) { return ConstructorNivel.SpriteDe(Pociones + "M_jars.png", dibujo); }

    // Objetos que se vendían antes y ya no (se borran al usar la herramienta)
    static readonly string[] Retirados = { "manzana", "queso", "muslo_pollo", "jamon", "pocion_pequena", "pocion_roja" };

    // =====================================================================
    //  2. ESCENA
    // =====================================================================

    static void CrearEscena(Catalogo catalogo, SkinJugadora.Skin[] skins)
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var camaraGO = new GameObject("Main Camera");
        camaraGO.tag = "MainCamera";
        var camara = camaraGO.AddComponent<Camera>();
        camara.orthographic = true;
        camara.clearFlags = CameraClearFlags.SolidColor;
        camara.backgroundColor = MarronOscuro;
        camaraGO.transform.position = new Vector3(0, 0, -10);

        var canvasGO = new GameObject("Canvas");
        canvasGO.AddComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var escalador = canvasGO.AddComponent<CanvasScaler>();
        escalador.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escalador.referenceResolution = new Vector2(1920, 1080);
        escalador.matchWidthOrHeight = 0.5f;
        canvasGO.AddComponent<GraphicRaycaster>();
        var raiz = canvasGO.transform;

        var tienda = new GameObject("GestorTienda").AddComponent<Tienda>();
        tienda.catalogo = catalogo;
        tienda.skins = skins;
        // Dónde se rescata cada personaje (el número es el de la skin: 1 Pingüino, 2 Mapache...).
        // Cuando un nivel nuevo tenga cofre, añade aquí su personaje.
        tienda.dondeSeConsigue = new string[skins.Length];
        tienda.dondeSeConsigue[1] = "Nivel 1";
        tienda.dondeSeConsigue[2] = "Nivel 2";
        tienda.iconoMoneda = Png(ConstructorInterfaz.IconoMonedas);
        tienda.iconoGema = Png(ConstructorInterfaz.IconoGemas);
        tienda.botonComprar = Png(BotonVerde);
        tienda.botonUsar = Png(BotonAzul);
        tienda.botonApagado = Png(BotonMadera);
        tienda.pestanaElegida = Png(BotonAzul);
        tienda.pestanaNormal = Png(BotonMadera);

        // ---- Fondo (el mismo que la pantalla de inicio, más oscuro) ----
        var fondo = CrearNivelTutorial.CrearImagen("Fondo", raiz, Png(RutaFondo));
        CrearNivelTutorial.Estirar(fondo.rectTransform);
        var ajuste = fondo.gameObject.AddComponent<AspectRatioFitter>();
        ajuste.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        ajuste.aspectRatio = 1950f / 1300f;
        fondo.raycastTarget = false;
        var oscurecer = CrearNivelTutorial.CrearImagen("Oscurecer", raiz, null);
        CrearNivelTutorial.Estirar(oscurecer.rectTransform);
        oscurecer.color = new Color(0, 0, 0, 0.45f);
        oscurecer.raycastTarget = false;

        // ---- Título, mensaje, botón VOLVER y monedero ----
        var titulo = Texto("Titulo", raiz, "TIENDA", 76, Dorado, new Vector2(0, 488), new Vector2(800, 90));
        CrearNivelTutorial.Borde(titulo.gameObject, MarronOscuro, 5);

        tienda.textoMensaje = Texto("Mensaje", raiz, "", 30, Crema, new Vector2(0, 418), new Vector2(1400, 40));
        CrearNivelTutorial.Borde(tienda.textoMensaje.gameObject, MarronOscuro, 3);

        var volver = Boton("BotonVolver", raiz, BotonAzul, new Vector2(240, 100), Vector2.zero, "VOLVER", 40);
        var rv = volver.GetComponent<RectTransform>();
        rv.anchorMin = rv.anchorMax = new Vector2(0, 1);
        rv.anchoredPosition = new Vector2(160, -80);
        UnityEventTools.AddPersistentListener(volver.onClick, tienda.VolverAlMenu);

        CrearMonedero(raiz, tienda);

        // ---- Escaparate (izquierda) y mochila (derecha) ----
        CrearEscaparate(raiz, tienda);
        CrearMochila(raiz, tienda);

        // ---- EventSystem ----
        var es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
        es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>().AssignDefaultActions();
#else
        es.AddComponent<StandaloneInputModule>();
#endif

        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), RutaEscena);

        // A la lista de escenas (si no estaba)
        var escenas = EditorBuildSettings.scenes.Where(s => s.path != RutaEscena).ToList();
        escenas.Add(new EditorBuildSettingsScene(RutaEscena, true));
        EditorBuildSettings.scenes = escenas.ToArray();
    }

    static void CrearMonedero(Transform raiz, Tienda tienda)
    {
        var panel = ConstructorInterfaz.Panel("Monedero", raiz, ConstructorInterfaz.FondoPanel, 2f);
        var r = panel.rectTransform;
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(1, 1);
        r.anchoredPosition = new Vector2(-40, -36);
        r.sizeDelta = new Vector2(380, 88);

        ConstructorInterfaz.Icono("IconoMonedas", panel.transform, tienda.iconoMoneda, new Vector2(18, -14), 60);
        tienda.textoMonedas = Texto("TextoMonedas", panel.transform, "0", 38, Color.white, Vector2.zero, Vector2.zero);
        ConstructorInterfaz.ArribaIzquierda(tienda.textoMonedas.rectTransform, new Vector2(86, -14), new Vector2(100, 60));
        tienda.textoMonedas.alignment = TextAnchor.MiddleLeft;

        ConstructorInterfaz.Icono("IconoGemas", panel.transform, tienda.iconoGema, new Vector2(200, -14), 60);
        tienda.textoGemas = Texto("TextoGemas", panel.transform, "0", 38, Color.white, Vector2.zero, Vector2.zero);
        ConstructorInterfaz.ArribaIzquierda(tienda.textoGemas.rectTransform, new Vector2(268, -14), new Vector2(100, 60));
        tienda.textoGemas.alignment = TextAnchor.MiddleLeft;

        CrearNivelTutorial.Borde(tienda.textoMonedas.gameObject, MarronOscuro, 3);
        CrearNivelTutorial.Borde(tienda.textoGemas.gameObject, MarronOscuro, 3);
    }

    // Panel grande de la izquierda: pestañas arriba y las fichas debajo
    static void CrearEscaparate(Transform raiz, Tienda tienda)
    {
        var panel = ConstructorInterfaz.Panel("Escaparate", raiz, new Color(0.45f, 0.28f, 0.14f, 0.95f), 4f);
        panel.rectTransform.sizeDelta = new Vector2(1180, 880);
        panel.rectTransform.anchoredPosition = new Vector2(-300, -50);
        var p = panel.transform;

        // Pestañas
        string[] nombres = { "PERSONAJES", "PÓCIMAS", "ARMAS" };
        tienda.pestanas = new Image[nombres.Length];
        for (int i = 0; i < nombres.Length; i++)
        {
            var b = Boton("Pestana_" + nombres[i], p, BotonMadera, new Vector2(350, 105), new Vector2(-380 + i * 380, 370), nombres[i], 30);
            tienda.pestanas[i] = b.GetComponent<Image>();
        }

        // Zona de las fichas: se colocan solas en filas de 4
        var zona = new GameObject("Fichas", typeof(RectTransform));
        zona.transform.SetParent(p, false);
        var rz = zona.GetComponent<RectTransform>();
        rz.sizeDelta = new Vector2(1120, 720);
        rz.anchoredPosition = new Vector2(0, -60);
        var rejilla = zona.AddComponent<GridLayoutGroup>();
        rejilla.cellSize = new Vector2(255, 340);
        rejilla.spacing = new Vector2(18, 20);
        rejilla.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        rejilla.constraintCount = 4;
        rejilla.childAlignment = TextAnchor.UpperCenter;
        tienda.contenedorFichas = zona.transform;

        tienda.plantilla = CrearPlantillaFicha(zona.transform);
    }

    // La ficha que se copia por cada cosa que se vende
    static FichaTienda CrearPlantillaFicha(Transform padre)
    {
        var fondo = ConstructorInterfaz.Panel("Plantilla", padre, new Color(0.22f, 0.13f, 0.06f, 0.92f), 2f);
        var f = fondo.transform;
        var ficha = fondo.gameObject.AddComponent<FichaTienda>();

        var marcoIcono = CrearNivelTutorial.CrearImagen("FondoIcono", f, Png(ConstructorInterfaz.FondoHueco));
        marcoIcono.rectTransform.sizeDelta = new Vector2(130, 130);
        marcoIcono.rectTransform.anchoredPosition = new Vector2(0, 95);
        marcoIcono.raycastTarget = false;
        CrearNivelTutorial.Borde(marcoIcono.gameObject, MarronOscuro, 2);

        ficha.icono = CrearNivelTutorial.CrearImagen("Icono", marcoIcono.transform, null);
        ficha.icono.preserveAspect = true;
        ficha.icono.raycastTarget = false;
        ficha.icono.rectTransform.sizeDelta = new Vector2(108, 108);

        // De arriba abajo: dibujo · nombre · qué hace · precio · botón (sin pisarse)
        ficha.nombre = Texto("Nombre", f, "Nombre", 26, Dorado, new Vector2(0, 10), new Vector2(245, 36));
        CrearNivelTutorial.Borde(ficha.nombre.gameObject, MarronOscuro, 2);

        ficha.descripcion = Texto("Descripcion", f, "Qué hace", 18, Crema, new Vector2(0, -30), new Vector2(240, 44));
        ficha.descripcion.fontStyle = FontStyle.Normal;
        ficha.descripcion.horizontalOverflow = HorizontalWrapMode.Wrap;

        // Precio: icono + número, centrados
        var precio = new GameObject("Precio", typeof(RectTransform));
        precio.transform.SetParent(f, false);
        precio.GetComponent<RectTransform>().sizeDelta = new Vector2(160, 34);
        precio.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -72);
        ficha.grupoPrecio = precio;
        ficha.iconoPrecio = CrearNivelTutorial.CrearImagen("IconoPrecio", precio.transform, null);
        ficha.iconoPrecio.preserveAspect = true;
        ficha.iconoPrecio.raycastTarget = false;
        ficha.iconoPrecio.rectTransform.sizeDelta = new Vector2(34, 34);
        ficha.iconoPrecio.rectTransform.anchoredPosition = new Vector2(-28, 0);
        ficha.precio = Texto("Numero", precio.transform, "0", 28, Color.white, new Vector2(22, 0), new Vector2(80, 34));
        ficha.precio.alignment = TextAnchor.MiddleLeft;
        CrearNivelTutorial.Borde(ficha.precio.gameObject, MarronOscuro, 2);

        ficha.boton = Boton("Boton", f, BotonVerde, new Vector2(200, 62), new Vector2(0, -130), "COMPRAR", 24);
        ficha.imagenBoton = ficha.boton.GetComponent<Image>();
        ficha.textoBoton = ficha.boton.GetComponentInChildren<Text>();
        return ficha;
    }

    // Panel de la derecha: la mochila
    static void CrearMochila(Transform raiz, Tienda tienda)
    {
        var panel = ConstructorInterfaz.Panel("Mochila", raiz, new Color(0.45f, 0.28f, 0.14f, 0.95f), 4f);
        panel.rectTransform.sizeDelta = new Vector2(560, 880);
        panel.rectTransform.anchoredPosition = new Vector2(600, -50);
        var p = panel.transform;

        var titulo = Texto("Titulo", p, "MOCHILA", 50, Dorado, new Vector2(0, 375), new Vector2(500, 70));
        CrearNivelTutorial.Borde(titulo.gameObject, MarronOscuro, 4);
        var sub = Texto("Subtitulo", p, DatosJugador.TamanoMochila + " huecos · 1 objeto en cada uno", 22, Crema, new Vector2(0, 325), new Vector2(500, 34));
        sub.fontStyle = FontStyle.Italic;

        // Huecos en 2 filas de 3
        int n = DatosJugador.TamanoMochila;
        tienda.huecos = new HuecoMochila[n];
        for (int i = 0; i < n; i++)
        {
            var h = ConstructorInterfaz.Hueco("Hueco" + (i + 1), p, 140, null);
            h.GetComponent<RectTransform>().anchoredPosition = new Vector2(-164 + (i % 3) * 164, 200 - (i / 3) * 164);
            tienda.huecos[i] = h;
        }

        tienda.textoSeleccion = Texto("Seleccion", p, "", 28, Crema, new Vector2(0, -80), new Vector2(500, 110));
        tienda.textoSeleccion.horizontalOverflow = HorizontalWrapMode.Wrap;
        CrearNivelTutorial.Borde(tienda.textoSeleccion.gameObject, MarronOscuro, 2);

        tienda.botonEquipar = Boton("BotonEquipar", p, BotonAzul, new Vector2(300, 100), new Vector2(0, -205), "EQUIPAR", 36);
        tienda.botonVender = Boton("BotonVender", p, BotonRojo, new Vector2(340, 100), new Vector2(0, -320), "VENDER", 30);
        tienda.textoVender = tienda.botonVender.GetComponentInChildren<Text>();

        var pista = Texto("Pista", p, "En los niveles: teclas 1-6 para beber\nuna pócima o cambiar de arma", 20, Crema, new Vector2(0, -400), new Vector2(520, 56));
        pista.fontStyle = FontStyle.Italic;
    }

    // =====================================================================
    //  3. BOTÓN EN LA PANTALLA DE INICIO
    // =====================================================================

    static void AnadirBotonAlMenu()
    {
        if (!File.Exists(RutaMenu)) return;
        var escena = EditorSceneManager.OpenScene(RutaMenu, OpenSceneMode.Single);
        var menu = Object.FindFirstObjectByType<MenuPrincipal>();
        var canvas = Object.FindFirstObjectByType<Canvas>();
        if (menu == null || canvas == null || GameObject.Find("BotonTienda") != null) return;

        // [TUTORIAL] [TIENDA] [SALIR] en la misma fila
        var tutorial = GameObject.Find("BotonTutorial");
        var salir = GameObject.Find("BotonSalir");
        if (tutorial != null) tutorial.GetComponent<RectTransform>().anchoredPosition = new Vector2(-400, -370);
        if (salir != null) salir.GetComponent<RectTransform>().anchoredPosition = new Vector2(400, -370);

        var boton = CrearNivelTutorial.CrearBotonSprite("BotonTienda", canvas.transform, Png(BotonMorado),
            new Vector2(360, 155), new Vector2(0, -370), "TIENDA", 52);
        if (salir != null) boton.transform.SetSiblingIndex(salir.transform.GetSiblingIndex() + 1);

        // Que quede por debajo del panel de ayuda (que se abre encima de todo)
        var ayuda = menu.panelAyuda;
        if (ayuda != null) ayuda.transform.SetAsLastSibling();

        UnityEventTools.AddPersistentListener(boton.onClick, menu.AbrirTienda);
        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
    }

    // =====================================================================
    //  AYUDANTES
    // =====================================================================

    static Text Texto(string nombre, Transform padre, string contenido, int tamano, Color color, Vector2 posicion, Vector2 tamanoCaja)
    {
        var t = CrearNivelTutorial.CrearTexto(nombre, padre, contenido, tamano, color);
        t.rectTransform.anchoredPosition = posicion;
        t.rectTransform.sizeDelta = tamanoCaja;
        return t;
    }

    static Button Boton(string nombre, Transform padre, string sprite, Vector2 tamano, Vector2 posicion, string texto, int tamanoTexto)
    {
        var b = CrearNivelTutorial.CrearBotonSprite(nombre, padre, Png(sprite), tamano, posicion, texto, tamanoTexto);
        b.GetComponent<Image>().preserveAspect = false; // que llene todo el tamaño pedido
        return b;
    }
}
