using UnityEngine;

// Cambia el aspecto de la jugadora según el personaje elegido.
// Va en el prefab "player". Cada skin es un Animator Controller distinto
// con las mismas animaciones (Idle, Run, Jump...) pero otros dibujos.
// La lista la rellena la herramienta  Herramientas > Crear Skins.
public class SkinJugadora : MonoBehaviour
{
    [System.Serializable]
    public class Skin
    {
        public string nombre;
        public RuntimeAnimatorController animaciones;
        public Sprite retrato; // la imagen grande, para la tienda o el selector
    }

    public Skin[] skins;

    void Awake()
    {
        // Awake va antes que el Start de PlayerMovement, así ya empieza con su skin
        Aplicar(DatosJugador.SkinElegida);
    }

    public void Aplicar(int numero)
    {
        if (skins == null || skins.Length == 0) return;

        // Si la skin no existe o no está desbloqueada, usamos la de siempre
        if (numero < 0 || numero >= skins.Length || skins[numero].animaciones == null || !DatosJugador.SkinDesbloqueada(numero))
            numero = 0;

        GetComponent<Animator>().runtimeAnimatorController = skins[numero].animaciones;
    }
}
