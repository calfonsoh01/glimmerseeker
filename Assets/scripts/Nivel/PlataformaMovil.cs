using System.Collections.Generic;
using UnityEngine;

// Una plataforma que va y viene sola (un ascensor, o una plataforma que va de lado a lado).
// Necesita un Rigidbody2D: lo ponemos en "Kinematic" para que no le afecte la gravedad
// pero sí empuje a la jugadora.
[RequireComponent(typeof(Rigidbody2D))]
public class PlataformaMovil : MonoBehaviour
{
    [Tooltip("Cuánto se desplaza desde donde empieza. (0, 4) = sube 4 · (6, 0) = va 6 a la derecha")]
    public Vector2 recorrido = new Vector2(0f, 4f);

    [Tooltip("Segundos que tarda en ir de un extremo al otro")]
    public float duracion = 2.5f;

    Rigidbody2D rb;
    Vector2 inicio;

    // Quién va montado encima (para llevarlo con nosotros cuando nos movemos de lado)
    readonly List<Rigidbody2D> pasajeros = new List<Rigidbody2D>();

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        inicio = rb.position;
    }

    void FixedUpdate()
    {
        // PingPong va de 0 a 1 y vuelve a 0 una y otra vez.
        // SmoothStep hace que frene un poco en los extremos.
        float t = Mathf.SmoothStep(0f, 1f, Mathf.PingPong(Time.time / duracion, 1f));
        Vector2 destino = inicio + recorrido * t;
        Vector2 paso = destino - rb.position;   // lo que nos movemos en este instante
        rb.MovePosition(destino);

        // Al ir de lado, la jugadora no se movería sola: la desplazamos lo mismo que la plataforma.
        // (Hacia arriba no hace falta: la plataforma ya la empuja.)
        foreach (var pasajero in pasajeros)
            if (pasajero != null) pasajero.position += new Vector2(paso.x, 0f);
    }

    void OnCollisionStay2D(Collision2D choque)
    {
        if (!choque.collider.CompareTag("Player") || choque.rigidbody == null) return;

        // ¿Está ENCIMA? Desde la plataforma, el contacto apunta hacia abajo
        bool encima = false;
        foreach (ContactPoint2D contacto in choque.contacts)
            if (contacto.normal.y < -0.5f) encima = true;

        if (encima && !pasajeros.Contains(choque.rigidbody)) pasajeros.Add(choque.rigidbody);
        if (!encima) pasajeros.Remove(choque.rigidbody);
    }

    void OnCollisionExit2D(Collision2D choque)
    {
        if (choque.rigidbody != null) pasajeros.Remove(choque.rigidbody);
    }
}
