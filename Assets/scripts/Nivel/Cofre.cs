using System.Collections;
using UnityEngine;

// El cofre del final del nivel. Al llegar la jugadora:
//   1. la jugadora se para
//   2. el cofre se abre (animación del pack)
//   3. sale el personaje rescatado con un salto
//   4. se desbloquea su skin y se completa el nivel
// Necesita un Collider2D marcado como "Is Trigger".
public class Cofre : MonoBehaviour
{
    [Header("Cofre")]
    public Animator animador;                               // el Animator del cofre (está en un hijo del prefab)
    public string animacionAbrir = "ANIM_Chest_Royal_Open"; // nombre del estado en su Animator

    [Header("Personaje rescatado")]
    public GameObject personaje;        // empieza escondido
    public int numeroSkin = 1;          // 1 = Pingüino (ver DatosJugador)
    public string nombrePersonaje = "Pingüino";
    public Vector2 dondeAterriza = new Vector2(1.7f, 0f); // respecto al cofre

    [Header("Tiempos (segundos)")]
    public float esperaAntesDeSalir = 0.7f;
    public float duracionSalto = 0.8f;
    public float esperaAntesDelPanel = 1.5f;

    bool abierto;

    void Start()
    {
        if (personaje != null) personaje.SetActive(false);
    }

    void OnTriggerEnter2D(Collider2D otro)
    {
        if (abierto || !otro.CompareTag("Player")) return;
        abierto = true;
        StartCoroutine(Abrir(otro.gameObject));
    }

    // Una "corrutina": una función que puede esperar (yield) sin congelar el juego
    IEnumerator Abrir(GameObject jugadora)
    {
        // 1. La jugadora se para y mira al cofre
        var movimiento = jugadora.GetComponent<PlayerMovement>();
        if (movimiento != null) movimiento.enabled = false;
        var rb = jugadora.GetComponent<Rigidbody2D>();
        if (rb != null) rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        jugadora.GetComponent<SpriteRenderer>().flipX = false;
        jugadora.GetComponent<Animator>().Play("Idle");

        // 2. Se abre el cofre
        if (animador != null) animador.Play(animacionAbrir);
        yield return new WaitForSeconds(esperaAntesDeSalir);

        // 3. Sale el personaje dando un salto en arco
        if (personaje != null)
        {
            personaje.SetActive(true);
            var animPersonaje = personaje.GetComponent<Animator>();
            if (animPersonaje != null) animPersonaje.Play("DoubleJump");

            Vector3 desde = transform.position + new Vector3(0f, 0.6f, 0f);
            Vector3 hasta = transform.position + (Vector3)dondeAterriza;
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / duracionSalto;
                float altura = Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI) * 2f; // sube y baja
                personaje.transform.position = Vector3.Lerp(desde, hasta, t) + new Vector3(0f, altura, 0f);
                yield return null; // espera al siguiente fotograma
            }
            personaje.transform.position = hasta;
            if (animPersonaje != null) animPersonaje.Play("Idle");
        }

        // 4. Se desbloquea su skin y termina el nivel
        DatosJugador.DesbloquearSkin(numeroSkin);
        yield return new WaitForSeconds(esperaAntesDelPanel);

        GestorNivel.Instancia.Victoria("¡Has rescatado a " + nombrePersonaje + "!\nYa puedes elegirlo como personaje.");
    }
}
