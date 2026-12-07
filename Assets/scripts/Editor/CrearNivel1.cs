using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Herramienta de editor: crea la escena del Nivel 1 ("El Bosque") con todo montado.
// Menú:  Herramientas > Crear Nivel 1
//
// Mapa del nivel (de izquierda a derecha). "y" es la altura del suelo; debajo de los huecos hay un río.
//   TRAMO 1  x 0-44    Pradera: suelo, un escalón y dos huecos pequeños
//   TRAMO 2  x 44-76   Gran foso con 5 plataformas flotantes
//   TRAMO 3  x 76-123  CHECKPOINT (el único) · ascensor hasta una repisa alta y bajada por plataformas
//   TRAMO 4  x 123-147 Pilares sobre un foso
//   TRAMO 5  x 147-170 Explanada final con el COFRE (se rescata al Pingüino)
public static class CrearNivel1
{
    const string RutaEscena = "Assets/Scenes/Nivel1_Bosque.unity";
    const string RutaTutorial = "Assets/Scenes/Nivel0_Tutorial.unity";
    const string PlantillaEscena = "Assets/Settings/Scenes/URP2DSceneTemplate.unity";
    const string RutaPrefabJugadora = "Assets/Prefabs/player.prefab";

    // ---- Assets ----
    const string Bosque = "Assets/2D Forest Tileset Pack Toon Style/Day/";
    const string CarpetaFondos = Bosque + "Background Day/";
    const string CarpetaBloques = Bosque + "Platform Blocks Day/";
    const string CarpetaPlantas = Bosque + "Platform Plants Day/";
    const string RutaCofre = "Assets/Modern 2D Animated Chests Pack_FREE Demo/Chests/Royal/PF_Chest_Royal.prefab";
    const string CarpetaSprites = "Assets/Sprites/Nivel/";
    const string BotonVerde = "Assets/Buttons/PNG/6button_green_middle.png";
    const string BotonAzul = "Assets/Buttons/PNG/5button_blue_middle.png";
    const string IconoMenu = "Assets/Art By Kandles/Basic Icons/Textures/Large/Menu.png";

    // ---- Personaje del cofre (cámbialo aquí: 1 Pingüino, 2 Mapache, 3 Caballero, 4 Rana, 5 Robot, 6 Esqueleto) ----
    const int SkinRescatada = 1;

    // ---- Tamaños ----
    const float PixelesPorUnidadBloques = 450f; // un bloque de piedra (550 px) mide ~1.2 unidades
    const float FondoDelSuelo = -7f;            // hasta dónde bajan los bloques de tierra
    const float FinalDelNivel = 170f;
    const float Hundir = 0.06f;                 // cuánto se hunden los pies en la hierba (para que no parezca que flota)

    // ---- Cámara ----
    const float TamanoCamara = 4.2f;
    static readonly Vector2 CamaraInicio = new Vector2(5.5f, 1.2f);
    const float CamaraMinX = 5.5f, CamaraMaxX = 162.5f, CamaraMinY = 1.2f, CamaraMaxY = 6.5f;
    // Mitad del ancho que ve la cámara (pantalla 16:9) + margen para pantallas más anchas
    const float MitadVista = TamanoCamara * 16f / 9f + 4f;

    static readonly Color Dorado = new Color(1f, 0.84f, 0.32f);
    static readonly Color Crema = new Color(1f, 0.95f, 0.82f);
    static readonly Color MarronOscuro = new Color(0.22f, 0.13f, 0.06f);

    static Sprite sprGema, sprMoneda, sprCartel;
    static Sprite bHierbaIzq, bHierba, bHierbaDer, bPiedraIzq, bPiedra, bPiedraDer;
    static Sprite pIzq, pCentro, pDer;
    static Transform carpetaFondo, carpetaNivel, carpetaObjetos, carpetaDecorado;

    [MenuItem("Herramientas/Crear Nivel 1")]
    public static void Crear()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        if (File.Exists(RutaEscena))
        {
            if (!EditorUtility.DisplayDialog("Nivel 1",
                "Ya existe la escena Nivel1_Bosque. ¿Quieres sustituirla por una nueva?", "Sí, sustituir", "Cancelar"))
                return;
            AssetDatabase.DeleteAsset(RutaEscena);
        }

