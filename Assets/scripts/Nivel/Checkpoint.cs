using UnityEngine;

// Al pasar por aquí, este sitio se convierte en el nuevo punto de reaparición.
// Necesita un Collider2D marcado como "Is Trigger".
public class Checkpoint : MonoBehaviour
{
    bool activado;

    void OnTriggerEnter2D(Collider2D otro)
    {
        if (activado || !otro.CompareTag("Player")) return;

        activado = true;
        GestorNivel.Instancia.puntoReaparicion = transform;
        Debug.Log("Checkpoint activado: " + name);
    }
}
