using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Herramienta de editor: crea la escena del nivel tutorial con todo montado.
// Úsala desde el menú superior de Unity:  Herramientas > Crear Nivel Tutorial
//
// Mapa del nivel (de izquierda a derecha, el suelo está en y = 0):
//   x=0  inicio · cartel "muévete" · monedas
//   x=12 cartel "salta"        · bloque bajo (x 15-17) con gema encima
//   x=21 cartel "doble salto"  · muro alto  (x 25-27) con gema encima
//   x=29 cartel "huecos" (checkpoint) · hueco (x 31-34) con monedas y gema
//   x=37 escalón y plataforma flotante, gema en la flotante
//   x=46 cartel "meta"          · bandera en x=49
public static class CrearNivelTutorial
{
    const string RutaEscena = "Assets/Scenes/Nivel0_Tutorial.unity";
    const string NombreEscena = "Nivel0_Tutorial";
    const string RutaMenu = "Assets/Scenes/MenuInicio.unity";
    const string PlantillaEscena = "Assets/Settings/Scenes/URP2DSceneTemplate.unity";

    const string RutaPrefabJugadora = "Assets/Prefabs/Jugadora.prefab";
    const string RutaSinFriccion = "Assets/Materiales/SinFriccion.physicsMaterial2D";

    // ---- Assets ----
    const string CarpetaSprites = "Assets/Sprites/Nivel/";
    const string RutaFondo = "Assets/Chibi Monster Free (Unique Skill Animated Prefab with SFX)/Demo/Art/BG.png";
    const string RutaSpriteJugadora = "Assets/PlayerCharacters/2D Characters-Cute Adventurers/Sprites/ImageSequence/s0/redhood-skin_0-idle_00.png";
    const string RutaAnimatorJugadora = "Assets/character_Penguin.controller";
    const string BotonVerde = "Assets/Buttons/PNG/6button_green_middle.png";
    const string BotonAzul = "Assets/Buttons/PNG/5button_blue_middle.png";
    const string IconoMenu = "Assets/Art By Kandles/Basic Icons/Textures/Large/Menu.png";

    static readonly Color Dorado = new Color(1f, 0.84f, 0.32f);
    static readonly Color Crema = new Color(1f, 0.95f, 0.82f);
    static readonly Color MarronOscuro = new Color(0.22f, 0.13f, 0.06f);

    static Sprite sprPlataforma, sprGema, sprMoneda, sprCartel, sprMeta;
    static Transform carpetaNivel;

    [MenuItem("Herramientas/Crear Nivel Tutorial")]
    public static void Crear()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        if (File.Exists(RutaEscena))
        {
            if (!EditorUtility.DisplayDialog("Nivel tutorial",
                "Ya existe la escena Nivel0_Tutorial. ¿Quieres sustituirla por una nueva?", "Sí, sustituir", "Cancelar"))
                return;
            AssetDatabase.DeleteAsset(RutaEscena);
        }

        CargarSpritesNivel();

        // Partimos de la plantilla 2D del proyecto (ya trae cámara y luz 2D)
        if (!AssetDatabase.CopyAsset(PlantillaEscena, RutaEscena))
        {
            EditorUtility.DisplayDialog("Nivel tutorial", "No encuentro la plantilla de escena:\n" + PlantillaEscena, "Vale");
            return;
        }
        EditorSceneManager.OpenScene(RutaEscena, OpenSceneMode.Single);

        // ---------- Gestor del nivel ----------
        var gestor = new GameObject("GestorNivel").AddComponent<GestorNivel>();
        gestor.guardaProgreso = false; // el tutorial es de práctica: no suma monedas a la partida

        // ---------- Jugadora ----------
        var jugadora = CrearJugadora();
        jugadora.transform.position = new Vector3(2f, 1.2f, 0f);

        var inicio = new GameObject("PuntoInicio").transform;
        inicio.position = jugadora.transform.position;
        gestor.puntoReaparicion = inicio;

