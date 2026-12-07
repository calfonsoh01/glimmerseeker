using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Piezas comunes para construir niveles desde scripts de editor.
// Cada nivel (CrearNivel2, CrearNivel3...) solo tiene que preocuparse de lo que lo hace
// diferente (su fondo, sus plataformas, sus peligros...) y usa esto para el resto:
// la jugadora, la cámara, el fondo con parallax, monedas, gemas, carteles, checkpoints,
// el cofre del final, el marcador (con la barra de vida), pócimas y el panel de victoria.
//
// Orden de uso (mira CrearNivel2 como ejemplo):
//   1. EmpezarEscena(...)       crea la escena vacía
//   2. PrepararNivel(...)       jugadora, cámara, gestor y carpetas
//   3. ...el nivel en sí...     (Capa, Dibujo, Moneda, Gema, Cartel, Checkpoint, Cofre...)
//   4. Interfaz(...)            marcador y panel final
//   5. Terminar(...)            guarda y lo añade a la lista de escenas y al menú
public static class ConstructorNivel
{
    const string PlantillaEscena = "Assets/Settings/Scenes/URP2DSceneTemplate.unity";
    const string RutaPrefabJugadora = "Assets/Prefabs/player.prefab";
    const string RutaMenu = "Assets/Scenes/MenuInicio.unity";
    const string CarpetaSprites = "Assets/Sprites/Nivel/";
    const string BotonVerde = "Assets/Buttons/PNG/6button_green_middle.png";
    const string BotonAzul = "Assets/Buttons/PNG/5button_blue_middle.png";
    const string IconoMenu = "Assets/Art By Kandles/Basic Icons/Textures/Large/Menu.png";

    public static readonly Color Dorado = new Color(1f, 0.84f, 0.32f);
    public static readonly Color Crema = new Color(1f, 0.95f, 0.82f);
    public static readonly Color MarronOscuro = new Color(0.22f, 0.13f, 0.06f);

    // Carpetas de la Hierarchy donde se va colocando todo
    public static Transform Fondo, Escenario, Decorado, Objetos;

    // Datos de la cámara del nivel que se está construyendo (para calcular el parallax)
    static float camMinX, camMaxX, mitadVista;
    static Vector2 camInicio;

    static Sprite sprGema, sprMoneda, sprCartel;

    // =====================================================================
    //  1. ESCENA
    // =====================================================================

    // Crea la escena (a partir de la plantilla 2D) y la abre. Devuelve false si se cancela.
    public static bool EmpezarEscena(string rutaEscena)
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return false;

        string nombre = Path.GetFileNameWithoutExtension(rutaEscena);
        if (File.Exists(rutaEscena))
        {
            if (!EditorUtility.DisplayDialog(nombre,
                "Ya existe la escena " + nombre + ". ¿Quieres sustituirla por una nueva?", "Sí, sustituir", "Cancelar"))
                return false;
            AssetDatabase.DeleteAsset(rutaEscena);
        }

