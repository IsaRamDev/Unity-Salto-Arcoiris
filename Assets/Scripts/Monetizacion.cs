using UnityEngine;

// =====================================================================
//  SALTO ARCOÍRIS: MONETIZACIÓN (anuncios y compras dentro de la app)
//
//  El modelo es el típico de los juegos casuales en Play Store:
//
//   1. ANUNCIOS CON RECOMPENSA (el jugador decide si los ve; son los que más pagan):
//      - Revivir después de chocar (cada vez que chocas)
//      - Duplicar el premio diario
//      - Duplicar las estrellas de la partida
//      - +30 estrellas gratis en la tienda (máximo 5 al día)
//
//   2. ANUNCIO DE PANTALLA COMPLETA ("intersticial"):
//      - 1 cada 3 partidas, solo al tocar "Reiniciar" (nunca a media partida)
//        Si quieres que salga SIEMPRE, cambia PARTIDAS_ENTRE_INTERSTICIALES a 1
//
//   3. COMPRAS CON DINERO REAL (Google Play Billing):
//      - Quitar anuncios: se acaban los intersticiales y "revivir" es gratis
//      - Paquetes de estrellas (para desbloquear personajes más rápido)
//      - Personajes exclusivos que no se consiguen con estrellas
//
//  AHORA TODO ESTÁ SIMULADO (MODO_PRUEBA = true). Para publicar hay que conectar:
//   - Anuncios: "Google Mobile Ads for Unity" (AdMob) o Unity LevelPlay
//   - Compras:  paquete "In App Purchasing" de Unity (com.unity.purchasing)
//  Solo hay que cambiar las funciones marcadas con  >>> CONECTAR AQUÍ <<<
//
//  Los precios de PRODUCTOS son solo para mostrar en modo prueba. Los precios
//  reales se ponen en Google Play Console, y con Unity IAP se muestra el precio
//  que Google da (ya en la moneda de cada país).
// =====================================================================
public partial class Juego
{
    const bool MODO_PRUEBA = true;
    const int PARTIDAS_ENTRE_INTERSTICIALES = 3;
    const int ESTRELLAS_POR_ANUNCIO = 30, ANUNCIOS_GRATIS_DIA = 5;

    const string ID_SIN_ANUNCIOS = "quitar_anuncios";

    class Producto
    {
        public string id, nombre, precio, etiqueta; public int estrellas; public bool consumible;
        public Producto(string i, string n, string p, int e, bool c, string et = null)
        { id = i; nombre = n; precio = p; estrellas = e; consumible = c; etiqueta = et; }
    }

    // Los mismos IDs se tienen que crear en Google Play Console > Monetizar > Productos
    static readonly Producto[] PRODUCTOS =
    {
        new Producto(ID_SIN_ANUNCIOS,  "Quitar anuncios",  "$49 MXN",  0,    false),
        new Producto("estrellas_500",  "500 estrellas",    "$19 MXN",  500,  true),
        new Producto("estrellas_1500", "1,500 estrellas",  "$45 MXN",  1500, true, "etiq_popular"),
        new Producto("estrellas_5000", "5,000 estrellas",  "$119 MXN", 5000, true, "etiq_mejor"),
        new Producto("skin_oro",       "Oro",              "$25 MXN",  0,    false),
        new Producto("skin_galaxia",   "Galaxia",          "$25 MXN",  0,    false),
    };

    int partidasDesdeIntersticial;

    string NombreProducto(Producto p) => T("prod_" + p.id);   // nombre en el idioma del jugador

    Producto BuscarProducto(string id)
    {
        foreach (var p in PRODUCTOS) if (p.id == id) return p;
        return null;
    }

    // >>> CONECTAR AQUÍ <<<  (con Unity IAP: producto.metadata.localizedPriceString)
    string PrecioDe(string id)
    {
        var p = BuscarProducto(id);
        return p != null ? p.precio : "";
    }

    // ---------------- ANUNCIOS ----------------

    // Llama a alTerminar(true) solo si el jugador vio el anuncio completo
    void VerAnuncioRecompensado(string titulo, System.Action<bool> alTerminar)
    {
        // >>> CONECTAR AQUÍ <<<  mostrar el anuncio recompensado real y, en su
        // evento "recompensa obtenida", llamar alTerminar(true); si lo cierra antes, alTerminar(false).
        MostrarAnuncio(titulo, completo =>
        {
            if (completo) Evento("anuncio_visto", ("tipo", "recompensa"));
            alTerminar(completo);
        });
    }

