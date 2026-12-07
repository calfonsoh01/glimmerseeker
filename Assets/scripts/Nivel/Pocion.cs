using UnityEngine;

// Una pócima que devuelve vida. Flota arriba y abajo como las monedas.
// Si la jugadora tiene la vida llena, NO la recoge (se queda para luego).
// Necesita un Collider2D marcado como "Is Trigger".
//
// Para poner una en un nivel:  Herramientas > Colocar pócima
public class Pocion : MonoBehaviour
{
    [Tooltip("Vida que devuelve (la vida máxima es 100)")]
    public int curacion = 30;

    public float alturaFlotar = 0.1f;
    public float velocidadFlotar = 2.5f;

    Vector3 posicionInicial;

    void Start()
    {
        posicionInicial = transform.position;
    }

    void Update()
    {
        float y = Mathf.Sin(Time.time * velocidadFlotar + posicionInicial.x) * alturaFlotar;
        transform.position = posicionInicial + new Vector3(0f, y, 0f);
    }

    // También "Stay": si pasa por encima con la vida llena y luego se hace daño, ya la coge
    void OnTriggerEnter2D(Collider2D otro) { IntentarRecoger(otro); }
    void OnTriggerStay2D(Collider2D otro) { IntentarRecoger(otro); }

    void IntentarRecoger(Collider2D otro)
    {
        if (!otro.CompareTag("Player")) return;

        var salud = otro.GetComponent<Salud>();
        if (salud != null && salud.Curar(curacion))
            Destroy(gameObject);
    }

    // Crea una pócima completa (dibujo + collider + este script).
    // La usan las herramientas de editor que construyen los niveles.
    public static GameObject Crear(Vector3 posicion, Sprite dibujo, Transform padre = null)
    {
        var go = new GameObject("Pocion");
        if (padre != null) go.transform.SetParent(padre);
        go.transform.position = posicion;

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = dibujo;
        sr.sortingOrder = 5;

        // Que mida 0.8 de alto, sea cual sea el tamaño de la imagen
        if (dibujo != null)
            go.transform.localScale = Vector3.one * (0.8f / dibujo.bounds.size.y);

        var col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        if (dibujo != null) col.radius = dibujo.bounds.size.y * 0.4f;

        go.AddComponent<Pocion>();
        return go;
    }
}
