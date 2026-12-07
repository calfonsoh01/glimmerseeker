using UnityEngine;
using UnityEngine.UI;

// Un hueco de la mochila (en la tienda y en el marcador de los niveles).
// Muestra el icono del objeto que hay dentro, o nada si está vacío.
// El marco se pone dorado si es el arma que llevas en la mano,
// y blanco si es el hueco que has seleccionado en la tienda.
public class HuecoMochila : MonoBehaviour
{
    public Image fondo;
    public Image icono;
    public Outline marco;
    public Text numero;
    public Button boton;

    static readonly Color Dorado = new Color(1f, 0.84f, 0.32f);
    static readonly Color Apagado = new Color(0.22f, 0.13f, 0.06f, 0.9f);

    public void Mostrar(Objeto objeto, bool equipada, bool seleccionado)
    {
        if (icono != null)
        {
            icono.enabled = objeto != null && objeto.icono != null;
            if (objeto != null) icono.sprite = objeto.icono;
        }

        // Un hueco vacío se ve más oscuro
        if (fondo != null) fondo.color = objeto != null ? Color.white : new Color(0.55f, 0.5f, 0.45f, 0.75f);

        if (marco != null)
        {
            if (seleccionado) marco.effectColor = Color.white;
            else if (equipada) marco.effectColor = Dorado;
            else marco.effectColor = Apagado;
            marco.effectDistance = (seleccionado || equipada) ? new Vector2(4, -4) : new Vector2(2, -2);
        }
    }
}
