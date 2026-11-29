using UnityEngine;
using UnityEngine.EventSystems;

// Animación sencilla para botones: crece un poco al pasar el ratón
// y se encoge al pulsarlo. Ponlo en cualquier botón.
public class EfectoBoton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    public float escalaEncima = 1.08f;  // tamaño con el ratón encima
    public float escalaPulsado = 0.95f; // tamaño al pulsar
    public float suavidad = 12f;        // lo rápido que cambia

    Vector3 escalaNormal;
    float objetivo = 1f;
    bool encima;

    void Awake()
    {
        escalaNormal = transform.localScale;
    }

    void Update()
    {
        // Va acercándose poco a poco al tamaño objetivo
        transform.localScale = Vector3.Lerp(transform.localScale, escalaNormal * objetivo, Time.unscaledDeltaTime * suavidad);
    }

    public void OnPointerEnter(PointerEventData e) { encima = true;  objetivo = escalaEncima; }
    public void OnPointerExit(PointerEventData e)  { encima = false; objetivo = 1f; }
    public void OnPointerDown(PointerEventData e)  { objetivo = escalaPulsado; }
    public void OnPointerUp(PointerEventData e)    { objetivo = encima ? escalaEncima : 1f; }

    void OnDisable()
    {
        // Si el botón se oculta, vuelve a su tamaño normal
        objetivo = 1f;
        encima = false;
        transform.localScale = escalaNormal;
    }
}
