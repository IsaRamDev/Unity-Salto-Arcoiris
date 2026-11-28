using System.Text;
using UnityEngine;

// =====================================================================
//  SALTO ARCOÍRIS: ESTADÍSTICAS
//
//  Cada cosa importante que pasa en el juego manda un "evento". Con eso
//  puedes ver en un panel (gráficas) cosas como:
//   - En qué nivel abandona la gente          -> "nivel_alcanzado" y "partida_fin"
//   - Cuántos terminan el tutorial            -> "tutorial_completo" / "tutorial_saltado"
//   - Cuánto se revive y cómo (anuncio/estrellas) -> "revivir"
//   - Qué anuncios ven y qué compran          -> "anuncio_visto", "compra"
//   - Si regresan por el premio diario        -> "premio_diario"
//  (Los días que regresa la gente y cuánto tiempo juega los mide Firebase solo.)
//
//  AHORA solo se escriben en la Consola de Unity (para que veas que funcionan).
//  Para verlos de verdad, conecta Firebase Analytics (gratis):
//   1. Crea un proyecto en console.firebase.google.com y agrega tu app Android
//      (con el mismo identificador del paquete, p. ej. com.isaga.saltoarcoiris).
//   2. Descarga "google-services.json" y ponlo en Assets/.
//   3. Importa el paquete "FirebaseAnalytics.unitypackage" del Firebase Unity SDK.
//   4. Cambia la función Evento() donde dice  >>> CONECTAR AQUÍ <<<
//  Recuerda declararlo en Play Console (Seguridad de los datos) y en la política.
// =====================================================================
public partial class Juego
{
    void Evento(string nombre, params (string clave, object valor)[] datos)
    {
        if (MODO_PRUEBA)
        {
            var sb = new StringBuilder("[Estadística] ").Append(nombre);
            foreach (var d in datos) sb.Append("  ").Append(d.clave).Append('=').Append(d.valor);
            Debug.Log(sb.ToString());
        }

        // >>> CONECTAR AQUÍ <<<  con Firebase:
        //   var p = new Firebase.Analytics.Parameter[datos.Length];
        //   for (int i = 0; i < datos.Length; i++)
        //       p[i] = datos[i].valor is int n ? new Firebase.Analytics.Parameter(datos[i].clave, n)
        //                                      : new Firebase.Analytics.Parameter(datos[i].clave, datos[i].valor.ToString());
        //   Firebase.Analytics.FirebaseAnalytics.LogEvent(nombre, p);
    }
}
