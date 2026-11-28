using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

// =====================================================================
//  MENÚ "IsaGa" EN UNITY (barra de arriba)
//
//   IsaGa > 1. Configurar Android
//      Pone nombre, empresa, identificador, versión, ícono, orientación,
//      requisitos de Google Play (API 36, 64 bits, IL2CPP, formato AAB)
//      y la llave de firma. Se puede usar las veces que quieras.
//
//   IsaGa > 2. Generar AAB para Play Store
//      Crea el archivo .aab que se sube a Play Console (en el Escritorio,
//      carpeta "SaltoArcoiris-Builds"). Después de cada build exitoso sube
//      solo el "número de versión" (Google exige que cada subida sea mayor).
//
//  La llave de firma vive FUERA del proyecto, en Documentos/IsaGa-Llaves,
//  junto con su contraseña. Este script la lee de ahí para que nunca tengas
//  que escribirla. ¡Haz una copia de esa carpeta en un lugar seguro!
// =====================================================================
[InitializeOnLoad]
public static class ConfigurarAndroid
{
    const string EMPRESA = "IsaGa";
    const string NOMBRE = "Salto Arcoíris";
    const string PAQUETE = "com.isaga.saltoarcoiris";   // ¡No se puede cambiar después de publicar!
    const string VERSION = "1.0.0";                      // la que ven los jugadores
    const int API_OBJETIVO = 36;                         // Android 16: lo que exige Google Play en 2026
    const int API_MINIMA = 25;                           // Android 7.1
    const string ALIAS = "saltoarcoiris";

