using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Herramientas del sistema de vida:
//
//   Herramientas > Añadir barra de vida a los niveles
//       Pone el script Salud en el prefab de la jugadora y añade la barra de vida
//       al marcador de todos los niveles que aún no la tienen. Basta con usarla una vez.
//
//   Herramientas > Colocar pócima
//       Pone una pócima en el centro de la vista de la escena (Scene),
//       dentro de "Coleccionables". Luego se arrastra a donde se quiera.
public static class HerramientasVida
{
    const string RutaPrefabJugadora = "Assets/Prefabs/player.prefab";
    const string CarpetaEscenas = "Assets/Scenes";

    // La pócima roja del pack "2D Potions&Flowers"
    const string RutaPociones = "Assets/2D Potions&Flowers/Sprites/M_jars2.png";
    const string DibujoPocion = "M_jars2_3";

    public static Sprite SpritePocion()
    {
        return ConstructorNivel.SpriteDe(RutaPociones, DibujoPocion);
    }

    [MenuItem("Herramientas/Añadir barra de vida a los niveles")]
    public static void AnadirBarraVida()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        // 1. La jugadora necesita el script Salud
        PonerSaludEnJugadora();

        // 2. La barra en cada nivel (los que tienen GestorNivel y aún no tienen barra)
        string escenaAbierta = EditorSceneManager.GetActiveScene().path;
        var icono = SpritePocion();
        string anadidas = "";

        foreach (string guid in AssetDatabase.FindAssets("t:Scene", new[] { CarpetaEscenas }))
        {
            string ruta = AssetDatabase.GUIDToAssetPath(guid);
            var escena = EditorSceneManager.OpenScene(ruta, OpenSceneMode.Single);

            if (Object.FindFirstObjectByType<GestorNivel>() == null) continue;              // no es un nivel
            if (Object.FindFirstObjectByType<BarraVida>(FindObjectsInactive.Include) != null) continue; // ya la tiene

            var canvas = GameObject.Find("Interfaz");
            if (canvas == null)
            {
                Debug.LogWarning("No encuentro el Canvas \"Interfaz\" en " + ruta);
                continue;
            }

            BarraVida.Crear(canvas.transform, icono);
            EditorSceneManager.MarkSceneDirty(escena);
            EditorSceneManager.SaveScene(escena);
            anadidas += "\n  · " + escena.name;
        }

        if (!string.IsNullOrEmpty(escenaAbierta))
            EditorSceneManager.OpenScene(escenaAbierta, OpenSceneMode.Single);

        EditorUtility.DisplayDialog("Barra de vida",
            anadidas == "" ? "Todos los niveles ya tenían la barra de vida."
                           : "He añadido la barra de vida a:" + anadidas, "Vale");
    }

    static void PonerSaludEnJugadora()
    {
        var raiz = PrefabUtility.LoadPrefabContents(RutaPrefabJugadora);
        if (raiz == null)
        {
            Debug.LogWarning("No encuentro el prefab de la jugadora: " + RutaPrefabJugadora);
            return;
        }
        if (raiz.GetComponent<Salud>() == null)
        {
            raiz.AddComponent<Salud>();
            PrefabUtility.SaveAsPrefabAsset(raiz, RutaPrefabJugadora);
        }
        PrefabUtility.UnloadPrefabContents(raiz);
    }

    [MenuItem("Herramientas/Colocar pócima")]
    public static void ColocarPocion()
    {
        Vector3 posicion = Vector3.zero;
        if (SceneView.lastActiveSceneView != null)
            posicion = SceneView.lastActiveSceneView.pivot;
        posicion.z = 0f;

        var carpeta = GameObject.Find("Coleccionables");
        var pocion = Pocion.Crear(posicion, SpritePocion(), carpeta != null ? carpeta.transform : null);

        Undo.RegisterCreatedObjectUndo(pocion, "Colocar pócima");
        Selection.activeGameObject = pocion;
        EditorSceneManager.MarkSceneDirty(pocion.scene);
    }
}