        // Primero preparamos los personajes (y el prefab de la jugadora con SkinJugadora)
        var skins = CrearSkins.Crear();
        if (skins == null) return;

        CargarSprites();

        if (!AssetDatabase.CopyAsset(PlantillaEscena, RutaEscena))
        {
            EditorUtility.DisplayDialog("Nivel 1", "No encuentro la plantilla de escena:\n" + PlantillaEscena, "Vale");
            return;
        }
        EditorSceneManager.OpenScene(RutaEscena, OpenSceneMode.Single);

        // ---------- Gestor, jugadora y cámara ----------
        var gestor = new GameObject("GestorNivel").AddComponent<GestorNivel>();

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RutaPrefabJugadora);
        if (prefab == null)
        {
            EditorUtility.DisplayDialog("Nivel 1", "No encuentro el prefab de la jugadora:\n" + RutaPrefabJugadora, "Vale");
            return;
        }
        var jugadora = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        jugadora.transform.position = new Vector3(1f, 1.2f, 0f);

        var inicio = new GameObject("PuntoInicio").transform;
        inicio.position = jugadora.transform.position;
        gestor.puntoReaparicion = inicio;

        var camara = Camera.main;
        camara.orthographicSize = TamanoCamara;
        camara.transform.position = new Vector3(CamaraInicio.x, CamaraInicio.y, -10f);
        var seguir = camara.gameObject.AddComponent<CamaraSeguir>();
        seguir.objetivo = jugadora.transform;
        seguir.minX = CamaraMinX; seguir.maxX = CamaraMaxX;
        seguir.minY = CamaraMinY; seguir.maxY = CamaraMaxY;

        // ---------- Partes del nivel ----------
        carpetaFondo = new GameObject("Fondo").transform;
        carpetaNivel = new GameObject("Escenario").transform;
        carpetaDecorado = new GameObject("Decorado").transform;
        carpetaObjetos = new GameObject("Coleccionables").transform;

        CrearFondo(camara);
        CrearEscenario();
        CrearDecorado();
        CrearCarteles();
        CrearColeccionables();
        CrearCofre(skins[SkinRescatada]);
        CrearInterfaz(gestor, skins[SkinRescatada]);

        // ---------- Guardar ----------
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        AnadirALaListaDeEscenas(RutaEscena);

        EditorUtility.DisplayDialog("Nivel 1",
            "¡Listo! Se ha creado la escena Nivel1_Bosque.\n\n" +
            "Pulsa Play para probarlo.\n" +
            "Truco: Herramientas > Borrar datos guardados, para volver a cerrar el cofre.",
            "Vale");
    }

    // =====================================================================
    //  FONDO (capas con parallax)
    // =====================================================================

    static void CrearFondo(Camera camara)
    {
        // El cielo va pegado a la cámara, como en el tutorial
        var cielo = new GameObject("Cielo").AddComponent<SpriteRenderer>();
        cielo.sprite = CrearNivelTutorial.CargarSprite(CarpetaFondos + "Daylight sky.png");
        cielo.sortingOrder = -100;
        cielo.transform.SetParent(camara.transform, false);
        cielo.transform.localPosition = new Vector3(0f, 0f, 10f);
        if (cielo.sprite != null)
        {
            // Lo justo para cubrir toda la vista
            Vector2 tamano = cielo.sprite.bounds.size;
            float escala = Mathf.Max(MitadVista * 2f / tamano.x, (TamanoCamara * 2f + 1f) / tamano.y);
            cielo.transform.localScale = Vector3.one * escala;
        }

        CrearNubes();

        //            nombre             archivo               seguimiento altura  abajo  orden
        CapaParallax("Montanas_Lejos", "Mountains Far.png",    0.85f,      8.0f,  -3.5f, -90);
        CapaParallax("Montanas_Medio", "Mountains MIddle.png", 0.75f,      6.5f,  -3.8f, -85);
        CapaParallax("Colinas_Lejos",  "Hills Far.png",        0.65f,      6.0f,  -3.5f, -80);
        CapaParallax("Colinas_Medio",  "Hills Middle.png",     0.55f,      5.5f,  -3.7f, -75);
        CapaParallax("Colinas_Cerca",  "Hills CLose.png",      0.45f,      5.0f,  -3.8f, -70);
        CapaParallax("Arboles_Cerca",  "Trees Close.png",      0.30f,      5.5f,  -3.5f, -65, new Color(0.8f, 0.88f, 0.8f));
        // El río no se mueve (seguimiento 0): está a la altura del nivel, debajo de los huecos
        CapaParallax("Rio",            "Water Large.png",      0f,         2.4f,  -3.3f, -2);
    }

    // Una capa del fondo: repetimos la imagen a lo ancho todas las veces necesarias
    static void CapaParallax(string nombre, string archivo, float seguimiento, float altura, float abajo, int orden, Color? color = null)
    {
        var sprite = CrearNivelTutorial.CargarSprite(CarpetaFondos + archivo);
        if (sprite == null) return;

        var capa = new GameObject(nombre).transform;
        capa.SetParent(carpetaFondo);
        capa.gameObject.AddComponent<Parallax>().seguimiento = seguimiento;

        float escala = altura / sprite.bounds.size.y;
        float ancho = sprite.bounds.size.x * escala;

        // Trozo de esta capa que la cámara llegará a ver de un extremo a otro del nivel
        float desde = CamaraMinX * (1f - seguimiento) + CamaraInicio.x * seguimiento - MitadVista;
        float hasta = CamaraMaxX * (1f - seguimiento) + CamaraInicio.x * seguimiento + MitadVista;
        int copias = Mathf.CeilToInt((hasta - desde) / ancho) + 1;

        for (int i = 0; i < copias; i++)
        {
            var sr = new GameObject(nombre + "_" + i).AddComponent<SpriteRenderer>();
            sr.transform.SetParent(capa);
            sr.sprite = sprite;
            sr.sortingOrder = orden;
            sr.color = color ?? Color.white;
            sr.flipX = i % 2 == 1; // una sí y otra no al revés: así los bordes siempre encajan
            sr.transform.localScale = Vector3.one * escala;
            sr.transform.position = new Vector3(desde + ancho / 2f + i * (ancho - 0.02f), abajo + altura / 2f, 0f);
        }
    }

    static void CrearNubes()
    {
        var capa = new GameObject("Nubes").transform;
        capa.SetParent(carpetaFondo);
        capa.gameObject.AddComponent<Parallax>().seguimiento = 0.9f;

        // x, y, altura, nº de dibujo
        float[,] nubes =
        {
            { -6f, 4.3f, 2.2f, 1 }, { 1f, 5.2f, 1.6f, 2 }, { 8f, 4.0f, 2.4f, 3 },
            { 15f, 5.4f, 1.8f, 4 }, { 22f, 4.4f, 2.0f, 5 }, { 29f, 5.6f, 2.3f, 1 }, { 36f, 4.2f, 1.7f, 3 },
        };
        for (int i = 0; i < nubes.GetLength(0); i++)
        {
            var sprite = CrearNivelTutorial.CargarSprite(CarpetaFondos + "Clouds Day_" + (int)nubes[i, 3] + ".png");
            if (sprite == null) continue;
            var sr = new GameObject("Nube_" + i).AddComponent<SpriteRenderer>();
            sr.transform.SetParent(capa);
            sr.sprite = sprite;
            sr.sortingOrder = -95;
            sr.color = new Color(1f, 1f, 1f, 0.9f);
            sr.transform.localScale = Vector3.one * (nubes[i, 2] / sprite.bounds.size.y);
            sr.transform.position = new Vector3(nubes[i, 0], nubes[i, 1], 0f);
        }
    }

    // =====================================================================
    //  ESCENARIO (suelos, plataformas, ascensor, límites)
    // =====================================================================

    static void CrearEscenario()
    {
        // ---- TRAMO 1: pradera ----
        Suelo("Suelo_Inicio", -2f, 22f, 0f);
        Suelo("Escalon", 22f, 30f, 1f);
        Suelo("Suelo_2", 33f, 40f, 1f);                     // hueco 30-33
        Plataforma("Flotante_Hueco", 41.2f, 42.8f, 2.4f);   // hueco 40-44 con ayuda (y una gema)

        // ---- TRAMO 2: el gran foso ----
        Suelo("Suelo_3", 44f, 52f, 0f);
        Plataforma("Flotante_1", 54f, 56.5f, 1.2f);
        Plataforma("Flotante_2", 58.5f, 61f, 2.4f);
        Plataforma("Flotante_3", 63f, 65.5f, 1.6f);
        Plataforma("Flotante_4", 67.5f, 70f, 2.8f);
        Plataforma("Flotante_5", 72f, 74.5f, 1.6f);

        // ---- TRAMO 3: ascensor y repisa alta ----
        Suelo("Suelo_4", 76f, 98f, 0.5f);
        var ascensor = Plataforma("Ascensor", 99.5f, 102.5f, 0.2f);
        ascensor.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
        var movil = ascensor.AddComponent<PlataformaMovil>();
        movil.recorrido = new Vector2(0f, 4.4f); // sube hasta la altura de la repisa
        movil.duracion = 2.8f;
        Suelo("Repisa_Alta", 104f, 113f, 4.5f);
        Plataforma("Bajada_1", 115f, 117.5f, 3.4f);
        Plataforma("Bajada_2", 119.5f, 122f, 2.2f);

        // ---- TRAMO 4: pilares ----
        Suelo("Suelo_5", 123.5f, 136f, 0.5f);
        Suelo("Pilar_1", 138f, 140f, 1.6f);
        Suelo("Pilar_2", 142.5f, 144.5f, 2.6f);

        // ---- TRAMO 5: explanada final ----
        Suelo("Suelo_Final", 147f, FinalDelNivel, 0.5f);

        // Límites a los lados
        ParedInvisible("LimiteIzquierdo", -2.5f);
        ParedInvisible("LimiteDerecho", FinalDelNivel + 0.5f);

        // Zona de caída: dentro del río, a lo largo de todo el nivel
        var caida = new GameObject("ZonaCaida");
        caida.transform.SetParent(carpetaNivel);
        caida.transform.position = new Vector3(FinalDelNivel / 2f, -3.6f, 0f);
        var col = caida.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(FinalDelNivel + 20f, 2f);
        caida.AddComponent<ZonaCaida>();

        // Checkpoints (con su cartel)
        // Un solo punto de control, a mitad del nivel (más reto)
        Checkpoint(78.5f, 0.5f);
    }

    // Un bloque de tierra con hierba arriba, de xIzq a xDer, con la superficie en yArriba.
    //  [hierba izq][ hierba centro (se repite) ][hierba der]
    //  [piedra izq][ piedra centro (se repite) ][piedra der]   <- baja hasta FondoDelSuelo
    static void Suelo(string nombre, float xIzq, float xDer, float yArriba)
    {
        var suelo = new GameObject(nombre);
        suelo.transform.SetParent(carpetaNivel);
        suelo.transform.position = new Vector3((xIzq + xDer) / 2f, yArriba, 0f);

        float wIzq = bHierbaIzq.bounds.size.x, wDer = bHierbaDer.bounds.size.x;
        float altoHierba = bHierba.bounds.size.y;
        float yPiedra = yArriba - altoHierba;          // donde empieza la piedra
        float altoPiedra = yPiedra - FondoDelSuelo;

        // Fila de arriba (hierba)
        Pieza(suelo, bHierbaIzq, xIzq, xIzq + wIzq, yArriba - altoHierba, yArriba, 1);
        Pieza(suelo, bHierba, xIzq + wIzq, xDer - wDer, yArriba - altoHierba, yArriba, 1);
        Pieza(suelo, bHierbaDer, xDer - wDer, xDer, yArriba - altoHierba, yArriba, 1);

        // Relleno de piedra hacia abajo
        float wPiedraIzq = bPiedraIzq.bounds.size.x, wPiedraDer = bPiedraDer.bounds.size.x;
        Pieza(suelo, bPiedraIzq, xIzq + wIzq - wPiedraIzq, xIzq + wIzq, FondoDelSuelo, yPiedra, 0);
        Pieza(suelo, bPiedra, xIzq + wIzq, xDer - wDer, FondoDelSuelo, yPiedra, 0);
        Pieza(suelo, bPiedraDer, xDer - wDer, xDer - wDer + wPiedraDer, FondoDelSuelo, yPiedra, 0);

        // Un solo collider para todo el bloque
        var col = suelo.AddComponent<BoxCollider2D>();
        float alto = yArriba - FondoDelSuelo;
        col.size = new Vector2(xDer - xIzq - 0.1f, alto - Hundir);
        col.offset = new Vector2(0f, -(alto + Hundir) / 2f); // un poco por debajo del borde de la hierba
    }

    // Plataforma flotante. Se puede atravesar desde abajo (PlatformEffector2D "one way").
    static GameObject Plataforma(string nombre, float xIzq, float xDer, float yArriba)
    {
        var plataforma = new GameObject(nombre);
        plataforma.transform.SetParent(carpetaNivel);
        plataforma.transform.position = new Vector3((xIzq + xDer) / 2f, yArriba, 0f);

        float alto = pCentro.bounds.size.y;
        float wIzq = pIzq.bounds.size.x, wDer = pDer.bounds.size.x;
        Pieza(plataforma, pIzq, xIzq, xIzq + wIzq, yArriba - alto, yArriba, 1);
        Pieza(plataforma, pCentro, xIzq + wIzq, xDer - wDer, yArriba - alto, yArriba, 1);
        Pieza(plataforma, pDer, xDer - wDer, xDer, yArriba - alto, yArriba, 1);

        var col = plataforma.AddComponent<BoxCollider2D>();
        col.size = new Vector2(xDer - xIzq - 0.1f, 0.25f);
        col.offset = new Vector2(0f, -0.125f - Hundir);
        col.usedByEffector = true;
        var efecto = plataforma.AddComponent<PlatformEffector2D>();
        efecto.useOneWay = true;  // solo frena si llegas desde arriba
        efecto.surfaceArc = 160f;
        return plataforma;
    }

    // Un trozo de dibujo que se repite (modo Tiled) para rellenar un rectángulo
    static void Pieza(GameObject padre, Sprite sprite, float xIzq, float xDer, float yAbajo, float yArriba, int orden)
    {
        float ancho = xDer - xIzq, alto = yArriba - yAbajo;
        if (ancho <= 0.01f || alto <= 0.01f) return;

        var sr = new GameObject(sprite.name).AddComponent<SpriteRenderer>();
        sr.transform.SetParent(padre.transform);
        sr.transform.position = new Vector3(xIzq + ancho / 2f, yAbajo + alto / 2f, 0f);
        sr.sprite = sprite;
        sr.drawMode = SpriteDrawMode.Tiled; // repite el dibujo en vez de estirarlo
        sr.size = new Vector2(ancho, alto);
        sr.sortingOrder = orden;
    }

    static void ParedInvisible(string nombre, float x)
    {
        var go = new GameObject(nombre);
        go.transform.SetParent(carpetaNivel);
        go.transform.position = new Vector3(x, 5f, 0f);
        go.AddComponent<BoxCollider2D>().size = new Vector2(1f, 30f);
    }

    static void Checkpoint(float x, float ySuelo)
    {
        var cartel = Cartel("Cartel_Checkpoint", x, ySuelo, "PUNTO DE\nCONTROL");
        var cp = new GameObject("Checkpoint");
        cp.transform.SetParent(cartel.transform, false);
        var col = cp.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(1f, 8f);
        cp.AddComponent<global::Checkpoint>();
    }

    // =====================================================================
    //  DECORADO (árboles y plantas; no chocan con nada)
    // =====================================================================

    static void CrearDecorado()
    {
        // archivo, x, altura del suelo, tamaño, ¿volteado?
        Planta("tree 1.png", 0.5f, 0f, 3.6f);
        Planta("big plant 2.png", 4f, 0f, 0.9f);
        Planta("small plant 3.png", 9.5f, 0f, 0.4f);
        Planta("tree 2.png", 18f, 0f, 3.9f, true);
        Planta("big plant 1.png", 27.5f, 1f, 0.7f);
        Planta("tree 1.png", 37f, 1f, 3.4f, true);
        Planta("small plant 5.png", 50.5f, 0f, 0.45f);
        Planta("big plant 3.png", 82f, 0.5f, 0.8f);
        Planta("tree 2.png", 88f, 0.5f, 4f);
        Planta("small plant 2.png", 96f, 0.5f, 0.35f);
        Planta("tree 1.png", 109.5f, 4.5f, 3.3f);
        Planta("big plant 4.png", 129f, 0.5f, 0.7f);
        Planta("tree 2.png", 133f, 0.5f, 3.8f, true);
        Planta("big plant 2.png", 151f, 0.5f, 0.9f);
        Planta("tree 1.png", 167f, 0.5f, 4.2f, true);
        Planta("small plant 4.png", 160f, 0.5f, 0.45f);
    }

    static void Planta(string archivo, float x, float ySuelo, float altura, bool voltear = false)
    {
        var sprite = CrearNivelTutorial.CargarSprite(CarpetaPlantas + archivo);
        if (sprite == null) return;
        var sr = new GameObject(Path.GetFileNameWithoutExtension(archivo)).AddComponent<SpriteRenderer>();
        sr.transform.SetParent(carpetaDecorado);
        sr.sprite = sprite;
        sr.flipX = voltear;
        sr.sortingOrder = -5; // detrás de la jugadora y de la hierba
        sr.transform.localScale = Vector3.one * (altura / sprite.bounds.size.y);
        // un poco hundida, para que la hierba tape la base
        sr.transform.position = new Vector3(x, ySuelo - 0.12f + altura / 2f, 0f);
    }

    // =====================================================================
    //  CARTELES
    // =====================================================================

    static void CrearCarteles()
    {
        Cartel("Cartel_Bienvenida", 3f, 0f, "NIVEL 1\nEl Bosque");
        Cartel("Cartel_Tienda", 13f, 0f, "¡Guarda monedas y gemas\npara la tienda!");
        Cartel("Cartel_Foso", 50f, 0f, "Las plataformas se\natraviesan desde abajo");
        Cartel("Cartel_Ascensor", 95f, 0.5f, "¡Sube al ascensor!");
        Cartel("Cartel_Cofre", 156f, 0.5f, "Alguien pide ayuda\ndentro del cofre...");
    }

    // Igual que los carteles del tutorial: un tablón con texto encima
    static GameObject Cartel(string nombre, float x, float ySuelo, string texto)
    {
        var go = new GameObject(nombre);
        go.transform.SetParent(carpetaNivel);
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

    // =====================================================================
    //  MONEDAS Y GEMAS
    // =====================================================================

    static void CrearColeccionables()
    {
        // TRAMO 1
        Fila(5f, 10f, 0.8f, 6);
        Fila(15f, 19f, 0.8f, 5);
        Fila(23.5f, 25.5f, 1.8f, 3);
        Gema(26f, 3.4f);                       // doble salto desde el escalón
        Moneda(31f, 2.2f); Moneda(31.8f, 2.6f); Moneda(32.6f, 2.2f); // arco sobre el hueco
        Fila(35f, 38f, 1.8f, 4);
        Moneda(42f, 3.2f);
        Gema(42f, 4.4f);                       // encima de la plataforma del hueco

        // TRAMO 2: una moneda sobre cada plataforma del foso
        Fila(48f, 51f, 0.8f, 4);
        Moneda(55.2f, 2.0f); Moneda(59.7f, 3.2f); Moneda(64.2f, 2.4f); Moneda(68.7f, 3.6f); Moneda(73.2f, 2.4f);
        Gema(68.7f, 5.6f);                     // doble salto desde la plataforma más alta

        // TRAMO 3
        Fila(80f, 86f, 1.3f, 7);
        Gema(90f, 3.5f);
        Moneda(101f, 2f); Moneda(101f, 3f); Moneda(101f, 4f); // se cogen subiendo en el ascensor
        Fila(106f, 111f, 5.3f, 6);
        Gema(112.3f, 5.6f);
        Moneda(116.2f, 4.2f); Moneda(120.7f, 3.0f);

        // TRAMO 4
        Fila(127f, 133f, 1.3f, 7);
        Moneda(137f, 2.6f);
        Gema(139f, 3.4f);
        Moneda(141.3f, 3.6f);
        Gema(143.5f, 5.2f);
        Moneda(145.8f, 3.4f);

        // TRAMO 5
        Fila(149f, 154f, 1.3f, 6);
        Gema(158f, 1.4f);
    }

    static void Fila(float xDesde, float xHasta, float y, int cantidad)
    {
        for (int i = 0; i < cantidad; i++)
            Moneda(Mathf.Lerp(xDesde, xHasta, cantidad == 1 ? 0f : i / (cantidad - 1f)), y);
    }

    static void Moneda(float x, float y) { Coleccionable(TipoColeccionable.Moneda, x, y); }
    static void Gema(float x, float y) { Coleccionable(TipoColeccionable.Gema, x, y); }

    static void Coleccionable(TipoColeccionable tipo, float x, float y)
    {
        var go = new GameObject(tipo == TipoColeccionable.Gema ? "Gema" : "Moneda");
        go.transform.SetParent(carpetaObjetos);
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
    //  COFRE Y PERSONAJE RESCATADO
    // =====================================================================

    static void CrearCofre(SkinJugadora.Skin skin)
    {
        const float x = 163f, ySuelo = 0.5f;

        var cofre = new GameObject("Cofre");
        cofre.transform.position = new Vector3(x, ySuelo, 0f);

        // Zona que detecta a la jugadora (empieza un poco antes del cofre)
        var zona = cofre.AddComponent<BoxCollider2D>();
        zona.isTrigger = true;
        zona.size = new Vector2(3f, 3f);
        zona.offset = new Vector2(-0.5f, 1.5f);
        var script = cofre.AddComponent<Cofre>();
        script.numeroSkin = SkinRescatada;
        script.nombrePersonaje = skin.nombre;
        script.dondeAterriza = new Vector2(1.7f, 0.55f);

        // ---- El cofre del pack (prefab con su animación y partículas) ----
        var prefabCofre = AssetDatabase.LoadAssetAtPath<GameObject>(RutaCofre);
        if (prefabCofre != null)
        {
            var visual = (GameObject)PrefabUtility.InstantiatePrefab(prefabCofre, cofre.transform);
            visual.transform.localPosition = Vector3.zero;
            AjustarCofre(visual, 1.6f, ySuelo);
            script.animador = visual.GetComponentInChildren<Animator>();
        }
        else Debug.LogWarning("No encuentro el cofre: " + RutaCofre);

        // ---- El personaje que sale del cofre ----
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

    // El cofre del pack es enorme (1024 px): lo escalamos y lo apoyamos en el suelo
    static void AjustarCofre(GameObject visual, float altoDeseado, float ySuelo)
    {
        var cerrado = visual.GetComponentsInChildren<SpriteRenderer>(true).FirstOrDefault(s => s.name.Trim() == "close");
        if (cerrado == null) return;

        // En el dibujo, el cofre ocupa de la fila 309 a la 905 de 1024 (el resto es transparente)
        const float parteVisible = (905f - 309f) / 1024f;
        const float huecoAbajo = (1024f - 906f) / 1024f;

        float altoActual = cerrado.bounds.size.y * parteVisible;
        visual.transform.localScale *= altoDeseado / altoActual;

        float baseDelCofre = cerrado.bounds.min.y + cerrado.bounds.size.y * huecoAbajo;
        visual.transform.position += new Vector3(0f, ySuelo - baseDelCofre, 0f);

        // Que las partículas se encojan con el cofre y que todo se dibuje delante del fondo
        foreach (var ps in visual.GetComponentsInChildren<ParticleSystem>(true))
        {
            var principal = ps.main;
            principal.scalingMode = ParticleSystemScalingMode.Hierarchy;
        }
        foreach (var r in visual.GetComponentsInChildren<Renderer>(true))
            r.sortingOrder += 3;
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
    //  INTERFAZ (marcador y panel final)
    // =====================================================================

    static void CrearInterfaz(GestorNivel gestor, SkinJugadora.Skin skin)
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

        // Marcador
        gestor.textoGemas = CrearNivelTutorial.Contador(raiz, "MarcadorGemas", sprGema, new Vector2(60, -60));
        gestor.textoMonedas = CrearNivelTutorial.Contador(raiz, "MarcadorMonedas", sprMoneda, new Vector2(60, -160));
        BarraVida.Crear(raiz, HerramientasVida.SpritePocion());

        // Botón de menú
        var botonMenu = CrearNivelTutorial.CrearBotonSprite("BotonMenu", raiz, CrearNivelTutorial.CargarSprite(IconoMenu), new Vector2(110, 110), Vector2.zero, null, 0);
        var rtMenu = botonMenu.GetComponent<RectTransform>();
        rtMenu.anchorMin = rtMenu.anchorMax = new Vector2(1, 1);
        rtMenu.anchoredPosition = new Vector2(-90, -90);
        UnityEventTools.AddPersistentListener(botonMenu.onClick, gestor.VolverAlMenu);

        // Panel final
        var velo = CrearNivelTutorial.CrearImagen("PanelVictoria", raiz, null);
        CrearNivelTutorial.Estirar(velo.rectTransform);
        velo.color = new Color(0, 0, 0, 0.6f);

        var caja = CrearNivelTutorial.CrearImagen("Caja", velo.transform, AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd"));
        caja.type = Image.Type.Sliced;
        caja.color = new Color(0.45f, 0.28f, 0.14f);
        caja.rectTransform.sizeDelta = new Vector2(1150, 760);
        CrearNivelTutorial.Borde(caja.gameObject, Crema, 5);

        var titulo = CrearNivelTutorial.CrearTexto("Titulo", caja.transform, "¡NIVEL 1 COMPLETADO!", 64, Dorado);
        titulo.rectTransform.sizeDelta = new Vector2(1100, 100);
        titulo.rectTransform.anchoredPosition = new Vector2(0, 290);
        CrearNivelTutorial.Borde(titulo.gameObject, MarronOscuro, 4);

        // Retrato del personaje rescatado
        var retrato = CrearNivelTutorial.CrearImagen("Retrato", caja.transform, skin.retrato);
        retrato.preserveAspect = true;
        retrato.raycastTarget = false;
        retrato.rectTransform.sizeDelta = new Vector2(300, 300);
        retrato.rectTransform.anchoredPosition = new Vector2(-350, 40);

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
    //  SPRITES Y LISTA DE ESCENAS
    // =====================================================================

    static void CargarSprites()
    {
        sprGema = CrearNivelTutorial.CargarSprite(CarpetaSprites + "Gema.png");
        sprMoneda = CrearNivelTutorial.CargarSprite(CarpetaSprites + "Moneda.png");
        sprCartel = CrearNivelTutorial.CargarSprite(CarpetaSprites + "Cartel.png");

        bHierbaIzq = Bloque("left_grass.png");
        bHierba = Bloque("center_grass.png");
        bHierbaDer = Bloque("right_grass.png");
        bPiedraIzq = Bloque("center left.png");
        bPiedra = Bloque("center.png");
        bPiedraDer = Bloque("center right.png");
        pIzq = Bloque("platform left grass.png");
        pCentro = Bloque("platform center grass.png");
        pDer = Bloque("platform right grass.png");
    }

    // Los bloques se importan preparados para repetirse (modo Tiled)
    static Sprite Bloque(string archivo)
    {
        return CrearNivelTutorial.CargarSprite(CarpetaBloques + archivo, PixelesPorUnidadBloques, Vector4.zero, true);
    }

    static void AnadirALaListaDeEscenas(string ruta)
    {
        var escenas = EditorBuildSettings.scenes.Where(s => s.path != ruta).ToList();
        int posTutorial = escenas.FindIndex(s => s.path == RutaTutorial); // justo detrás del tutorial
        escenas.Insert(posTutorial >= 0 ? posTutorial + 1 : escenas.Count, new EditorBuildSettingsScene(ruta, true));
        EditorBuildSettings.scenes = escenas.ToArray();
    }
}
