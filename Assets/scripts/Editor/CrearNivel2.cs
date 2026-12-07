using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Herramienta de editor: crea la escena del Nivel 2 ("Las Islas del Bosque").
// Menú:  Herramientas > Crear Nivel 2
//
// Usa el pack "Forest sprite pack" (distinto del Nivel 1) y las piezas comunes de ConstructorNivel.
//
// Mapa (los números son las x donde se puede pisar; "y" es la altura de la superficie):
//   TRAMO 1  x -2-30    Islas de hierba · una caja · los primeros pinchos
//   TRAMO 2  x 30-54    Plataforma de madera que va de lado a lado · cajas apiladas
//   TRAMO 3  x 54-92    Islas de roca escalonadas · CHECKPOINT (el único) · zarzas
//   TRAMO 4  x 92-128   Ascensor · isla alta · otra plataforma de madera · pinchos
//   TRAMO 5  x 128-162  Dos islas pequeñas y la isla final con el COFRE (se rescata al Mapache)
public static class CrearNivel2
{
    const string RutaEscena = "Assets/Scenes/Nivel2_Islas.unity";
    const string RutaNivelAnterior = "Assets/Scenes/Nivel1_Bosque.unity";

    // ---- Assets del "Forest sprite pack" ----
    const string Pack = "Assets/Forest sprite pack/Sprites/";
    const string Islas = Pack + "forest gr sides.png"; // islas de hierba y de roca
    const string Madera = Pack + "Gears.png";           // plataforma de madera
    const string Peligros = Pack + "danger.png";        // caja, pinchos, zarzas, letreros

    // ---- Cofre y personaje (1 Pingüino, 2 Mapache, 3 Caballero, 4 Rana, 5 Robot, 6 Esqueleto) ----
    const string RutaCofre = "Assets/Modern 2D Animated Chests Pack_FREE Demo/Chests/Energy/PF_Chest_Energy.prefab";
    const int SkinRescatada = 2;

    const float FinalDelNivel = 162f;

    // En cada dibujo de isla, qué parte de arriba es solo puntas de hierba (no se pisa)
    static readonly Dictionary<string, float> HierbaArriba = new Dictionary<string, float>
    {
        { "0", 0.20f }, { "1", 0.24f }, { "2", 0.24f }, { "4", 0.22f }, { "5", 0.21f },
        { "7", 0.27f }, { "8", 0.24f }, { "9", 0.25f }, { "10", 0.28f }, { "11", 0.30f },
    };

    [MenuItem("Herramientas/Crear Nivel 2")]
    public static void Crear()
    {
        var skins = CrearSkins.Crear();
        if (skins == null) return;
        if (!ConstructorNivel.EmpezarEscena(RutaEscena)) return;

        // Jugadora en x=1 · cámara de 4.2 · límites de la cámara
        var gestor = ConstructorNivel.PrepararNivel(new Vector2(1f, 1.2f), 4.2f,
            new Vector2(5.5f, 1.2f), 5.5f, 155f, 1.2f, 7.5f);

        CrearFondo();
        CrearEscenario();
        CrearPeligrosYCajas();
        CrearDecorado();
        CrearCarteles();
        CrearColeccionables();

        ConstructorNivel.Cofre(157f, 0f, RutaCofre, "Close", "ANIM_Chest_Energy_Open", 319f, 1000f,
            SkinRescatada, skins[SkinRescatada]);
        ConstructorNivel.Interfaz(gestor, "¡NIVEL 2 COMPLETADO!", skins[SkinRescatada].retrato);
        ConstructorNivel.Terminar(RutaEscena, RutaNivelAnterior);

        EditorUtility.DisplayDialog("Nivel 2",
            "¡Listo! Se ha creado la escena Nivel2_Islas.\n\n" +
            "Ya está en la lista de niveles del botón JUGAR: se juega después de superar el Nivel 1.\n" +
            "Para probarlo directamente, abre la escena y pulsa Play.", "Vale");
    }

    // =====================================================================
    //  FONDO
    // =====================================================================

