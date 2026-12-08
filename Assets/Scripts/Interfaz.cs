using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// =====================================================================
//  SALTO ARCOÍRIS: la interfaz (HUD, inicio, pausa, tienda, ajustes y
//  fin de partida). Todo se construye con código.
//
//  Pantallas (cada cosa en un solo lugar, sin vueltas):
//   Inicio  -> Jugar · Tienda · Ajustes
//   Jugando -> solo el botón II (pausa)
//   Pausa   -> Seguir · Reiniciar · Ajustes · Salir al inicio
//   Fin     -> Revivir (anuncio o estrellas) · x2 estrellas (anuncio) · Reiniciar · Inicio
//
//  Los anuncios y las compras están en Monetizacion.cs
//  Los textos (español / inglés) están en Idioma.cs
// =====================================================================
public partial class Juego
{
    Font fuente; bool fuentePropia;
    GameObject canvasGO;
    RectTransform raiz;
    Rect ultimaZonaSegura;
    int ultimoAncho, ultimoAlto;
    CanvasScaler escala;
    readonly Dictionary<string, GameObject> paneles = new Dictionary<string, GameObject>();
    string panelActual;

    // HUD (lo que se ve mientras juegas)
    GameObject hud, hudBotones;
    Button btnPausaHUD;
    Text txtPuntos, txtRecordHUD, txtEstrellasHUD, txtCuenta, txtCartel, txtAviso;
    CanvasGroup cartelCG; float cartelT;
    GameObject avisoGO; Coroutine avisoCo;
    int ultimoPuntos = -1, ultimoRecord = -1, ultimoEstrellas = -1, ultimoNivel = -1;

    // Paneles
    Text txtInicioDatos, txtPausaRecord;
    Text txtFinPuntos, txtFinRecord, txtFinGanadas;
    Button btnRevivirAnuncio, btnRevivirEstrellas, btnDuplicar, btnFinSinAnuncios, btnDeNuevo;
    Text txtExplicaRevivir;
    Image fondoRevivirEstrellas; Text letraRevivirEstrellas;

    // Estrellas: contadores grandes, barra de "próximo personaje" y animaciones
    readonly List<Text> monederos = new List<Text>();
    Text txtProxInicio, txtProxFin; RectTransform barraInicio, barraFin;
    RectTransform iconoEstrellaHUD; float saltoIcono;
    Coroutine conteoCo;
    string volverAjustes = "inicio";

    // Tienda
    Text txtYaSinAnuncios, txtExplicaSinAnuncios;
    GameObject tabPersonajes, tabEstrellas;
    Image fondoTabPersonajes, fondoTabEstrellas;
    Text letraTabPersonajes, letraTabEstrellas;
    Button btnSinAnuncios, btnAnuncioGratis;
    readonly List<Image> celdasSkin = new List<Image>();
    readonly List<Image> bolasSkin = new List<Image>();
    readonly List<Text> botonesSkin = new List<Text>();
    readonly List<Image> fondosBotonSkin = new List<Image>();
    readonly List<Image> brillosSkin = new List<Image>();

    // Ajustes
    readonly List<Text> textosAjustes = new List<Text>();
    readonly List<Image> fondosAjustes = new List<Image>();
    static readonly string[] NOMBRES_AJUSTES = { "efectos", "musica", "vibracion" };   // claves de Idioma.cs

    GameObject anuncioGO, confirmarGO;
    Text txtAnuncioTitulo, txtAnuncioCuenta, txtConfTitulo, txtConfTexto, txtConfPrecio;
    Button btnCerrarAnuncio;
    System.Action<bool> alTerminarAnuncio, alConfirmar;
    bool anuncioCompleto;

    static readonly Color FONDO_PANEL = new Color(0.23f, 0.05f, 0.25f, 0.82f);

    // =================================================================
    //  CONSTRUCCIÓN
    // =================================================================
    void CrearInterfaz()
    {
        // Letra del juego: Lilita One (Assets/Resources/Fuentes, licencia libre OFL). Si falta, la de Unity.
        fuente = Resources.Load<Font>("Fuentes/LilitaOne-Regular");
        fuentePropia = fuente != null;
        if (!fuentePropia) fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        if (FindFirstObjectByType<EventSystem>() == null)
        {
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
            es.AddComponent<StandaloneInputModule>();
#endif
        }

        var cgo = new GameObject("Interfaz");
        canvasGO = cgo;
        var canvas = cgo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        escala = cgo.AddComponent<CanvasScaler>();
        escala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escala.referenceResolution = new Vector2(1080, 1920);
        escala.matchWidthOrHeight = 0.5f;
        cgo.AddComponent<GraphicRaycaster>();

        raiz = NuevoRT("ZonaSegura", cgo.transform);   // evita el "notch" de la cámara
        Estirar(raiz);
        AplicarZonaSegura();

        // El orden importa: lo que se crea después queda encima
        CrearPanelInicio();
        CrearPanelFin();
        CrearHUD();
        CrearPanelPausa();
        CrearPanelTienda();
        CrearPanelAjustes();
        CrearPanelPrivacidad();
        CrearPanelTutorial();
        CrearPanelPremio();
        CrearAnuncio();
        CrearConfirmar();
        CrearAviso();
    }

