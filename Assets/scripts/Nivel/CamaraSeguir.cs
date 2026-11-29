using UnityEngine;

// La cámara sigue a la jugadora suavemente, sin salirse de los límites del nivel.
public class CamaraSeguir : MonoBehaviour
{
    public Transform objetivo;
    public float suavizado = 6f;
    public Vector2 desplazamiento = new Vector2(1.5f, 1f); // mira un poco por delante y por encima

    [Header("Límites del nivel")]
    public float minX = 0f;
    public float maxX = 50f;
    public float minY = 0f;
    public float maxY = 10f;

    void LateUpdate()
    {
        if (objetivo == null) return;

        Vector3 destino = new Vector3(
            objetivo.position.x + desplazamiento.x,
            objetivo.position.y + desplazamiento.y,
            transform.position.z);

        destino.x = Mathf.Clamp(destino.x, minX, maxX);
        destino.y = Mathf.Clamp(destino.y, minY, maxY);

        transform.position = Vector3.Lerp(transform.position, destino, Time.deltaTime * suavizado);
    }
}
