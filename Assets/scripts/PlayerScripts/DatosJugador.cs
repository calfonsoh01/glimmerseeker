using UnityEngine;

// Lo que el juego recuerda entre partidas: monedas, gemas y personajes.
// Se guarda con PlayerPrefs (un pequeño "almacén" de Unity en el ordenador).
// Al ser "static" se usa desde cualquier script sin ponerlo en ningún objeto:
//     DatosJugador.Monedas += 5;
//     if (DatosJugador.SkinDesbloqueada(1)) ...
public static class DatosJugador
{
    // ---------- Monedero (para la tienda) ----------

    public static int Monedas
    {
        get { return PlayerPrefs.GetInt("monedas", 0); }
        set { PlayerPrefs.SetInt("monedas", Mathf.Max(0, value)); PlayerPrefs.Save(); }
    }

    public static int Gemas
    {
        get { return PlayerPrefs.GetInt("gemas", 0); }
        set { PlayerPrefs.SetInt("gemas", Mathf.Max(0, value)); PlayerPrefs.Save(); }
    }

    // Para la tienda: intenta pagar. Devuelve true si había bastante dinero.
    public static bool Pagar(int monedas, int gemas)
    {
        if (Monedas < monedas || Gemas < gemas) return false;
        Monedas -= monedas;
        Gemas -= gemas;
        return true;
    }

    // ---------- Personajes (skins) ----------
    // 0 = Lobo (la de siempre) · 1 = Pingüino · 2 = Mapache · 3 = Caballero
    // 4 = Rana · 5 = Robot · 6 = Esqueleto

    // La skin 0 está siempre desbloqueada
    public static bool SkinDesbloqueada(int numero)
    {
        return numero == 0 || PlayerPrefs.GetInt("skin_" + numero, 0) == 1;
    }

    public static void DesbloquearSkin(int numero)
    {
        PlayerPrefs.SetInt("skin_" + numero, 1);
        PlayerPrefs.Save();
    }

    // La skin que el jugador ha elegido para jugar
    public static int SkinElegida
    {
        get { return PlayerPrefs.GetInt("skin_elegida", 0); }
        set { PlayerPrefs.SetInt("skin_elegida", value); PlayerPrefs.Save(); }
    }

    // ---------- Niveles ----------

    public static bool NivelCompletado(string escena)
    {
        return PlayerPrefs.GetInt("nivel_" + escena, 0) == 1;
    }

    public static void MarcarNivelCompletado(string escena)
    {
        PlayerPrefs.SetInt("nivel_" + escena, 1);
        PlayerPrefs.Save();
    }

    // Posición (0, 1, 2...) del primer nivel de la lista que aún no se ha completado.
    // Si ya están todos completados, devuelve el último.
    public static int PosicionNivelActual(string[] niveles)
    {
        for (int i = 0; i < niveles.Length; i++)
            if (!NivelCompletado(niveles[i])) return i;
        return niveles.Length - 1;
    }

    // ---------- Mochila (inventario) ----------
    // Tiene 6 huecos. En cada hueco cabe UN objeto (una pócima o un arma).
    // Se guarda como texto con los ids separados por comas, por ejemplo:
    //     "manzana,,hacha,pocion_pequena,,"   (los huecos vacíos no tienen nada)
    // Las monedas y las gemas NO ocupan hueco.

    public const int TamanoMochila = 6;

    // Devuelve los 6 huecos ("" = vacío)
    public static string[] Mochila()
    {
        var huecos = new string[TamanoMochila];
        string[] guardado = PlayerPrefs.GetString("mochila", "").Split(',');
        for (int i = 0; i < TamanoMochila; i++)
            huecos[i] = i < guardado.Length ? guardado[i] : "";
        return huecos;
    }

    static void GuardarMochila(string[] huecos)
    {
        PlayerPrefs.SetString("mochila", string.Join(",", huecos));
        PlayerPrefs.Save();
    }

    public static bool MochilaLlena()
    {
        foreach (string id in Mochila())
            if (string.IsNullOrEmpty(id)) return false;
        return true;
    }

    public static bool TieneEnMochila(string id)
    {
        return System.Array.IndexOf(Mochila(), id) >= 0;
    }

    // Mete un objeto en el primer hueco libre. Devuelve false si la mochila está llena.
    public static bool MeterEnMochila(string id)
    {
        var huecos = Mochila();
        for (int i = 0; i < huecos.Length; i++)
        {
            if (string.IsNullOrEmpty(huecos[i]))
            {
                huecos[i] = id;
                GuardarMochila(huecos);
                return true;
            }
        }
        return false;
    }

    // Saca el objeto de un hueco (al usarlo o venderlo) y devuelve cuál era
    public static string SacarDeMochila(int hueco)
    {
        var huecos = Mochila();
        if (hueco < 0 || hueco >= huecos.Length) return "";
        string id = huecos[hueco];
        huecos[hueco] = "";
        GuardarMochila(huecos);

        // Si era el arma que llevaba en la mano, ya no lleva ninguna
        if (id == ArmaEquipada && !TieneEnMochila(id)) ArmaEquipada = "";
        return id;
    }

    // Vacía los huecos con objetos que ya no existen en el juego
    // (por ejemplo, la comida que se compró antes de quitarla de la tienda).
    // "existe" es una pregunta: ¿este id sigue en el catálogo?
    public static void LimpiarMochila(System.Func<string, bool> existe)
    {
        var huecos = Mochila();
        bool cambiado = false;
        for (int i = 0; i < huecos.Length; i++)
        {
            if (!string.IsNullOrEmpty(huecos[i]) && !existe(huecos[i]))
            {
                huecos[i] = "";
                cambiado = true;
            }
        }
        if (cambiado) GuardarMochila(huecos);
        if (ArmaEquipada != "" && !existe(ArmaEquipada)) ArmaEquipada = "";
    }

    // El arma que lleva en la mano (su id, o "" si ninguna)
    public static string ArmaEquipada
    {
        get { return PlayerPrefs.GetString("arma_equipada", ""); }
        set { PlayerPrefs.SetString("arma_equipada", value); PlayerPrefs.Save(); }
    }

    // Para hacer pruebas: empieza de cero
    public static void BorrarTodo()
    {
        PlayerPrefs.DeleteAll();
        PlayerPrefs.Save();
    }
}
