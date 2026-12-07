using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.UI;

public static class CrearPantallaInicio
{
    const string RutaEscena = "Assets/Scenes/MenuInicio.unity";
    const string NombreJuego = "Glimmer Seeker";

    // ---- Assets que usa la pantalla ----
    const string RutaFondo = "Assets/Sprites/UI/FondoMenu.png"; // montado con las capas del "2D Forest Tileset Pack Toon Style"
    const string RutaCinta = "Assets/Chibi Monster Free (Unique Skill Animated Prefab with SFX)/Demo/Art/BGRoad.png";
    const string CarpetaPersonaje = "Assets/PlayerCharacters/2D Characters-Cute Adventurers/Sprites/ImageSequence/s0";
    const string BotonVerde = "Assets/Buttons/PNG/6button_green_middle.png";
    const string BotonAzul = "Assets/Buttons/PNG/5button_blue_middle.png";
    const string BotonMorado = "Assets/Buttons/PNG/7button_green_middle.png";
    const string IconoAyuda = "Assets/Art By Kandles/Basic Icons/Textures/Large/QuestionMark.png";
    const string IconoOk = "Assets/Art By Kandles/Basic Icons/Textures/Large/Checkmark.png";

    // Colores (tonos de los assets: marrones y dorados)
    static readonly Color Dorado = new Color(1f, 0.84f, 0.32f);
    static readonly Color Crema = new Color(1f, 0.95f, 0.82f);
    static readonly Color MarronOscuro = new Color(0.22f, 0.13f, 0.06f);

    [MenuItem("Herramientas/Crear Pantalla de Inicio")]
    public static void Crear()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        if (File.Exists(RutaEscena) &&
            !EditorUtility.DisplayDialog("Pantalla de inicio",
                "Ya existe la escena MenuInicio. ¿Quieres sustituirla por una nueva?", "Sí, sustituir", "Cancelar"))
            return;

        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // ---------- Cámara ----------
        var camaraGO = new GameObject("Main Camera");
        camaraGO.tag = "MainCamera";
        var camara = camaraGO.AddComponent<Camera>();
        camara.orthographic = true;
        camara.clearFlags = CameraClearFlags.SolidColor;
        camara.backgroundColor = MarronOscuro;
        camaraGO.transform.position = new Vector3(0, 0, -10);

        // ---------- Canvas ----------
        var canvasGO = new GameObject("Canvas");
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var escalador = canvasGO.AddComponent<CanvasScaler>();
        escalador.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escalador.referenceResolution = new Vector2(1920, 1080);
        escalador.matchWidthOrHeight = 0.5f;
        canvasGO.AddComponent<GraphicRaycaster>();
        var raiz = canvasGO.transform;

        // ---------- Fondo (rellena la pantalla sin deformarse) ----------
        var fondo = CrearImagen("Fondo", raiz, CargarSprite(RutaFondo));
        Estirar(fondo.rectTransform);
        var ajuste = fondo.gameObject.AddComponent<AspectRatioFitter>();
        ajuste.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        ajuste.aspectRatio = 1920f / 1080f;
        fondo.raycastTarget = false;

        var oscurecer = CrearImagen("Oscurecer", raiz, null);
        Estirar(oscurecer.rectTransform);
        oscurecer.color = new Color(0, 0, 0, 0.15f);
        oscurecer.raycastTarget = false;

        // ---------- Título sobre la cinta ----------
        var grupoTitulo = new GameObject("Titulo", typeof(RectTransform));
        grupoTitulo.transform.SetParent(raiz, false);
        var rectTitulo = grupoTitulo.GetComponent<RectTransform>();
        rectTitulo.sizeDelta = new Vector2(1400, 788);
        rectTitulo.anchoredPosition = new Vector2(0, 260);
        grupoTitulo.AddComponent<Flotar>();

        var cinta = CrearImagen("Cinta", grupoTitulo.transform, CargarSprite(RutaCinta));
        Estirar(cinta.rectTransform);
        cinta.preserveAspect = true;
        cinta.raycastTarget = false;

        var textoTitulo = CrearTexto("TextoTitulo", grupoTitulo.transform, NombreJuego, 120, Dorado);
        textoTitulo.rectTransform.sizeDelta = new Vector2(1300, 200);
        textoTitulo.rectTransform.anchoredPosition = new Vector2(0, 10);
        Borde(textoTitulo.gameObject, MarronOscuro, 5);
        var sombra = textoTitulo.gameObject.AddComponent<Shadow>();
        sombra.effectColor = new Color(0, 0, 0, 0.6f);
        sombra.effectDistance = new Vector2(6, -8);

        var subtitulo = CrearTexto("Subtitulo", raiz, "¡Recoge todas las gemas!", 44, Crema);
        subtitulo.rectTransform.sizeDelta = new Vector2(1200, 80);
        subtitulo.rectTransform.anchoredPosition = new Vector2(0, 60);
        subtitulo.fontStyle = FontStyle.BoldAndItalic;
        Borde(subtitulo.gameObject, MarronOscuro, 3);