        // ---------- Cámara ----------
        var camara = Camera.main;
        camara.orthographicSize = 3.6f;
        camara.transform.position = new Vector3(6f, 1f, -10f);
        var seguir = camara.gameObject.AddComponent<CamaraSeguir>();
        seguir.objetivo = jugadora.transform;
        seguir.minX = 4.5f;
        seguir.maxX = 45.5f;
        seguir.minY = 0.6f;
        seguir.maxY = 4f;

        // Fondo pegado a la cámara (se mueve con ella)
        var fondo = new GameObject("Fondo").AddComponent<SpriteRenderer>();
        fondo.sprite = CargarSprite(RutaFondo);
        fondo.sortingOrder = -100;
        fondo.transform.SetParent(camara.transform, false);
        fondo.transform.localPosition = new Vector3(0f, 0f, 10f);
        fondo.transform.localScale = Vector3.one * 0.8f;

        // ---------- Escenario ----------
        carpetaNivel = new GameObject("Nivel").transform;

        Plataforma("Suelo1", -1f, 31f, -3f, 0f);
        Plataforma("BloqueSalto", 15f, 17f, 0f, 1.0f);
        Plataforma("MuroDobleSalto", 25f, 27f, 0f, 2.4f);
        Plataforma("Suelo2", 34f, 53f, -3f, 0f);
        Plataforma("Escalon", 37f, 39f, 0f, 1.4f);
        Plataforma("PlataformaFlotante", 40.5f, 42.5f, 2.2f, 2.8f);

        ParedInvisible("LimiteIzquierdo", -1.5f);
        ParedInvisible("LimiteDerecho", 53.5f);

        // Zona de caída: muy por debajo, a lo largo de todo el nivel
        var caida = new GameObject("ZonaCaida");
        caida.transform.SetParent(carpetaNivel);
        caida.transform.position = new Vector3(26f, -9f, 0f);
        var colCaida = caida.AddComponent<BoxCollider2D>();
        colCaida.isTrigger = true;
        colCaida.size = new Vector2(80f, 2f);
        caida.AddComponent<ZonaCaida>();

        // ---------- Carteles ----------
        Cartel("Cartel_Moverse", 4f, "Muévete con las FLECHAS\no con A y D");
        Cartel("Cartel_Saltar", 12f, "Pulsa ESPACIO\npara saltar");
        Cartel("Cartel_DobleSalto", 21.5f, "Pulsa ESPACIO otra vez\nen el aire: ¡DOBLE SALTO!");
        var cartelHueco = Cartel("Cartel_Huecos", 29.3f, "¡Cuidado con los huecos!\nSi caes, vuelves aquí");
        Cartel("Cartel_Meta", 46f, "¡Llega a la bandera\npara terminar!");

        // El cartel de los huecos también es un checkpoint
        var cp = new GameObject("Checkpoint");
        cp.transform.SetParent(cartelHueco.transform, false);
        cp.transform.localPosition = new Vector3(0f, 0.3f, 0f);
        var colCp = cp.AddComponent<BoxCollider2D>();
        colCp.isTrigger = true;
        colCp.size = new Vector2(1f, 6f);
        cp.AddComponent<Checkpoint>();

        // ---------- Monedas y gemas ----------
        var carpetaObjetos = new GameObject("Coleccionables").transform;

        foreach (float x in new[] { 6.5f, 7.5f, 8.5f }) PonerColeccionable(carpetaObjetos, TipoColeccionable.Moneda, x, 0.7f);
        PonerColeccionable(carpetaObjetos, TipoColeccionable.Gema, 16f, 1.7f);
        foreach (float x in new[] { 19f, 20f }) PonerColeccionable(carpetaObjetos, TipoColeccionable.Moneda, x, 0.7f);
        PonerColeccionable(carpetaObjetos, TipoColeccionable.Gema, 26f, 3.1f);
        PonerColeccionable(carpetaObjetos, TipoColeccionable.Moneda, 31.7f, 1.3f);
        PonerColeccionable(carpetaObjetos, TipoColeccionable.Moneda, 32.5f, 1.8f);
        PonerColeccionable(carpetaObjetos, TipoColeccionable.Moneda, 33.3f, 1.3f);
        PonerColeccionable(carpetaObjetos, TipoColeccionable.Moneda, 38f, 2.1f);
        PonerColeccionable(carpetaObjetos, TipoColeccionable.Gema, 41.5f, 3.4f);
        foreach (float x in new[] { 44f, 45f }) PonerColeccionable(carpetaObjetos, TipoColeccionable.Moneda, x, 0.7f);

