using System.Collections;
using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// =====================================================================
//  SALTO ARCOÍRIS: el mundo del juego (personaje, obstáculos, escenario)
//  La interfaz (menús, tienda, botones) está en Interfaz.cs
//
//  No hace falta arrastrar nada en el editor: al presionar Play, Unity
//  ejecuta Arrancar() y el juego se construye solo.
// =====================================================================
public partial class Juego : MonoBehaviour
{
    // ---------- 1. CONFIGURACIÓN (puedes jugar con estos números) ----------
    const float R = 0.625f;              // radio del personaje
    const float JX = 2.5f;               // posición horizontal fija del personaje
    const float GRAVEDAD = 72f;
    // Salto variable: un toque rápido = brinco bajito; dejarlo presionado = brinco alto.
    // Mientras mantienes presionado (hasta IMPULSO_MAX seg.) la gravedad casi no jala.
    const float SALTO = 18f, SALTO2 = 15.5f;          // impulso del toque (brinco mínimo)
    const float IMPULSO_MAX = 0.22f;                  // cuánto tiempo cuenta dejarlo presionado
    const float GRAVEDAD_IMPULSO = 0.3f;              // gravedad mientras se mantiene (30%)
    const float VEL_INICIAL = 7f, VEL_MAX = 32f, ACELERACION = 0.15f;
    const float SUBIDA_NIVEL = 1.6f;     // cuánto más rápido arranca cada nivel nuevo
    const float SEG_NIVEL = 18f;         // cada nivel dura 18 segundos
    const float CAM_TAM = 10f, CAM_Y = 6.25f, TECHO = 16.25f;  // el suelo está en y = 0
    const int RASTRO = 22, NPART = 80;

    enum Estado { Inicio, Jugando, Pausado, Cuenta, Fin }

    // Convierte "#ff006e" en un Color de Unity
    static Color C(string hex)
    {
        int v = System.Convert.ToInt32(hex.Substring(1), 16);
        return new Color(((v >> 16) & 255) / 255f, ((v >> 8) & 255) / 255f, (v & 255) / 255f, 1f);
    }
    static readonly Color AMARILLO = C("#ffbe0b"), ROSA = C("#ff006e"), MENTA = C("#06d6a0"),
                          VERDE_OSCURO = C("#063b2e"), OSCURO = C("#3a0d3f");
    static readonly Color[] COLORES = { C("#ef476f"), C("#ffbe0b"), C("#06d6a0"), C("#118ab2"), C("#8338ec"), C("#ff006e") };
    static readonly Color[] ARCOIRIS = { C("#ff006e"), C("#fb5607"), C("#ffbe0b"), C("#06d6a0"), C("#3a86ff"), C("#8338ec") };
    static readonly Color[] ESTELA_ORO = { C("#fff3b0"), C("#ffe066"), C("#ffd60a"), C("#ffc300"), C("#ffaa00"), C("#e08e00") };
    static readonly Color[] ESTELA_GALAXIA = { C("#f72585"), C("#b5179e"), C("#7209b7"), C("#560bad"), C("#3a0ca3"), C("#4cc9f0") };
    const float IMAN = 4.5f;   // distancia a la que el Arcoíris atrae estrellas

    class Mundo
    {
        public string nombre; public Color[] cielo, colinas; public Color sol, suelo, franja, pasto; public float noche, tono;
        public Mundo(string n, string[] ci, string so, string[] co, string su, string fr, string pa, float no, float to)
        {
            nombre = n; cielo = System.Array.ConvertAll(ci, C); colinas = System.Array.ConvertAll(co, C);
            sol = C(so); suelo = C(su); franja = C(fr); pasto = C(pa); noche = no; tono = to;
        }
    }

    // Personajes especiales: cada uno se ve distinto y tiene un poder
    //  Arcoíris: cambia de color + IMÁN de estrellas
    //  Oro:      corona y estela dorada + ESTRELLAS x2
    //  Galaxia:  anillo de planeta y estrellitas + ESCUDO que aguanta 1 choque
    enum Especial { Ninguno, Arcoiris, Oro, Galaxia }

    class Skin
    {
        public string id, nombre, producto, poder = ""; public int precio; public Color cuerpo, brillo; public bool arco;
        public Especial especial;
        // producto != null: es exclusivo y se compra con dinero real (ver Monetizacion.cs)
        public Skin(string i, string n, int p, string c, string b, string prod = null)
        {
            id = i; nombre = n; precio = p; arco = c == null; producto = prod;
            cuerpo = arco ? Color.white : C(c); brillo = C(b); if (arco) brillo.a = 0.47f;
        }
    }

    class Obs { public string tipo; public float x, w, h, yb, fase; public GameObject go; }
    class Est { public float x, y, giro; public Transform t; }

    Mundo[] mundos;
    Skin[] skins;
    Datos datos;
    Estado estado = Estado.Inicio;
    Camera cam;
    float W = 11.25f;   // ancho visible del mundo (cambia según la pantalla)

    // Jugador
    Transform jugador; SpriteRenderer jCuerpo, jBrillo;
    GameObject accOro, accGalaxia; SpriteRenderer burbuja; readonly List<SpriteRenderer> estrellitas = new List<SpriteRenderer>();
    float jy, jvy; int saltos;
    bool impulsando; float tiempoImpulso;

    // Partida
    float vel, distancia, paisaje, siguiente, invencible, tiempo;
    int nEstrellas, estrellasGuardadas, derrotasSesion;
    bool yaDuplico, escudo; int estrellasExtra, revividas;
    float destelloT, tiempoPartida;
    int mundoAct, mundoPrev; float mezcla = 1f;   // paleta de colores del escenario
    int nivel = 1; float tiempoNivel;
    readonly List<Obs> obstaculos = new List<Obs>();
    readonly List<Est> estrellas = new List<Est>();
    readonly List<float> rastro = new List<float>();
    SpriteRenderer[,] rastroSR;

