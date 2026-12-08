using System.Collections.Concurrent;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using GoogleMobileAds.Api;
using GoogleMobileAds.Ump.Api;
using UnityEngine.Purchasing;
using Unity.Services.Core;

// =====================================================================
//  SALTO ARCOÍRIS: MONETIZACIÓN (anuncios y compras dentro de la app)
//
//   1. ANUNCIOS CON RECOMPENSA (el jugador decide si los ve):
//      revivir, duplicar el premio diario, duplicar estrellas, +30 estrellas (máx. 5 al día)
//   2. INTERSTICIAL: 1 cada 3 partidas, solo al tocar "Reiniciar" (nunca a media partida)
//   3. COMPRAS (Google Play Billing vía Unity IAP 5):
//      quitar anuncios, paquetes de estrellas y personajes exclusivos
//
//  INTERRUPTORES (arriba de la clase):
//   - MODO_PRUEBA = true  -> todo simulado, sin AdMob ni Google Play (como antes).
//   - MODO_PRUEBA = false -> AdMob y compras reales.
//   - ANUNCIOS_DE_PRUEBA = true -> se usan los anuncios de prueba oficiales de Google.
//       Déjalo en true durante TODAS las pruebas (interna y cerrada).
//       Cámbialo a false SOLO en la versión que mandes a producción.
//       Nunca toques tus propios anuncios reales: AdMob puede suspender tu cuenta.
//
//  Requiere instalar en Unity: "Google Mobile Ads for Unity" y "In-App Purchasing".
//  El ID de la app de AdMob va en Assets > Google Mobile Ads > Settings.
// =====================================================================
public partial class Juego
{
    const bool MODO_PRUEBA = false;
    const bool ANUNCIOS_DE_PRUEBA = true;

    // IDs de AdMob de Salto Arcoíris (app: ca-app-pub-7081071264893874~7232296094)
    const string ADMOB_INTERSTICIAL = "ca-app-pub-7081071264893874/7084297293";
    const string ADMOB_RECOMPENSA   = "ca-app-pub-7081071264893874/6748633250";
    // IDs de prueba oficiales de Google para Android (siempre muestran anuncios de prueba)
    const string PRUEBA_INTERSTICIAL = "ca-app-pub-3940256099942544/1033173712";
    const string PRUEBA_RECOMPENSA   = "ca-app-pub-3940256099942544/5224354917";
    static string IdIntersticial => ANUNCIOS_DE_PRUEBA ? PRUEBA_INTERSTICIAL : ADMOB_INTERSTICIAL;
    static string IdRecompensa   => ANUNCIOS_DE_PRUEBA ? PRUEBA_RECOMPENSA   : ADMOB_RECOMPENSA;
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

    // ---------------- ANUNCIOS REALES (AdMob) ----------------
    bool anunciosIniciados, anunciosListos, cargandoIntersticial, cargandoRecompensa;
    InterstitialAd intersticial;
    RewardedAd recompensado;

    void IniciarAnuncios()
    {
        if (anunciosIniciados) return;
        anunciosIniciados = true;
        MobileAds.Initialize(estadoInicio => EnHiloPrincipal(() =>
        {
            anunciosListos = true;
            CargarIntersticial();
            CargarRecompensa();
        }));
    }

    void CargarIntersticial()
    {
        if (!anunciosListos || datos.sinAnuncios || cargandoIntersticial) return;
        if (intersticial != null && intersticial.CanShowAd()) return;
        cargandoIntersticial = true;
        InterstitialAd.Load(IdIntersticial, new AdRequest(), (ad, error) => EnHiloPrincipal(() =>
        {
            cargandoIntersticial = false;
            if (error != null || ad == null) { Debug.LogWarning("[Anuncios] El intersticial no cargó: " + error); return; }
            if (intersticial != null) intersticial.Destroy();
            intersticial = ad;
        }));
    }

    void CargarRecompensa()
    {
        if (!anunciosListos || cargandoRecompensa) return;
        if (recompensado != null && recompensado.CanShowAd()) return;
        cargandoRecompensa = true;
        RewardedAd.Load(IdRecompensa, new AdRequest(), (ad, error) => EnHiloPrincipal(() =>
        {
            cargandoRecompensa = false;
            if (error != null || ad == null) { Debug.LogWarning("[Anuncios] El recompensado no cargó: " + error); return; }
            if (recompensado != null) recompensado.Destroy();
            recompensado = ad;
        }));
    }