        if (!AssetDatabase.CopyAsset(PlantillaEscena, rutaEscena))
        {
            EditorUtility.DisplayDialog(nombre, "No encuentro la plantilla de escena:\n" + PlantillaEscena, "Vale");
            return false;
        }
        EditorSceneManager.OpenScene(rutaEscena, OpenSceneMode.Single);
        return true;
    }

    // =====================================================================
    //  2. JUGADORA, CÁMARA Y GESTOR
    // =====================================================================

    public static GestorNivel PrepararNivel(Vector2 inicioJugadora, float tamanoCamara,
        Vector2 inicioCamara, float minX, float maxX, float minY, float maxY)
    {
        sprGema = CrearNivelTutorial.CargarSprite(CarpetaSprites + "Gema.png");
        sprMoneda = CrearNivelTutorial.CargarSprite(CarpetaSprites + "Moneda.png");
        sprCartel = CrearNivelTutorial.CargarSprite(CarpetaSprites + "Cartel.png");

        var gestor = new GameObject("GestorNivel").AddComponent<GestorNivel>();

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RutaPrefabJugadora);
        var jugadora = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        jugadora.transform.position = inicioJugadora;

        var inicio = new GameObject("PuntoInicio").transform;
        inicio.position = inicioJugadora;
        gestor.puntoReaparicion = inicio;

        var camara = Camera.main;
        camara.orthographicSize = tamanoCamara;
        camara.transform.position = new Vector3(inicioCamara.x, inicioCamara.y, -10f);
        var seguir = camara.gameObject.AddComponent<CamaraSeguir>();
        seguir.objetivo = jugadora.transform;
        seguir.minX = minX; seguir.maxX = maxX;
        seguir.minY = minY; seguir.maxY = maxY;

        camMinX = minX; camMaxX = maxX; camInicio = inicioCamara;
        mitadVista = tamanoCamara * 16f / 9f + 4f; // mitad de lo que se ve (16:9) + margen

        Fondo = new GameObject("Fondo").transform;
        Escenario = new GameObject("Escenario").transform;
        Decorado = new GameObject("Decorado").transform;
        Objetos = new GameObject("Coleccionables").transform;
        return gestor;
    }

    // =====================================================================
    //  FONDO
    // =====================================================================

    // Cielo pegado a la cámara, del tamaño justo para cubrir la vista
    public static void Cielo(Sprite sprite)
    {
        if (sprite == null) return;
        var camara = Camera.main;
        var cielo = new GameObject("Cielo").AddComponent<SpriteRenderer>();
        cielo.sprite = sprite;
        cielo.sortingOrder = -100;
        cielo.transform.SetParent(camara.transform, false);
        cielo.transform.localPosition = new Vector3(0f, 0f, 10f);
        Vector2 tamano = sprite.bounds.size;
        float escala = Mathf.Max(mitadVista * 2f / tamano.x, (camara.orthographicSize * 2f + 1f) / tamano.y);
        cielo.transform.localScale = Vector3.one * escala;
    }

    // Una capa de fondo con parallax que se repite a lo ancho de todo el nivel.
    // "dibujos" puede ser un solo dibujo o varios (se van alternando: árbol 1, árbol 2...).
    // "altura" es lo que mide el dibujo más alto; "abajo" es donde se apoyan todos.
    // "separacion" negativa hace que se solapen un poco.
    public static Transform Capa(string nombre, Sprite[] dibujos, float seguimiento, float altura, float abajo,
        int orden, Color color, float separacion = 0f)
    {
        dibujos = dibujos.Where(d => d != null).ToArray();
        var capa = CapaVacia(nombre, seguimiento);
        if (dibujos.Length == 0) return capa;

        float escala = altura / dibujos.Max(d => d.bounds.size.y);

        // Trozo de esta capa que la cámara llegará a ver de un extremo al otro del nivel
        float desde = camMinX * (1f - seguimiento) + camInicio.x * seguimiento - mitadVista;
        float hasta = camMaxX * (1f - seguimiento) + camInicio.x * seguimiento + mitadVista;

        float x = desde;
        for (int i = 0; x < hasta; i++)
        {
            var d = dibujos[i % dibujos.Length];
            float ancho = d.bounds.size.x * escala;
            // Si solo hay un dibujo, uno sí y otro no al revés, para que los bordes encajen
            bool voltear = dibujos.Length == 1 && i % 2 == 1;
            var sr = Dibujo(capa, nombre + "_" + i, d, x + ancho / 2f, abajo, d.bounds.size.y * escala, orden, voltear);
            sr.color = color;
            x += ancho + separacion;
        }
        return capa;
    }

    // Capa con parallax vacía, para colocar dibujos sueltos (nubes, una montaña...)
    public static Transform CapaVacia(string nombre, float seguimiento)
    {
        var capa = new GameObject(nombre).transform;
        capa.SetParent(Fondo);
        capa.gameObject.AddComponent<Parallax>().seguimiento = seguimiento;
        return capa;
    }

    // Coloca un dibujo con su parte de abajo en "yAbajo", centrado en "x" y con la altura pedida.
    // Funciona aunque el dibujo tenga el punto de apoyo (pivot) en un sitio raro.
    public static SpriteRenderer Dibujo(Transform padre, string nombre, Sprite sprite, float x, float yAbajo,
        float altura, int orden, bool voltear = false)
    {
        var sr = new GameObject(nombre).AddComponent<SpriteRenderer>();
        sr.transform.SetParent(padre);
        sr.sprite = sprite;
        sr.sortingOrder = orden;
        sr.flipX = voltear;
        if (sprite == null) return sr;

        Bounds b = sprite.bounds; // medidas del dibujo respecto a su pivot
        float escala = altura / b.size.y;
        sr.transform.localScale = Vector3.one * escala;
        sr.transform.position = new Vector3(x - b.center.x * escala * (voltear ? -1f : 1f), yAbajo - b.min.y * escala, 0f);
        return sr;
    }

    // Un dibujo concreto de una imagen cortada en varios (Sprite Mode = Multiple)
    public static Sprite SpriteDe(string ruta, string nombre)
    {
        var s = AssetDatabase.LoadAllAssetsAtPath(ruta).OfType<Sprite>().FirstOrDefault(x => x.name == nombre);
        if (s == null) Debug.LogWarning("No encuentro el dibujo '" + nombre + "' dentro de " + ruta);
        return s;
    }

    // =====================================================================
    //  ESCENARIO COMÚN
    // =====================================================================

    public static void ParedInvisible(float x)
    {
        var go = new GameObject("LimiteInvisible");
        go.transform.SetParent(Escenario);
        go.transform.position = new Vector3(x, 5f, 0f);
        go.AddComponent<BoxCollider2D>().size = new Vector2(1f, 40f);
    }

    // Franja invisible: si la jugadora cae aquí, vuelve al último checkpoint
    public static void ZonaCaida(float xDesde, float xHasta, float y)
    {
        var caida = new GameObject("ZonaCaida");
        caida.transform.SetParent(Escenario);
        caida.transform.position = new Vector3((xDesde + xHasta) / 2f, y, 0f);
        var col = caida.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(xHasta - xDesde + 20f, 2f);
        caida.AddComponent<global::ZonaCaida>();
    }

    // Tablón con texto, como los del tutorial
    public static GameObject Cartel(float x, float ySuelo, string texto)
    {
        var go = new GameObject("Cartel");
        go.transform.SetParent(Escenario);
        go.transform.position = new Vector3(x, ySuelo + 0.9f, 0f);
        go.transform.localScale = Vector3.one * 0.9f;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprCartel;
        sr.sortingOrder = 2;

        var canvasGO = new GameObject("Texto", typeof(RectTransform));
        canvasGO.transform.SetParent(go.transform, false);
        canvasGO.transform.localPosition = new Vector3(0f, 0.33f, 0f);
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = 3;
        canvasGO.AddComponent<CanvasScaler>().dynamicPixelsPerUnit = 4f;
        var rt = canvasGO.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(220f, 100f);
        rt.localScale = Vector3.one * 0.01f;

        var t = CrearNivelTutorial.CrearTexto("Linea", canvasGO.transform, texto, 22, Crema);
        CrearNivelTutorial.Estirar(t.rectTransform);
        t.resizeTextForBestFit = true;
        t.resizeTextMinSize = 10;
        t.resizeTextMaxSize = 24;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Truncate;
        CrearNivelTutorial.Borde(t.gameObject, MarronOscuro, 1.5f);
        return go;
    }

    public static void Checkpoint(float x, float ySuelo)
    {
        var cartel = Cartel(x, ySuelo, "PUNTO DE\nCONTROL");
        var cp = new GameObject("Checkpoint");
        cp.transform.SetParent(cartel.transform, false);
        var col = cp.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(1f, 10f);
        cp.AddComponent<global::Checkpoint>();
    }

    // =====================================================================
    //  MONEDAS Y GEMAS
    // =====================================================================

    public static void Moneda(float x, float y) { Coleccionable(TipoColeccionable.Moneda, x, y); }
    public static void Gema(float x, float y) { Coleccionable(TipoColeccionable.Gema, x, y); }

    // Varias monedas en fila, de xDesde a xHasta
    public static void Fila(float xDesde, float xHasta, float y, int cantidad)
    {
        for (int i = 0; i < cantidad; i++)
            Moneda(Mathf.Lerp(xDesde, xHasta, cantidad == 1 ? 0f : i / (cantidad - 1f)), y);
    }

    static void Coleccionable(TipoColeccionable tipo, float x, float y)
    {
        var go = new GameObject(tipo == TipoColeccionable.Gema ? "Gema" : "Moneda");
        go.transform.SetParent(Objetos);
        go.transform.position = new Vector3(x, y, 0f);
        go.transform.localScale = Vector3.one * (tipo == TipoColeccionable.Gema ? 0.55f : 0.42f);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = tipo == TipoColeccionable.Gema ? sprGema : sprMoneda;
        sr.sortingOrder = 5;

        var col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.55f;

        go.AddComponent<global::Coleccionable>().tipo = tipo;
    }

    // =====================================================================
    //  PÓCIMAS (devuelven vida)
    // =====================================================================

    public static void Pocion(float x, float y)
    {
        global::Pocion.Crear(new Vector3(x, y, 0f), HerramientasVida.SpritePocion(), Objetos);
    }

    // =====================================================================
    //  COFRE DEL FINAL
    // =====================================================================

    // rutaCofre: prefab del pack de cofres · hijoCerrado: nombre del dibujo del cofre cerrado
    // animacionAbrir: estado de su Animator · filaArriba/filaAbajo: dónde empieza y acaba el
    // cofre dentro de su imagen de 1024 px (el resto es transparente)
    public static void Cofre(float x, float ySuelo, string rutaCofre, string hijoCerrado, string animacionAbrir,
        float filaArriba, float filaAbajo, int numeroSkin, SkinJugadora.Skin skin)
    {
        var cofre = new GameObject("Cofre");
        cofre.transform.position = new Vector3(x, ySuelo, 0f);

        var zona = cofre.AddComponent<BoxCollider2D>();
        zona.isTrigger = true;
        zona.size = new Vector2(3f, 3f);
        zona.offset = new Vector2(-0.5f, 1.5f);
        var script = cofre.AddComponent<global::Cofre>();
        script.animacionAbrir = animacionAbrir;
        script.numeroSkin = numeroSkin;
        script.nombrePersonaje = skin.nombre;
        script.dondeAterriza = new Vector2(1.7f, 0.55f);

        var prefabCofre = AssetDatabase.LoadAssetAtPath<GameObject>(rutaCofre);
        if (prefabCofre != null)
        {
            var visual = (GameObject)PrefabUtility.InstantiatePrefab(prefabCofre, cofre.transform);
            visual.transform.localPosition = Vector3.zero;
            script.animador = visual.GetComponentInChildren<Animator>();

            var cerrado = visual.GetComponentsInChildren<SpriteRenderer>(true).FirstOrDefault(s => s.name.Trim() == hijoCerrado);
            if (cerrado != null)
            {
                // Lo escalamos para que el cofre mida 1.6 de alto y lo apoyamos en el suelo
                float altoImagen = cerrado.sprite.rect.height;
                float altoActual = cerrado.bounds.size.y * (filaAbajo - filaArriba) / altoImagen;
                visual.transform.localScale *= 1.6f / altoActual;
                float baseCofre = cerrado.bounds.min.y + cerrado.bounds.size.y * (altoImagen - filaAbajo) / altoImagen;
                visual.transform.position += new Vector3(0f, ySuelo - baseCofre, 0f);
            }
            foreach (var ps in visual.GetComponentsInChildren<ParticleSystem>(true))
            {
                var principal = ps.main;
                principal.scalingMode = ParticleSystemScalingMode.Hierarchy; // que las partículas encojan con él
            }
            foreach (var r in visual.GetComponentsInChildren<Renderer>(true))
                r.sortingOrder += 3;
        }
        else Debug.LogWarning("No encuentro el cofre: " + rutaCofre);

        // El personaje que sale del cofre
        var personaje = new GameObject(skin.nombre);
        personaje.transform.SetParent(cofre.transform, false);
        personaje.transform.localPosition = script.dondeAterriza;
        var sr = personaje.AddComponent<SpriteRenderer>();
        sr.sprite = PrimerDibujo(skin.animaciones);
        sr.sortingOrder = 9;
        sr.flipX = true; // mirando hacia la jugadora
        personaje.AddComponent<Animator>().runtimeAnimatorController = skin.animaciones;
        script.personaje = personaje;
    }

    static Sprite PrimerDibujo(RuntimeAnimatorController animaciones)
    {
        foreach (var clip in animaciones.animationClips)
        {
            if (clip.name != "Idle") continue;
            foreach (var curva in AnimationUtility.GetObjectReferenceCurveBindings(clip))
            {
                var fotogramas = AnimationUtility.GetObjectReferenceCurve(clip, curva);
                if (fotogramas.Length > 0) return fotogramas[0].value as Sprite;
            }
        }
        return null;
    }

    // =====================================================================
    //  4. INTERFAZ (marcador y panel final)
    // =====================================================================

    public static void Interfaz(GestorNivel gestor, string titulo, Sprite retrato)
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

        gestor.textoGemas = CrearNivelTutorial.Contador(raiz, "MarcadorGemas", sprGema, new Vector2(60, -60));
        gestor.textoMonedas = CrearNivelTutorial.Contador(raiz, "MarcadorMonedas", sprMoneda, new Vector2(60, -160));
        BarraVida.Crear(raiz, HerramientasVida.SpritePocion());

        var botonMenu = CrearNivelTutorial.CrearBotonSprite("BotonMenu", raiz, CrearNivelTutorial.CargarSprite(IconoMenu), new Vector2(110, 110), Vector2.zero, null, 0);
        var rtMenu = botonMenu.GetComponent<RectTransform>();
        rtMenu.anchorMin = rtMenu.anchorMax = new Vector2(1, 1);
        rtMenu.anchoredPosition = new Vector2(-90, -90);
        UnityEventTools.AddPersistentListener(botonMenu.onClick, gestor.VolverAlMenu);

        var velo = CrearNivelTutorial.CrearImagen("PanelVictoria", raiz, null);
        CrearNivelTutorial.Estirar(velo.rectTransform);
        velo.color = new Color(0, 0, 0, 0.6f);

        var caja = CrearNivelTutorial.CrearImagen("Caja", velo.transform, AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd"));
        caja.type = Image.Type.Sliced;
        caja.color = new Color(0.45f, 0.28f, 0.14f);
        caja.rectTransform.sizeDelta = new Vector2(1150, 760);
        CrearNivelTutorial.Borde(caja.gameObject, Crema, 5);

        var textoTitulo = CrearNivelTutorial.CrearTexto("Titulo", caja.transform, titulo, 64, Dorado);
        textoTitulo.rectTransform.sizeDelta = new Vector2(1100, 100);
        textoTitulo.rectTransform.anchoredPosition = new Vector2(0, 290);
        CrearNivelTutorial.Borde(textoTitulo.gameObject, MarronOscuro, 4);

        var imagenRetrato = CrearNivelTutorial.CrearImagen("Retrato", caja.transform, retrato);
        imagenRetrato.preserveAspect = true;
        imagenRetrato.raycastTarget = false;
        imagenRetrato.rectTransform.sizeDelta = new Vector2(300, 300);
        imagenRetrato.rectTransform.anchoredPosition = new Vector2(-350, 40);

        gestor.textoResultado = CrearNivelTutorial.CrearTexto("Resultado", caja.transform, "", 40, Crema);
        gestor.textoResultado.rectTransform.sizeDelta = new Vector2(640, 330);
        gestor.textoResultado.rectTransform.anchoredPosition = new Vector2(150, 40);
        gestor.textoResultado.horizontalOverflow = HorizontalWrapMode.Wrap;
        CrearNivelTutorial.Borde(gestor.textoResultado.gameObject, MarronOscuro, 3);

        var repetir = CrearNivelTutorial.CrearBotonSprite("BotonRepetir", caja.transform, CrearNivelTutorial.CargarSprite(BotonVerde), new Vector2(380, 165), new Vector2(-210, -250), "REPETIR", 50);
        UnityEventTools.AddPersistentListener(repetir.onClick, gestor.Reiniciar);
        var menu = CrearNivelTutorial.CrearBotonSprite("BotonMenuVictoria", caja.transform, CrearNivelTutorial.CargarSprite(BotonAzul), new Vector2(380, 165), new Vector2(210, -250), "MENÚ", 50);
        UnityEventTools.AddPersistentListener(menu.onClick, gestor.VolverAlMenu);

        gestor.panelVictoria = velo.gameObject;
        velo.gameObject.SetActive(false);

        var es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
        es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>().AssignDefaultActions();
#else
        es.AddComponent<StandaloneInputModule>();
#endif
    }

    // =====================================================================
    //  5. GUARDAR
    // =====================================================================

    // Guarda la escena, la pone en la lista de escenas detrás del nivel anterior
    // y la añade a la lista de niveles del botón JUGAR del menú
    public static void Terminar(string rutaEscena, string rutaNivelAnterior)
    {
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());

        var escenas = EditorBuildSettings.scenes.Where(s => s.path != rutaEscena).ToList();
        int posAnterior = escenas.FindIndex(s => s.path == rutaNivelAnterior);
        escenas.Insert(posAnterior >= 0 ? posAnterior + 1 : escenas.Count, new EditorBuildSettingsScene(rutaEscena, true));
        EditorBuildSettings.scenes = escenas.ToArray();

        string nombre = Path.GetFileNameWithoutExtension(rutaEscena);
        if (File.Exists(RutaMenu))
        {
            var escenaMenu = EditorSceneManager.OpenScene(RutaMenu, OpenSceneMode.Single);
            var menu = Object.FindFirstObjectByType<MenuPrincipal>();
            if (menu != null && !menu.niveles.Contains(nombre))
            {
                menu.niveles = menu.niveles.Concat(new[] { nombre }).ToArray();
                EditorUtility.SetDirty(menu);
                EditorSceneManager.MarkSceneDirty(escenaMenu);
                EditorSceneManager.SaveScene(escenaMenu);
            }
            EditorSceneManager.OpenScene(rutaEscena, OpenSceneMode.Single);
        }
    }
}
