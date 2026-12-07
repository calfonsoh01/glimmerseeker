using UnityEngine;

// (Los números son los que se guardan en los archivos: no los cambies.
//  El 0 era la comida, que ya no existe.)
public enum TipoObjeto { Pocion = 1, Arma = 2 }

// Un objeto de la tienda: una pócima o un arma.
// Cada uno es un archivo en  Assets/Datos/Objetos  (se crean con  Herramientas > Crear Tienda).
// Se pueden editar en el Inspector: nombre, precio, cuánto cura, cuánto daño hace...
// Para añadir uno nuevo: clic derecho > Create > Glimmer Seeker > Objeto de la tienda,
// y luego arrástralo a la lista del Catalogo (Assets/Datos/Catalogo).
[CreateAssetMenu(menuName = "Glimmer Seeker/Objeto de la tienda", fileName = "NuevoObjeto")]
public class Objeto : ScriptableObject
{
    [Tooltip("Nombre interno, sin espacios ni tildes. Es lo que se guarda en la mochila. ¡No lo cambies después!")]
    public string id;
    public string nombre;
    public TipoObjeto tipo = TipoObjeto.Pocion;
    public Sprite icono;

    [Header("Precio (si los dos son 0, es gratis)")]
    public int precioMonedas;
    public int precioGemas;

    [Header("Pócimas")]
    [Tooltip("Porcentaje de la vida máxima que recupera")]
    [Range(0, 100)] public int curacion;

    [Header("Armas")]
    [Tooltip("Vida que quitará a los enemigos en cada golpe")]
    public int danio;

    public bool EsArma { get { return tipo == TipoObjeto.Arma; } }

    // Texto corto para la tienda y la mochila
    public string Efecto()
    {
        if (EsArma) return "Daño: " + danio;
        return "Recupera " + curacion + "% de vida";
    }

    // Lo que te dan si lo vendes: la mitad
    public int VentaMonedas { get { return precioMonedas / 2; } }
    public int VentaGemas { get { return precioGemas / 2; } }
}