    static void CrearFondo()
    {
        ConstructorNivel.Cielo(CrearNivelTutorial.CargarSprite(Pack + "sky 3.png"));

        // Nubes y la montaña grande: dibujos sueltos en capas muy lejanas
        var nubes = ConstructorNivel.CapaVacia("Nubes", 0.92f);
        string[] tiposNube = { "clouds_4", "clouds_10", "clouds_5", "clouds_11", "clouds_2" };
        float[] xNube = { -6f, 4f, 13f, 22f, 31f, 40f };
        for (int i = 0; i < xNube.Length; i++)
        {
            var sr = ConstructorNivel.Dibujo(nubes, "Nube", ConstructorNivel.SpriteDe(Pack + "clouds.png", tiposNube[i % tiposNube.Length]),
                xNube[i], 3.2f + (i % 3) * 0.8f, 1.1f, -95);
            sr.color = new Color(1f, 1f, 1f, 0.85f);
        }

        var montanas = ConstructorNivel.CapaVacia("Montana", 0.85f);
        var montana = CrearNivelTutorial.CargarSprite(Pack + "mount big.png");
        ConstructorNivel.Dibujo(montanas, "Montana_1", montana, 3f, -3f, 8.5f, -90);
        ConstructorNivel.Dibujo(montanas, "Montana_2", montana, 30f, -3f, 6.5f, -90, true);

        //                         nombre                dibujos                                         seguimiento altura abajo  orden color                              separación
        ConstructorNivel.Capa("Arboles_Lejos", Varios(Pack + "back trees.png", "back trees_", 0, 5), 0.60f, 7.0f, -3.0f, -80, new Color(0.6f, 0.75f, 0.75f), -0.3f);
        ConstructorNivel.Capa("Prados", new[] { S("fields. 1.png", "fields._1"), S("fields. 1.png", "fields._4"), S("fields. 1.png", "fields._8") },
                                                                                                      0.45f, 3.8f, -3.5f, -70, Color.white, -1.5f);

        // Abismo: roca oscura que se repite, al fondo de los huecos entre islas
        var roca = CrearNivelTutorial.CargarSprite(Pack + "forest gr fill.png", 250f, Vector4.zero, true);
        var abismo = new GameObject("Abismo").AddComponent<SpriteRenderer>();
        abismo.transform.SetParent(ConstructorNivel.Fondo);
        abismo.sprite = roca;
        abismo.drawMode = SpriteDrawMode.Tiled;
        abismo.size = new Vector2(FinalDelNivel + 40f, 8f);
        abismo.transform.position = new Vector3(FinalDelNivel / 2f, -1.8f - 4f, 0f);
        abismo.color = new Color(0.35f, 0.42f, 0.42f);
        abismo.sortingOrder = -65;

        // Arbustos cercanos, que tapan el borde del abismo
        ConstructorNivel.Capa("Arbustos", Varios(Pack + "bushes.png", "bushes_", 0, 3), 0.25f, 2.8f, -3.8f, -60, new Color(0.75f, 0.85f, 0.8f), -1.2f);
    }

    // =====================================================================
    //  ESCENARIO: islas y plataformas de madera
    // =====================================================================

    static void CrearEscenario()
    {
        // ---- TRAMO 1 ----
        Isla("9", -2f, 12f, 0f);
        Isla("2", 14.5f, 19f, 1f);
        Isla("10", 21.5f, 30f, 0.5f);

        // ---- TRAMO 2 ----
        PlataformaMadera("Madera_1", 32.8f, 0.5f, new Vector2(8f, 0f), 3.5f);   // va de lado a lado
        Isla("0", 44f, 54f, 0.8f);

        // ---- TRAMO 3: rocas escalonadas ----
        Isla("4", 56.5f, 60f, 2f);
        Isla("7", 62.5f, 65.5f, 3.2f);
        Isla("8", 68.5f, 72f, 2.2f);
        Isla("5", 74.5f, 77f, 3.6f);
        Isla("11", 80.5f, 92f, 1f);

        // ---- TRAMO 4 ----
        PlataformaMadera("Ascensor", 95.25f, 0.2f, new Vector2(0f, 4.8f), 2.8f); // sube y baja
        Isla("1", 98.5f, 107f, 5f);
        PlataformaMadera("Madera_2", 109.3f, 4f, new Vector2(6.5f, 0f), 3f);
        Isla("9", 119f, 128f, 2f);

        // ---- TRAMO 5 ----
        Isla("2", 130.5f, 134.5f, 3f);
        Isla("10", 137f, 141f, 1.8f);
        Isla("0", 144f, FinalDelNivel, 0f);

        ConstructorNivel.ParedInvisible(-2.5f);
        ConstructorNivel.ParedInvisible(FinalDelNivel + 0.5f);
        ConstructorNivel.ZonaCaida(-2f, FinalDelNivel, -4f);

        // Un solo punto de control, a mitad del nivel (más reto)
        ConstructorNivel.Checkpoint(82.3f, 1f);
    }