    // ¿El próximo "Reiniciar" mostrará anuncio? (para avisarlo en el botón)
    bool TocaIntersticial() => !datos.sinAnuncios && partidasDesdeIntersticial + 1 >= PARTIDAS_ENTRE_INTERSTICIALES;

    // Se llama al tocar "Reiniciar". Si toca anuncio, lo muestra y luego sigue.
    void IntersticialSiToca(System.Action luego)
    {
        bool toca = TocaIntersticial();
        partidasDesdeIntersticial++;
        if (!toca) { luego(); return; }
        partidasDesdeIntersticial = 0;

        // >>> CONECTAR AQUÍ <<<  mostrar el intersticial real y llamar luego() cuando se cierre
        // (o de inmediato si no hay anuncio cargado: nunca dejes al jugador esperando).
        Evento("anuncio_visto", ("tipo", "intersticial"));
        MostrarAnuncio(T("anuncio"), _ => luego(), 3);
    }

    int AnunciosGratisRestantes()
    {
        string hoy = System.DateTime.Now.ToString("yyyy-MM-dd");
        if (datos.diaAnuncios != hoy) { datos.diaAnuncios = hoy; datos.anunciosHoy = 0; }
        return Mathf.Max(0, ANUNCIOS_GRATIS_DIA - datos.anunciosHoy);
    }

    void VerAnuncioGratis()
    {
        if (AnunciosGratisRestantes() <= 0) return;
        VerAnuncioRecompensado(T("anuncio_gratis", ESTRELLAS_POR_ANUNCIO), completo =>
        {
            if (completo)
            {
                datos.anunciosHoy++;
                datos.estrellas += ESTRELLAS_POR_ANUNCIO;
                datos.Guardar();
                Sonar(Sonidos.Compra); Aviso(T("mas_estrellas", ESTRELLAS_POR_ANUNCIO));
            }
            else Aviso(T("ver_completo"));
            PintarTienda();
        });
    }

    // ---------------- COMPRAS ----------------

    void Comprar(string id, System.Action<bool> resultado)
    {
        var p = BuscarProducto(id);
        if (p == null) { resultado?.Invoke(false); return; }

        // >>> CONECTAR AQUÍ <<<  con Unity IAP: controlador.InitiatePurchase(id) y, cuando
        // Google confirme la compra (ProcessPurchase), llamar Entregar(id) y resultado(true).
        Evento("compra_iniciada", ("producto", id));
        Confirmar(NombreProducto(p), Descripcion(p), PrecioDe(id), ok =>
        {
            if (ok) Entregar(id);
            resultado?.Invoke(ok);
        });
    }

    string Descripcion(Producto p)
    {
        if (p.id == ID_SIN_ANUNCIOS) return T("desc_sin_anuncios");
        if (p.estrellas > 0) return T("desc_estrellas");
        foreach (var s in skins)
            if (s.producto == p.id) return T("desc_skin", PoderSkin(s));
        return "";
    }

    // Da al jugador lo que compró (también se usa al restaurar compras)
    void Entregar(string id)
    {
        var p = BuscarProducto(id);
        if (p == null) return;
        if (id == ID_SIN_ANUNCIOS) datos.sinAnuncios = true;
        else if (id.StartsWith("skin_"))
        {
            string skin = id.Substring(5);
            if (!datos.skins.Contains(skin)) datos.skins.Add(skin);
            datos.skin = skin;
        }
        else datos.estrellas += p.estrellas;
        datos.Guardar();
        Sonar(Sonidos.Compra);
        Aviso(T("gracias_compra"));
        Evento("compra", ("producto", id));
    }

    // No hay botón de "Restaurar compras": en Android, Google Play devuelve solas las compras
    // permanentes (quitar anuncios y personajes) cuando el jugador reinstala con su misma cuenta.
    // >>> CONECTAR AQUÍ <<<  con Unity IAP eso llega por ProcessPurchase al iniciar: ahí se llama Entregar(id).
    // (Solo si algún día lo publicas en iPhone, Apple sí exige un botón para restaurar.)

    // Solo en MODO_PRUEBA: deshace las compras simuladas para volver a probar la tienda
    void BorrarComprasPrueba()
    {
        datos.sinAnuncios = false;
        foreach (var s in skins)
            if (s.producto != null)
            {
                datos.skins.Remove(s.id);
                if (datos.skin == s.id) datos.skin = skins[0].id;
            }
        datos.Guardar();
        Aviso(T("compras_borradas"));
    }
}
