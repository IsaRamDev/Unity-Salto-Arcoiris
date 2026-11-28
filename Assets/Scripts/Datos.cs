using System.Collections.Generic;
using UnityEngine;

// Todo lo que el juego recuerda entre sesiones: récord, estrellas, personajes, compras y ajustes.
// Se guarda en PlayerPrefs (la "memoria" pequeña que Unity da en cada celular).
[System.Serializable]
public class Datos
{
    public int record = 0;
    public int nivelMax = 1;
    public int estrellas = 0;
    public List<string> skins = new List<string> { "chicle" };
    public string skin = "chicle";
    public bool sinAnuncios = false;
    public bool sonido = true;
    public bool musica = true;
    public bool vibracion = true;
    public string diaAnuncios = "";   // para el límite diario de estrellas gratis
    public int anunciosHoy = 0;
    public string idioma = "";        // "" = el del celular, "es" o "en"
    public bool tutorialVisto = false;
    public string premioUltimo = "";  // fecha del último premio diario reclamado
    public int premioRacha = 0;       // días seguidos reclamados (1 a 7)

    const string CLAVE = "salto_datos";

    public static Datos Cargar()
    {
        string json = PlayerPrefs.GetString(CLAVE, "");
        if (string.IsNullOrEmpty(json)) return new Datos();
        try
        {
            Datos d = JsonUtility.FromJson<Datos>(json);
            if (d.skins == null || d.skins.Count == 0) d.skins = new List<string> { "chicle" };
            return d;
        }
        catch
        {
            return new Datos();
        }
    }

    public void Guardar()
    {
        PlayerPrefs.SetString(CLAVE, JsonUtility.ToJson(this));
        PlayerPrefs.Save();
    }
}
