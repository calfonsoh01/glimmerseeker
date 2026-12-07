using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

// La mochila dentro de los niveles (abajo a la izquierda).
// Con las teclas 1-6 (o pulsando el hueco con el ratón):
//   - pócima: se la bebe y recupera vida (si ya tiene la vida llena, no se gasta)
//   - arma: se la pone en la mano
public class MochilaNivel : MonoBehaviour
{
    public Catalogo catalogo;
    public HuecoMochila[] huecos;

    Salud salud;

    void Start()
    {
        var jugadora = GameObject.FindWithTag("Player");
        if (jugadora != null) salud = jugadora.GetComponent<Salud>();

        for (int i = 0; i < huecos.Length; i++)
        {
            int n = i; // copia para el botón
            if (huecos[i].boton != null) huecos[i].boton.onClick.AddListener(() => PulsarHueco(n));
        }
        DatosJugador.LimpiarMochila(id => catalogo.Buscar(id) != null);
        Actualizar();
    }

    void Update()
    {
        if (Keyboard.current == null || Time.timeScale == 0f) return;

        if (Keyboard.current.digit1Key.wasPressedThisFrame) Usar(0);
        if (Keyboard.current.digit2Key.wasPressedThisFrame) Usar(1);
        if (Keyboard.current.digit3Key.wasPressedThisFrame) Usar(2);
        if (Keyboard.current.digit4Key.wasPressedThisFrame) Usar(3);
        if (Keyboard.current.digit5Key.wasPressedThisFrame) Usar(4);
        if (Keyboard.current.digit6Key.wasPressedThisFrame) Usar(5);
    }

    // Al pulsar con el ratón: usamos el objeto y "soltamos" el botón,
    // para que la barra espaciadora (saltar) no vuelva a pulsarlo
    void PulsarHueco(int hueco)
    {
        Usar(hueco);
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }

    public void Usar(int hueco)
    {
        if (Time.timeScale == 0f) return; // con el panel de victoria abierto, no
        var objeto = catalogo.Buscar(DatosJugador.Mochila()[hueco]);
        if (objeto == null) return;

        if (objeto.EsArma)
        {
            DatosJugador.ArmaEquipada = objeto.id;
        }
        else if (salud != null && salud.CurarPorcentaje(objeto.curacion))
        {
            DatosJugador.SacarDeMochila(hueco); // solo se gasta si ha curado algo
        }
        Actualizar();
    }

    public void Actualizar()
    {
        var contenido = DatosJugador.Mochila();
        string arma = DatosJugador.ArmaEquipada;
        for (int i = 0; i < huecos.Length; i++)
        {
            var objeto = catalogo != null ? catalogo.Buscar(contenido[i]) : null;
            huecos[i].Mostrar(objeto, objeto != null && objeto.id == arma, false);
        }
    }
}
