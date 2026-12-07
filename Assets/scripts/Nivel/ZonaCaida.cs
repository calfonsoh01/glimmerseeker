using UnityEngine;

// Zona invisible debajo del nivel: si la jugadora cae aquí,
// vuelve al último punto de reaparición y pierde un poco de vida
// (cuánta, se cambia en el GestorNivel: "Daño Caida").
// Necesita un Collider2D marcado como "Is Trigger".
public class ZonaCaida : MonoBehaviour
{
    void OnTriggerEnter2D(Collider2D otro)
    {
        if (otro.CompareTag("Player"))
            GestorNivel.Instancia.Caida(otro.gameObject);
    }
}