        // ---------- Meta ----------
        var meta = new GameObject("Meta");
        meta.transform.position = new Vector3(49f, 1.0f, 0f);
        var srMeta = meta.AddComponent<SpriteRenderer>();
        srMeta.sprite = sprMeta;
        srMeta.sortingOrder = 1;
        meta.transform.localScale = Vector3.one * 0.8f;
        var colMeta = meta.AddComponent<BoxCollider2D>();
        colMeta.isTrigger = true;
        colMeta.size = new Vector2(1f, 2.5f);
        meta.AddComponent<Meta>();

        // ---------- Interfaz (marcador y panel de victoria) ----------
        CrearInterfaz(gestor);

        // ---------- Guardar ----------
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        AnadirALaListaDeEscenas(RutaEscena);
        ConectarConMenu();
        EditorSceneManager.OpenScene(RutaEscena, OpenSceneMode.Single);

        EditorUtility.DisplayDialog("Nivel tutorial",
            "¡Listo! Se ha creado la escena Nivel0_Tutorial.\n\n" +
            "El botón JUGAR del menú ya lleva a este nivel.\n" +
            "Pulsa Play para probarlo (o empieza desde MenuInicio).",
            "Vale");
    }

    // ================= Jugadora =================

    static GameObject CrearJugadora()
    {
        // Si ya existe el prefab (de una vez anterior), lo reutilizamos
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RutaPrefabJugadora);
        if (prefab != null)
            return (GameObject)PrefabUtility.InstantiatePrefab(prefab);

        // Si no, la montamos igual que en tu escena de pruebas
        var go = new GameObject("Jugadora");
        go.tag = "Player";

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = CargarSprite(RutaSpriteJugadora);
        sr.sortingOrder = 10;

        var rb = go.AddComponent<Rigidbody2D>();
        rb.gravityScale = 2f;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;

        var col = go.AddComponent<CapsuleCollider2D>();
        col.size = new Vector2(0.8f, 1.05f);
        col.offset = new Vector2(0f, -0.02f); // la parte de abajo coincide con los pies del dibujo
        col.sharedMaterial = SinFriccion(); // para que no se quede pegada a las paredes

        var anim = go.AddComponent<Animator>();
        anim.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(RutaAnimatorJugadora);

        var mov = go.AddComponent<PlayerMovement>();
        mov.speed = 5f;
        mov.jumpForce = 8f;

        // La guardamos como prefab para poder usarla en los próximos niveles
        Directory.CreateDirectory(Path.GetDirectoryName(RutaPrefabJugadora));
        PrefabUtility.SaveAsPrefabAssetAndConnect(go, RutaPrefabJugadora, InteractionMode.AutomatedAction);
        return go;
    }

    static PhysicsMaterial2D SinFriccion()
    {
        var mat = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(RutaSinFriccion);
        if (mat != null) return mat;

        Directory.CreateDirectory(Path.GetDirectoryName(RutaSinFriccion));
        mat = new PhysicsMaterial2D("SinFriccion") { friction = 0f, bounciness = 0f };
        AssetDatabase.CreateAsset(mat, RutaSinFriccion);
        return mat;
    }

    // ================= Escenario =================

    // Un bloque de tierra entre dos x (izquierda/derecha) y dos y (abajo/arriba)
    static void Plataforma(string nombre, float xIzq, float xDer, float yAbajo, float yArriba)
    {
        var go = new GameObject(nombre);
        go.transform.SetParent(carpetaNivel);
        float ancho = xDer - xIzq, alto = yArriba - yAbajo;
        go.transform.position = new Vector3(xIzq + ancho / 2f, yAbajo + alto / 2f, 0f);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprPlataforma;
        sr.drawMode = SpriteDrawMode.Tiled; // repite el dibujo en vez de estirarlo
        sr.size = new Vector2(ancho, alto);

        var col = go.AddComponent<BoxCollider2D>();
        col.size = new Vector2(ancho, alto);
    }

    static void ParedInvisible(string nombre, float x)
    {
        var go = new GameObject(nombre);
        go.transform.SetParent(carpetaNivel);
        go.transform.position = new Vector3(x, 5f, 0f);
        var col = go.AddComponent<BoxCollider2D>();
        col.size = new Vector2(1f, 20f);
    }

    static GameObject Cartel(string nombre, float x, string texto)
    {
        var go = new GameObject(nombre);
        go.transform.SetParent(carpetaNivel);
        go.transform.position = new Vector3(x, 0.9f, 0f);
        go.transform.localScale = Vector3.one * 0.9f;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprCartel;
        sr.sortingOrder = 1;

        // Texto encima del tablón: un Canvas pequeño en el mundo
        var canvasGO = new GameObject("Texto", typeof(RectTransform));
        canvasGO.transform.SetParent(go.transform, false);
        canvasGO.transform.localPosition = new Vector3(0f, 0.33f, 0f);
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = 2;
        canvasGO.AddComponent<CanvasScaler>().dynamicPixelsPerUnit = 4f;
        var rt = canvasGO.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(220f, 100f);
        rt.localScale = Vector3.one * 0.01f;

        var t = CrearTexto("Linea", canvasGO.transform, texto, 22, Crema);
        Estirar(t.rectTransform);
        t.resizeTextForBestFit = true;
        t.resizeTextMinSize = 10;
        t.resizeTextMaxSize = 24;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Truncate;
        Borde(t.gameObject, MarronOscuro, 1.5f);
        return go;
    }

    static void PonerColeccionable(Transform padre, TipoColeccionable tipo, float x, float y)
    {
        var go = new GameObject(tipo == TipoColeccionable.Gema ? "Gema" : "Moneda");
        go.transform.SetParent(padre);
        go.transform.position = new Vector3(x, y, 0f);
        go.transform.localScale = Vector3.one * (tipo == TipoColeccionable.Gema ? 0.55f : 0.42f);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = tipo == TipoColeccionable.Gema ? sprGema : sprMoneda;
        sr.sortingOrder = 5;

        var col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.55f;

        go.AddComponent<Coleccionable>().tipo = tipo;
    }

    // ================= Interfaz =================

    static void CrearInterfaz(GestorNivel gestor)
    {
        var canvasGO = new GameObject("Interfaz");
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var escalador = canvasGO.AddComponent<CanvasScaler>();
        escalador.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escalador.referenceResolution = new Vector2(1920, 1080);
        escalador.matchWidthOrHeight = 0.5f;
        canvasGO.AddComponent<GraphicRaycaster>();
        var raiz = canvasGO.transform;

        // Marcador arriba a la izquierda
        gestor.textoGemas = Contador(raiz, "MarcadorGemas", sprGema, new Vector2(60, -60));
        gestor.textoMonedas = Contador(raiz, "MarcadorMonedas", sprMoneda, new Vector2(60, -160));
        BarraVida.Crear(raiz, HerramientasVida.SpritePocion());

        // Botón de menú arriba a la derecha
        var botonMenu = CrearBotonSprite("BotonMenu", raiz, CargarSprite(IconoMenu), new Vector2(110, 110), Vector2.zero, null, 0);
        var rtMenu = botonMenu.GetComponent<RectTransform>();
        rtMenu.anchorMin = rtMenu.anchorMax = new Vector2(1, 1);
        rtMenu.anchoredPosition = new Vector2(-90, -90);
        UnityEventTools.AddPersistentListener(botonMenu.onClick, gestor.VolverAlMenu);

        // Panel de victoria
        var velo = CrearImagen("PanelVictoria", raiz, null);
        Estirar(velo.rectTransform);
        velo.color = new Color(0, 0, 0, 0.6f);

        var caja = CrearImagen("Caja", velo.transform, AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd"));
        caja.type = Image.Type.Sliced;
        caja.color = new Color(0.45f, 0.28f, 0.14f);
        caja.rectTransform.sizeDelta = new Vector2(1000, 640);
        Borde(caja.gameObject, Crema, 5);

        var titulo = CrearTexto("Titulo", caja.transform, "¡TUTORIAL COMPLETADO!", 64, Dorado);
        titulo.rectTransform.sizeDelta = new Vector2(950, 100);
        titulo.rectTransform.anchoredPosition = new Vector2(0, 220);
        Borde(titulo.gameObject, MarronOscuro, 4);

        gestor.textoResultado = CrearTexto("Resultado", caja.transform, "", 46, Crema);
        gestor.textoResultado.rectTransform.sizeDelta = new Vector2(900, 160);
        gestor.textoResultado.rectTransform.anchoredPosition = new Vector2(0, 50);
        Borde(gestor.textoResultado.gameObject, MarronOscuro, 3);

        var repetir = CrearBotonSprite("BotonRepetir", caja.transform, CargarSprite(BotonVerde), new Vector2(380, 165), new Vector2(-210, -190), "REPETIR", 50);
        UnityEventTools.AddPersistentListener(repetir.onClick, gestor.Reiniciar);
        var menu = CrearBotonSprite("BotonMenuVictoria", caja.transform, CargarSprite(BotonAzul), new Vector2(380, 165), new Vector2(210, -190), "MENÚ", 50);
        UnityEventTools.AddPersistentListener(menu.onClick, gestor.VolverAlMenu);

        gestor.panelVictoria = velo.gameObject;
        velo.gameObject.SetActive(false);

        // EventSystem (para que los botones respondan)
        var es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
        es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>().AssignDefaultActions();
#else
        es.AddComponent<StandaloneInputModule>();
#endif
    }

    internal static Text Contador(Transform padre, string nombre, Sprite icono, Vector2 posicion)
    {
        var img = CrearImagen(nombre, padre, icono);
        img.preserveAspect = true;
        img.raycastTarget = false;
        var rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
        rt.pivot = new Vector2(0, 1);
        rt.sizeDelta = new Vector2(90, 90);
        rt.anchoredPosition = posicion;

        var t = CrearTexto("Texto", img.transform, "0 / 0", 54, Color.white);
        t.alignment = TextAnchor.MiddleLeft;
        t.rectTransform.anchorMin = t.rectTransform.anchorMax = new Vector2(1, 0.5f);
        t.rectTransform.pivot = new Vector2(0, 0.5f);
        t.rectTransform.sizeDelta = new Vector2(250, 90);
        t.rectTransform.anchoredPosition = new Vector2(15, 0);
        Borde(t.gameObject, MarronOscuro, 4);
        return t;
    }

    // ================= Conectar con el menú =================

    static void ConectarConMenu()
    {
        if (!File.Exists(RutaMenu)) return;

        var escenaMenu = EditorSceneManager.OpenScene(RutaMenu, OpenSceneMode.Single);
        var menu = Object.FindFirstObjectByType<MenuPrincipal>();
        if (menu != null)
        {
            menu.escenaTutorial = NombreEscena; // el botón TUTORIAL lleva aquí
            EditorUtility.SetDirty(menu);
            EditorSceneManager.MarkSceneDirty(escenaMenu);
            EditorSceneManager.SaveScene(escenaMenu);
        }
    }

    static void AnadirALaListaDeEscenas(string ruta)
    {
        // Quitamos la entrada antigua (si la había) y la volvemos a poner
        var escenas = EditorBuildSettings.scenes.Where(s => s.path != ruta).ToList();

        // Justo detrás del menú (o al final si no hay menú)
        int posMenu = escenas.FindIndex(s => s.path == RutaMenu);
        escenas.Insert(posMenu >= 0 ? posMenu + 1 : escenas.Count, new EditorBuildSettingsScene(ruta, true));
        EditorBuildSettings.scenes = escenas.ToArray();
    }

    // ================= Sprites =================

    static void CargarSpritesNivel()
    {
        sprPlataforma = CargarSprite(CarpetaSprites + "Plataforma.png", 128f, new Vector4(0, 0, 0, 36), true);
        sprGema = CargarSprite(CarpetaSprites + "Gema.png");
        sprMoneda = CargarSprite(CarpetaSprites + "Moneda.png");
        sprCartel = CargarSprite(CarpetaSprites + "Cartel.png");
        sprMeta = CargarSprite(CarpetaSprites + "Meta.png");
    }

    // Carga un PNG como Sprite y ajusta cómo se importa
    internal static Sprite CargarSprite(string ruta, float pixelesPorUnidad = 100f, Vector4 borde = default, bool paraRepetir = false)
    {
        var imp = AssetImporter.GetAtPath(ruta) as TextureImporter;
        if (imp == null)
        {
            Debug.LogWarning("No encuentro la imagen: " + ruta);
            return null;
        }

        bool cambiar = imp.textureType != TextureImporterType.Sprite;
        if (paraRepetir)
        {
            var ajustes = new TextureImporterSettings();
            imp.ReadTextureSettings(ajustes);
            if (ajustes.spriteMeshType != SpriteMeshType.FullRect || imp.spriteBorder != borde || imp.spritePixelsPerUnit != pixelesPorUnidad)
            {
                ajustes.spriteMeshType = SpriteMeshType.FullRect; // necesario para el modo "Tiled"
                imp.SetTextureSettings(ajustes);
                imp.spriteBorder = borde;
                imp.spritePixelsPerUnit = pixelesPorUnidad;
                cambiar = true;
            }
        }
        if (cambiar)
        {
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.SaveAndReimport();
        }

        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ruta);
        if (sprite == null)
            sprite = AssetDatabase.LoadAllAssetsAtPath(ruta).OfType<Sprite>().FirstOrDefault();
        return sprite;
    }

    // ================= Ayudantes de interfaz =================

    internal static Image CrearImagen(string nombre, Transform padre, Sprite sprite)
    {
        var go = new GameObject(nombre, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(padre, false);
        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        return img;
    }

    internal static Text CrearTexto(string nombre, Transform padre, string contenido, int tamano, Color color)
    {
        var go = new GameObject(nombre, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(padre, false);
        var t = go.GetComponent<Text>();
        t.text = contenido;
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize = tamano;
        t.fontStyle = FontStyle.Bold;
        t.color = color;
        t.alignment = TextAnchor.MiddleCenter;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        return t;
    }

    internal static Button CrearBotonSprite(string nombre, Transform padre, Sprite sprite, Vector2 tamano, Vector2 posicion, string texto, int tamanoTexto)
    {
        var img = CrearImagen(nombre, padre, sprite);
        img.preserveAspect = true;
        img.rectTransform.sizeDelta = tamano;
        img.rectTransform.anchoredPosition = posicion;

        var boton = img.gameObject.AddComponent<Button>();
        var colores = boton.colors;
        colores.highlightedColor = new Color(1f, 1f, 0.85f);
        colores.selectedColor = Color.white;
        colores.pressedColor = new Color(0.8f, 0.8f, 0.8f);
        boton.colors = colores;
        img.gameObject.AddComponent<EfectoBoton>();

        if (!string.IsNullOrEmpty(texto))
        {
            var t = CrearTexto("Texto", img.transform, texto, tamanoTexto, Color.white);
            Estirar(t.rectTransform);
            t.rectTransform.offsetMin = new Vector2(0, 6);
            Borde(t.gameObject, MarronOscuro, 4);
        }
        return boton;
    }

    internal static void Borde(GameObject go, Color color, float grosor)
    {
        var o = go.AddComponent<Outline>();
        o.effectColor = color;
        o.effectDistance = new Vector2(grosor, -grosor);
    }

    internal static void Estirar(RectTransform r)
    {
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = Vector2.zero;
        r.offsetMax = Vector2.zero;
    }
}
