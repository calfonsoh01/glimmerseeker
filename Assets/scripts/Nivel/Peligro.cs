using UnityEngine;

// Algo que hace daño al tocarlo: pinchos, zarzas, obstáculos...
// Quita vida a la jugadora y le da un empujón para que salga de él.
// Si se queda encima, vuelve a hacerle daño cuando se le acaba la invulnerabilidad.
//
// Sirve tanto con un Collider2D "Is Trigger" (pinchos que se atraviesan)
// como con uno sólido (un tronco, una roca que se mueve...).
//
// ENEMIGOS: un enemigo que haga daño al tocarlo solo tiene que llevar también este script.
public class Peligro : MonoBehaviour
{
    [Tooltip("Vida que quita cada golpe (la vida máxima de la jugadora es 100)")]
    public int danio = 20;

    [Tooltip("Empujón hacia el lado contrario al peligro")]
    public float empujeLateral = 4f;

    [Tooltip("Empujón hacia arriba (un saltito para salir de los pinchos)")]
    public float empujeArriba = 7f;

    Collider2D miCollider;

    void Awake()
    {
        miCollider = GetComponent<Collider2D>();
    }

    void OnTriggerEnter2D(Collider2D otro) { Tocar(otro.gameObject); }
    void OnTriggerStay2D(Collider2D otro) { Tocar(otro.gameObject); }
    void OnCollisionEnter2D(Collision2D choque) { Tocar(choque.gameObject); }
    void OnCollisionStay2D(Collision2D choque) { Tocar(choque.gameObject); }

    void Tocar(GameObject quien)
    {
        if (!quien.CompareTag("Player")) return;

        var salud = quien.GetComponent<Salud>();
        if (salud == null)
        {
            // Sin vida (no debería pasar): como antes, vuelve al punto de control
            GestorNivel.Instancia.Reaparecer(quien);
            return;
        }

        // Si era invulnerable, este toque no cuenta
        if (!salud.RecibirDanio(danio)) return;
        if (salud.EstaMuerta) return;

        // Empujón hacia el lado contrario al peligro
        var movimiento = quien.GetComponent<PlayerMovement>();
        if (movimiento != null)
        {
            float centro = miCollider != null ? miCollider.bounds.center.x : transform.position.x;
            float lado = quien.transform.position.x < centro ? -1f : 1f;
            movimiento.Empujar(new Vector2(lado * empujeLateral, empujeArriba));
        }
    }
}