        // ---------- Personaje animado (la misma caperucita del juego) ----------
        var fotogramas = CargarFotogramas(CarpetaPersonaje, "idle");
        var personaje = CrearImagen("Personaje", raiz, fotogramas.FirstOrDefault());
        personaje.rectTransform.sizeDelta = new Vector2(420, 392);
        personaje.rectTransform.anchoredPosition = new Vector2(-580, -260);
        personaje.preserveAspect = true;
        personaje.raycastTarget = false;
        var animador = personaje.gameObject.AddComponent<AnimadorSpritesUI>();
        animador.fotogramas = fotogramas.ToArray();
        animador.velocidad = 10f;

        // ---------- Gestor del menú ----------
        var gestorGO = new GameObject("GestorMenu");
        var menu = gestorGO.AddComponent<MenuPrincipal>();
        menu.escenaTutorial = "Nivel0_Tutorial";
        menu.niveles = new[] { "Nivel1_Bosque", "Nivel2_Islas" }; // cuando haya más niveles, se añaden aquí en orden

        // ---------- Botones principales (pack Buttons) ----------
        //            [   JUGAR   ]          <- la partida de verdad
        //   Nivel 1 · 0 monedas · 0 gemas   <- progreso guardado
        //   [ TUTORIAL ]  [ TIENDA ]  [  SALIR  ]
        var botonJugar = CrearBotonSprite("BotonJugar", raiz, CargarSprite(BotonVerde), new Vector2(440, 190), new Vector2(0, -110), "JUGAR", 64);
        UnityEventTools.AddPersistentListener(botonJugar.onClick, menu.Jugar);

        menu.textoProgreso = CrearTexto("TextoProgreso", raiz, "Nivel 1   ·   0 monedas   ·   0 gemas", 34, Crema);
        menu.textoProgreso.rectTransform.sizeDelta = new Vector2(1000, 60);
        menu.textoProgreso.rectTransform.anchoredPosition = new Vector2(0, -235);
        Borde(menu.textoProgreso.gameObject, MarronOscuro, 3);

        var botonTutorial = CrearBotonSprite("BotonTutorial", raiz, CargarSprite(BotonAzul), new Vector2(360, 155), new Vector2(-400, -370), "TUTORIAL", 48);
        UnityEventTools.AddPersistentListener(botonTutorial.onClick, menu.JugarTutorial);

        var botonTienda = CrearBotonSprite("BotonTienda", raiz, CargarSprite(BotonMorado), new Vector2(360, 155), new Vector2(0, -370), "TIENDA", 52);
        UnityEventTools.AddPersistentListener(botonTienda.onClick, menu.AbrirTienda);

        var botonSalir = CrearBotonSprite("BotonSalir", raiz, CargarSprite(BotonAzul), new Vector2(360, 155), new Vector2(400, -370), "SALIR", 52);
        UnityEventTools.AddPersistentListener(botonSalir.onClick, menu.Salir);

        // ---------- Botón de ayuda arriba a la derecha (Basic Icons) ----------
        var botonAyuda = CrearBotonSprite("BotonAyuda", raiz, CargarSprite(IconoAyuda), new Vector2(140, 140), new Vector2(-110, -110), null, 0);
        var rectAyuda = botonAyuda.GetComponent<RectTransform>();
        rectAyuda.anchorMin = rectAyuda.anchorMax = new Vector2(1, 1);
        rectAyuda.anchoredPosition = new Vector2(-110, -110);
        UnityEventTools.AddPersistentListener(botonAyuda.onClick, menu.AbrirAyuda);

        // ---------- Panel "Cómo jugar" ----------
        var panel = CrearPanelAyuda(raiz, menu);
        menu.panelAyuda = panel;
        panel.SetActive(false);

        // ---------- EventSystem (para que los botones respondan) ----------
        var eventSystemGO = new GameObject("EventSystem");
        var eventSystem = eventSystemGO.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
        var modulo = eventSystemGO.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
        modulo.AssignDefaultActions();
#else
        eventSystemGO.AddComponent<StandaloneInputModule>();
#endif
        eventSystem.firstSelectedGameObject = botonJugar.gameObject;

        // ---------- Nombre del juego en la configuración ----------
        PlayerSettings.productName = NombreJuego;

