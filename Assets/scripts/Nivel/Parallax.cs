using UnityEngine;

// Efecto "parallax": una capa del fondo que acompaña a la cámara solo en parte.
//   seguimiento = 1   -> va pegada a la cámara (parece infinitamente lejos, como el cielo)
//   seguimiento = 0.8 -> se mueve casi con la cámara (montañas lejanas)
//   seguimiento = 0.3 -> se queda bastante atrás (colinas cercanas)
//   seguimiento = 0   -> no se mueve nada (como el suelo del nivel)
// Así las cosas lejanas pasan despacio y las cercanas deprisa: da sensación de profundidad.
[DefaultExecutionOrder(100)] // se ejecuta DESPUÉS de CamaraSeguir, para que no tiemble
public class Parallax : MonoBehaviour
{
    [Range(0f, 1f)] public float seguimiento = 0.5f;

    Transform camara;
    Vector3 posicionInicial, camaraInicial;

    void Start()
    {
        camara = Camera.main.transform;
        posicionInicial = transform.position;
        camaraInicial = camara.position;
    }

    void LateUpdate()
    {
        Vector3 recorrido = camara.position - camaraInicial; // cuánto se ha movido la cámara
        transform.position = posicionInicial + new Vector3(recorrido.x * seguimiento, recorrido.y * seguimiento, 0f);
    }
}
