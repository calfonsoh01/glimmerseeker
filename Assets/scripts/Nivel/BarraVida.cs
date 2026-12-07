using UnityEngine;
using UnityEngine.UI;

// La barra de vida del marcador (arriba a la izquierda, debajo de las monedas).
// Busca sola a la jugadora y se apunta a su Salud para enterarse de los cambios.
//
// - "Relleno": la vida actual. Cambia de color: verde > amarillo > rojo.
// - "Rastro": una franja clara que se queda detrás y baja despacio,
//   para que se vea cuánto se ha perdido en el golpe.
//
// La crea la herramienta  Herramientas > Añadir barra de vida a los niveles
// (y los scripts que construyen los niveles). Si un nivel no la tiene,
// el GestorNivel la crea al empezar.
public class BarraVida : MonoBehaviour
{
    public RectTransform relleno;
    public RectTransform rastro;
    public Image imagenRelleno;
    public Text texto;

    [Header("Colores")]
    public Color colorLlena = new Color(0.35f, 0.85f, 0.3f);
    public Color colorMedia = new Color(1f, 0.8f, 0.2f);
    public Color colorBaja = new Color(0.9f, 0.2f, 0.15f);

    [Tooltip("Lo rápido que baja el rastro claro")]
    public float velocidadRastro = 0.6f;

    Salud salud;
    float objetivo = 1f;   // 1 = vida llena, 0 = sin vida
    float actualRastro = 1f;

    void Start()
    {
        var jugadora = GameObject.FindWithTag("Player");
        if (jugadora != null) salud = jugadora.GetComponent<Salud>();

        if (salud == null)
        {
            Debug.LogWarning("BarraVida: no encuentro la Salud de la jugadora");
            return;
        }

        salud.AlCambiar += Actualizar;
        Actualizar(salud.VidaActual, salud.vidaMaxima);
        actualRastro = objetivo;
        Poner(rastro, actualRastro);
    }

    void OnDestroy()
    {
        if (salud != null) salud.AlCambiar -= Actualizar;
    }

    void Actualizar(int vida, int maxima)
    {
        objetivo = maxima > 0 ? (float)vida / maxima : 0f;
        Poner(relleno, objetivo);

        if (imagenRelleno != null)
        {
            imagenRelleno.color = objetivo > 0.5f
                ? Color.Lerp(colorMedia, colorLlena, (objetivo - 0.5f) * 2f)
                : Color.Lerp(colorBaja, colorMedia, objetivo * 2f);
        }
        if (texto != null) texto.text = vida + " / " + maxima;

        // Al curarse el rastro no se queda atrás
        if (objetivo > actualRastro)
        {
            actualRastro = objetivo;
            Poner(rastro, actualRastro);
        }
    }

    void Update()
    {
        if (actualRastro <= objetivo) return;
        actualRastro = Mathf.MoveTowards(actualRastro, objetivo, velocidadRastro * Time.deltaTime);
        Poner(rastro, actualRastro);
    }

    // Estira la barra de 0 (vacía) a 1 (llena) moviendo su borde derecho
    static void Poner(RectTransform barra, float cantidad)
    {
        if (barra == null) return;
        barra.anchorMax = new Vector2(Mathf.Clamp01(cantidad), 1f);
    }

    // =====================================================================
    //  Crear la barra con código (dentro del Canvas "Interfaz")
    // =====================================================================

    static readonly Color Crema = new Color(1f, 0.95f, 0.82f);
    static readonly Color MarronOscuro = new Color(0.22f, 0.13f, 0.06f);

    public static BarraVida Crear(Transform canvas, Sprite icono)
    {
        // Contenedor, debajo del marcador de monedas
        var raiz = new GameObject("BarraVida", typeof(RectTransform));
        raiz.transform.SetParent(canvas, false);
        var rt = raiz.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
        rt.pivot = new Vector2(0, 1);
        rt.sizeDelta = new Vector2(520, 90);
        rt.anchoredPosition = new Vector2(60, -260);

        // Que quede por detrás del panel de victoria
        var panel = canvas.Find("PanelVictoria");
        if (panel != null) raiz.transform.SetSiblingIndex(panel.GetSiblingIndex());

        // Icono (la pócima)
        if (icono != null)
        {
            var imgIcono = Imagen("Icono", raiz.transform, icono, Color.white);
            imgIcono.preserveAspect = true;
            var r = imgIcono.rectTransform;
            r.anchorMin = r.anchorMax = new Vector2(0, 0.5f);
            r.pivot = new Vector2(0, 0.5f);
            r.sizeDelta = new Vector2(90, 90);
            r.anchoredPosition = Vector2.zero;
        }

        // Marco marrón con borde crema
        var marco = Imagen("Marco", raiz.transform, null, MarronOscuro);
        var rm = marco.rectTransform;
        rm.anchorMin = rm.anchorMax = new Vector2(0, 0.5f);
        rm.pivot = new Vector2(0, 0.5f);
        rm.sizeDelta = new Vector2(400, 44);
        rm.anchoredPosition = new Vector2(105, 0);
        var borde = marco.gameObject.AddComponent<Outline>();
        borde.effectColor = Crema;
        borde.effectDistance = new Vector2(3, -3);

        // Zona interior (con un pequeño margen dentro del marco)
        var interior = new GameObject("Interior", typeof(RectTransform)).GetComponent<RectTransform>();
        interior.SetParent(marco.transform, false);
        interior.anchorMin = Vector2.zero;
        interior.anchorMax = Vector2.one;
        interior.offsetMin = new Vector2(5, 5);
        interior.offsetMax = new Vector2(-5, -5);

        var fondo = Imagen("Fondo", interior, null, new Color(0.1f, 0.06f, 0.03f));
        Estirar(fondo.rectTransform);

        var rastro = Imagen("Rastro", interior, null, new Color(1f, 0.9f, 0.75f, 0.85f));
        Estirar(rastro.rectTransform);

        var relleno = Imagen("Relleno", interior, null, new Color(0.35f, 0.85f, 0.3f));
        Estirar(relleno.rectTransform);

        // Brillo en la parte de arriba del relleno, para que no sea tan plano
        var brillo = Imagen("Brillo", relleno.transform, null, new Color(1f, 1f, 1f, 0.25f));
        var rb = brillo.rectTransform;
        rb.anchorMin = new Vector2(0, 0.55f);
        rb.anchorMax = new Vector2(1, 0.85f);
        rb.offsetMin = rb.offsetMax = Vector2.zero;

        // Texto "100 / 100"
        var textoGO = new GameObject("Texto", typeof(RectTransform), typeof(Text));
        textoGO.transform.SetParent(marco.transform, false);
        var t = textoGO.GetComponent<Text>();
        t.text = "100 / 100";
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize = 28;
        t.fontStyle = FontStyle.Bold;
        t.color = Color.white;
        t.alignment = TextAnchor.MiddleCenter;
        t.raycastTarget = false;
        Estirar(t.rectTransform);
        var bordeTexto = textoGO.AddComponent<Outline>();
        bordeTexto.effectColor = MarronOscuro;
        bordeTexto.effectDistance = new Vector2(2, -2);

        var barra = raiz.AddComponent<BarraVida>();
        barra.relleno = relleno.rectTransform;
        barra.rastro = rastro.rectTransform;
        barra.imagenRelleno = relleno;
        barra.texto = t;
        return barra;
    }

    static Image Imagen(string nombre, Transform padre, Sprite sprite, Color color)
    {
        var go = new GameObject(nombre, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(padre, false);
        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    static void Estirar(RectTransform r)
    {
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = Vector2.zero;
        r.offsetMax = Vector2.zero;
    }
}