    // Una isla flotante. Se puede pisar de xIzq a xDer, con la hierba a la altura "y".
    // Se atraviesa desde abajo (como las plataformas flotantes del Nivel 1).
    static void Isla(string numero, float xIzq, float xDer, float y)
    {
        var sprite = ConstructorNivel.SpriteDe(Islas, "forest gr sides_" + numero);
        if (sprite == null) return;

        var isla = new GameObject("Isla_" + numero);
        isla.transform.SetParent(ConstructorNivel.Escenario);
        var sr = isla.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;

        // El dibujo es un poco más ancho que la parte que se pisa (los bordes son redondeados)
        Bounds b = sprite.bounds;
        float escala = (xDer - xIzq) / 0.8f / b.size.x;
        isla.transform.localScale = Vector3.one * escala;

        // Altura (dentro del dibujo) donde se pisa: un poco por debajo de las puntas de la hierba
        float pisar = b.max.y - HierbaArriba[numero] * b.size.y;
        isla.transform.position = new Vector3((xIzq + xDer) / 2f - b.center.x * escala, y - pisar * escala, 0f);

        // Collider fino justo en la superficie (medidas "por dentro", antes de escalar)
        var col = isla.AddComponent<BoxCollider2D>();
        float grosor = 0.5f / escala;
        col.size = new Vector2(b.size.x * 0.8f, grosor);
        col.offset = new Vector2(b.center.x, pisar - grosor / 2f);
        col.usedByEffector = true;
        var efecto = isla.AddComponent<PlatformEffector2D>();
        efecto.useOneWay = true;
        efecto.surfaceArc = 160f;
    }

    // Plataforma de madera del pack. Si "recorrido" no es cero, se mueve (PlataformaMovil).
    static void PlataformaMadera(string nombre, float x, float y, Vector2 recorrido, float duracion)
    {
        var sprite = ConstructorNivel.SpriteDe(Madera, "lift_0");
        if (sprite == null) return;

        var plataforma = new GameObject(nombre);
        plataforma.transform.SetParent(ConstructorNivel.Escenario);
        var sr = plataforma.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = 1;

        Bounds b = sprite.bounds;
        float escala = 2.6f / b.size.x; // 2.6 de ancho
        plataforma.transform.localScale = Vector3.one * escala;

        // La parte de arriba del dibujo es un brillo transparente (el 17 % de su altura):
        // la madera de verdad empieza debajo, y ahí es donde se pisa
        float pisar = b.max.y - 0.19f * b.size.y;
        plataforma.transform.position = new Vector3(x - b.center.x * escala, y - pisar * escala, 0f);

        var col = plataforma.AddComponent<BoxCollider2D>();
        float grosor = 0.3f / escala;
        col.size = new Vector2(b.size.x * 0.95f, grosor);
        col.offset = new Vector2(b.center.x, pisar - grosor / 2f);
        col.usedByEffector = true;
        var efecto = plataforma.AddComponent<PlatformEffector2D>();
        efecto.useOneWay = true;
        efecto.surfaceArc = 160f;

        if (recorrido != Vector2.zero)
        {
            plataforma.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
            var movil = plataforma.AddComponent<PlataformaMovil>();
            movil.recorrido = recorrido;
            movil.duracion = duracion;
        }
    }

    // =====================================================================
    //  PELIGROS Y CAJAS
    // =====================================================================

    static void CrearPeligrosYCajas()
    {
        Caja(9f, 0f);
        Caja(50f, 0.8f);
        Caja(51.05f, 0.8f);
        Caja(51.05f, 1.85f); // encima de la anterior

        Pinchos("Pinchos", "danger_5", 25.75f, 0.5f, 1.6f);
        Pinchos("Zarzas", "danger_4", 87f, 1f, 2.2f);
        Pinchos("Pinchos", "danger_5", 123.75f, 2f, 1.6f);
    }

    // Caja de madera sólida (1 x 1), apoyada en ySuelo
    static void Caja(float x, float ySuelo)
    {
        var sr = ConstructorNivel.Dibujo(ConstructorNivel.Escenario, "Caja", ConstructorNivel.SpriteDe(Peligros, "danger_0"), x, ySuelo, 1.05f, 2);
        var col = sr.gameObject.AddComponent<BoxCollider2D>();
        col.size = sr.sprite.bounds.size * 0.95f;
        col.offset = sr.sprite.bounds.center;
    }

