using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// =====================================================================
//  SALTO ARCOÍRIS: PREMIO DIARIO
//
//  - Un regalo en la esquina del inicio; brilla y tiene "!" cuando hay premio.
//  - Al abrir el juego, si hay premio, la ventanita sale sola.
//  - 7 días seguidos: 20, 30, 40, 50, 70, 100 y el día 7 un gran premio de 300.
//  - Si faltas un día, vuelves al día 1. Al completar la semana empieza otra.
//  - Se puede duplicar viendo un anuncio (más ingresos por anuncio con recompensa).
// =====================================================================
public partial class Juego
{
    static readonly int[] PREMIOS = { 20, 30, 40, 50, 70, 100, 300 };

    readonly List<Image> premioCeldas = new List<Image>();
    readonly List<Text> premioEstados = new List<Text>();
    Button btnReclamar, btnReclamarX2;
    Text txtPremioVuelve;
    RectTransform iconoPremio; GameObject insigniaPremio;

    static string Hoy() => System.DateTime.Now.ToString("yyyy-MM-dd");
    static string Ayer() => System.DateTime.Now.AddDays(-1).ToString("yyyy-MM-dd");

    bool PremioDisponible() => datos.premioUltimo != Hoy();

    // Cuántos días de la racha actual ya reclamó, y cuál toca hoy (0 a 6)
    void EstadoPremio(out int reclamados, out int toca)
    {
        if (datos.premioUltimo == Hoy()) { reclamados = datos.premioRacha; toca = datos.premioRacha - 1; return; }
        bool sigue = datos.premioUltimo == Ayer() && datos.premioRacha < PREMIOS.Length;
        reclamados = sigue ? datos.premioRacha : 0;
        toca = reclamados;
    }

    void CrearPanelPremio()
    {
        var c = Panel("premio", new Color(0.23f, 0.05f, 0.25f, 0.92f));
        c.GetComponent<VerticalLayoutGroup>().spacing = 26;
        TxtCol(c, T("premio_titulo"), 90, AMARILLO, 120);
        TxtCol(c, T("premio_explica"), 36, new Color(1, 1, 1, 0.85f), 100);

        for (int fila = 0; fila < 2; fila++)
        {
            var f = NuevoRT("Fila", c);
            var fle = f.gameObject.AddComponent<LayoutElement>(); fle.preferredWidth = 880; fle.preferredHeight = 250;
            Fila(f, 20);
            int desde = fila == 0 ? 0 : 4, hasta = fila == 0 ? 4 : PREMIOS.Length;
            for (int i = desde; i < hasta; i++) CrearCeldaPremio(f, i);
        }

        btnReclamar = Btn(c, "", AMARILLO, OSCURO, () => ReclamarPremio(false));
        btnReclamarX2 = Btn(c, T("reclamar_x2"), MENTA, VERDE_OSCURO, () => ReclamarPremio(true), 720, 120, 46);
        txtPremioVuelve = TxtCol(c, T("vuelve_manana"), 42, MENTA, 100);
        Enlace(c, T("cerrar"), () => Volver("inicio"));
    }

    void CrearCeldaPremio(RectTransform fila, int i)
    {
        bool grande = i == PREMIOS.Length - 1;
        var celda = NuevoRT("Dia" + (i + 1), fila);
        var le = celda.gameObject.AddComponent<LayoutElement>(); le.preferredWidth = grande ? 420 : 200; le.preferredHeight = 250;
        var img = celda.gameObject.AddComponent<Image>(); img.sprite = Dibujos.Boton; img.type = Image.Type.Sliced;
        var v = celda.gameObject.AddComponent<VerticalLayoutGroup>();
        v.padding = new RectOffset(8, 8, 14, 12); v.spacing = 4; v.childAlignment = TextAnchor.UpperCenter;
        v.childControlWidth = true; v.childControlHeight = true; v.childForceExpandWidth = false; v.childForceExpandHeight = false;

        var dia = Txt(celda, grande ? T("dia_n", i + 1) + " · " + T("gran_premio") : T("dia_n", i + 1), 32, Color.white);
        var dle = dia.gameObject.AddComponent<LayoutElement>(); dle.preferredWidth = le.preferredWidth - 16; dle.preferredHeight = 42;

        var ic = NuevoRT("Estrellas", celda);
        var icle = ic.gameObject.AddComponent<LayoutElement>(); icle.preferredWidth = grande ? 300 : 90; icle.preferredHeight = 90;
        if (grande)   // el gran premio lleva un montón de estrellas
        {
            Fig(ic, Dibujos.Estrella, C("#fb5607"), -85f, -8f, 78f, 78f, -12f);
            Fig(ic, Dibujos.Estrella, C("#fb5607"), 85f, -8f, 78f, 78f, 12f);
            Fig(ic, Dibujos.Estrella, AMARILLO, 0f, 0f, 100f, 100f);
        }
        else Fig(ic, Dibujos.Estrella, AMARILLO, 0f, 0f, 84f, 84f);

        var cant = Txt(celda, "+" + PREMIOS[i], grande ? 52 : 42, AMARILLO);
        var cle = cant.gameObject.AddComponent<LayoutElement>(); cle.preferredWidth = le.preferredWidth - 16; cle.preferredHeight = 52;
        var est = Txt(celda, "", 28, MENTA);
        var ele = est.gameObject.AddComponent<LayoutElement>(); ele.preferredWidth = le.preferredWidth - 16; ele.preferredHeight = 32;

        premioCeldas.Add(img); premioEstados.Add(est);
    }

