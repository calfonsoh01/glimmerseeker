using UnityEngine;

// Una plataforma que va y viene sola (por ejemplo, un ascensor).
// Necesita un Rigidbody2D: lo ponemos en "Kinematic" para que no le afecte la gravedad
// pero sí empuje a la jugadora cuando sube.
[RequireComponent(typeof(Rigidbody2D))]
public class PlataformaMovil : MonoBehaviour
{
    [Tooltip("Cuánto se desplaza desde donde empieza. (0, 4) = sube 4 unidades")]
    public Vector2 recorrido = new Vector2(0f, 4f);

    [Tooltip("Segundos que tarda en ir de un extremo al otro")]
    public float duracion = 2.5f;

    Rigidbody2D rb;
    Vector2 inicio;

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
        rb.MovePosition(inicio + recorrido * t);
    }
}
