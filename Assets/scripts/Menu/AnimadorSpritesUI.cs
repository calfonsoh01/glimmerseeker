using UnityEngine;
using UnityEngine.UI;

// Anima una imagen de la interfaz (UI) pasando por una lista de sprites,
// como un "flipbook". Lo usamos para que el personaje respire en el menú.
[RequireComponent(typeof(Image))]
public class AnimadorSpritesUI : MonoBehaviour
{
    public Sprite[] fotogramas;
    [Tooltip("Fotogramas por segundo")]
    public float velocidad = 10f;

    Image imagen;

    void Awake()
    {
        imagen = GetComponent<Image>();
    }

    void Update()
    {
        if (fotogramas == null || fotogramas.Length == 0) return;

        int indice = (int)(Time.unscaledTime * velocidad) % fotogramas.Length;
        imagen.sprite = fotogramas[indice];
    }
}