    // Partículas (chispitas)
    readonly SpriteRenderer[] pSR = new SpriteRenderer[NPART];
    readonly Vector2[] pPos = new Vector2[NPART], pVel = new Vector2[NPART];
    readonly float[] pVida = new float[NPART];
    int pSig;

    // Escenario
    Texture2D texCielo; readonly Color[] pxCielo = new Color[4 * 64];
    float cieloK = -1f; int cieloA = -1, cieloB = -1;
    SpriteRenderer cielo, sol, halo, luna, suelo, pasto;
    readonly SpriteRenderer[,] colinasSR = new SpriteRenderer[3, 2];
    readonly float[] altoColina = { 5.5f, 3.8f, 2.2f }, factorColina = { 0.1f, 0.25f, 0.45f };
    readonly List<SpriteRenderer> franjas = new List<SpriteRenderer>();
    readonly Transform[] nubes = new Transform[4];
    readonly List<SpriteRenderer> nubesSR = new List<SpriteRenderer>();
    readonly SpriteRenderer[] estrellasCielo = new SpriteRenderer[40];
    readonly Vector3[] ecDatos = new Vector3[40];

    // Paleta de colores actual (mezcla entre el mundo anterior y el nuevo)
    readonly Color[] pCielo = new Color[3], pColinas = new Color[3];
    Color pSol, pSuelo, pFranja, pPasto; float pNoche;

    AudioSource sfx, musica;

    // ---------- 2. ARRANQUE ----------
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Arrancar()
    {
        if (FindFirstObjectByType<Juego>() != null) return;
        new GameObject("Juego").AddComponent<Juego>();
    }

    void Start()
    {
        Application.targetFrameRate = 60;              // Android usa 30 si no se lo pides
        Screen.sleepTimeout = SleepTimeout.NeverSleep; // que la pantalla no se apague jugando
        datos = Datos.Cargar();
        ElegirIdioma();
        CrearDatosFijos();
        Dibujos.Preparar();

        var tonos = new float[mundos.Length];
        for (int i = 0; i < mundos.Length; i++) tonos[i] = mundos[i].tono;
        Sonidos.Preparar(tonos);
        sfx = gameObject.AddComponent<AudioSource>();
        musica = gameObject.AddComponent<AudioSource>();
        musica.loop = true; musica.volume = 0.5f; musica.clip = Sonidos.Musica[0];

        PrepararCamara();
        CrearEscenario();
        CrearJugador();
        CrearParticulas();
        CrearInterfaz();
        NuevaPartida();
        IrAlInicio();
        if (PremioDisponible()) AbrirPremio();   // la ventanita del premio sale sola si hay
        IniciarMonetizacion();                   // AdMob y Google Play (ver Monetizacion.cs)
    }

    void CrearDatosFijos()
    {
        mundos = new[]
        {
            new Mundo("Día soleado",   new[]{"#4cc9f0","#a0e7ff","#ffe66d"}, "#ffd23f", new[]{"#ff8fab","#ff70a6","#c77dff"}, "#7b2cbf", "#9d4edd", "#06d6a0", 0f, 0f),
            new Mundo("Atardecer",     new[]{"#ff7b00","#ff9e5e","#ffd6a5"}, "#fff3b0", new[]{"#f26a8d","#d0386b","#8f1d4a"}, "#5c1036", "#7a1a49", "#ffbe0b", 0f, 5f),
            new Mundo("Noche dulce",   new[]{"#240046","#5a189a","#c0498a"}, "#fff1e6", new[]{"#4361ee","#3a0ca3","#560bad"}, "#10002b", "#2a0a4f", "#f72585", 1f, -3f),
            new Mundo("Mundo caramelo",new[]{"#ff99c8","#ffc8dd","#fcf6bd"}, "#ffffff", new[]{"#a9def9","#e4c1f9","#ff99c8"}, "#ff5d8f", "#ff87ab", "#7ae582", 0f, 2f),
        };
        skins = new[]
        {
            new Skin("chicle",   "Chicle",   0,   "#ff006e", "#ff5c9d"),
            new Skin("limon",    "Limón",    150,  "#ffbe0b", "#ffe066"),
            new Skin("menta",    "Menta",    400,  "#06d6a0", "#7af0c9"),
            new Skin("uva",      "Uva",      800,  "#8338ec", "#b388ff"),
            new Skin("cielo",    "Cielo",    1500, "#3a86ff", "#8ab8ff"),
            new Skin("arcoiris", "Arcoíris", 3000, null,      "#ffffff") { especial = Especial.Arcoiris, poder = "Imán de estrellas" },
            // Exclusivos: solo con dinero real
            new Skin("oro",      "Oro",      0,    "#ffc300", "#fff3b0", "skin_oro")     { especial = Especial.Oro, poder = "Estrellas x2" },
            new Skin("galaxia",  "Galaxia",  0,    "#240046", "#f72585", "skin_galaxia") { especial = Especial.Galaxia, poder = "Escudo: 1 choque" },
        };
    }

    // ---------- 3. CONSTRUIR EL MUNDO ----------
    SpriteRenderer SR(string n, Sprite s, Color c, int orden, Transform padre = null)
    {
        var go = new GameObject(n);
        if (padre != null) go.transform.SetParent(padre, false);
        var r = go.AddComponent<SpriteRenderer>();
        r.sprite = s; r.color = c; r.sortingOrder = orden;
        return r;
    }

    void PrepararCamara()
    {
        cam = Camera.main;
        if (cam == null)
        {
            var g = new GameObject("Main Camera");
            g.tag = "MainCamera";
            cam = g.AddComponent<Camera>();
        }
        cam.orthographic = true;
        cam.orthographicSize = CAM_TAM;
        cam.clearFlags = CameraClearFlags.SolidColor;
        AjustarCamara();
    }

    void AjustarCamara()
    {
        W = 2f * CAM_TAM * cam.aspect;
        cam.transform.position = new Vector3(W / 2f, CAM_Y, -10f);
    }

