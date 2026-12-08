using System.Collections.Generic;
using UnityEngine;

// =====================================================================
//  SALTO ARCOÍRIS: IDIOMAS (español / inglés)
//
//  Al abrir el juego por primera vez se usa el idioma del celular
//  (si está en español -> español; cualquier otro -> inglés).
//  En Ajustes se puede cambiar, y se recuerda.
//
//  Para usar un texto en el código: T("clave")  o  T("clave", valor1, valor2...)
//  ({0}, {1}... se reemplazan por los valores).
//  Para agregar un texto nuevo: añade una línea aquí con las dos versiones.
// =====================================================================
public partial class Juego
{
    static bool ingles;

    static readonly Dictionary<string, string[]> TEXTOS = new Dictionary<string, string[]>
    {
        // ---------- Inicio ----------
        { "titulo",            new[] { "Salto\nArcoíris", "Rainbow\nJump" } },
        { "jugar",             new[] { "Jugar", "Play" } },
        { "tienda",            new[] { "Tienda", "Shop" } },
        { "ajustes",           new[] { "Ajustes", "Settings" } },
        { "record_nivelmax",   new[] { "Récord {0}  ·  Nivel máx {1}", "Best {0}  ·  Top level {1}" } },
        { "todos_personajes",  new[] { "¡Ya tienes todos los personajes de estrellas!", "You have every star character!" } },
        { "te_alcanza",        new[] { "¡Ya te alcanza para {0}! Búscalo en la tienda", "You can get {0}! Find it in the shop" } },
        { "proximo",           new[] { "Próximo personaje: {0}   {1} / {2}", "Next character: {0}   {1} / {2}" } },

        // ---------- Juego ----------
        { "hud_record",        new[] { "Récord {0}  ·  Nivel {1}", "Best {0}  ·  Level {1}" } },
        { "nivel_cartel",      new[] { "Nivel {0}\n¡Más rápido!", "Level {0}\nFaster!" } },
        { "pista_saltar",      new[] { "¡Toca para saltar! Mantén para más alto", "Tap to jump! Hold to go higher" } },
        { "pista_doble",       new[] { "¡Toca otra vez en el aire!", "Tap again in the air!" } },

        // ---------- Pausa ----------
        { "pausa",             new[] { "Pausa", "Paused" } },
        { "pausa_info",        new[] { "Nivel {0}  ·  Récord {1}", "Level {0}  ·  Best {1}" } },
        { "seguir",            new[] { "Seguir jugando", "Keep playing" } },
        { "reiniciar",         new[] { "Reiniciar", "Restart" } },
        { "reiniciar_anuncio", new[] { "Reiniciar · con anuncio", "Restart · with ad" } },
        { "salir_inicio",      new[] { "Salir al inicio", "Back to home" } },

        // ---------- Fin de partida ----------
        { "chocaste",          new[] { "¡Chocaste!", "You crashed!" } },
        { "fin_record",        new[] { "Nivel {0}  ·  Récord: {1}", "Level {0}  ·  Best: {1}" } },
        { "fin_nuevo",         new[] { "Nivel {0}  ·  ¡Nuevo récord!", "Level {0}  ·  New record!" } },
        { "mas_estrellas",     new[] { "+{0} estrellas", "+{0} stars" } },
        { "revivir_explica",   new[] { "Revive y sigue en el nivel {0} con tus puntos", "Revive and keep going on level {0}" } },
        { "revivir_gratis",    new[] { "Revivir\ngratis", "Revive\nfree" } },
        { "revivir_anuncio",   new[] { "Revivir\nver anuncio", "Revive\nwatch ad" } },
        { "revivir_estrellas", new[] { "Revivir\n{0} estrellas", "Revive\n{0} stars" } },
        { "duplicar",          new[] { "Duplicar: +{0} estrellas · ver anuncio", "Double: +{0} stars · watch ad" } },
        { "duplicadas",        new[] { "¡Estrellas duplicadas!", "Stars doubled!" } },
        { "inicio",            new[] { "Inicio", "Home" } },

        // ---------- Tienda ----------
        { "personajes",        new[] { "Personajes", "Characters" } },
        { "estrellas",         new[] { "Estrellas", "Stars" } },
        { "n_estrellas",       new[] { "{0} estrellas", "{0} stars" } },
        { "en_uso",            new[] { "En uso", "Selected" } },
        { "usar",              new[] { "Usar", "Use" } },
        { "desbloqueado",      new[] { "¡{0} desbloqueado!", "{0} unlocked!" } },
        { "te_faltan",         new[] { "Te faltan {0} estrellas", "You need {0} more stars" } },
        { "estrellas_sirven",  new[] { "Las estrellas sirven para desbloquear personajes", "Stars unlock new characters" } },
        { "anuncio_gratis_btn",new[] { "Ver anuncio · +{0} estrellas\n(te quedan {1} hoy)", "Watch ad · +{0} stars\n({1} left today)" } },
        { "vuelve_estrellas",  new[] { "Vuelve mañana por más\nestrellas gratis", "Come back tomorrow\nfor more free stars" } },
        { "pago_unico",        new[] { "Pago único", "One-time purchase" } },
        { "quitar_precio",     new[] { "Quitar anuncios · {0}", "Remove ads · {0}" } },
        { "sin_anuncios_exp",  new[] { "Cero anuncios: premios al instante y revivir gratis siempre", "Zero ads: instant rewards and always revive for free" } },
        { "ya_sin_anuncios",   new[] { "Ya compraste \"Quitar anuncios\":\ncero anuncios y revivir gratis", "You bought \"Remove ads\":\nzero ads and free revives" } },
        { "cerrar",            new[] { "Cerrar", "Close" } },

        // ---------- Personajes ----------
        { "skin_chicle",       new[] { "Chicle", "Bubblegum" } },
        { "skin_limon",        new[] { "Limón", "Lemon" } },
        { "skin_menta",        new[] { "Menta", "Mint" } },
        { "skin_uva",          new[] { "Uva", "Grape" } },
        { "skin_cielo",        new[] { "Cielo", "Sky" } },
        { "skin_arcoiris",     new[] { "Arcoíris", "Rainbow" } },
        { "skin_oro",          new[] { "Oro", "Gold" } },
        { "skin_galaxia",      new[] { "Galaxia", "Galaxy" } },
        { "poder_arcoiris",    new[] { "Imán de estrellas", "Star magnet" } },
        { "poder_oro",         new[] { "Estrellas x2", "Stars x2" } },
        { "poder_galaxia",     new[] { "Escudo: 1 choque", "Shield: 1 crash" } },

        // ---------- Productos ----------
        { "prod_quitar_anuncios", new[] { "Quitar anuncios", "Remove ads" } },
        { "prod_estrellas_500",   new[] { "500 estrellas", "500 stars" } },
        { "prod_estrellas_1500",  new[] { "1,500 estrellas", "1,500 stars" } },
        { "prod_estrellas_5000",  new[] { "5,000 estrellas", "5,000 stars" } },
        { "prod_skin_oro",        new[] { "Oro", "Gold" } },
        { "prod_skin_galaxia",    new[] { "Galaxia", "Galaxy" } },
        { "etiq_popular",      new[] { "¡El más popular!", "Most popular!" } },
        { "etiq_mejor",        new[] { "¡El mejor precio!", "Best value!" } },
        { "desc_sin_anuncios", new[] { "Un solo pago. Cero anuncios: los premios se dan al instante y siempre revives gratis.", "One payment. Zero ads: rewards are instant and you always revive for free." } },
        { "desc_estrellas",    new[] { "Para desbloquear personajes más rápido.", "Unlock characters faster." } },
        { "desc_skin",         new[] { "Personaje exclusivo con poder: {0}. Es tuyo para siempre.", "Exclusive character with a power: {0}. Yours forever." } },
        { "gracias_compra",    new[] { "¡Gracias por tu compra!", "Thanks for your purchase!" } },

        // ---------- Ajustes ----------
        { "efectos",           new[] { "Efectos", "Sound effects" } },
        { "musica",            new[] { "Música", "Music" } },
        { "vibracion",         new[] { "Vibración", "Vibration" } },
        { "ajuste_valor",      new[] { "{0}: {1}", "{0}: {1}" } },
        { "si",                new[] { "Sí", "On" } },
        { "no",                new[] { "No", "Off" } },
        { "idioma_boton",      new[] { "Idioma: Español", "Language: English" } },
        { "como_jugar",        new[] { "Cómo jugar", "How to play" } },
        { "privacidad_enlace", new[] { "Política de privacidad", "Privacy policy" } },
        { "privacidad_titulo", new[] { "Privacidad", "Privacy" } },
        { "borrar_prueba",     new[] { "Borrar compras de prueba", "Reset test purchases" } },
        { "compras_borradas",  new[] { "Compras de prueba borradas", "Test purchases reset" } },

        // ---------- Anuncios y compras simulados ----------
        { "anuncio_prueba",    new[] { "ANUNCIO DE PRUEBA (simulado)", "TEST AD (simulated)" } },
        { "anuncio",           new[] { "Anuncio", "Ad" } },
        { "cerrar_x",          new[] { "Cerrar  X", "Close  X" } },
        { "termina_en",        new[] { "Termina en {0} s", "Ends in {0} s" } },
        { "listo",             new[] { "Listo", "Done" } },
        { "comprar",           new[] { "Comprar", "Buy" } },
        { "comprar_simulado",  new[] { "Comprar (simulado)", "Buy (simulated)" } },
        { "cancelar",          new[] { "Cancelar", "Cancel" } },
        { "ver_completo",      new[] { "Hay que ver el anuncio completo", "You need to watch the whole ad" } },
        { "duplicar_gratis",   new[] { "Duplicar: +{0} estrellas", "Double: +{0} stars" } },
        { "reclamar_x2_gratis",new[] { "Reclamar x2", "Claim x2" } },
        { "anuncio_no_listo",  new[] { "El anuncio aún no está listo. Intenta en unos segundos", "The ad isn't ready yet. Try again in a few seconds" } },
        { "tienda_no_lista",   new[] { "La tienda no está disponible. Revisa tu conexión", "The store isn't available. Check your connection" } },
        { "compra_no_completada", new[] { "La compra no se completó", "The purchase wasn't completed" } },
        { "anuncio_revivir",   new[] { "Mira el anuncio completo para revivir", "Watch the whole ad to revive" } },
        { "anuncio_duplicar",  new[] { "Mira el anuncio completo para duplicar tus estrellas", "Watch the whole ad to double your stars" } },
        { "anuncio_gratis",    new[] { "Mira el anuncio completo y gana {0} estrellas", "Watch the whole ad and earn {0} stars" } },
        { "anuncio_premio",    new[] { "Mira el anuncio completo para duplicar tu premio", "Watch the whole ad to double your reward" } },

        // ---------- Tutorial ----------
        { "tut_1",             new[] { "Toca para saltar.\nToque rápido = brinco bajito,\ndéjalo presionado = brinco alto", "Tap to jump.\nQuick tap = small hop,\nhold it = big jump" } },
        { "tut_2",             new[] { "Toca otra vez en el aire\npara un doble salto", "Tap again in the air\nfor a double jump" } },
        { "tut_3",             new[] { "Esquiva picos, cajas y nubes gruñonas.\n¡Cada nivel va más rápido!", "Dodge spikes, boxes and grumpy clouds.\nEvery level gets faster!" } },
        { "tut_4",             new[] { "Junta estrellas para desbloquear\npersonajes con poderes", "Collect stars to unlock\ncharacters with powers" } },
        { "tut_5",             new[] { "Botón II: pausa.\nSi chocas, revive y sigue en tu nivel", "II button: pause.\nIf you crash, revive and keep your level" } },
        { "siguiente",         new[] { "Siguiente", "Next" } },
        { "a_jugar",           new[] { "¡A jugar!", "Let's play!" } },
        { "saltar_tutorial",   new[] { "Saltar tutorial", "Skip tutorial" } },

        // ---------- Premio diario ----------
        { "premio_titulo",     new[] { "Premio diario", "Daily reward" } },
        { "dia_n",             new[] { "Día {0}", "Day {0}" } },
        { "premio_explica",    new[] { "Entra cada día por tu premio.\nSi faltas un día, vuelves al día 1", "Come back every day for a reward.\nMiss a day and you start over" } },
        { "reclamar",          new[] { "Reclamar +{0}", "Claim +{0}" } },
        { "reclamar_x2",       new[] { "Reclamar x2 · ver anuncio", "Claim x2 · watch ad" } },
        { "vuelve_manana",     new[] { "Vuelve mañana por tu siguiente premio", "Come back tomorrow for your next reward" } },
        { "gran_premio",       new[] { "¡Gran premio!", "Big prize!" } },
        { "hoy",               new[] { "¡Hoy!", "Today!" } },
    };

    static string T(string clave)
    {
        if (TEXTOS.TryGetValue(clave, out var v)) return v[ingles ? 1 : 0];
        Debug.LogWarning("Falta el texto: " + clave);
        return clave;
    }

    static string T(string clave, params object[] valores) => string.Format(T(clave), valores);

    string NombreSkin(Skin s) => T("skin_" + s.id);
    string PoderSkin(Skin s) => s.poder == "" ? "" : T("poder_" + s.id);

    // Primera vez: el idioma del celular. Después: lo que el jugador eligió.
    void ElegirIdioma()
    {
        if (datos.idioma == "es") ingles = false;
        else if (datos.idioma == "en") ingles = true;
        else ingles = Application.systemLanguage != SystemLanguage.Spanish;
    }

    void CambiarIdioma()
    {
        ingles = !ingles;
        datos.idioma = ingles ? "en" : "es";
        datos.Guardar();
        Evento("idioma_cambiado", ("idioma", datos.idioma));
        ReconstruirInterfaz();
    }
}
