using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Herramienta de editor: prepara los 7 personajes del pack "Cute Adventurers".
// Menú:  Herramientas > Crear Skins
//
// Cómo funciona:
//   Las animaciones de la jugadora (Idle, Run, Jump, Fall, DoubleJump, Die) usan los
//   dibujos de la carpeta s0. Las demás carpetas (s1...s6) tienen los MISMOS dibujos
//   con otro personaje y con los mismos nombres (solo cambia el número de skin).
//   Así que copiamos cada animación cambiando "skin_0" por "skin_1", "skin_2"...
//   y lo juntamos en un "Animator Override Controller": el mismo Animator de siempre,
//   pero con las animaciones sustituidas.
public static class CrearSkins
{
    const string RutaAnimatorBase = "Assets/character_Penguin.controller"; // el de la jugadora (skin 0)
    const string CarpetaPack = "Assets/PlayerCharacters/2D Characters-Cute Adventurers/Sprites/";
    const string CarpetaSalida = "Assets/Animaciones/Skins";
    const string RutaPrefabJugadora = "Assets/Prefabs/player.prefab";

    // Número de skin (carpeta sN) -> nombre en el juego y nombre de su retrato en el pack
    public static readonly string[] Nombres = { "Lobo", "Pingüino", "Mapache", "Caballero", "Rana", "Robot", "Esqueleto" };
    static readonly string[] Retratos = { "Wolf", "Penguin", "Raccoon", "Knight", "Frog", "Robot", "Skeleton" };

    [MenuItem("Herramientas/Crear Skins")]
    public static void CrearDesdeMenu()
    {
        Crear();
        EditorUtility.DisplayDialog("Skins",
            "¡Listo! Se han creado las animaciones de los 7 personajes en\n" + CarpetaSalida +
            "\n\nY el prefab 'player' ya tiene el componente SkinJugadora.", "Vale");
    }

    [MenuItem("Herramientas/Borrar datos guardados (pruebas)")]
    public static void BorrarDatos()
    {
        if (EditorUtility.DisplayDialog("Borrar datos",
            "Se borrarán monedas, gemas, skins desbloqueadas y niveles completados.", "Borrar", "Cancelar"))
            DatosJugador.BorrarTodo();
    }

    // Crea (o actualiza) todas las skins y devuelve la lista
    public static SkinJugadora.Skin[] Crear()
    {
        var animatorBase = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(RutaAnimatorBase);
        if (animatorBase == null)
        {
            Debug.LogError("No encuentro el Animator de la jugadora: " + RutaAnimatorBase);
            return null;
        }

        var skins = new SkinJugadora.Skin[Nombres.Length];
        for (int n = 0; n < Nombres.Length; n++)
        {
            skins[n] = new SkinJugadora.Skin
            {
                nombre = Nombres[n],
                retrato = CrearNivelTutorial.CargarSprite(CarpetaPack + "Character_Thumbnail/character_" + Retratos[n] + ".png"),
                // La skin 0 es la original; las demás se generan
                animaciones = n == 0 ? animatorBase : CrearSkin(animatorBase, n),
            };
        }

        PonerEnLaJugadora(skins);
        AssetDatabase.SaveAssets();
        return skins;
    }

    // ---------- Una skin ----------

    static AnimatorOverrideController CrearSkin(RuntimeAnimatorController animatorBase, int numero)
    {
        string carpeta = CarpetaSalida + "/" + numero + "_" + Nombres[numero];
        CrearCarpeta(carpeta);

        var aoc = new AnimatorOverrideController(animatorBase);
        var pares = new List<KeyValuePair<AnimationClip, AnimationClip>>();
        aoc.GetOverrides(pares); // lista de (animación original, sustituta)

        for (int i = 0; i < pares.Count; i++)
        {
            var original = pares[i].Key;
            var copia = CopiarAnimacion(original, numero);
            copia = Guardar(copia, carpeta + "/" + original.name + ".anim");
            pares[i] = new KeyValuePair<AnimationClip, AnimationClip>(original, copia);
        }
        aoc.ApplyOverrides(pares);
        aoc.name = "Skin_" + Nombres[numero];

        return Guardar(aoc, carpeta + "/Skin_" + Nombres[numero] + ".overrideController");
    }

    // Copia una animación cambiando cada dibujo de la skin 0 por el de otra skin
    static AnimationClip CopiarAnimacion(AnimationClip original, int numero)
    {
        var copia = Object.Instantiate(original); // copia exacta (duración, bucle, velocidad...)
        copia.name = original.name;

        foreach (var curva in AnimationUtility.GetObjectReferenceCurveBindings(original))
        {
            var fotogramas = AnimationUtility.GetObjectReferenceCurve(original, curva);
            for (int f = 0; f < fotogramas.Length; f++)
            {
                var dibujo = fotogramas[f].value as Sprite;
                if (dibujo == null) continue;

                // ".../s0/redhood-skin_0-run_3.png"  ->  ".../s2/redhood-skin_2-run_3.png"
                string ruta = AssetDatabase.GetAssetPath(dibujo)
                    .Replace("/s0/", "/s" + numero + "/")
                    .Replace("skin_0-", "skin_" + numero + "-");

                var nuevo = CrearNivelTutorial.CargarSprite(ruta);
                if (nuevo != null) fotogramas[f].value = nuevo;
                else Debug.LogWarning("Falta el dibujo " + ruta + " (se deja el original)");
            }
            AnimationUtility.SetObjectReferenceCurve(copia, curva, fotogramas);
        }
        return copia;
    }

    // ---------- Prefab de la jugadora ----------

    static void PonerEnLaJugadora(SkinJugadora.Skin[] skins)
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(RutaPrefabJugadora) == null)
        {
            Debug.LogWarning("No encuentro el prefab " + RutaPrefabJugadora + ". Añade SkinJugadora a mano.");
            return;
        }

        // Abrimos el prefab "por dentro", le ponemos el componente y lo guardamos
        var raiz = PrefabUtility.LoadPrefabContents(RutaPrefabJugadora);
        var componente = raiz.GetComponent<SkinJugadora>();
        if (componente == null) componente = raiz.AddComponent<SkinJugadora>();
        componente.skins = skins;
        PrefabUtility.SaveAsPrefabAsset(raiz, RutaPrefabJugadora);
        PrefabUtility.UnloadPrefabContents(raiz);
    }

    // ---------- Ayudantes ----------

    // Si el archivo ya existía lo sobreescribimos "por dentro", para que no se
    // rompan las referencias que otras escenas tengan a él
    static T Guardar<T>(T nuevo, string ruta) where T : Object
    {
        var existente = AssetDatabase.LoadAssetAtPath<T>(ruta);
        if (existente == null)
        {
            AssetDatabase.CreateAsset(nuevo, ruta);
            return nuevo;
        }
        EditorUtility.CopySerialized(nuevo, existente);
        EditorUtility.SetDirty(existente);
        return existente;
    }

    public static void CrearCarpeta(string ruta)
    {
        if (AssetDatabase.IsValidFolder(ruta)) return;
        int barra = ruta.LastIndexOf('/');
        string padre = ruta.Substring(0, barra);
        CrearCarpeta(padre);
        AssetDatabase.CreateFolder(padre, ruta.Substring(barra + 1));
    }
}