    void CrearEscenario()
    {
        texCielo = new Texture2D(4, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        cielo = SR("Cielo", Sprite.Create(texCielo, new Rect(0, 0, 4, 64), new Vector2(0.5f, 0f), 4f), Color.white, -100);

        for (int i = 0; i < estrellasCielo.Length; i++)
        {
            estrellasCielo[i] = SR("EstrellaCielo", Dibujos.Cuadro, Color.white, -95);
            estrellasCielo[i].transform.localScale = Vector3.one * 0.07f;
            ecDatos[i] = new Vector3(Random.value, Random.Range(4.5f, TECHO), Random.value * 6f);
        }

        halo = SR("Halo", Dibujos.Circulo, Color.white, -92); halo.transform.localScale = Vector3.one * 4f;
        sol = SR("Sol", Dibujos.Circulo, Color.white, -91); sol.transform.localScale = Vector3.one * 2.9f;
        luna = SR("SombraLuna", Dibujos.Circulo, Color.white, -90); luna.transform.localScale = Vector3.one * 2.5f;

        for (int i = 0; i < nubes.Length; i++)
        {
            nubes[i] = new GameObject("Nube").transform;
            var a = SR("a", Dibujos.Circulo, Color.white, -85, nubes[i]);
            a.transform.localScale = new Vector3(2.1f, 0.9f, 1f);
            var b = SR("b", Dibujos.Circulo, Color.white, -85, nubes[i]);
            b.transform.localPosition = new Vector3(0.69f, 0.25f, 0f);
            b.transform.localScale = new Vector3(1.5f, 0.9f, 1f);
            nubesSR.Add(a); nubesSR.Add(b);
        }

        for (int c = 0; c < 3; c++)
            for (int k = 0; k < 2; k++)
                colinasSR[c, k] = SR("Colina", Dibujos.Colinas[c], Color.white, -70 + c * 5);

        suelo = SR("Suelo", Dibujos.Cuadro, Color.white, -40);
        for (int i = 0; i < 18; i++)
        {
            var f = SR("Franja", Dibujos.Franja, Color.white, -39);
            f.transform.localScale = new Vector3(1.2f, 4f, 1f);
            franjas.Add(f);
        }
        pasto = SR("Pasto", Dibujos.Cuadro, Color.white, -38);
    }

    void CrearJugador()
    {
        jugador = new GameObject("Jugador").transform;
        jCuerpo = SR("Cuerpo", Dibujos.Circulo, Color.white, 5, jugador);
        jCuerpo.transform.localScale = Vector3.one * 1.25f;
        jBrillo = SR("Brillo", Dibujos.Circulo, Color.white, 6, jugador);
        jBrillo.transform.localPosition = new Vector3(-0.19f, 0.22f, 0f);
        jBrillo.transform.localScale = Vector3.one * 0.69f;
        Parte("Ojo", Color.white, 7, 0.19f, 0.16f, 0.44f);
        Parte("Ojo", Color.white, 7, -0.125f, 0.16f, 0.375f);
        Parte("Pupila", OSCURO, 8, 0.25f, 0.125f, 0.22f);
        Parte("Pupila", OSCURO, 8, -0.06f, 0.125f, 0.19f);

        // Accesorios del Oro: corona con gema
        accOro = new GameObject("Oro"); accOro.transform.SetParent(jugador, false);
        Pieza(accOro.transform, Dibujos.Corona, C("#ffd60a"), 9, 0.02f, 0.8f, 0.85f, 0.55f, 8f);
        Pieza(accOro.transform, Dibujos.Circulo, C("#ff006e"), 10, 0.04f, 0.63f, 0.16f, 0.16f);
        Pieza(accOro.transform, Dibujos.Circulo, Color.white, 10, -0.3f, 0.98f, 0.1f, 0.1f);
        Pieza(accOro.transform, Dibujos.Circulo, Color.white, 10, 0.36f, 1.03f, 0.1f, 0.1f);

        // Accesorios de la Galaxia: nebulosa, estrellitas en el cuerpo y anillo de planeta
        accGalaxia = new GameObject("Galaxia"); accGalaxia.transform.SetParent(jugador, false);
        Pieza(accGalaxia.transform, Dibujos.Circulo, ConAlfa(C("#4cc9f0"), 0.35f), 6, 0.22f, -0.22f, 0.55f, 0.5f);
        float[,] pe = { { -0.32f, -0.18f, 0.16f }, { 0.3f, -0.36f, 0.13f }, { -0.06f, -0.42f, 0.11f }, { 0.4f, 0.05f, 0.12f }, { -0.38f, 0.3f, 0.1f } };
        for (int i = 0; i < pe.GetLength(0); i++)
        {
            var e = SR("Estrellita", Dibujos.Estrella, Color.white, 6, accGalaxia.transform);
            e.transform.localPosition = new Vector3(pe[i, 0], pe[i, 1], 0f);
            e.transform.localScale = Vector3.one * pe[i, 2];
            estrellitas.Add(e);
        }
        Pieza(accGalaxia.transform, Dibujos.AnilloAtras, C("#ff70a6"), 4, 0f, -0.1f, 2.1f, 0.6f, -12f);
        Pieza(accGalaxia.transform, Dibujos.AnilloFrente, C("#ff70a6"), 6, 0f, -0.1f, 2.1f, 0.6f, -12f);

        // Burbuja del escudo
        burbuja = SR("Escudo", Dibujos.Circulo, new Color(0.6f, 0.9f, 1f, 0.22f), 11, jugador);
        burbuja.transform.localScale = Vector3.one * 1.95f;

        rastroSR = new SpriteRenderer[RASTRO, 6];
        for (int i = 0; i < RASTRO; i++)
            for (int k = 0; k < 6; k++)
            {
                rastroSR[i, k] = SR("Rastro", Dibujos.Cuadro, ARCOIRIS[k], 4);
                rastroSR[i, k].transform.localScale = new Vector3(0.25f, 0.125f, 1f);
                rastroSR[i, k].enabled = false;
            }
    }

    void Parte(string n, Color c, int orden, float x, float y, float tam)
    {
        var p = SR(n, Dibujos.Circulo, c, orden, jugador);
        p.transform.localPosition = new Vector3(x, y, 0f);
        p.transform.localScale = Vector3.one * tam;
    }

    void CrearParticulas()
    {
        for (int i = 0; i < NPART; i++)
        {
            pSR[i] = SR("Chispa", Dibujos.Cuadro, Color.white, 9);
            pSR[i].transform.localScale = Vector3.one * 0.16f;
            pSR[i].enabled = false;
        }
    }

    // ---------- 4. PARTIDA ----------
    void NuevaPartida()
    {
        foreach (var o in obstaculos) Destroy(o.go);
        obstaculos.Clear();
        foreach (var e in estrellas) Destroy(e.t.gameObject);
        estrellas.Clear();
        rastro.Clear();
        jy = R; jvy = 0f; saltos = 0; impulsando = false;
        vel = VEL_INICIAL; distancia = 0f; siguiente = 10f;
        nEstrellas = 0; estrellasGuardadas = 0; revividas = 0; tiempoPartida = 0f; yaDuplico = false; estrellasExtra = 0; escudo = TieneEscudo(); invencible = 0f;
        mundoAct = 0; mundoPrev = 0; mezcla = 1f;
        nivel = 1; tiempoNivel = 0f;
        musica.Stop(); musica.clip = Sonidos.Musica[0]; musica.pitch = 1f;
    }

    int Puntos() => Mathf.FloorToInt(distancia * 3.2f) + nEstrellas * 10;

    Skin SkinActual()
    {
        foreach (var s in skins) if (s.id == datos.skin) return s;
        return skins[0];
    }

    bool TieneEscudo() => SkinActual().especial == Especial.Galaxia;

    Color ColorCuerpo()
    {
        var s = SkinActual();
        return s.arco ? Color.HSVToRGB(tiempo * 0.444f % 1f, 0.9f, 1f) : s.cuerpo;
    }

    // ---------- 5. CICLO PRINCIPAL (se ejecuta en cada cuadro) ----------
    void Update()
    {
        float dt = Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);
        EjecutarPendientes();   // avisos de AdMob y Google Play
        tiempo += dt;
        AjustarCamara();
        AplicarZonaSegura();

        if (Atras()) BotonAtras();

        if (estado == Estado.Jugando)
        {
            if (Toco()) Saltar();
            Actualizar(dt);
        }
        else if (estado == Estado.Inicio)
        {
            paisaje += 2.2f * dt;
            jy = R + Mathf.Abs(Mathf.Sin(tiempo * 3f)) * 1.25f;
        }

        if (estado == Estado.Jugando || estado == Estado.Inicio)
        {
            EmitirDestellos(dt);
            rastro.Insert(0, jy);
            if (rastro.Count > RASTRO) rastro.RemoveAt(rastro.Count - 1);
        }

        mezcla = Mathf.Min(1f, mezcla + dt / 1.5f);
        ActualizarParticulas(estado == Estado.Pausado || estado == Estado.Cuenta ? 0f : dt);
        CalcularPaleta();
        DibujarEscenario();
        DibujarJugador();
        ActualizarInterfaz(dt);
        ControlarMusica();
    }

