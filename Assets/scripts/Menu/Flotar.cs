using UnityEngine;

// Hace que un elemento de la UI suba y baje suavemente (para el título).
public class Flotar : MonoBehaviour
{
    public float altura = 12f;     // cuántos píxeles sube y baja
    public float velocidad = 1.5f; // lo rápido que se mueve

    RectTransform rect;
    Vector2 posicionInicial;

    void Awake()
    {
        rect = GetComponent<RectTransform>();
        posicionInicial = rect.anchoredPosition;
    }

    void Update()
    {
        float desplazamiento = Mathf.Sin(Time.unscaledTime * velocidad) * altura;
        rect.anchoredPosition = posicionInicial + new Vector2(0f, desplazamiento);
    }
}
