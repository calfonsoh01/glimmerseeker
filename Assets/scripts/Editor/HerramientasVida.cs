using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Herramientas del marcador y de la vida:
//
//   Herramientas > Actualizar interfaz de los niveles
//       Pone el script Salud en el prefab de la jugadora y cambia el marcador de todos
//       los niveles por el nuevo (panel pequeño con vida, monedas y gemas + la mochila
//       + el botón que abre el inventario y pone el juego en pausa)
//       y añade el botón CONTINUAR al panel de victoria.
//       Se puede usar las veces que quieras: siempre deja el marcador nuevo.
//
//   Herramientas > Colocar pócima
//       Pone una pócima en el centro de la vista de la escena (Scene),
//       dentro de "Coleccionables". Luego se arrastra a donde se quiera.
public static class HerramientasVida
{
    const string RutaPrefabJugadora = "Assets/Prefabs/player.prefab";
    const string CarpetaEscenas = "Assets/Scenes";

    // La pócima roja con amapola del pack "2D Potions&Flowers"
    const string RutaPociones = "Assets/2D Potions&Flowers/Sprites/M_jars.png";
    const string DibujoPocion = "M_jars_7";

    // Lo que había en el marcador antiguo (y el nuevo, por si se vuelve a usar la herramienta)
    static readonly string[] PiezasMarcador = { "MarcadorGemas", "MarcadorMonedas", "BarraVida", "Marcador", "Mochila", "Inventario" };

    public static Sprite SpritePocion()
    {
        return ConstructorNivel.SpriteDe(RutaPociones, DibujoPocion);
    }

    [MenuItem("Herramientas/Actualizar interfaz de los niveles")]
    public static void ActualizarMarcador()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        // 1. La jugadora necesita el script Salud
        PonerSaludEnJugadora();

        // 2. El marcador nuevo en cada nivel (los que tienen GestorNivel)
        string escenaAbierta = EditorSceneManager.GetActiveScene().path;
        string cambiadas = "";

        foreach (string guid in AssetDatabase.FindAssets("t:Scene", new[] { CarpetaEscenas }))
        {
            string ruta = AssetDatabase.GUIDToAssetPath(guid);
            var escena = EditorSceneManager.OpenScene(ruta, OpenSceneMode.Single);

            var gestor = Object.FindFirstObjectByType<GestorNivel>();
            if (gestor == null) continue; // no es un nivel

            var canvas = GameObject.Find("Interfaz");
            if (canvas == null)
            {
                Debug.LogWarning("No encuentro el Canvas \"Interfaz\" en " + ruta);
                continue;
            }

            // Quitamos el marcador antiguo
            foreach (string pieza in PiezasMarcador)
            {
                var viejo = canvas.transform.Find(pieza);
                while (viejo != null)
                {
                    Object.DestroyImmediate(viejo.gameObject);
                    viejo = canvas.transform.Find(pieza);
                }
            }

            ConstructorInterfaz.Marcador(canvas.transform, gestor);

            // Las pócimas que ya estaban puestas en el nivel, con el dibujo nuevo
            foreach (var pocion in Object.FindObjectsByType<Pocion>(FindObjectsSortMode.None))
            {
                var sr = pocion.GetComponent<SpriteRenderer>();
                if (sr == null) continue;
                sr.sprite = SpritePocion();
                if (sr.sprite != null) // que siga midiendo 0.8 de alto
                    pocion.transform.localScale = Vector3.one * (0.8f / sr.sprite.bounds.size.y);
                var col = pocion.GetComponent<CircleCollider2D>();
                if (col != null && sr.sprite != null) col.radius = sr.sprite.bounds.size.y * 0.4f;
            }
            EditorUtility.SetDirty(gestor);
            EditorSceneManager.MarkSceneDirty(escena);
            EditorSceneManager.SaveScene(escena);
            cambiadas += "\n  · " + escena.name;
        }

        if (!string.IsNullOrEmpty(escenaAbierta))
            EditorSceneManager.OpenScene(escenaAbierta, OpenSceneMode.Single);

        EditorUtility.DisplayDialog("Marcador",
            cambiadas == "" ? "No he encontrado ningún nivel." : "He puesto el marcador nuevo en:" + cambiadas, "Vale");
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

        // Si la vista está mirando la interfaz (muy lejos del nivel), la ponemos junto a la jugadora
        var jugadora = GameObject.FindWithTag("Player");
        if (jugadora != null && Vector2.Distance(posicion, jugadora.transform.position) > 300f)
            posicion = jugadora.transform.position + new Vector3(2f, 0.5f, 0f);

        var carpeta = GameObject.Find("Coleccionables");
        var pocion = Pocion.Crear(posicion, SpritePocion(), carpeta != null ? carpeta.transform : null);

        Undo.RegisterCreatedObjectUndo(pocion, "Colocar pócima");
        Selection.activeGameObject = pocion;
        if (SceneView.lastActiveSceneView != null) SceneView.lastActiveSceneView.FrameSelected();
        EditorSceneManager.MarkSceneDirty(pocion.scene);
    }
}