    // Pinchos o zarzas: al tocarlos se pierde vida (script Peligro)
    static void Pinchos(string nombre, string dibujo, float x, float ySuelo, float ancho)
    {
        var sprite = ConstructorNivel.SpriteDe(Peligros, dibujo);
        if (sprite == null) return;
        float altura = ancho * sprite.bounds.size.y / sprite.bounds.size.x;
        var sr = ConstructorNivel.Dibujo(ConstructorNivel.Escenario, nombre, sprite, x, ySuelo - 0.1f, altura, 3);

        // La zona que pincha es la mitad de abajo (las puntas de arriba perdonan un poco)
        Bounds b = sprite.bounds;
        var col = sr.gameObject.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(b.size.x * 0.8f, b.size.y * 0.5f);
        col.offset = new Vector2(b.center.x, b.min.y + b.size.y * 0.25f);
        sr.gameObject.AddComponent<Peligro>();
    }

    // =====================================================================
    //  DECORADO
    // =====================================================================

    static void CrearDecorado()
    {
        var d = ConstructorNivel.Decorado;
        // Árboles detrás de la jugadora (un poco hundidos para que la hierba tape la base)
        ConstructorNivel.Dibujo(d, "Arbol", S("new trees.png", "new trees_1"), 1f, -0.15f, 5f, -5);
        ConstructorNivel.Dibujo(d, "Arbol", S("new trees.png", "new trees_3"), 10.8f, -0.15f, 4f, -5, true);
        ConstructorNivel.Dibujo(d, "Arbol", S("new trees.png", "new trees_0"), 47f, 0.65f, 4.5f, -5);
        ConstructorNivel.Dibujo(d, "Arbol", S("new trees.png", "new trees_4"), 103f, 4.85f, 4.5f, -5);
        ConstructorNivel.Dibujo(d, "Arbol", S("new trees.png", "new trees_2"), 126.5f, 1.85f, 4.8f, -5);
        ConstructorNivel.Dibujo(d, "Arbol", S("new trees.png", "new trees_0"), 147f, -0.15f, 4.5f, -5, true);
        ConstructorNivel.Dibujo(d, "Arbol", S("new trees.png", "new trees_1"), 160.5f, -0.15f, 5.5f, -5);

        // Letreros del pack
        ConstructorNivel.Dibujo(d, "Flecha", S("danger.png", "danger_6"), -0.8f, -0.1f, 1.1f, -4);
        ConstructorNivel.Dibujo(d, "Calavera", S("danger.png", "danger_3"), 84.5f, 0.9f, 1f, -4);
        ConstructorNivel.Dibujo(d, "Calavera", S("danger.png", "danger_3"), 121.9f, 1.9f, 1f, -4, true);

        // Arbustos, hierbas y flores
        ConstructorNivel.Dibujo(d, "Hierba", S("grass.png", "grass_0"), 5.5f, -0.1f, 0.8f, -4);
        ConstructorNivel.Dibujo(d, "Hierba", S("grass.png", "grass_1"), 16.5f, 0.9f, 0.5f, -4);
        ConstructorNivel.Dibujo(d, "Roca", S("shrubs..png", "shrubs._6"), 81.6f, 0.9f, 1.1f, -4);
        ConstructorNivel.Dibujo(d, "Arbusto", S("shrubs..png", "shrubs._2"), 139f, 1.7f, 0.7f, -4);
        ConstructorNivel.Dibujo(d, "Arbusto", S("shrubs..png", "shrubs._9"), 152f, -0.1f, 0.9f, -4);

        // x, altura de la isla
        float[,] flores = { { 3.5f, 0f }, { 17.5f, 1f }, { 28f, 0.5f }, { 48.5f, 0.8f }, { 58.5f, 2f }, { 90.5f, 1f },
                            { 100.5f, 5f }, { 105.5f, 5f }, { 127f, 2f }, { 148.5f, 0f }, { 155f, 0f } };
        for (int i = 0; i < flores.GetLength(0); i++)
            ConstructorNivel.Dibujo(d, "Flor", S("Flowers.png", "Flowers_" + (i % 12)), flores[i, 0], flores[i, 1] - 0.08f, 0.35f, 4);
    }

    // =====================================================================
    //  CARTELES
    // =====================================================================

