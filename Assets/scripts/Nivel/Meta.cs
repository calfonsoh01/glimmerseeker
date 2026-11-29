using UnityEngine;

// La bandera del final. Al tocarla, el nivel se completa.
// Necesita un Collider2D marcado como "Is Trigger".
public class Meta : MonoBehaviour
{
    void OnTriggerEnter2D(Collider2D otro)
    {
        if (otro.CompareTag("Player"))
            GestorNivel.Instancia.Victoria();
    }
}