    // ---------- 6. CONTROLES ----------
    bool Toco()
    {
        bool toque = false;
        Vector2 pos = Vector2.zero;
#if ENABLE_INPUT_SYSTEM
        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
        { toque = true; pos = Touchscreen.current.primaryTouch.position.ReadValue(); }
        else if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        { toque = true; pos = Mouse.current.position.ReadValue(); }
        if (Keyboard.current != null && (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.upArrowKey.wasPressedThisFrame))
            return true;
#else
        if (Input.GetMouseButtonDown(0)) { toque = true; pos = Input.mousePosition; }
        if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.UpArrow)) return true;
#endif
        // Si tocó un botón de arriba (pausa, menú, tienda), no saltamos
        return toque && !SobreBotonesHUD(pos);
    }

    // ¿Sigue presionado el dedo / botón / tecla?
    bool Presionado()
    {
#if ENABLE_INPUT_SYSTEM
        return (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed) ||
               (Mouse.current != null && Mouse.current.leftButton.isPressed) ||
               (Keyboard.current != null && (Keyboard.current.spaceKey.isPressed || Keyboard.current.upArrowKey.isPressed));
#else
        return Input.GetMouseButton(0) || Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.UpArrow);
#endif
    }

    bool Atras()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Escape);
#endif
    }

    void Saltar()
    {
        if (saltos >= 2) return;
        jvy = saltos == 0 ? SALTO : SALTO2;
        saltos++;
        impulsando = true; tiempoImpulso = 0f;
        AvanzarPista();
        Sonar(saltos == 1 ? Sonidos.Salto : Sonidos.Salto2);
        Chispas(JX, jy - R, saltos == 1 ? Color.white : AMARILLO, 10);
    }

    // ---------- 7. LÓGICA DEL JUEGO ----------
    void Actualizar(float dt)
    {
        // Velocidad: cada nivel arranca más rápido y, dentro del nivel, sigue acelerando
        tiempoNivel += dt; tiempoPartida += dt;
        float objetivo = Mathf.Min(VEL_MAX, VelocidadNivel(nivel) + tiempoNivel * ACELERACION);
        vel = Mathf.MoveTowards(vel, objetivo, 4f * dt);   // el acelerón del nuevo nivel se siente pero no es brusco
        distancia += vel * dt;
        paisaje += vel * dt;
        invencible = Mathf.Max(0f, invencible - dt);

        // ¿Subió de nivel?
        if (tiempoNivel >= SEG_NIVEL)
        {
            nivel++; tiempoNivel = 0f;
            if (nivel > datos.nivelMax) { datos.nivelMax = nivel; datos.Guardar(); }
            Evento("nivel_alcanzado", ("nivel", nivel));
            int m = (nivel - 1) % mundos.Length;   // el escenario va rotando de colores
            mundoPrev = mundoAct; mundoAct = m; mezcla = 0f;
            MostrarCartelNivel(); Sonar(Sonidos.Mundo); Vibrar();
            musica.clip = Sonidos.Musica[m];
            musica.pitch = 1f + Mathf.Min(0.35f, (nivel - 1) * 0.035f);   // la música también se acelera
            if (datos.musica) musica.Play();
        }

        // Física del salto
        float g = GRAVEDAD;
        if (impulsando)
        {
            if (Presionado() && jvy > 0f && tiempoImpulso < IMPULSO_MAX) { g *= GRAVEDAD_IMPULSO; tiempoImpulso += dt; }
            else impulsando = false;   // al soltar, ya no sube más
        }
        jvy -= g * dt;
        jy += jvy * dt;
        if (jy <= R) { jy = R; jvy = 0f; saltos = 0; }

        // Nuevos obstáculos
        siguiente -= vel * dt;
        if (siguiente <= 0f) CrearObstaculo();

        // Mover obstáculos
        for (int i = obstaculos.Count - 1; i >= 0; i--)
        {
            var o = obstaculos[i];
            o.x -= (vel + (o.tipo == "volador" ? 1.9f : 0f)) * dt;
            o.fase += dt * 4f;
            PosicionarObs(o);
            if (o.x + o.w < -1f) { Destroy(o.go); obstaculos.RemoveAt(i); }
        }

        // Mover y recoger estrellas
        for (int i = estrellas.Count - 1; i >= 0; i--)
        {
            var s = estrellas[i];
            s.x -= vel * dt; s.giro += dt * 4f;
            if (SkinActual().especial == Especial.Arcoiris)   // poder: imán
            {
                var hacia = new Vector2(JX - s.x, jy - s.y);
                if (hacia.magnitude < IMAN) { var m = hacia.normalized * 18f * dt; s.x += m.x; s.y += m.y; }
            }
            s.t.position = new Vector3(s.x, s.y, 0f);
            s.t.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(s.giro) * 23f);
            bool tomada = Vector2.Distance(new Vector2(s.x, s.y), new Vector2(JX, jy)) < R + 0.44f;
            if (tomada)
            {
                nEstrellas += SkinActual().especial == Especial.Oro ? 2 : 1;   // poder: estrellas x2
                Chispas(s.x, s.y, AMARILLO, 8); Sonar(Sonidos.Estrella);
            }
            if (tomada || s.x < -1f) { Destroy(s.t.gameObject); estrellas.RemoveAt(i); }
        }

        // Choques (zona un poco más chica que el dibujo, para que sea justo)
        if (invencible <= 0f)
        {
            foreach (var o in obstaculos)
            {
                Zona(o, out float zx, out float zy, out float zw, out float zh);
                float cx = Mathf.Clamp(JX, zx, zx + zw), cy = Mathf.Clamp(jy, zy, zy + zh);
                if (new Vector2(JX - cx, jy - cy).magnitude < R * 0.85f)
                {
                    if (escudo) { RomperEscudo(); break; }   // poder: escudo
                    Perder(); return;
                }
            }
        }
    }

    void Zona(Obs o, out float x, out float y, out float w, out float h)
    {
        if (o.tipo == "pico") { x = o.x + 0.28f; y = 0f; w = o.w - 0.56f; h = o.h - 0.5f; }
        else if (o.tipo == "volador") { float yy = o.yb + Mathf.Sin(o.fase) * 0.19f; x = o.x + 0.125f; y = yy - 0.34f; w = o.w - 0.25f; h = 0.69f; }
        else { x = o.x + 0.125f; y = 0f; w = o.w - 0.25f; h = o.h - 0.09f; }
    }

    static float VelocidadNivel(int n) => Mathf.Min(VEL_MAX, VEL_INICIAL + (n - 1) * SUBIDA_NIVEL);

    // Dificultad por nivel:
    //  Nivel 1: picos y cajas sueltas
    //  Nivel 2: aparecen las nubes gruñonas y cajas más anchas
    //  Nivel 3: picos dobles
    //  Nivel 4: combos caja + pico
    //  Nivel 5+: picos triples y nubes más frecuentes
    //  Cada nivel: más velocidad y obstáculos más juntos
    void CrearObstaculo()
    {
        float r = Random.value;
        float x0 = W + 0.6f;
        float probVolador = nivel < 2 ? 0f : Mathf.Min(0.35f, 0.15f + nivel * 0.03f);
        float probCombo = nivel < 3 ? 0f : Mathf.Min(0.45f, (nivel - 2) * 0.1f);

        if (r < probVolador)
        {
            // Nube gruñona: vuela a media altura. Se esquiva quedándose en el suelo.
            var o = NuevoObs(x0, "volador");
            o.w = 1.44f; o.h = 0.81f; o.yb = 3f;
            o.go = CrearVolador();
            for (int i = 0; i < 3; i++) CrearEstrella(o.x + i * 0.94f, 0.81f);
        }
        else if (Random.value < probCombo)
        {
            // Combo: varios obstáculos pegados que se saltan de una vez
            int tipo = Random.Range(0, nivel >= 5 ? 3 : (nivel >= 4 ? 2 : 1));
            if (tipo == 0) { NuevoPico(x0); NuevoPico(x0 + 1.31f); }                       // pico doble
            else if (tipo == 1) { var c = NuevaCaja(x0, 1.06f, 1.6f); NuevoPico(x0 + c.w); } // caja + pico
            else { NuevoPico(x0); NuevoPico(x0 + 1.31f); NuevoPico(x0 + 2.62f); }           // pico triple
            float alto = tipo == 1 ? 1.6f : 1.31f;
            if (Random.value < 0.5f) ArcoEstrellas(x0 + 1.3f, alto);
        }
        else
        {
            Obs o;
            if (r < 0.5f) o = NuevoPico(x0);
            else
            {
                float anchoMax = nivel >= 2 ? 2.62f : 1.75f;
                float altoMax = Mathf.Min(2.9f, 2.25f + (nivel - 1) * 0.1f);   // cajas un poco más altas cada nivel
                o = NuevaCaja(x0, Random.Range(1.06f, anchoMax), Random.Range(1.12f, altoMax));
            }
            if (Random.value < 0.6f) ArcoEstrellas(o.x + o.w / 2f, o.h);
        }

        // Espacio hasta el siguiente: se achica con cada nivel, pero siempre deja tiempo de reaccionar
        float apretado = Mathf.Max(0.45f, 1f - (nivel - 1) * 0.07f);
        siguiente = Random.Range(7.2f, 13.4f) * apretado + vel * 0.38f;
    }

    // Arco de 4 estrellas sobre un obstáculo, a una altura al azar:
    //  - bajas: se toman con un toque rápido (brinco bajito)
    //  - altas: hay que dejar presionado para el brinco alto
    //  - muy altas (desde el nivel 2): hace falta el doble salto
    void ArcoEstrellas(float cx, float alto)
    {
        float r = Random.value;
        float probMuyAlta = nivel < 2 ? 0f : Mathf.Min(0.3f, 0.1f + nivel * 0.03f);
        float cima, curva;
        if (r < probMuyAlta) { cima = Mathf.Max(alto + 4f, 7f); curva = 1f; }
        else if (r < probMuyAlta + (1f - probMuyAlta) * 0.5f) { cima = alto + 1.4f; curva = 0.5f; }
        else { cima = Mathf.Min(alto + 3.4f, 5.4f); curva = 1.25f; }
        for (int i = 0; i < 4; i++)
            CrearEstrella(cx + (i - 1.5f) * 1.06f, cima - curva + Mathf.Sin((i + 0.5f) / 4f * Mathf.PI) * curva);
    }

    Obs NuevoObs(float x, string tipo)
    {
        var o = new Obs { x = x, tipo = tipo, fase = Random.value * 6f };
        obstaculos.Add(o);
        return o;
    }

    Obs NuevoPico(float x)
    {
        var o = NuevoObs(x, "pico");
        o.w = 1.31f; o.h = 1.31f;
        o.go = CrearPico(o.w, o.h, COLORES[Random.Range(0, COLORES.Length)]);
        PosicionarObs(o);
        return o;
    }

    Obs NuevaCaja(float x, float w, float h)
    {
        var o = NuevoObs(x, "caja");
        o.w = w; o.h = h;
        o.go = CrearCaja(o.w, o.h, COLORES[Random.Range(0, COLORES.Length)]);
        PosicionarObs(o);
        return o;
    }

    void PosicionarObs(Obs o)
    {
        float y = o.tipo == "volador" ? o.yb + Mathf.Sin(o.fase) * 0.19f : 0f;
        o.go.transform.position = new Vector3(o.x, y, 0f);
    }

    GameObject CrearCaja(float w, float h, Color col)
    {
        var p = new GameObject("Caja").transform;
        var cuerpo = SR("Cuerpo", Dibujos.Redondeado, col, 1, p);
        cuerpo.transform.localPosition = new Vector3(w / 2f, h / 2f, 0f);
        cuerpo.transform.localScale = new Vector3(w, h, 1f);
        var luz = SR("Luz", Dibujos.Cuadro, new Color(1f, 1f, 1f, 0.33f), 2, p);
        luz.transform.localPosition = new Vector3(w / 2f, h - 0.25f, 0f);
        luz.transform.localScale = new Vector3(w - 0.38f, 0.19f, 1f);
        var sombra = SR("Sombra", Dibujos.Cuadro, new Color(0f, 0f, 0f, 0.13f), 2, p);
        sombra.transform.localPosition = new Vector3(w / 2f, 0.125f, 0f);
        sombra.transform.localScale = new Vector3(w, 0.25f, 1f);
        return p.gameObject;
    }

    GameObject CrearPico(float w, float h, Color col)
    {
        var p = new GameObject("Pico").transform;
        var t = SR("Cuerpo", Dibujos.Triangulo, col, 1, p);
        t.transform.localPosition = new Vector3(w / 2f, h / 2f, 0f);
        t.transform.localScale = new Vector3(w, h, 1f);
        return p.gameObject;
    }

    GameObject CrearVolador()
    {
        var p = new GameObject("NubeGrunona").transform;
        Pieza(p, Dibujos.Circulo, Color.white, 1, 0.72f, 0f, 1.5f, 0.88f);
        Pieza(p, Dibujos.Circulo, Color.white, 1, 0.31f, 0.06f, 0.75f, 0.62f);
        Pieza(p, Dibujos.Circulo, Color.white, 1, 1.13f, 0.06f, 0.75f, 0.62f);
        Pieza(p, Dibujos.Circulo, OSCURO, 2, 0.5f, 0.03f, 0.16f, 0.16f);
        Pieza(p, Dibujos.Circulo, OSCURO, 2, 0.94f, 0.03f, 0.16f, 0.16f);
        Pieza(p, Dibujos.Cuadro, OSCURO, 2, 0.47f, 0.2f, 0.28f, 0.07f, -20f);   // cejas enojadas
        Pieza(p, Dibujos.Cuadro, OSCURO, 2, 0.97f, 0.2f, 0.28f, 0.07f, 20f);
        Pieza(p, Dibujos.Cuadro, C("#ff70a6"), 2, 0.72f, -0.38f, 1.2f, 0.09f);
        return p.gameObject;
    }

    void Pieza(Transform p, Sprite s, Color c, int orden, float x, float y, float sx, float sy, float rot = 0f)
    {
        var r = SR("Pieza", s, c, orden, p);
        r.transform.localPosition = new Vector3(x, y, 0f);
        r.transform.localScale = new Vector3(sx, sy, 1f);
        r.transform.localRotation = Quaternion.Euler(0f, 0f, rot);
    }

    void CrearEstrella(float x, float y)
    {
        var t = new GameObject("Estrella").transform;
        var borde = SR("Borde", Dibujos.Estrella, C("#fb5607"), 0, t);
        borde.transform.localScale = Vector3.one * 0.95f;
        var cuerpo = SR("Cuerpo", Dibujos.Estrella, AMARILLO, 1, t);
        cuerpo.transform.localScale = Vector3.one * 0.78f;
        t.position = new Vector3(x, y, 0f);
        estrellas.Add(new Est { x = x, y = y, giro = Random.value * 6f, t = t });
    }

    void RomperEscudo()
    {
        escudo = false;
        invencible = 1.3f;
        Chispas(JX, jy, C("#4cc9f0"), 16);
        Chispas(JX, jy, C("#ff70a6"), 12);
        Sonar(Sonidos.Choque);
        Vibrar();
    }

    void Perder()
    {
        estado = Estado.Fin;
        Chispas(JX, jy, SkinActual().arco ? AMARILLO : SkinActual().cuerpo, 24);
        Sonar(Sonidos.Choque);
        Vibrar();
        int p = Puntos();
        bool nuevo = p > datos.record;
        if (nuevo) datos.record = p;
        int nuevas = nEstrellas - estrellasGuardadas;
        datos.estrellas += nuevas;   // las estrellas van a tu monedero
        estrellasGuardadas = nEstrellas;
        datos.Guardar();
        derrotasSesion++;
        Evento("partida_fin", ("nivel", nivel), ("puntos", p), ("estrellas", nEstrellas),
               ("revividas", revividas), ("segundos", Mathf.RoundToInt(tiempoPartida)), ("personaje", datos.skin));
        PintarFin(p, nuevo, nuevas);
        Mostrar("fin");
    }

    void Revivir()
    {
        revividas++;
        escudo = TieneEscudo();   // la Galaxia recupera su escudo al revivir
        invencible = 2f;
        for (int i = obstaculos.Count - 1; i >= 0; i--)
            if (obstaculos[i].x < 8.1f) { Destroy(obstaculos[i].go); obstaculos.RemoveAt(i); }
        jy = R; jvy = 0f; saltos = 0; impulsando = false;
        Mostrar(null);
        StartCoroutine(CuentaRegresiva());
    }

    // ---------- 8. DIBUJAR EL ESCENARIO ----------
    void CalcularPaleta()
    {
        Mundo A = mundos[mundoPrev], B = mundos[mundoAct];
        float k = mezcla;
        for (int i = 0; i < 3; i++)
        {
            pCielo[i] = Color.Lerp(A.cielo[i], B.cielo[i], k);
            pColinas[i] = Color.Lerp(A.colinas[i], B.colinas[i], k);
        }
        pSol = Color.Lerp(A.sol, B.sol, k);
        pSuelo = Color.Lerp(A.suelo, B.suelo, k);
        pFranja = Color.Lerp(A.franja, B.franja, k);
        pPasto = Color.Lerp(A.pasto, B.pasto, k);
        pNoche = Mathf.Lerp(A.noche, B.noche, k);
    }

    static Color ConAlfa(Color c, float a) { c.a = a; return c; }

    void DibujarEscenario()
    {
        // Cielo degradado: solo se repinta cuando cambian los colores
        if (cieloK != mezcla || cieloA != mundoPrev || cieloB != mundoAct)
        {
            cieloK = mezcla; cieloA = mundoPrev; cieloB = mundoAct;
            for (int j = 0; j < 64; j++)
            {
                float t = 1f - j / 63f;
                Color c = t < 0.6f ? Color.Lerp(pCielo[0], pCielo[1], t / 0.6f) : Color.Lerp(pCielo[1], pCielo[2], (t - 0.6f) / 0.4f);
                for (int i = 0; i < 4; i++) pxCielo[j * 4 + i] = c;
            }
            texCielo.SetPixels(pxCielo);
            texCielo.Apply();
        }
        cielo.transform.position = new Vector3(W / 2f, 0f, 0f);
        cielo.transform.localScale = new Vector3(W + 1f, TECHO / 16f + 0.1f, 1f);
        cam.backgroundColor = pSuelo;

        for (int i = 0; i < estrellasCielo.Length; i++)
        {
            var e = estrellasCielo[i];
            e.enabled = pNoche > 0.01f;
            if (!e.enabled) continue;
            e.transform.position = new Vector3(ecDatos[i].x * W, ecDatos[i].y, 0f);
            e.color = ConAlfa(Color.white, pNoche * (0.5f + 0.5f * Mathf.Sin(tiempo * 3f + ecDatos[i].z)));
        }

        var posSol = new Vector3(W * 0.75f, 11.875f, 0f);
        halo.transform.position = posSol; halo.color = ConAlfa(pSol, 0.25f);
        sol.transform.position = posSol; sol.color = pSol;
        luna.transform.position = posSol + new Vector3(0.62f, 0.375f, 0f);
        luna.color = ConAlfa(pCielo[0], pNoche);

        Color colNube = ConAlfa(Color.white, pNoche > 0.5f ? 0.27f : 0.87f);
        foreach (var n in nubesSR) n.color = colNube;
        for (int i = 0; i < nubes.Length; i++)
        {
            float x = Mathf.Repeat(i * 4.06f - paisaje * 0.05f, W + 3.75f) - 1.875f;
            float y = TECHO - (70f + (i * 48) % 140) / 32f;
            nubes[i].position = new Vector3(x, y, 0f);
        }

        for (int c = 0; c < 3; c++)
        {
            Vector3 tam = Dibujos.Colinas[c].bounds.size;
            float off = Mathf.Repeat(paisaje * factorColina[c], W);
            for (int k = 0; k < 2; k++)
            {
                var s = colinasSR[c, k];
                s.color = pColinas[c];
                s.transform.position = new Vector3(-off + k * W, 0f, 0f);
                s.transform.localScale = new Vector3(W / tam.x + 0.02f, altoColina[c] / tam.y, 1f);
            }
        }

        suelo.color = pSuelo;
        suelo.transform.position = new Vector3(W / 2f, -2.4f, 0f);
        suelo.transform.localScale = new Vector3(W + 2f, 4.8f, 1f);
        pasto.color = pPasto;
        pasto.transform.position = new Vector3(W / 2f, -0.155f, 0f);
        pasto.transform.localScale = new Vector3(W + 2f, 0.31f, 1f);
        float mov = Mathf.Repeat(paisaje, 1.25f);
        for (int i = 0; i < franjas.Count; i++)
        {
            franjas[i].color = pFranja;
            franjas[i].transform.position = new Vector3(i * 1.25f - mov - 0.6f, -0.31f, 0f);
        }
    }

    void DibujarJugador()
    {
        jugador.position = new Vector3(JX, jy, 0f);
        float estira = Mathf.Clamp(jvy / 94f, -0.25f, 0.25f);    // se estira al subir y se aplasta al caer
        jugador.localScale = new Vector3(1f - estira * 0.6f, 1f + estira, 1f);
        bool parpadea = invencible > 0f && Mathf.FloorToInt(tiempo * 12f) % 2 == 1;
        jugador.gameObject.SetActive(!parpadea);
        var sk = SkinActual();
        jCuerpo.color = ColorCuerpo();
        Color brillo = sk.brillo;
        if (sk.especial == Especial.Oro) brillo.a = 0.6f + 0.4f * Mathf.Sin(tiempo * 6f);        // brilla como metal
        if (sk.especial == Especial.Galaxia) brillo.a = 0.55f;                                     // nebulosa rosa
        jBrillo.color = brillo;
        accOro.SetActive(sk.especial == Especial.Oro);
        accGalaxia.SetActive(sk.especial == Especial.Galaxia);
        if (sk.especial == Especial.Galaxia)
            for (int i = 0; i < estrellitas.Count; i++)
                estrellitas[i].color = ConAlfa(Color.white, 0.45f + 0.55f * Mathf.Abs(Mathf.Sin(tiempo * 2.5f + i * 1.7f)));
        burbuja.enabled = sk.especial == Especial.Galaxia && (escudo || estado == Estado.Inicio);
        if (burbuja.enabled) burbuja.transform.localScale = Vector3.one * (1.95f + 0.06f * Mathf.Sin(tiempo * 5f));
        Color[] estela = sk.especial == Especial.Oro ? ESTELA_ORO : sk.especial == Especial.Galaxia ? ESTELA_GALAXIA : ARCOIRIS;

        for (int i = 0; i < RASTRO; i++)
            for (int k = 0; k < 6; k++)
            {
                var s = rastroSR[i, k];
                bool on = i > 0 && i < rastro.Count;
                s.enabled = on;
                if (!on) continue;
                s.transform.position = new Vector3(JX - i * 0.22f, rastro[i] + 0.375f - k * 0.125f, 0f);
                s.color = ConAlfa(estela[k], 1f - (float)i / rastro.Count);
            }
    }

    // ---------- 9. EFECTOS ----------
    void Chispas(float x, float y, Color c, int n)
    {
        for (int k = 0; k < n; k++)
        {
            int i = pSig; pSig = (pSig + 1) % NPART;
            pPos[i] = new Vector2(x, y);
            pVel[i] = new Vector2(Random.Range(-5f, 1.9f), Random.Range(1.25f, 8.1f));
            pVida[i] = Random.Range(0.3f, 0.7f);
            pSR[i].color = c;
            pSR[i].enabled = true;
        }
    }

    // Los personajes especiales sueltan destellos detrás
    void EmitirDestellos(float dt)
    {
        var e = SkinActual().especial;
        if (e == Especial.Ninguno || !jugador.gameObject.activeSelf) return;
        destelloT -= dt;
        if (destelloT > 0f) return;
        destelloT = 0.06f;
        Color c = e == Especial.Oro ? (Random.value < 0.5f ? Color.white : C("#ffd60a"))
                : e == Especial.Galaxia ? (Random.value < 0.5f ? Color.white : C("#4cc9f0"))
                : Color.HSVToRGB(Random.value, 0.8f, 1f);
        int i = pSig; pSig = (pSig + 1) % NPART;
        pPos[i] = new Vector2(JX - 0.5f, jy + Random.Range(-0.45f, 0.45f));
        pVel[i] = new Vector2(Random.Range(-4f, -2f), Random.Range(0f, 2.5f));
        pVida[i] = Random.Range(0.35f, 0.6f);
        pSR[i].color = c;
        pSR[i].enabled = true;
    }

    void ActualizarParticulas(float dt)
    {
        for (int i = 0; i < NPART; i++)
        {
            if (pVida[i] <= 0f) { if (pSR[i].enabled) pSR[i].enabled = false; continue; }
            pVel[i].y -= 28f * dt;
            pPos[i] += pVel[i] * dt;
            pVida[i] -= dt;
            pSR[i].transform.position = pPos[i];
            pSR[i].color = ConAlfa(pSR[i].color, Mathf.Clamp01(pVida[i] * 1.6f));
        }
    }

    void Sonar(AudioClip c)
    {
        if (datos.sonido && c != null) sfx.PlayOneShot(c, 0.8f);
    }

    void Vibrar()
    {
        if (!datos.vibracion) return;
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
        Handheld.Vibrate();
#endif
    }

    void ControlarMusica()
    {
        bool debe = estado == Estado.Jugando && datos.musica;
        if (debe && !musica.isPlaying)
        {
            if (musica.time > 0f) musica.UnPause(); else musica.Play();
        }
        else if (!debe && musica.isPlaying) musica.Pause();
    }

    // Si el usuario sale de la app (llamada, notificación), el juego se pausa solo
    void OnApplicationPause(bool pausada)
    {
        if (pausada && estado == Estado.Jugando) Pausar();
    }
}