    static string CarpetaLlaves => Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.Personal), "Documents", "IsaGa-Llaves");
    static string ArchivoLlave => Path.Combine(CarpetaLlaves, "saltoarcoiris-upload.keystore");
    static string ArchivoClave => Path.Combine(CarpetaLlaves, "CLAVES-saltoarcoiris.txt");

    // Unity olvida las contraseñas de la llave al cerrarse; las volvemos a poner al abrir
    static ConfigurarAndroid()
    {
        EditorApplication.delayCall += () =>
        {
            if (PlayerSettings.Android.useCustomKeystore && File.Exists(ArchivoLlave)) PonerFirma(false);
        };
    }

    [MenuItem("IsaGa/1. Configurar Android (nombre, paquete, ícono, firma)", false, 1)]
    static void Configurar()
    {
        var android = NamedBuildTarget.Android;

        // Nombre, empresa, identificador y versión
        PlayerSettings.companyName = EMPRESA;
        PlayerSettings.productName = NOMBRE;
        PlayerSettings.SetApplicationIdentifier(android, PAQUETE);
        PlayerSettings.bundleVersion = VERSION;
        if (PlayerSettings.Android.bundleVersionCode < 1) PlayerSettings.Android.bundleVersionCode = 1;

        // Requisitos de Google Play
        PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)API_MINIMA;
        PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)API_OBJETIVO;
        PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);   // necesario para 64 bits
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7;
        EditorUserBuildSettings.buildAppBundle = true;                                  // Play Store pide .aab

        // El juego es vertical
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;

        bool icono = PonerIcono();
        bool firma = File.Exists(ArchivoLlave) && PonerFirma(true);

        AssetDatabase.SaveAssets();
        EditorUtility.DisplayDialog("IsaGa · Configurar Android",
            "Listo:\n\n" +
            "• Nombre: " + NOMBRE + "\n" +
            "• Empresa: " + EMPRESA + "\n" +
            "• Identificador: " + PAQUETE + "\n" +
            "• Versión: " + VERSION + " (código " + PlayerSettings.Android.bundleVersionCode + ")\n" +
            "• Android: mínimo API " + API_MINIMA + ", objetivo API " + API_OBJETIVO + "\n" +
            "• IL2CPP, ARM64 + ARMv7, formato AAB, vertical\n" +
            "• Ícono: " + (icono ? "puesto" : "NO encontrado (Assets/Icono)") + "\n" +
            "• Llave de firma: " + (firma ? "puesta" : "NO encontrada en Documentos/IsaGa-Llaves"),
            "OK");
    }

    // ---------- Ícono ----------
    static Texture2D CargarIcono(string ruta)
    {
        var imp = AssetImporter.GetAtPath(ruta) as TextureImporter;
        if (imp == null) return null;
        bool cambio = imp.textureType != TextureImporterType.Default || imp.mipmapEnabled ||
                      imp.textureCompression != TextureImporterCompression.Uncompressed || !imp.alphaIsTransparency;
        if (cambio)
        {
            imp.textureType = TextureImporterType.Default;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.maxTextureSize = 1024;
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(ruta);
    }

    static bool PonerIcono()
    {
        var completo = CargarIcono("Assets/Icono/Icono.png");
        var fondo = CargarIcono("Assets/Icono/IconoFondo.png");
        var frente = CargarIcono("Assets/Icono/IconoFrente.png");
        if (completo == null) return false;

        var android = NamedBuildTarget.Android;
        PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { completo }, IconKind.Any);   // ícono general
        foreach (var tipo in PlayerSettings.GetSupportedIconKinds(android))
        {
            var iconos = PlayerSettings.GetPlatformIcons(android, tipo);
            foreach (var ic in iconos)
            {
                if (ic.maxLayerCount >= 2 && fondo != null && frente != null)   // ícono adaptable (Android 8+)
                {
                    ic.SetTexture(fondo, 0);
                    ic.SetTexture(frente, 1);
                }
                else ic.SetTexture(completo, 0);                                  // ícono normal y redondo
            }
            PlayerSettings.SetPlatformIcons(android, tipo, iconos);
        }
        return true;
    }

    // ---------- Llave de firma ----------
    static string LeerClave()
    {
        if (!File.Exists(ArchivoClave)) return null;
        foreach (var linea in File.ReadAllLines(ArchivoClave))
            if (linea.StartsWith("Contraseña:")) return linea.Substring("Contraseña:".Length).Trim();
        return null;
    }

    static bool PonerFirma(bool avisar)
    {
        string clave = LeerClave();
        if (string.IsNullOrEmpty(clave))
        {
            if (avisar) Debug.LogWarning("No encontré la contraseña en " + ArchivoClave);
            return false;
        }
        PlayerSettings.Android.useCustomKeystore = true;
        PlayerSettings.Android.keystoreName = ArchivoLlave;
        PlayerSettings.Android.keystorePass = clave;
        PlayerSettings.Android.keyaliasName = ALIAS;
        PlayerSettings.Android.keyaliasPass = clave;
        return true;
    }

    // ---------- Build para Play Store ----------
    [MenuItem("IsaGa/2. Generar AAB para Play Store", false, 2)]
    static void GenerarAAB()
    {
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
        {
            if (!EditorUtility.DisplayDialog("IsaGa", "Primero hay que cambiar la plataforma a Android (tarda unos minutos la primera vez). ¿Cambiar ahora?", "Sí", "Cancelar")) return;
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
        }
        if (!PonerFirma(true))
        {
            EditorUtility.DisplayDialog("IsaGa", "No encontré la llave de firma en Documentos/IsaGa-Llaves. Sin ella Google Play no acepta el archivo.", "OK");
            return;
        }
        if (Juego_ModoPrueba() && !EditorUtility.DisplayDialog("IsaGa",
            "Ojo: MODO_PRUEBA sigue activado (anuncios y compras simulados).\n\nSirve para la prueba interna, pero NO para publicar al público.\n\n¿Generar de todas formas?", "Generar", "Cancelar"))
            return;

        EditorUserBuildSettings.buildAppBundle = true;
        string carpeta = Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.DesktopDirectory), "SaltoArcoiris-Builds");
        Directory.CreateDirectory(carpeta);
        int codigo = PlayerSettings.Android.bundleVersionCode;
        string archivo = Path.Combine(carpeta, "SaltoArcoiris-" + PlayerSettings.bundleVersion + "-" + codigo + ".aab");

        var escenas = new System.Collections.Generic.List<string>();
        foreach (var e in EditorBuildSettings.scenes) if (e.enabled) escenas.Add(e.path);

        var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = escenas.ToArray(),
            locationPathName = archivo,
            target = BuildTarget.Android,
            options = BuildOptions.None
        });

        if (r.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded)
        {
            PlayerSettings.Android.bundleVersionCode = codigo + 1;   // el siguiente build ya lleva un número mayor
            AssetDatabase.SaveAssets();
            EditorUtility.RevealInFinder(archivo);
            EditorUtility.DisplayDialog("IsaGa", "¡Listo! Se creó:\n" + Path.GetFileName(archivo) +
                "\n\nEse archivo es el que se sube a Play Console.", "OK");
        }
        else EditorUtility.DisplayDialog("IsaGa", "El build falló. Revisa la Consola de Unity para ver el error.", "OK");
    }

    // Lee MODO_PRUEBA de Monetizacion.cs para avisar antes de publicar
    static bool Juego_ModoPrueba()
    {
        string ruta = "Assets/Scripts/Monetizacion.cs";
        return File.Exists(ruta) && File.ReadAllText(ruta).Contains("const bool MODO_PRUEBA = true");
    }
}
