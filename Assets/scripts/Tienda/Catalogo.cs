using UnityEngine;

// La lista de todo lo que se vende en la tienda (Assets/Datos/Catalogo).
// La tienda y la mochila de los niveles la usan para saber qué es cada objeto.
[CreateAssetMenu(menuName = "Glimmer Seeker/Catálogo de la tienda", fileName = "Catalogo")]
public class Catalogo : ScriptableObject
{
    public Objeto[] objetos;

    // Busca un objeto por su id (el que se guarda en la mochila)
    public Objeto Buscar(string id)
    {
        if (string.IsNullOrEmpty(id) || objetos == null) return null;
        foreach (var o in objetos)
            if (o != null && o.id == id) return o;
        return null;
    }
}