    static void CrearCarteles()
    {
        ConstructorNivel.Cartel(3.5f, 0f, "NIVEL 2\nLas Islas del Bosque");
        ConstructorNivel.Cartel(22.6f, 0.5f, "¡Cuidado con\nlos pinchos!");
        ConstructorNivel.Cartel(28.6f, 0.5f, "Súbete a la\nplataforma de madera");
        ConstructorNivel.Cartel(90.8f, 1f, "¡Al ascensor!");
        ConstructorNivel.Cartel(153.5f, 0f, "Alguien pide ayuda\ndentro del cofre...");
    }

    // =====================================================================
    //  MONEDAS Y GEMAS
    // =====================================================================

    static void CrearColeccionables()
    {
        // TRAMO 1
        ConstructorNivel.Fila(5.5f, 7.5f, 0.8f, 3);
        ConstructorNivel.Moneda(9f, 1.9f);                        // encima de la caja
        ConstructorNivel.Fila(15.5f, 18f, 1.8f, 3);
        ConstructorNivel.Gema(20.2f, 3.2f);                       // en el salto entre islas
        ConstructorNivel.Fila(23.8f, 24.4f, 1.3f, 2);
        ConstructorNivel.Moneda(25.1f, 2.4f); ConstructorNivel.Moneda(25.75f, 2.8f); ConstructorNivel.Moneda(26.4f, 2.4f); // sobre los pinchos
        ConstructorNivel.Fila(27.3f, 29.5f, 1.3f, 3);

        // TRAMO 2: a lo largo del recorrido de la plataforma de madera
        ConstructorNivel.Fila(34f, 40f, 1.3f, 4);
        ConstructorNivel.Gema(37f, 3.6f);
        ConstructorNivel.Fila(46.5f, 48.5f, 1.6f, 3);
        ConstructorNivel.Moneda(51.05f, 3.3f);                    // sobre las cajas apiladas
        ConstructorNivel.Gema(52.6f, 4.6f);

        // TRAMO 3: una moneda en cada roca
        ConstructorNivel.Moneda(58.2f, 2.8f);
        ConstructorNivel.Moneda(64f, 4f);
        ConstructorNivel.Moneda(70.2f, 3f);
        ConstructorNivel.Gema(75.8f, 5.4f);
        ConstructorNivel.Fila(83.6f, 85.4f, 1.8f, 3);
        ConstructorNivel.Moneda(86.4f, 3f); ConstructorNivel.Moneda(87f, 3.4f); ConstructorNivel.Moneda(87.6f, 3f); // sobre las zarzas
        ConstructorNivel.Fila(89f, 90f, 1.8f, 2);
        ConstructorNivel.Pocion(91.4f, 1.6f);                     // para recuperarse de las zarzas

        // TRAMO 4
        ConstructorNivel.Moneda(95.25f, 1.5f); ConstructorNivel.Moneda(95.25f, 2.5f); ConstructorNivel.Moneda(95.25f, 3.5f); ConstructorNivel.Moneda(95.25f, 4.5f); // subiendo en el ascensor
        ConstructorNivel.Fila(100f, 105f, 5.8f, 6);
        ConstructorNivel.Gema(104f, 7.6f);                        // doble salto en la isla alta
        ConstructorNivel.Fila(111f, 115f, 4.8f, 3);
        ConstructorNivel.Fila(121.3f, 122.4f, 2.8f, 2);
        ConstructorNivel.Moneda(123.2f, 3.9f); ConstructorNivel.Moneda(123.75f, 4.3f); ConstructorNivel.Moneda(124.3f, 3.9f); // sobre los pinchos
        ConstructorNivel.Fila(125.3f, 127.3f, 2.8f, 3);

        // TRAMO 5
        ConstructorNivel.Gema(132.5f, 4.2f);
        ConstructorNivel.Fila(138f, 140f, 2.6f, 3);
        ConstructorNivel.Fila(145.5f, 151f, 0.8f, 6);
        ConstructorNivel.Gema(149f, 3.3f);
    }

    // ---- Ayudantes para no repetir la ruta del pack ----

    static Sprite S(string archivo, string nombre)
    {
        return ConstructorNivel.SpriteDe(Pack + archivo, nombre);
    }

    // Dibujos numerados seguidos: "back trees_0", "back trees_1"...
    static Sprite[] Varios(string ruta, string prefijo, int desde, int hasta)
    {
        var lista = new List<Sprite>();
        for (int i = desde; i <= hasta; i++) lista.Add(ConstructorNivel.SpriteDe(ruta, prefijo + i));
        return lista.ToArray();
    }
}
