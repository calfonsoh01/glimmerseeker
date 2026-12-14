using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Menú:  Herramientas > Personaje del menú según la skin
// Pone el script PersonajeMenu en el personaje de MenuInicio y le carga
// los dibujos "idle" de los 7 personajes (carpetas s0...s6 del pack).
// Úsala otra vez si vuelves a crear la pantalla de inicio.
public static class PrepararPersonajeMenu
{
    const string RutaMenu = "Assets/Scenes/MenuInicio.unity";
    const string CarpetaSkins = "Assets/PlayerCharacters/2D Characters-Cute Adventurers/Sprites/ImageSequence/s";

    [MenuItem("Herramientas/Personaje del menú según la skin")]
    public static void Preparar()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var escena = EditorSceneManager.OpenScene(RutaMenu, OpenSceneMode.Single);

        var personaje = GameObject.Find("Personaje");
        if (personaje == null || personaje.GetComponent<AnimadorSpritesUI>() == null)
        {
            EditorUtility.DisplayDialog("Personaje del menú", "No encuentro el objeto 'Personaje' en MenuInicio.", "Vale");
            return;
        }

        var comp = personaje.GetComponent<PersonajeMenu>();
        if (comp == null) comp = personaje.AddComponent<PersonajeMenu>();

        comp.skins = new PersonajeMenu.FotogramasSkin[CrearSkins.Nombres.Length];
        for (int n = 0; n < comp.skins.Length; n++)
        {
            comp.skins[n] = new PersonajeMenu.FotogramasSkin
            {
                nombre = CrearSkins.Nombres[n],
                idle = Directory.GetFiles(CarpetaSkins + n, "*-idle_*.png")
                    .Select(r => r.Replace('\\', '/'))
                    .OrderBy(r => r)
                    .Select(r => CrearNivelTutorial.CargarSprite(r))
                    .Where(s => s != null)
                    .ToArray()
            };
        }

        EditorUtility.SetDirty(comp);
        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        EditorUtility.DisplayDialog("Personaje del menú",
            "¡Listo! El personaje del menú ahora muestra la skin que esté EN USO.", "Vale");
    }
}
