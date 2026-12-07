using System;
using System.Collections;
using UnityEngine;

// La vida de un personaje. Ahora la usa la jugadora; más adelante, los enemigos
// pueden llevar este mismo script (así se les podrá quitar vida con las armas).
//
//   salud.RecibirDanio(20)   le quita vida  (pinchos, obstáculos y, en el futuro, enemigos)
//   salud.Curar(30)          le devuelve vida (las pócimas)
//
// Después de un golpe es invulnerable un momento (y parpadea), para que un mismo
// pincho no le quite toda la vida de una vez.
//
// Otros scripts se "apuntan" a sus avisos para enterarse de lo que pasa:
//   salud.AlCambiar += ...   la barra de vida se redibuja
//   salud.AlMorir   += ...   el GestorNivel la hace reaparecer (o un enemigo desaparece)
public class Salud : MonoBehaviour
{
    [Header("Vida")]
    public int vidaMaxima = 100;

    [Tooltip("Segundos sin poder recibir daño después de un golpe")]
    public float tiempoInvulnerable = 1f;

    public int VidaActual { get; private set; }
    public bool EstaMuerta { get { return VidaActual <= 0; } }
    public bool EsInvulnerable { get { return Time.time < finInvulnerable; } }

    // Avisos
    public event Action<int, int> AlCambiar;   // (vida actual, vida máxima)
    public event Action AlRecibirDanio;
    public event Action AlMorir;

    float finInvulnerable;
    SpriteRenderer sprite;

    void Awake()
    {
        VidaActual = vidaMaxima;
        sprite = GetComponent<SpriteRenderer>();
    }

    // Quita vida. Devuelve true si el golpe ha hecho daño
    // (false si era invulnerable en ese momento o ya estaba muerta).
    public bool RecibirDanio(int cantidad, bool ignorarInvulnerabilidad = false)
    {
        if (EstaMuerta || cantidad <= 0) return false;
        if (EsInvulnerable && !ignorarInvulnerabilidad) return false;

        VidaActual = Mathf.Max(0, VidaActual - cantidad);
        if (AlCambiar != null) AlCambiar(VidaActual, vidaMaxima);

        StopAllCoroutines();
        PonerTransparencia(1f);

        if (EstaMuerta)
        {
            if (AlMorir != null) AlMorir();
            return true;
        }

        if (AlRecibirDanio != null) AlRecibirDanio();
        finInvulnerable = Time.time + tiempoInvulnerable;
        StartCoroutine(Parpadear());
        return true;
    }

    // Devuelve vida. Devuelve false si no hacía falta (vida llena o muerta),
    // así la pócima no se gasta.
    public bool Curar(int cantidad)
    {
        if (EstaMuerta || cantidad <= 0 || VidaActual >= vidaMaxima) return false;

        VidaActual = Mathf.Min(vidaMaxima, VidaActual + cantidad);
        if (AlCambiar != null) AlCambiar(VidaActual, vidaMaxima);
        return true;
    }

    // Igual que Curar, pero con un porcentaje de la vida máxima (25 = una cuarta parte)
    public bool CurarPorcentaje(int porcentaje)
    {
        return Curar(Mathf.CeilToInt(vidaMaxima * porcentaje / 100f));
    }

    // Vida llena otra vez (al reaparecer después de morir)
    public void Restaurar()
    {
        VidaActual = vidaMaxima;
        if (AlCambiar != null) AlCambiar(VidaActual, vidaMaxima);

        // Un momento de invulnerabilidad para no morir nada más aparecer
        finInvulnerable = Time.time + tiempoInvulnerable;
        StopAllCoroutines();
        StartCoroutine(Parpadear());
    }

    // Parpadea mientras es invulnerable
    IEnumerator Parpadear()
    {
        bool visible = true;
        while (EsInvulnerable)
        {
            visible = !visible;
            PonerTransparencia(visible ? 1f : 0.3f);
            yield return new WaitForSeconds(0.08f);
        }
        PonerTransparencia(1f);
    }

    void PonerTransparencia(float alfa)
    {
        if (sprite == null) return;
        Color c = sprite.color;
        c.a = alfa;
        sprite.color = c;
    }
}
