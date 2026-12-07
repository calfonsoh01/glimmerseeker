using UnityEngine;
using UnityEngine.UI;

// Una ficha de la tienda: dibujo, nombre, qué hace, precio y botón.
// La tienda copia la ficha "Plantilla" una vez por cada cosa que vende.
public class FichaTienda : MonoBehaviour
{
    public Image icono;
    public Text nombre;
    public Text descripcion;
    public GameObject grupoPrecio;   // icono de moneda/gema + número
    public Image iconoPrecio;
    public Text precio;
    public Button boton;
    public Text textoBoton;
    public Image imagenBoton;
}