    void CrearIconoPremio(RectTransform panelInicio)
    {
        var r = NuevoRT("Regalo", panelInicio);
        Colocar(r, new Vector2(0, 1), new Vector2(36, -30), new Vector2(160, 180));
        var fondo = r.gameObject.AddComponent<Image>(); fondo.color = new Color(0, 0, 0, 0);
        var b = r.gameObject.AddComponent<Button>(); b.targetGraphic = fondo;
        b.onClick.AddListener(() => { Sonar(Sonidos.Boton); AbrirPremio(); });

        iconoPremio = NuevoRT("Dibujo", r);
        Colocar(iconoPremio, new Vector2(0.5f, 1f), new Vector2(0, -6), new Vector2(150, 140));
        iconoPremio.pivot = new Vector2(0.5f, 0.5f); iconoPremio.anchoredPosition = new Vector2(0, -76);
        Fig(iconoPremio, Dibujos.Redondeado, ROSA, 0f, -22f, 112f, 84f);
        Fig(iconoPremio, Dibujos.Redondeado, C("#ff5c9d"), 0f, 26f, 130f, 34f);
        Fig(iconoPremio, Dibujos.Cuadro, AMARILLO, 0f, -10f, 24f, 116f);
        Fig(iconoPremio, Dibujos.Circulo, AMARILLO, -22f, 54f, 44f, 34f, 20f);
        Fig(iconoPremio, Dibujos.Circulo, AMARILLO, 22f, 54f, 44f, 34f, -20f);

        var ins = NuevoRT("Insignia", r);
        Colocar(ins, new Vector2(1, 1), new Vector2(-4, -4), new Vector2(52, 52));
        var iimg = ins.gameObject.AddComponent<Image>(); iimg.sprite = Dibujos.Circulo; iimg.color = C("#ef233c"); iimg.raycastTarget = false;
        var it = Txt(ins, "!", 40, Color.white); Estirar(it.rectTransform);
        insigniaPremio = ins.gameObject;

        var et = Txt(r, T("premio_titulo"), 26, Color.white, TextAnchor.LowerCenter, OSCURO);
        Estirar(et.rectTransform);
    }

    void AbrirPremio()
    {
        PintarPremio();
        Mostrar("premio");
    }

    void PintarPremio()
    {
        EstadoPremio(out int reclamados, out int toca);
        bool hay = PremioDisponible();
        for (int i = 0; i < premioCeldas.Count; i++)
        {
            bool hecho = i < reclamados, hoy = hay && i == toca;
            premioCeldas[i].color = hoy ? new Color(1f, 0.75f, 0.04f, 0.55f)
                                  : hecho ? new Color(0.02f, 0.84f, 0.63f, 0.3f)
                                  : new Color(1, 1, 1, 0.1f);
            premioEstados[i].text = hecho ? T("listo") : hoy ? T("hoy") : "";
        }
        btnReclamar.gameObject.SetActive(hay);
        btnReclamarX2.gameObject.SetActive(hay);
        txtPremioVuelve.gameObject.SetActive(!hay);
        if (hay) btnReclamar.GetComponentInChildren<Text>().text = T("reclamar", PREMIOS[toca]);
        btnReclamarX2.GetComponentInChildren<Text>().text = T(datos.sinAnuncios ? "reclamar_x2_gratis" : "reclamar_x2");
    }

    void ReclamarPremio(bool doble)
    {
        if (!PremioDisponible()) return;
        if (doble)
        {
            VerAnuncioRecompensado(T("anuncio_premio"), completo =>
            {
                if (completo) EntregarPremio(true);
                else Aviso(T("ver_completo"));
            });
            return;
        }
        EntregarPremio(false);
    }

    void EntregarPremio(bool doble)
    {
        if (!PremioDisponible()) return;
        EstadoPremio(out _, out int toca);
        int cantidad = PREMIOS[toca] * (doble ? 2 : 1);
        datos.estrellas += cantidad;
        datos.premioRacha = toca + 1;
        datos.premioUltimo = Hoy();
        datos.Guardar();
        Sonar(Sonidos.Compra);
        Aviso(T("mas_estrellas", cantidad));
        Evento("premio_diario", ("dia", toca + 1), ("doble", doble ? 1 : 0));
        PintarPremio();
        PintarInicio();
    }

    // El regalo del inicio salta y muestra "!" cuando hay premio
    void ActualizarIconoPremio()
    {
        if (iconoPremio == null || panelActual != "inicio") return;
        bool hay = PremioDisponible();
        insigniaPremio.SetActive(hay);
        float s = hay ? 1f + 0.07f * Mathf.Abs(Mathf.Sin(tiempo * 4f)) : 1f;
        iconoPremio.localScale = Vector3.one * s;
        iconoPremio.localRotation = Quaternion.Euler(0f, 0f, hay ? Mathf.Sin(tiempo * 8f) * 6f * Mathf.Max(0f, Mathf.Sin(tiempo * 1.5f)) : 0f);
    }
}