    void MostrarIntersticialReal(System.Action luego)
    {
        if (intersticial == null || !intersticial.CanShowAd())
        {
            CargarIntersticial();
            luego();   // no hay anuncio listo: nunca dejamos al jugador esperando
            return;
        }
        var ad = intersticial; intersticial = null;
        bool terminado = false;
        System.Action fin = () => EnHiloPrincipal(() =>
        {
            if (terminado) return;
            terminado = true;
            ad.Destroy();
            CargarIntersticial();
            luego();
        });
        ad.OnAdFullScreenContentClosed += () => fin();
        ad.OnAdFullScreenContentFailed += errorAd => fin();
        ad.Show();
    }

    void MostrarRecompensaReal(System.Action<bool> alTerminar)
    {
        if (recompensado == null || !recompensado.CanShowAd())
        {
            CargarRecompensa();
            Aviso(T("anuncio_no_listo"));
            return;
        }
        var ad = recompensado; recompensado = null;
        bool gano = false, terminado = false;
        System.Action fin = () => EnHiloPrincipal(() =>
        {
            if (terminado) return;
            terminado = true;
            ad.Destroy();
            CargarRecompensa();
            alTerminar(gano);
        });
        ad.OnAdFullScreenContentClosed += () => fin();
        ad.OnAdFullScreenContentFailed += errorAd => fin();
        ad.Show(premio => { gano = true; });
    }

    string NombreProducto(Producto p) => T("prod_" + p.id);   // nombre en el idioma del jugador

    Producto BuscarProducto(string id)
    {
        foreach (var p in PRODUCTOS) if (p.id == id) return p;
        return null;
    }

    // Precio en la moneda del jugador (lo da Google Play). Mientras no llega, el de referencia.
    string PrecioDe(string id)
    {
        if (!MODO_PRUEBA && !Application.isEditor && productosTienda.TryGetValue(id, out var real) && real.metadata != null &&
            !string.IsNullOrEmpty(real.metadata.localizedPriceString))
            return real.metadata.localizedPriceString;
        var p = BuscarProducto(id);
        return p != null ? p.precio : "";
    }

    // Botones que muestran un precio: se repintan cuando Google Play manda los precios reales
    class EtiquetaPrecio { public Text texto; public System.Func<string> valor; }
    readonly List<EtiquetaPrecio> etiquetasPrecio = new List<EtiquetaPrecio>();
    Button ConPrecio(Button b, System.Func<string> valor)
    {
        etiquetasPrecio.Add(new EtiquetaPrecio { texto = b.GetComponentInChildren<Text>(), valor = valor });
        return b;
    }
    void RepintarPrecios()
    {
        foreach (var e in etiquetasPrecio) if (e.texto != null) e.texto.text = e.valor();
        if (paneles.TryGetValue("tienda", out var t) && t.activeSelf) PintarTienda();
    }

    // ---------------- ARRANQUE ----------------

    // Los SDK avisan desde otros hilos; Unity solo deja tocar la pantalla desde el principal
    readonly ConcurrentQueue<System.Action> pendientesPrincipal = new ConcurrentQueue<System.Action>();
    void EnHiloPrincipal(System.Action a) => pendientesPrincipal.Enqueue(a);
    void EjecutarPendientes()
    {
        while (pendientesPrincipal.TryDequeue(out var a))
        {
            try { a(); } catch (System.Exception e) { Debug.LogException(e); }
        }
    }

    // Se llama una vez al final de Start()
    void IniciarMonetizacion()
    {
        if (MODO_PRUEBA) return;
        IniciarCompras();

        // Consentimiento (UMP de Google): pregunta solo a quien la ley lo exige
        ConsentInformation.Update(new ConsentRequestParameters(), error => EnHiloPrincipal(() =>
        {
            if (error != null) Debug.LogWarning("[Anuncios] Consentimiento: " + error.Message);
            ConsentForm.LoadAndShowConsentFormIfRequired(errorForm => EnHiloPrincipal(() =>
            {
                if (errorForm != null) Debug.LogWarning("[Anuncios] Formulario: " + errorForm.Message);
                if (ConsentInformation.CanRequestAds()) IniciarAnuncios();
            }));
        }));
        // Si ya dio su consentimiento en otra sesión, no hay que esperar
        if (ConsentInformation.CanRequestAds()) IniciarAnuncios();
    }

    // ---------------- ANUNCIOS ----------------

    // Llama a alTerminar(true) solo si el jugador vio el anuncio completo
    void VerAnuncioRecompensado(string titulo, System.Action<bool> alTerminar)
    {
        // Quien pagó "Quitar anuncios" recibe la recompensa al instante, sin ningún anuncio
        if (datos.sinAnuncios) { alTerminar(true); return; }
        System.Action<bool> conEvento = completo =>
        {
            if (completo) Evento("anuncio_visto", ("tipo", "recompensa"));
            alTerminar(completo);
        };
        if (MODO_PRUEBA) MostrarAnuncio(titulo, conEvento);
        else MostrarRecompensaReal(conEvento);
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

        Evento("anuncio_visto", ("tipo", "intersticial"));
        if (MODO_PRUEBA) MostrarAnuncio(T("anuncio"), _ => luego(), 3);
        else MostrarIntersticialReal(luego);
    }

