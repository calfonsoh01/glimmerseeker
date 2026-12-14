using UnityEngine;

// Pone en la pantalla de inicio el personaje que el jugador tiene "EN USO".
// Va en Canvas > Personaje (en MenuInicio), junto a AnimadorSpritesUI.
// Las listas de dibujos las rellena  Herramientas > Personaje del menú según la skin
[RequireComponent(typeof(AnimadorSpritesUI))]
public class PersonajeMenu : MonoBehaviour
{
    [System.Serializable]
    public class FotogramasSkin
    {
        public string nombre;
        public Sprite[] idle; // los dibujos de estar quieto
    }

    [Tooltip("Mismo orden que las skins: 0 Lobo, 1 Pingüino, 2 Mapache...")]
    public FotogramasSkin[] skins;

    // Awake se ejecuta cada vez que se carga la escena del menú
    // (al abrir el juego y al volver desde la tienda o desde un nivel)
    void Awake()
    {
        if (skins == null || skins.Length == 0) return;

        int numero = DatosJugador.SkinElegida;

        // Si no existe o no está desbloqueada, usamos la de siempre (igual que SkinJugadora)
        if (numero < 0 || numero >= skins.Length || !DatosJugador.SkinDesbloqueada(numero)
            || skins[numero].idle == null || skins[numero].idle.Length == 0)
            numero = 0;

        // Le damos al animador los dibujos de ese personaje
        GetComponent<AnimadorSpritesUI>().fotogramas = skins[numero].idle;
    }
}
