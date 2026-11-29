using UnityEngine;

public enum TipoColeccionable { Gema, Moneda }

// Una gema o una moneda. Flota arriba y abajo y, cuando la jugadora
// la toca, se suma al marcador y desaparece.
// Necesita un Collider2D marcado como "Is Trigger".
public class Coleccionable : MonoBehaviour
{
    public TipoColeccionable tipo = TipoColeccionable.Moneda;
    public float alturaFlotar = 0.12f;
    public float velocidadFlotar = 3f;

    Vector3 posicionInicial;
    float desfase; // para que no floten todas a la vez

    void Start()
    {
        posicionInicial = transform.position;
        desfase = transform.position.x;
        if (GestorNivel.Instancia != null) GestorNivel.Instancia.Registrar(tipo);
    }

    void Update()
    {
        float y = Mathf.Sin((Time.time + desfase) * velocidadFlotar) * alturaFlotar;
        transform.position = posicionInicial + new Vector3(0f, y, 0f);

        // Las monedas además "giran" (encogiendo el ancho)
        if (tipo == TipoColeccionable.Moneda)
        {
            float ancho = Mathf.Abs(Mathf.Cos((Time.time + desfase) * 2f));
            Vector3 escala = transform.localScale;
            escala.x = Mathf.Abs(escala.y) * Mathf.Max(ancho, 0.15f);
            transform.localScale = escala;
        }
    }

    void OnTriggerEnter2D(Collider2D otro)
    {
        if (!otro.CompareTag("Player")) return;

        if (GestorNivel.Instancia != null) GestorNivel.Instancia.Recoger(tipo);
        Destroy(gameObject);
    }
}