    int AnunciosGratisRestantes()
    {
        string hoy = System.DateTime.Now.ToString("yyyy-MM-dd");
        if (datos.diaAnuncios != hoy) { datos.diaAnuncios = hoy; datos.anunciosHoy = 0; }
        return Mathf.Max(0, ANUNCIOS_GRATIS_DIA - datos.anunciosHoy);
    }

    void VerAnuncioGratis()
    {
        if (datos.sinAnuncios || AnunciosGratisRestantes() <= 0) return;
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

        Evento("compra_iniciada", ("producto", id));
        if (MODO_PRUEBA)
        {
            Confirmar(NombreProducto(p), Descripcion(p), PrecioDe(id), ok =>
            {
                if (ok) Entregar(id);
                resultado?.Invoke(ok);
            });
            return;
        }
        if (tienda == null || !productosTienda.TryGetValue(id, out var producto))
        {
            Aviso(T("tienda_no_lista"));
            resultado?.Invoke(false);
            return;
        }
        alTerminarCompra = resultado;
        tienda.PurchaseProduct(producto);   // Google Play muestra su propia ventana de pago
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

    // Igual que Entregar, pero sin aviso ni sonido: para compras permanentes que Google
    // devuelve al abrir el juego (reinstalación, otro celular con la misma cuenta)
    void Restaurar(string id)
    {
        var p = BuscarProducto(id);
        if (p == null || p.consumible) return;
        if (id == ID_SIN_ANUNCIOS) datos.sinAnuncios = true;
        else if (id.StartsWith("skin_"))
        {
            string skin = id.Substring(5);
            if (!datos.skins.Contains(skin)) datos.skins.Add(skin);
        }
        datos.Guardar();
    }

    // ---------------- COMPRAS REALES (Unity IAP 5 + Google Play) ----------------
    // No hay botón de "Restaurar compras": en Android, Google Play devuelve solas las compras
    // permanentes al iniciar (llegan por OnPurchasesFetched). En iPhone sí haría falta.
    StoreController tienda;
    readonly Dictionary<string, Product> productosTienda = new Dictionary<string, Product>();
    System.Action<bool> alTerminarCompra;

    async void IniciarCompras()
    {
        try
        {
            await UnityServices.InitializeAsync();
            tienda = UnityIAPServices.StoreController();
            // Suscribirse a los eventos ANTES de conectar
            tienda.OnPurchasePending += CompraPendiente;
            tienda.OnPurchaseFailed += CompraFallida;
            tienda.OnProductsFetched += ProductosRecibidos;
            tienda.OnPurchasesFetched += ComprasAnteriores;
            await tienda.Connect();

            var lista = new List<ProductDefinition>();
            foreach (var p in PRODUCTOS)
                lista.Add(new ProductDefinition(p.id, p.consumible ? ProductType.Consumable : ProductType.NonConsumable));
            tienda.FetchProducts(lista);
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[Compras] No se pudo conectar con Google Play: " + e.Message);
        }
    }

    void ProductosRecibidos(List<Product> productos)
    {
        foreach (var pr in productos) productosTienda[pr.definition.id] = pr;
        RepintarPrecios();
        tienda.FetchPurchases();   // trae las compras que el jugador ya tenía
    }

    void ComprasAnteriores(Orders pedidos)
    {
        foreach (var pedido in pedidos.ConfirmedOrders)
            foreach (var info in pedido.Info.PurchasedProductInfo)
                Restaurar(info.productId);
        RepintarPrecios();
    }

    // Google confirmó el pago: entregar y avisar a Google que ya se entregó
    void CompraPendiente(PendingOrder pedido)
    {
        foreach (var info in pedido.Info.PurchasedProductInfo) Entregar(info.productId);
        tienda.ConfirmPurchase(pedido);
        var f = alTerminarCompra; alTerminarCompra = null;
        f?.Invoke(true);
        RepintarPrecios();
    }

    void CompraFallida(FailedOrder pedido)
    {
        Debug.Log("[Compras] La compra no se completó (cancelada o rechazada por Google Play)");
        Aviso(T("compra_no_completada"));
        var f = alTerminarCompra; alTerminarCompra = null;
        f?.Invoke(false);
    }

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