    void CrearHUD()
    {
        var r = NuevoRT("HUD", raiz); Estirar(r);
        hud = r.gameObject;

        txtPuntos = Txt(r, "0", 100, Color.white, TextAnchor.UpperLeft, OSCURO);
        Colocar(txtPuntos.rectTransform, new Vector2(0, 1), new Vector2(40, -24), new Vector2(520, 120));
        txtRecordHUD = Txt(r, "", 40, Color.white, TextAnchor.UpperLeft, OSCURO);
        Colocar(txtRecordHUD.rectTransform, new Vector2(0, 1), new Vector2(44, -144), new Vector2(720, 60));

        // Mientras juegas solo hay un botón: pausa. Todo lo demás está dentro de la pausa.
        var fila = NuevoRT("BotonesHUD", r);
        Colocar(fila, new Vector2(1, 1), new Vector2(-30, -30), new Vector2(130, 120));
        hudBotones = fila.gameObject;
        btnPausaHUD = Btn(fila, "II", Color.white, OSCURO, Pausar, 130, 120, 48);
        Estirar((RectTransform)btnPausaHUD.transform);

        // Contador de estrellas de esta partida
        var est = NuevoRT("Estrellas", r);
        Colocar(est, new Vector2(1, 1), new Vector2(-30, -170), new Vector2(320, 80));
        var icono = NuevoRT("Icono", est);
        icono.anchorMin = icono.anchorMax = icono.pivot = new Vector2(1, 0.5f);
        icono.sizeDelta = new Vector2(76, 76);
        var img = icono.gameObject.AddComponent<Image>(); img.sprite = Dibujos.Estrella; img.color = AMARILLO; img.raycastTarget = false;
        iconoEstrellaHUD = icono;
        txtEstrellasHUD = Txt(est, "0", 56, Color.white, TextAnchor.MiddleRight, OSCURO);
        Estirar(txtEstrellasHUD.rectTransform); txtEstrellasHUD.rectTransform.offsetMax = new Vector2(-90, 0);

        // Cartel de cambio de nivel y cuenta regresiva
        txtCartel = Txt(r, "", 90, Color.white, TextAnchor.MiddleCenter, OSCURO);
        Colocar(txtCartel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 380), new Vector2(1000, 260));
        cartelCG = txtCartel.gameObject.AddComponent<CanvasGroup>(); cartelCG.alpha = 0f;
        // Pistas de la primera partida
        txtPista = Txt(r, "", 80, Color.white, TextAnchor.MiddleCenter, OSCURO);
        Colocar(txtPista.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 120), new Vector2(1000, 200));
        txtPista.gameObject.SetActive(false);
        txtCuenta = Txt(r, "3", 260, AMARILLO, TextAnchor.MiddleCenter, OSCURO);
        Colocar(txtCuenta.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 150), new Vector2(600, 400));
        txtCuenta.gameObject.SetActive(false);
    }

    void CrearPanelInicio()
    {
        var c = Panel("inicio", new Color(0.23f, 0.05f, 0.25f, 0.45f));
        var titulo = TxtCol(c, T("titulo"), 150, AMARILLO, 360);
        var o = titulo.gameObject.AddComponent<Outline>(); o.effectColor = ROSA; o.effectDistance = new Vector2(8, -8);
        txtInicioDatos = TxtCol(c, "", 44, Color.white, 70);
        barraInicio = Progreso(c, out txtProxInicio);
        Btn(c, T("jugar"), AMARILLO, OSCURO, JugarDesdeInicio);
        Btn(c, T("tienda"), MENTA, VERDE_OSCURO, AbrirTienda);
        Btn(c, T("ajustes"), Color.white, ROSA, () => AbrirAjustes("inicio"));

        // Tus estrellas, siempre visibles arriba
        var m = Monedero(c.parent, 72);
        Colocar(m, new Vector2(0.5f, 1), new Vector2(0, -40), new Vector2(440, 120));

        // Regalo del premio diario, arriba a la izquierda
        CrearIconoPremio((RectTransform)c.parent);
    }

    void CrearPanelFin()
    {
        var c = Panel("fin", FONDO_PANEL);
        c.GetComponent<VerticalLayoutGroup>().spacing = 22;
        TxtCol(c, T("chocaste"), 96, Color.white, 110);
        txtFinPuntos = TxtCol(c, "0", 150, AMARILLO, 160);
        txtFinRecord = TxtCol(c, "", 44, Color.white, 56);

        // "+12 estrellas" con su ícono
        var fila = NuevoRT("Ganadas", c);
        var fle = fila.gameObject.AddComponent<LayoutElement>(); fle.preferredWidth = 880; fle.preferredHeight = 80;
        var h = Fila(fila, 14);
        var ic = NuevoRT("Icono", fila);
        var icle = ic.gameObject.AddComponent<LayoutElement>(); icle.preferredWidth = 70; icle.preferredHeight = 70;
        var icimg = ic.gameObject.AddComponent<Image>(); icimg.sprite = Dibujos.Estrella; icimg.color = AMARILLO; icimg.raycastTarget = false;
        txtFinGanadas = Txt(fila, "", 56, AMARILLO);
        barraFin = Progreso(c, out txtProxFin);

        // Revivir: siempre disponible, con anuncio o con estrellas
        txtExplicaRevivir = TxtCol(c, "", 36, new Color(1, 1, 1, 0.85f), 50);
        var filaR = NuevoRT("Revivir", c);
        var rle = filaR.gameObject.AddComponent<LayoutElement>(); rle.preferredWidth = 880; rle.preferredHeight = 150;
        Fila(filaR, 20);
        btnRevivirAnuncio = Btn(filaR, "", MENTA, VERDE_OSCURO, RevivirConAnuncio, 430, 150, 42);
        btnRevivirEstrellas = Btn(filaR, "", AMARILLO, OSCURO, RevivirConEstrellas, 430, 150, 42);
        fondoRevivirEstrellas = btnRevivirEstrellas.GetComponent<Image>();
        letraRevivirEstrellas = btnRevivirEstrellas.GetComponentInChildren<Text>();

        btnDuplicar = Btn(c, "", Color.white, ROSA, Duplicar, 720, 120, 46);
        // Reiniciar (desde el nivel 1): en rosa para que no se confunda con revivir
        btnDeNuevo = Btn(c, T("reiniciar"), ROSA, Color.white, JugarOtraVez);
        btnFinSinAnuncios = ConPrecio(Enlace(c, T("quitar_precio", PrecioDe(ID_SIN_ANUNCIOS)), () => Comprar(ID_SIN_ANUNCIOS, ok => PintarBotonesFin())),
            () => T("quitar_precio", PrecioDe(ID_SIN_ANUNCIOS))); Enlace(c, T("inicio"), IrAlInicio);
    }

    void CrearPanelPausa()
    {
        var c = Panel("pausa", FONDO_PANEL);
        TxtCol(c, T("pausa"), 110, Color.white, 140);
        txtPausaRecord = TxtCol(c, "", 48, AMARILLO, 70);
        Btn(c, T("seguir"), AMARILLO, OSCURO, Seguir);
        Btn(c, T("reiniciar"), MENTA, VERDE_OSCURO, Empezar);
        Btn(c, T("ajustes"), Color.white, ROSA, () => AbrirAjustes("pausa"));
        Enlace(c, T("salir_inicio"), IrAlInicio);
    }

    void CrearPanelTienda()
    {
        var c = Panel("tienda", FONDO_PANEL);
        c.GetComponent<VerticalLayoutGroup>().spacing = 24;
        TxtCol(c, T("tienda"), 100, Color.white, 110);
        var mon = Monedero(c, 60);
        var mle = mon.gameObject.AddComponent<LayoutElement>(); mle.preferredWidth = 400; mle.preferredHeight = 96;

        // Pestañas
        var fila = NuevoRT("Pestanas", c);
        var fle = fila.gameObject.AddComponent<LayoutElement>(); fle.preferredWidth = 880; fle.preferredHeight = 110;
        var h = fila.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.childAlignment = TextAnchor.MiddleCenter; h.spacing = 20;
        h.childControlWidth = true; h.childControlHeight = true;
        h.childForceExpandWidth = false; h.childForceExpandHeight = false;
        var b1 = Btn(fila, T("personajes"), AMARILLO, OSCURO, () => CambiarPestana(true), 420, 110, 46);
        var b2 = Btn(fila, T("estrellas"), AMARILLO, OSCURO, () => CambiarPestana(false), 420, 110, 46);
        fondoTabPersonajes = b1.GetComponent<Image>(); letraTabPersonajes = b1.GetComponentInChildren<Text>();
        fondoTabEstrellas = b2.GetComponent<Image>(); letraTabEstrellas = b2.GetComponentInChildren<Text>();

        // --- Pestaña Personajes ---
        var grid = Contenedor(c, "Personajes", 1040);
        tabPersonajes = grid.gameObject;
        var g = grid.gameObject.AddComponent<GridLayoutGroup>();
        g.cellSize = new Vector2(280, 333); g.spacing = new Vector2(20, 20);
        g.constraint = GridLayoutGroup.Constraint.FixedColumnCount; g.constraintCount = 3;
        g.childAlignment = TextAnchor.UpperCenter;

        for (int i = 0; i < skins.Length; i++)
        {
            int idx = i;
            var celda = NuevoRT("Celda", grid);
            var fondo = celda.gameObject.AddComponent<Image>();
            fondo.sprite = Dibujos.Boton; fondo.type = Image.Type.Sliced; fondo.color = new Color(1, 1, 1, 0.12f);
            var v = celda.gameObject.AddComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset(12, 12, 10, 12); v.spacing = 4; v.childAlignment = TextAnchor.UpperCenter;
            v.childControlWidth = true; v.childControlHeight = true; v.childForceExpandWidth = false; v.childForceExpandHeight = false;

            var mini = Miniatura(celda, skins[i], 130, out Image brilloMini);

            var nombre = Txt(celda, NombreSkin(skins[i]), 38, Color.white);
            var nle = nombre.gameObject.AddComponent<LayoutElement>(); nle.preferredWidth = 250; nle.preferredHeight = 46;
            var poder = Txt(celda, PoderSkin(skins[i]), 28, MENTA);
            var ple = poder.gameObject.AddComponent<LayoutElement>(); ple.preferredWidth = 250; ple.preferredHeight = 34;

            var b = Btn(celda, "", AMARILLO, OSCURO, () => TocarSkin(idx), 250, 84, 34);
            celdasSkin.Add(fondo); bolasSkin.Add(mini); brillosSkin.Add(brilloMini);
            botonesSkin.Add(b.GetComponentInChildren<Text>()); fondosBotonSkin.Add(b.GetComponent<Image>());
        }

        // --- Pestaña Estrellas ---
        var col = Contenedor(c, "Estrellas", 1040);
        tabEstrellas = col.gameObject;
        var vl = col.gameObject.AddComponent<VerticalLayoutGroup>();
        vl.childAlignment = TextAnchor.UpperCenter; vl.spacing = 22;
        vl.childControlWidth = true; vl.childControlHeight = true;
        vl.childForceExpandWidth = false; vl.childForceExpandHeight = false;

        // Las estrellas solo sirven para desbloquear personajes (no son vidas)
        TxtCol(col, T("estrellas_sirven"), 36, new Color(1, 1, 1, 0.85f), 50);
        btnAnuncioGratis = Btn(col, "", MENTA, VERDE_OSCURO, VerAnuncioGratis, 800, 130, 44);
        foreach (var p in PRODUCTOS)
        {
            if (p.estrellas <= 0) continue;
            string id = p.id; var prod = p;
            System.Func<string> texto = () => NombreProducto(prod) + " · " + PrecioDe(prod.id) + (prod.etiqueta != null ? "\n" + T(prod.etiqueta) : "");
            ConPrecio(Btn(col, texto(), AMARILLO, OSCURO, () => Comprar(id, ok => PintarTienda()), 800, 120, 42), texto);
        }
        TxtCol(col, T("pago_unico"), 36, new Color(1, 1, 1, 0.85f), 50);
        btnSinAnuncios = ConPrecio(Btn(col, T("quitar_precio", PrecioDe(ID_SIN_ANUNCIOS)), Color.white, ROSA,
            () => Comprar(ID_SIN_ANUNCIOS, ok => PintarTienda()), 800, 120, 44),
            () => T("quitar_precio", PrecioDe(ID_SIN_ANUNCIOS)));
        txtExplicaSinAnuncios = TxtCol(col, T("sin_anuncios_exp"), 34, new Color(1, 1, 1, 0.85f), 90);
        txtYaSinAnuncios = TxtCol(col, T("ya_sin_anuncios"), 40, MENTA, 120);

        Btn(c, T("cerrar"), AMARILLO, OSCURO, () => Volver("inicio"));
    }

    void CrearPanelAjustes()
    {
        var c = Panel("ajustes", FONDO_PANEL);
        c.GetComponent<VerticalLayoutGroup>().spacing = 24;
        TxtCol(c, T("ajustes"), 110, Color.white, 140);
        for (int i = 0; i < NOMBRES_AJUSTES.Length; i++)
        {
            int idx = i;
            var b = Btn(c, "", Color.white, OSCURO, () => CambiarAjuste(idx));
            textosAjustes.Add(b.GetComponentInChildren<Text>());
            fondosAjustes.Add(b.GetComponent<Image>());
        }
        Btn(c, T("idioma_boton"), MENTA, VERDE_OSCURO, CambiarIdioma);
        Enlace(c, T("como_jugar"), () => AbrirTutorial(false));
        Enlace(c, T("privacidad_enlace"), AbrirPrivacidad);
        if (MODO_PRUEBA) Enlace(c, T("borrar_prueba"), BorrarComprasPrueba);
        Btn(c, T("cerrar"), AMARILLO, OSCURO, () => Volver(volverAjustes));
    }

    void CrearAnuncio()
    {
        var c = Panel("anuncio", new Color(0.07f, 0.54f, 0.7f, 0.97f), false);
        anuncioGO = c.parent.gameObject;
        TxtCol(c, MODO_PRUEBA ? T("anuncio_prueba") : "", 36, new Color(1, 1, 1, 0.85f), 60);
        txtAnuncioTitulo = TxtCol(c, "", 72, Color.white, 220);
        txtAnuncioCuenta = TxtCol(c, "", 48, Color.white, 70);
        btnCerrarAnuncio = Btn(c, T("cerrar_x"), Color.white, ROSA, CerrarAnuncio);
    }

    void CrearConfirmar()
    {
        var c = Panel("confirmar", new Color(0.23f, 0.05f, 0.25f, 0.95f), false);
        confirmarGO = c.parent.gameObject;
        txtConfTitulo = TxtCol(c, "", 90, Color.white, 120);
        txtConfTexto = TxtCol(c, "", 44, Color.white, 160);
        txtConfPrecio = TxtCol(c, "", 140, AMARILLO, 170);
        Btn(c, MODO_PRUEBA ? T("comprar_simulado") : T("comprar"), AMARILLO, OSCURO, () => ResolverConfirmar(true));
        Btn(c, T("cancelar"), Color.white, ROSA, () => ResolverConfirmar(false));
    }

    void CrearAviso()
    {
        var r = NuevoRT("Aviso", raiz);
        Colocar(r, new Vector2(0.5f, 1), new Vector2(0, -280), new Vector2(860, 100));
        r.pivot = new Vector2(0.5f, 1);
        var img = r.gameObject.AddComponent<Image>();
        img.sprite = Dibujos.Boton; img.type = Image.Type.Sliced; img.color = OSCURO; img.raycastTarget = false;
        txtAviso = Txt(r, "", 42, Color.white);
        Estirar(txtAviso.rectTransform);
        avisoGO = r.gameObject;
        avisoGO.SetActive(false);
    }

    // =================================================================
    //  NAVEGACIÓN ENTRE PANTALLAS
    // =================================================================
    void Mostrar(string nombre)
    {
        panelActual = nombre;
        if (nombre != null) cartelT = 0f;   // el cartel "Nivel X" no debe tapar los menús
        foreach (var kv in paneles) kv.Value.SetActive(kv.Key == nombre);
        ActualizarVisibilidadHUD();
    }

    void ActualizarVisibilidadHUD()
    {
        hud.SetActive(estado != Estado.Inicio);
        hudBotones.SetActive(panelActual == null && estado == Estado.Jugando);
    }

    void Empezar()
    {
        StopAllCoroutines();
        txtCuenta.gameObject.SetActive(false);
        avisoGO.SetActive(false);
        NuevaPartida();
        estado = Estado.Jugando;
        Mostrar(null);
        Evento("partida_inicio", ("nivel_max", datos.nivelMax));
    }

    // "Jugar otra vez" desde el fin de partida: aquí es donde toca el anuncio cada cierto número de partidas
    void JugarOtraVez() => IntersticialSiToca(Empezar);

    void IrAlInicio()
    {
        StopAllCoroutines();
        txtCuenta.gameObject.SetActive(false);
        estado = Estado.Inicio;
        NuevaPartida();
        PintarInicio();
        Mostrar("inicio");
    }

    void Pausar()
    {
        if (estado != Estado.Jugando) return;
        estado = Estado.Pausado;
        txtPausaRecord.text = T("pausa_info", nivel, Mathf.Max(datos.record, Puntos()));
        Mostrar("pausa");
    }

    // Volver al juego después de una pausa, con cuenta regresiva 3-2-1
    void Seguir()
    {
        Mostrar(null);
        StartCoroutine(CuentaRegresiva());
    }

    IEnumerator CuentaRegresiva()
    {
        estado = Estado.Cuenta;
        ActualizarVisibilidadHUD();
        txtCuenta.gameObject.SetActive(true);
        for (int i = 3; i > 0; i--)
        {
            txtCuenta.text = i.ToString();
            Sonar(Sonidos.Boton);
            yield return new WaitForSecondsRealtime(0.6f);
        }
        txtCuenta.gameObject.SetActive(false);
        estado = Estado.Jugando;
        ActualizarVisibilidadHUD();
    }

    void AbrirTienda()
    {
        PintarTienda();
        CambiarPestana(true);
        Mostrar("tienda");
    }

    void CambiarPestana(bool personajes)
    {
        tabPersonajes.SetActive(personajes);
        tabEstrellas.SetActive(!personajes);
        fondoTabPersonajes.color = personajes ? AMARILLO : new Color(1, 1, 1, 0.2f);
        letraTabPersonajes.color = personajes ? OSCURO : Color.white;
        fondoTabEstrellas.color = !personajes ? AMARILLO : new Color(1, 1, 1, 0.2f);
        letraTabEstrellas.color = !personajes ? OSCURO : Color.white;
    }

    void AbrirAjustes(string desde)
    {
        volverAjustes = desde;
        PintarAjustes();
        Mostrar("ajustes");
    }

    void Volver(string destino)
    {
        if (destino == "inicio") PintarInicio();
        Mostrar(destino);
    }

    // Botón "atrás" de Android (o Esc en la compu)
    void BotonAtras()
    {
        if (anuncioGO.activeSelf) return;                       // no se puede saltar un anuncio
        if (confirmarGO.activeSelf) { ResolverConfirmar(false); return; }
        if (estado == Estado.Jugando) Pausar();
        else if (panelActual == "pausa") Seguir();
        else if (panelActual == "tienda") Volver("inicio");
        else if (panelActual == "ajustes") Volver(volverAjustes);
        else if (panelActual == "privacidad") Volver("ajustes");
        else if (panelActual == "premio") Volver("inicio");
        else if (panelActual == "tutorial") Volver(tutAntesDeJugar ? "inicio" : "ajustes");
    }

    // =================================================================
    //  FIN DE PARTIDA
    // =================================================================
    void PintarFin(int puntos, bool nuevo, int nuevas)
    {
        txtFinPuntos.text = puntos.ToString();
        txtFinRecord.text = nuevo ? T("fin_nuevo", nivel) : T("fin_record", nivel, datos.record);
        PintarBotonesFin();
        ContarEstrellas(datos.estrellas - nuevas);   // la barra se llena con lo que ganaste
    }

    void PintarBotonesFin()
    {
        txtFinGanadas.text = T("mas_estrellas", nEstrellas + estrellasExtra);

        bool gratis = datos.sinAnuncios;   // con "Quitar anuncios" revivir siempre es gratis
        btnRevivirAnuncio.GetComponentInChildren<Text>().text = gratis ? T("revivir_gratis") : T("revivir_anuncio");
        btnRevivirEstrellas.gameObject.SetActive(!gratis);
        int costo = CostoRevivir();
        bool alcanza = datos.estrellas >= costo;
        letraRevivirEstrellas.text = T("revivir_estrellas", costo);
        fondoRevivirEstrellas.color = alcanza ? AMARILLO : new Color(1, 1, 1, 0.25f);
        letraRevivirEstrellas.color = alcanza ? OSCURO : Color.white;

        txtExplicaRevivir.text = T("revivir_explica", nivel);
        btnDeNuevo.GetComponentInChildren<Text>().text = TocaIntersticial() ? T("reiniciar_anuncio") : T("reiniciar");

        int extra = nEstrellas;
        btnDuplicar.gameObject.SetActive(!yaDuplico && extra > 0);
        btnDuplicar.GetComponentInChildren<Text>().text = T(datos.sinAnuncios ? "duplicar_gratis" : "duplicar", extra);
        // La oferta de quitar anuncios aparece discreta (enlace) solo a quien ya jugó varias veces
        btnFinSinAnuncios.gameObject.SetActive(!datos.sinAnuncios && derrotasSesion >= PARTIDAS_ENTRE_INTERSTICIALES);
    }

    // Cada vez que revives en la misma partida cuesta el doble: 25, 50, 100, 200...
    int CostoRevivir() => 25 * (1 << Mathf.Min(revividas, 6));

    void RevivirConAnuncio()
    {
        if (datos.sinAnuncios) { Evento("revivir", ("tipo", "gratis"), ("nivel", nivel)); Revivir(); return; }
        VerAnuncioRecompensado(T("anuncio_revivir"), completo =>
        {
            if (completo) { Evento("revivir", ("tipo", "anuncio"), ("nivel", nivel)); Revivir(); }
            else Aviso(T("ver_completo"));
        });
    }

    void RevivirConEstrellas()
    {
        int costo = CostoRevivir();
        if (datos.estrellas < costo) { Aviso(T("te_faltan", costo - datos.estrellas)); return; }
        Evento("revivir", ("tipo", "estrellas"), ("nivel", nivel), ("costo", costo));
        datos.estrellas -= costo;
        datos.Guardar();
        PintarMonederos();
        Sonar(Sonidos.Compra);
        Revivir();
    }

    void Duplicar()
    {
        VerAnuncioRecompensado(T("anuncio_duplicar"), completo =>
        {
            if (completo && !yaDuplico)
            {
                int antes = datos.estrellas;
                yaDuplico = true;
                estrellasExtra += nEstrellas;
                datos.estrellas += nEstrellas;
                datos.Guardar();
                Sonar(Sonidos.Compra); Aviso(T("duplicadas"));
                PintarBotonesFin();
                ContarEstrellas(antes);
                return;
            }
            if (!completo) Aviso(T("ver_completo"));
            PintarBotonesFin();
        });
    }

    // El número de estrellas sube poco a poco, para que se note lo que ganaste
    void ContarEstrellas(int desde)
    {
        if (conteoCo != null) StopCoroutine(conteoCo);
        conteoCo = StartCoroutine(ConteoCo(desde, datos.estrellas));
    }

    IEnumerator ConteoCo(int desde, int hasta)
    {
        float t = 0f;
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / 0.9f;
            int v = Mathf.RoundToInt(Mathf.Lerp(desde, hasta, Mathf.SmoothStep(0f, 1f, t)));
            PintarProgreso(txtProxFin, barraFin, v);
            yield return null;
        }
        PintarProgreso(txtProxFin, barraFin, hasta);
        PintarMonederos();
        PintarBotonesFin();
    }

    // =================================================================
    //  INICIO, TIENDA Y AJUSTES
    // =================================================================
    void PintarInicio()
    {
        txtInicioDatos.text = T("record_nivelmax", datos.record, datos.nivelMax);
        PintarMonederos();
        PintarProgreso(txtProxInicio, barraInicio, datos.estrellas);
    }

    void PintarTienda()
    {
        PintarMonederos();
        for (int i = 0; i < skins.Length; i++)
        {
            var s = skins[i];
            bool tiene = datos.skins.Contains(s.id), uso = datos.skin == s.id, deDinero = s.producto != null;
            botonesSkin[i].text = uso ? T("en_uso") : tiene ? T("usar") : deDinero ? PrecioDe(s.producto) : T("n_estrellas", s.precio);
            bool rosa = deDinero && !tiene;   // los exclusivos se distinguen en rosa
            fondosBotonSkin[i].color = rosa ? ROSA : AMARILLO;
            botonesSkin[i].color = rosa ? Color.white : OSCURO;
            celdasSkin[i].color = uso ? new Color(1f, 0.75f, 0.04f, 0.45f)
                                : s.especial != Especial.Ninguno ? new Color(1f, 0.3f, 0.7f, 0.22f)   // especiales resaltan
                                : new Color(1, 1, 1, 0.12f);
        }

        int quedan = AnunciosGratisRestantes();
        btnAnuncioGratis.interactable = quedan > 0;
        btnAnuncioGratis.GetComponentInChildren<Text>().text = quedan > 0
            ? T("anuncio_gratis_btn", ESTRELLAS_POR_ANUNCIO, quedan)
            : T("vuelve_estrellas");
        btnAnuncioGratis.gameObject.SetActive(!datos.sinAnuncios);   // quien pagó no ve el "+30 estrellas"
        btnSinAnuncios.gameObject.SetActive(!datos.sinAnuncios);
        txtExplicaSinAnuncios.gameObject.SetActive(!datos.sinAnuncios);
        txtYaSinAnuncios.gameObject.SetActive(datos.sinAnuncios);
    }

    void TocarSkin(int i)
    {
        var s = skins[i];
        if (datos.skins.Contains(s.id)) { datos.skin = s.id; Evento("personaje_elegido", ("id", s.id)); }
        else if (s.producto != null) { Comprar(s.producto, ok => PintarTienda()); return; }
        else if (datos.estrellas >= s.precio)
        {
            datos.estrellas -= s.precio; datos.skins.Add(s.id); datos.skin = s.id;
            Sonar(Sonidos.Compra); Aviso(T("desbloqueado", NombreSkin(s)));
            Evento("personaje_desbloqueado", ("id", s.id), ("precio", s.precio));
        }
        else
        {
            Aviso(T("te_faltan", s.precio - datos.estrellas));
            CambiarPestana(false);   // lo llevamos a donde puede conseguirlas
            return;
        }
        datos.Guardar();
        PintarTienda();
    }

    bool LeerAjuste(int i) => i == 0 ? datos.sonido : i == 1 ? datos.musica : datos.vibracion;

    void CambiarAjuste(int i)
    {
        if (i == 0) datos.sonido = !datos.sonido;
        else if (i == 1) datos.musica = !datos.musica;
        else { datos.vibracion = !datos.vibracion; Vibrar(); }
        datos.Guardar();
        PintarAjustes();
    }

    void PintarAjustes()
    {
        for (int i = 0; i < NOMBRES_AJUSTES.Length; i++)
        {
            bool on = LeerAjuste(i);
            textosAjustes[i].text = T("ajuste_valor", T(NOMBRES_AJUSTES[i]), on ? T("si") : T("no"));
            textosAjustes[i].color = on ? OSCURO : Color.white;
            fondosAjustes[i].color = on ? Color.white : new Color(1, 1, 1, 0.25f);
        }
    }


    // =================================================================
    //  PANTALLAS DE ANUNCIO Y COMPRA SIMULADAS (solo en MODO_PRUEBA)
    // =================================================================
    void MostrarAnuncio(string titulo, System.Action<bool> alTerminar, int segundos = 5)
    {
        alTerminarAnuncio = alTerminar;
        StartCoroutine(AnuncioCo(titulo, segundos));
    }

    IEnumerator AnuncioCo(string titulo, int segundos)
    {
        anuncioCompleto = false;
        anuncioGO.SetActive(true);
        anuncioGO.transform.SetAsLastSibling();
        txtAnuncioTitulo.text = titulo;
        btnCerrarAnuncio.gameObject.SetActive(false);
        for (int s = segundos; s > 0; s--)
        {
            txtAnuncioCuenta.text = T("termina_en", s);
            yield return new WaitForSecondsRealtime(1f);
        }
        txtAnuncioCuenta.text = T("listo");
        anuncioCompleto = true;
        btnCerrarAnuncio.gameObject.SetActive(true);
    }

    void CerrarAnuncio()
    {
        anuncioGO.SetActive(false);
        var f = alTerminarAnuncio; alTerminarAnuncio = null;
        if (f != null) f(anuncioCompleto);
    }

    void Confirmar(string titulo, string texto, string precio, System.Action<bool> respuesta)
    {
        alConfirmar = respuesta;
        txtConfTitulo.text = titulo; txtConfTexto.text = texto; txtConfPrecio.text = precio;
        confirmarGO.SetActive(true);
        confirmarGO.transform.SetAsLastSibling();
    }

    void ResolverConfirmar(bool si)
    {
        confirmarGO.SetActive(false);
        var f = alConfirmar; alConfirmar = null;
        if (f != null) f(si);
    }

    void Aviso(string texto)
    {
        if (avisoCo != null) StopCoroutine(avisoCo);
        avisoCo = StartCoroutine(AvisoCo(texto));
    }

    IEnumerator AvisoCo(string texto)
    {
        txtAviso.text = texto;
        avisoGO.SetActive(true);
        avisoGO.transform.SetAsLastSibling();
        yield return new WaitForSecondsRealtime(1.8f);
        avisoGO.SetActive(false);
    }

    void MostrarCartelNivel()
    {
        txtCartel.text = T("nivel_cartel", nivel);
        cartelT = 2.2f;
    }

    // Se llama en cada cuadro desde Update()
    void ActualizarInterfaz(float dt)
    {
        int p = Puntos();
        if (p != ultimoPuntos) { ultimoPuntos = p; txtPuntos.text = p.ToString(); }
        int rec = Mathf.Max(datos.record, p);
        if (rec != ultimoRecord || nivel != ultimoNivel)
        {
            ultimoRecord = rec; ultimoNivel = nivel;
            txtRecordHUD.text = T("hud_record", rec, nivel);
        }
        if (nEstrellas != ultimoEstrellas)
        {
            if (nEstrellas > ultimoEstrellas && ultimoEstrellas >= 0) saltoIcono = 1f;   // el ícono "salta" al agarrar una
            ultimoEstrellas = nEstrellas; txtEstrellasHUD.text = nEstrellas.ToString();
        }
        saltoIcono = Mathf.Max(0f, saltoIcono - dt * 5f);
        iconoEstrellaHUD.localScale = Vector3.one * (1f + 0.45f * saltoIcono);

        if (estado == Estado.Jugando || estado == Estado.Fin) cartelT = Mathf.Max(0f, cartelT - dt);
        cartelCG.alpha = Mathf.Clamp01(cartelT * 2f);

        ActualizarTutorial();
        ActualizarIconoPremio();

        // El personaje Arcoíris cambia de color también en la tienda
        if (panelActual == "tienda")
            for (int i = 0; i < skins.Length; i++)
            {
                if (skins[i].arco) bolasSkin[i].color = Color.HSVToRGB(tiempo * 0.444f % 1f, 0.9f, 1f);
                if (skins[i].especial == Especial.Oro) brillosSkin[i].color = ConAlfa(skins[i].brillo, 0.6f + 0.4f * Mathf.Sin(tiempo * 6f));
            }
    }

    // Al cambiar de idioma se vuelve a construir toda la interfaz con los textos nuevos
    void ReconstruirInterfaz()
    {
        string volver = volverAjustes;
        StopAllCoroutines(); avisoCo = null; conteoCo = null;
        alTerminarAnuncio = null; alConfirmar = null;
        Destroy(canvasGO);
        paneles.Clear(); monederos.Clear();
        celdasSkin.Clear(); bolasSkin.Clear(); botonesSkin.Clear(); fondosBotonSkin.Clear(); brillosSkin.Clear();
        textosAjustes.Clear(); fondosAjustes.Clear();
        tutDibujos.Clear(); tutPuntos.Clear(); premioCeldas.Clear(); premioEstados.Clear();
        ultimoPuntos = ultimoRecord = ultimoEstrellas = ultimoNivel = -1;
        ultimoAncho = 0;   // obliga a recalcular la zona segura
        CrearInterfaz();
        volverAjustes = volver;
        PintarAjustes();
        Mostrar("ajustes");
    }

    // =================================================================
    //  AYUDANTES PARA CREAR INTERFAZ CON CÓDIGO
    // =================================================================
    // Fila horizontal centrada (sus hijos usan su tamaño preferido)
    HorizontalLayoutGroup Fila(RectTransform r, float espacio)
    {
        var h = r.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.childAlignment = TextAnchor.MiddleCenter; h.spacing = espacio;
        h.childControlWidth = true; h.childControlHeight = true;
        h.childForceExpandWidth = false; h.childForceExpandHeight = false;
        return h;
    }

    // Contador de estrellas: fondo oscuro + estrella + número. Todos se actualizan con PintarMonederos()
    RectTransform Monedero(Transform padre, int tam)
    {
        var r = NuevoRT("Monedero", padre);
        var img = r.gameObject.AddComponent<Image>();
        img.sprite = Dibujos.Boton; img.type = Image.Type.Sliced; img.color = new Color(0f, 0f, 0f, 0.35f); img.raycastTarget = false;
        var h = Fila(r, 16); h.padding = new RectOffset(30, 36, 8, 8);
        var ic = NuevoRT("Icono", r);
        var le = ic.gameObject.AddComponent<LayoutElement>(); le.preferredWidth = tam * 1.15f; le.preferredHeight = tam * 1.15f;
        var icimg = ic.gameObject.AddComponent<Image>(); icimg.sprite = Dibujos.Estrella; icimg.color = AMARILLO; icimg.raycastTarget = false;
        var t = Txt(r, "0", tam, Color.white);
        monederos.Add(t);
        return r;
    }

    void PintarMonederos()
    {
        string s = datos.estrellas.ToString("#,0", System.Globalization.CultureInfo.InvariantCulture);
        foreach (var t in monederos) t.text = s;
    }

    // Texto + barra de "Próximo personaje"; devuelve el relleno de la barra
    RectTransform Progreso(Transform col, out Text txt)
    {
        var cont = Contenedor(col, "Progreso", 104);
        var v = cont.gameObject.AddComponent<VerticalLayoutGroup>();
        v.childAlignment = TextAnchor.MiddleCenter; v.spacing = 10;
        v.childControlWidth = true; v.childControlHeight = true;
        v.childForceExpandWidth = false; v.childForceExpandHeight = false;
        txt = Txt(cont, "", 38, Color.white);
        var tle = txt.gameObject.AddComponent<LayoutElement>(); tle.preferredWidth = 880; tle.preferredHeight = 50;
        var fondo = NuevoRT("Barra", cont);
        var ble = fondo.gameObject.AddComponent<LayoutElement>(); ble.preferredWidth = 660; ble.preferredHeight = 40;
        var fimg = fondo.gameObject.AddComponent<Image>(); fimg.sprite = Dibujos.Boton; fimg.type = Image.Type.Sliced;
        fimg.color = new Color(1, 1, 1, 0.2f); fimg.raycastTarget = false;
        var relleno = NuevoRT("Relleno", fondo);
        relleno.anchorMin = Vector2.zero; relleno.anchorMax = new Vector2(0f, 1f); relleno.offsetMin = relleno.offsetMax = Vector2.zero;
        var rimg = relleno.gameObject.AddComponent<Image>(); rimg.sprite = Dibujos.Cuadro; rimg.color = AMARILLO; rimg.raycastTarget = false;
        fondo.gameObject.AddComponent<RectMask2D>();
        return relleno;
    }

    // El personaje más barato que aún no tienes (de los que se compran con estrellas)
    Skin ProximoSkin()
    {
        Skin mejor = null;
        foreach (var s in skins)
            if (s.producto == null && s.precio > 0 && !datos.skins.Contains(s.id) && (mejor == null || s.precio < mejor.precio))
                mejor = s;
        return mejor;
    }

    void PintarProgreso(Text t, RectTransform relleno, int valor)
    {
        var p = ProximoSkin();
        if (p == null) { t.text = T("todos_personajes"); relleno.anchorMax = Vector2.one; return; }
        t.text = valor >= p.precio ? T("te_alcanza", NombreSkin(p)) : T("proximo", NombreSkin(p), valor, p.precio);
        relleno.anchorMax = new Vector2(Mathf.Clamp01((float)valor / p.precio), 1f);
    }

    // Dibujo del personaje para la tienda: cuerpo, brillo, ojos y los accesorios de los especiales
    Image Miniatura(Transform padre, Skin s, float tam, out Image brillo)
    {
        var cont = NuevoRT("Mini", padre);
        var le = cont.gameObject.AddComponent<LayoutElement>(); le.preferredWidth = tam; le.preferredHeight = tam;
        float u = tam * 0.5f, baja = -0.14f;   // 1 unidad del juego = u píxeles; se baja un poco para que quepa la corona
        Image P(Sprite sp, Color c, float x, float y, float w, float h, float rot = 0f)
        {
            var r = NuevoRT("Parte", cont);
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.5f);
            r.anchoredPosition = new Vector2(x * u, (y + baja) * u);
            r.sizeDelta = new Vector2(w * u, h * u);
            r.localRotation = Quaternion.Euler(0f, 0f, rot);
            var im = r.gameObject.AddComponent<Image>(); im.sprite = sp; im.color = c; im.raycastTarget = false;
            return im;
        }
        bool gal = s.especial == Especial.Galaxia, oro = s.especial == Especial.Oro;
        if (gal) P(Dibujos.AnilloAtras, C("#ff70a6"), 0f, -0.1f, 2.1f, 0.6f, -12f);
        var cuerpo = P(Dibujos.Circulo, s.arco ? AMARILLO : s.cuerpo, 0f, 0f, 1.25f, 1.25f);
        brillo = P(Dibujos.Circulo, gal ? ConAlfa(s.brillo, 0.55f) : s.brillo, -0.19f, 0.22f, 0.69f, 0.69f);
        if (gal)
        {
            P(Dibujos.Circulo, ConAlfa(C("#4cc9f0"), 0.35f), 0.22f, -0.22f, 0.55f, 0.5f);
            P(Dibujos.Estrella, Color.white, -0.32f, -0.18f, 0.16f, 0.16f);
            P(Dibujos.Estrella, Color.white, 0.3f, -0.36f, 0.13f, 0.13f);
            P(Dibujos.Estrella, Color.white, 0.4f, 0.05f, 0.12f, 0.12f);
            P(Dibujos.AnilloFrente, C("#ff70a6"), 0f, -0.1f, 2.1f, 0.6f, -12f);
        }
        P(Dibujos.Circulo, Color.white, 0.19f, 0.16f, 0.44f, 0.44f);
        P(Dibujos.Circulo, Color.white, -0.125f, 0.16f, 0.375f, 0.375f);
        P(Dibujos.Circulo, OSCURO, 0.25f, 0.125f, 0.22f, 0.22f);
        P(Dibujos.Circulo, OSCURO, -0.06f, 0.125f, 0.19f, 0.19f);
        if (oro)
        {
            P(Dibujos.Corona, C("#ffd60a"), 0.02f, 0.8f, 0.85f, 0.55f, 8f);
            P(Dibujos.Circulo, C("#ff006e"), 0.04f, 0.63f, 0.16f, 0.16f);
        }
        return cuerpo;
    }

    // Un bloque de tamaño fijo dentro de una columna (para las pestañas de la tienda)
    RectTransform Contenedor(Transform col, string nombre, float alto)
    {
        var r = NuevoRT(nombre, col);
        var le = r.gameObject.AddComponent<LayoutElement>(); le.preferredWidth = 880; le.preferredHeight = alto;
        return r;
    }

    void AplicarZonaSegura()
    {
        if (raiz == null) return;
        Rect s = Screen.safeArea;
        int ancho = Screen.width, alto = Screen.height;
        if (ancho == 0 || alto == 0) return;
        // Se recalcula si cambia la zona segura O el tamaño de pantalla (p. ej. al cambiar de celular en el Simulador)
        if (s == ultimaZonaSegura && ancho == ultimoAncho && alto == ultimoAlto) return;
        ultimaZonaSegura = s; ultimoAncho = ancho; ultimoAlto = alto;

        // Celulares delgados: la interfaz se ajusta al ancho. Tablets: se ajusta al alto.
        // Así siempre hay al menos 1080 x 1920 unidades de espacio y nada se sale de la pantalla.
        escala.matchWidthOrHeight = (float)ancho / alto < 1080f / 1920f ? 0f : 1f;

        raiz.anchorMin = new Vector2(Mathf.Clamp01(s.xMin / ancho), Mathf.Clamp01(s.yMin / alto));
        raiz.anchorMax = new Vector2(Mathf.Clamp01(s.xMax / ancho), Mathf.Clamp01(s.yMax / alto));
        raiz.offsetMin = raiz.offsetMax = Vector2.zero;
    }

    bool SobreBotonesHUD(Vector2 posPantalla)
    {
        if (hudBotones == null || !hudBotones.activeInHierarchy) return false;
        return RectTransformUtility.RectangleContainsScreenPoint((RectTransform)hudBotones.transform, posPantalla, null);
    }

    RectTransform NuevoRT(string nombre, Transform padre)
    {
        var go = new GameObject(nombre, typeof(RectTransform));
        go.transform.SetParent(padre, false);
        return (RectTransform)go.transform;
    }

    static void Estirar(RectTransform r)
    {
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
        r.offsetMin = Vector2.zero; r.offsetMax = Vector2.zero;
    }

    static void Colocar(RectTransform r, Vector2 ancla, Vector2 pos, Vector2 tam)
    {
        r.anchorMin = r.anchorMax = r.pivot = ancla;
        r.anchoredPosition = pos;
        r.sizeDelta = tam;
    }

    Text Txt(Transform padre, string s, int tam, Color c, TextAnchor alin = TextAnchor.MiddleCenter, Color? contorno = null)
    {
        var r = NuevoRT("Texto", padre);
        var t = r.gameObject.AddComponent<Text>();
        t.font = fuente; t.text = s; t.fontSize = tam; t.color = c; t.alignment = alin;
        t.fontStyle = fuentePropia ? FontStyle.Normal : FontStyle.Bold;   // Lilita ya es gruesa
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        if (contorno.HasValue)
        {
            var o = r.gameObject.AddComponent<Outline>();
            o.effectColor = contorno.Value; o.effectDistance = new Vector2(5, -5);
        }
        return t;
    }

    Text TxtCol(Transform col, string s, int tam, Color c, float alto)
    {
        var t = Txt(col, s, tam, c);
        var le = t.gameObject.AddComponent<LayoutElement>();
        le.preferredWidth = 880; le.preferredHeight = alto;
        return t;
    }

    Button Btn(Transform padre, string s, Color fondo, Color letra, System.Action accion, float ancho = 720, float alto = 140, int tam = 54)
    {
        var r = NuevoRT("Boton", padre);
        r.sizeDelta = new Vector2(ancho, alto);
        var img = r.gameObject.AddComponent<Image>();
        img.sprite = Dibujos.Boton; img.type = Image.Type.Sliced; img.color = fondo;
        var b = r.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        b.onClick.AddListener(() => { Sonar(Sonidos.Boton); accion(); });
        var le = r.gameObject.AddComponent<LayoutElement>();
        le.preferredWidth = ancho; le.preferredHeight = alto;
        var t = Txt(r, s, tam, letra);
        Estirar(t.rectTransform);
        t.rectTransform.offsetMin = new Vector2(18, 6); t.rectTransform.offsetMax = new Vector2(-18, -6);
        // Si el texto no cabe (p. ej. en inglés), se achica solo en vez de salirse del botón
        t.resizeTextForBestFit = true; t.resizeTextMaxSize = tam; t.resizeTextMinSize = Mathf.RoundToInt(tam * 0.6f);
        t.verticalOverflow = VerticalWrapMode.Truncate;
        return b;
    }

    Button Enlace(Transform padre, string s, System.Action accion)
    {
        var b = Btn(padre, s, new Color(1, 1, 1, 0f), Color.white, accion, 600, 100, 42);
        // Subrayado para que se note que se puede tocar
        var t = b.GetComponentInChildren<Text>();
        float ancho = Mathf.Min(t.preferredWidth, 600f - 36f);
        var linea = NuevoRT("Subrayado", b.transform);
        linea.anchorMin = linea.anchorMax = linea.pivot = new Vector2(0.5f, 0.5f);
        linea.anchoredPosition = new Vector2(0f, -28f);
        linea.sizeDelta = new Vector2(ancho, 4f);
        var img = linea.gameObject.AddComponent<Image>();
        img.color = new Color(1f, 1f, 1f, 0.75f); img.raycastTarget = false;
        return b;
    }

    // Crea un panel de pantalla completa con una columna centrada; devuelve la columna
    RectTransform Panel(string nombre, Color fondo, bool registrar = true)
    {
        var r = NuevoRT("Panel_" + nombre, raiz); Estirar(r);
        var img = r.gameObject.AddComponent<Image>(); img.color = fondo;   // también bloquea toques al juego
        var col = NuevoRT("Columna", r);
        col.anchorMin = col.anchorMax = col.pivot = new Vector2(0.5f, 0.5f);
        col.sizeDelta = new Vector2(900, 1640);
        var v = col.gameObject.AddComponent<VerticalLayoutGroup>();
        v.childAlignment = TextAnchor.MiddleCenter; v.spacing = 30;
        v.childControlWidth = true; v.childControlHeight = true;
        v.childForceExpandWidth = false; v.childForceExpandHeight = false;
        r.gameObject.SetActive(false);
        if (registrar) paneles[nombre] = r.gameObject;
        return col;
    }
}