        // ---------- Guardar y poner la primera en la lista de escenas ----------
        Directory.CreateDirectory(Path.GetDirectoryName(RutaEscena));
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), RutaEscena);
        PonerPrimeraEnBuild(RutaEscena);

        EditorUtility.DisplayDialog("Pantalla de inicio",
            "¡Listo! Se ha creado la escena MenuInicio (en Assets/Scenes) y está la primera en la lista de escenas.\n\nPulsa Play para probarla.",
            "Vale");
    }

    // ================= Partes de la pantalla =================

    static GameObject CrearPanelAyuda(Transform padre, MenuPrincipal menu)
    {
        // Fondo oscuro que tapa todo (y bloquea los clics de detrás)
        var velo = CrearImagen("PanelAyuda", padre, null);
        Estirar(velo.rectTransform);
        velo.color = new Color(0, 0, 0, 0.6f);

        // Caja marrón
        var caja = CrearImagen("Caja", velo.transform, AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd"));
        caja.type = Image.Type.Sliced;
        caja.color = new Color(0.45f, 0.28f, 0.14f);
        caja.rectTransform.sizeDelta = new Vector2(1000, 600);
        Borde(caja.gameObject, Crema, 5);

        var titulo = CrearTexto("Titulo", caja.transform, "CÓMO JUGAR", 64, Dorado);
        titulo.rectTransform.sizeDelta = new Vector2(900, 100);
        titulo.rectTransform.anchoredPosition = new Vector2(0, 210);
        Borde(titulo.gameObject, MarronOscuro, 4);

        var instrucciones = CrearTexto("Instrucciones", caja.transform,
            "Muévete con las flechas o con A y D\n" +
            "Salta con la barra espaciadora\n" +
            "(¡pulsa otra vez en el aire para el doble salto!)\n\n" +
            "Recoge todas las gemas y monedas\n" +
            "¿Es tu primera vez? ¡Prueba el TUTORIAL!", 40, Crema);
        instrucciones.rectTransform.sizeDelta = new Vector2(900, 300);
        instrucciones.rectTransform.anchoredPosition = new Vector2(0, 10);
        instrucciones.fontStyle = FontStyle.Normal;
        instrucciones.lineSpacing = 1.15f;

        var botonOk = CrearBotonSprite("BotonCerrar", caja.transform, CargarSprite(IconoOk), new Vector2(130, 130), new Vector2(0, -220), null, 0);
        UnityEventTools.AddPersistentListener(botonOk.onClick, menu.CerrarAyuda);

        return velo.gameObject;
    }

    // ================= Ayudantes =================

    static Image CrearImagen(string nombre, Transform padre, Sprite sprite)
    {
        var go = new GameObject(nombre, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(padre, false);
        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        return img;
    }

    static Text CrearTexto(string nombre, Transform padre, string contenido, int tamano, Color color)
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

    // Botón hecho con una imagen del pack (y texto encima si se indica)
    static Button CrearBotonSprite(string nombre, Transform padre, Sprite sprite, Vector2 tamano, Vector2 posicion, string texto, int tamanoTexto)
    {
        var img = CrearImagen(nombre, padre, sprite);
        img.preserveAspect = true;
        img.rectTransform.sizeDelta = tamano;
        img.rectTransform.anchoredPosition = posicion;

        var boton = img.gameObject.AddComponent<Button>();
        var colores = boton.colors;
        colores.normalColor = Color.white;
        colores.highlightedColor = new Color(1f, 1f, 0.85f);
        colores.selectedColor = new Color(1f, 1f, 0.85f);
        colores.pressedColor = new Color(0.8f, 0.8f, 0.8f);
        boton.colors = colores;

        img.gameObject.AddComponent<EfectoBoton>();

        if (!string.IsNullOrEmpty(texto))
        {
            var t = CrearTexto("Texto", img.transform, texto, tamanoTexto, Color.white);
            Estirar(t.rectTransform);
            t.rectTransform.offsetMin = new Vector2(0, 6); // un poco hacia arriba, centrado en la parte de color
            Borde(t.gameObject, MarronOscuro, 4);
        }
        return boton;
    }

    static void Borde(GameObject go, Color color, float grosor)
    {
        var o = go.AddComponent<Outline>();
        o.effectColor = color;
        o.effectDistance = new Vector2(grosor, -grosor);
    }

    static void Estirar(RectTransform r)
    {
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = Vector2.zero;
        r.offsetMax = Vector2.zero;
    }

    // Carga un PNG como Sprite (si no estaba importado como Sprite, lo cambia)
    static Sprite CargarSprite(string ruta)
    {
        var importador = AssetImporter.GetAtPath(ruta) as TextureImporter;
        if (importador == null)
        {
            Debug.LogWarning("No encuentro la imagen: " + ruta);
            return null;
        }
        if (importador.textureType != TextureImporterType.Sprite)
        {
            importador.textureType = TextureImporterType.Sprite;
            importador.spriteImportMode = SpriteImportMode.Single;
            importador.SaveAndReimport();
        }
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ruta);
        if (sprite == null)
            sprite = AssetDatabase.LoadAllAssetsAtPath(ruta).OfType<Sprite>().FirstOrDefault();
        return sprite;
    }

    static List<Sprite> CargarFotogramas(string carpeta, string animacion)
    {
        return Directory.GetFiles(carpeta, "*-" + animacion + "_*.png")
            .Select(p => p.Replace('\\', '/'))
            .OrderBy(p => p)
            .Select(CargarSprite)
            .Where(s => s != null)
            .ToList();
    }

    static void PonerPrimeraEnBuild(string ruta)
    {
        var escenas = EditorBuildSettings.scenes.Where(s => s.path != ruta).ToList();
        escenas.Insert(0, new EditorBuildSettingsScene(ruta, true));
        EditorBuildSettings.scenes = escenas.ToArray();
    }
}
