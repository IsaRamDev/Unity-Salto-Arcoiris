using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// =====================================================================
//  SALTO ARCOÍRIS: TUTORIAL
//
//  - La primera vez que tocas "Jugar" salen 5 tarjetas con dibujos:
//    saltar, doble salto, obstáculos, estrellas y botones (pausa / revivir).
//  - Durante esa primera partida aparecen pistas: "¡Toca para saltar!" y
//    "¡Toca otra vez en el aire!" hasta que lo haces.
//  - Se puede volver a ver en Ajustes > Cómo jugar.
// =====================================================================
public partial class Juego
{
    const int PASOS_TUTORIAL = 5;
    readonly List<GameObject> tutDibujos = new List<GameObject>();
    readonly List<Image> tutPuntos = new List<Image>();
    Text txtTutorial, txtTutBoton;
    int tutPaso;
    bool tutAntesDeJugar;   // true: al terminar empieza la partida; false: regresa a Ajustes

    int pista;              // 0 = sin pista, 1 = "toca para saltar", 2 = "toca otra vez"
    Text txtPista;

    void CrearPanelTutorial()
    {
        var c = Panel("tutorial", new Color(0.23f, 0.05f, 0.25f, 0.92f));
        TxtCol(c, T("como_jugar"), 90, AMARILLO, 120);

        var escena = Contenedor(c, "Dibujo", 520);
        for (int i = 0; i < PASOS_TUTORIAL; i++)
        {
            var d = NuevoRT("Paso" + (i + 1), escena); Estirar(d);
            DibujarPaso(i, d);
            tutDibujos.Add(d.gameObject);
        }

        txtTutorial = TxtCol(c, "", 56, Color.white, 200);

        var fila = NuevoRT("Puntos", c);
        var fle = fila.gameObject.AddComponent<LayoutElement>(); fle.preferredWidth = 880; fle.preferredHeight = 40;
        Fila(fila, 18);
        for (int i = 0; i < PASOS_TUTORIAL; i++)
        {
            var p = NuevoRT("Punto", fila);
            var ple = p.gameObject.AddComponent<LayoutElement>(); ple.preferredWidth = 26; ple.preferredHeight = 26;
            var img = p.gameObject.AddComponent<Image>(); img.sprite = Dibujos.Circulo; img.raycastTarget = false;
            tutPuntos.Add(img);
        }

        txtTutBoton = Btn(c, "", AMARILLO, OSCURO, SiguientePaso).GetComponentInChildren<Text>();
        Enlace(c, T("saltar_tutorial"), () => { Evento("tutorial_saltado", ("paso", tutPaso + 1)); TerminarTutorial(); });
    }

    // Una figura dentro del dibujo (posición desde el centro, en píxeles)
    Image Fig(RectTransform padre, Sprite s, Color c, float x, float y, float w, float h, float rot = 0f)
    {
        var r = NuevoRT("Fig", padre);
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.5f);
        r.anchoredPosition = new Vector2(x, y); r.sizeDelta = new Vector2(w, h);
        r.localRotation = Quaternion.Euler(0f, 0f, rot);
        var img = r.gameObject.AddComponent<Image>(); img.sprite = s; img.color = c; img.raycastTarget = false;
        if (s == Dibujos.Boton || s == Dibujos.Redondeado) img.type = s == Dibujos.Boton ? Image.Type.Sliced : Image.Type.Simple;
        return img;
    }

    void Personaje(RectTransform padre, Skin s, float x, float y, float tam)
    {
        var cuerpo = Miniatura(padre, s, tam, out _);
        var cont = (RectTransform)cuerpo.transform.parent;
        cont.anchorMin = cont.anchorMax = cont.pivot = new Vector2(0.5f, 0.5f);
        cont.anchoredPosition = new Vector2(x, y); cont.sizeDelta = new Vector2(tam, tam);
    }

    void Flecha(RectTransform padre, float x, float y, float rot = 0f)
    {
        var r = NuevoRT("Flecha", padre);
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.5f);
        r.anchoredPosition = new Vector2(x, y); r.sizeDelta = new Vector2(80, 110);
        r.localRotation = Quaternion.Euler(0f, 0f, rot);
        Fig(r, Dibujos.Cuadro, Color.white, 0f, -20f, 24f, 60f);
        Fig(r, Dibujos.Triangulo, Color.white, 0f, 25f, 74f, 56f);
    }

    void Suelo(RectTransform d)
    {
        Fig(d, Dibujos.Cuadro, C("#7b2cbf"), 0f, -232f, 800f, 56f);
        Fig(d, Dibujos.Cuadro, MENTA, 0f, -200f, 800f, 14f);
    }

    void Nube(RectTransform d, float x, float y)
    {
        Fig(d, Dibujos.Circulo, Color.white, x, y, 180f, 105f);
        Fig(d, Dibujos.Circulo, Color.white, x - 50f, y + 8f, 90f, 75f);
        Fig(d, Dibujos.Circulo, Color.white, x + 50f, y + 8f, 90f, 75f);
        Fig(d, Dibujos.Circulo, OSCURO, x - 26f, y + 4f, 20f, 20f);
        Fig(d, Dibujos.Circulo, OSCURO, x + 26f, y + 4f, 20f, 20f);
        Fig(d, Dibujos.Cuadro, OSCURO, x - 28f, y + 26f, 34f, 8f, -20f);
        Fig(d, Dibujos.Cuadro, OSCURO, x + 28f, y + 26f, 34f, 8f, 20f);
    }

    void DibujarPaso(int i, RectTransform d)
    {
        var chicle = skins[0];
        switch (i)
        {
            case 0:   // Saltar
                Suelo(d);
                Fig(d, Dibujos.Triangulo, ROSA, 150f, -125f, 140f, 140f);
                Personaje(d, chicle, -120f, 10f, 170f);
                Flecha(d, -120f, 170f);
                Fig(d, Dibujos.Circulo, new Color(1, 1, 1, 0.25f), 300f, 150f, 120f, 120f);   // "toque" en la pantalla
                Fig(d, Dibujos.Circulo, new Color(1, 1, 1, 0.6f), 300f, 150f, 50f, 50f);
                break;
            case 1:   // Doble salto
                Suelo(d);
                for (int k = 0; k < 7; k++)
                {
                    float t = k / 6f;
                    Fig(d, Dibujos.Circulo, new Color(1, 1, 1, 0.5f), -300f + t * 300f, -150f + Mathf.Sin(t * Mathf.PI * 0.5f) * 280f, 18f, 18f);
                }
                Personaje(d, chicle, 60f, 150f, 160f);
                Flecha(d, 210f, 110f);
                Flecha(d, 290f, 150f);
                Fig(d, Dibujos.Boton, AMARILLO, -230f, 150f, 150f, 90f);
                var x2 = Txt(Fig(d, Dibujos.Cuadro, new Color(0, 0, 0, 0), -230f, 150f, 150f, 90f).rectTransform, "x2", 60, OSCURO);
                Estirar(x2.rectTransform);
                break;
            case 2:   // Obstáculos
                Suelo(d);
                Fig(d, Dibujos.Triangulo, ROSA, -270f, -130f, 130f, 130f);
                Fig(d, Dibujos.Redondeado, AMARILLO, 0f, -110f, 150f, 170f);
                Nube(d, 270f, 40f);
                for (int k = 0; k < 3; k++) Fig(d, Dibujos.Cuadro, new Color(1, 1, 1, 0.45f), -330f + k * 30f, 120f - k * 50f, 140f, 10f);
                break;
            case 3:   // Estrellas -> personajes
                for (int k = 0; k < 3; k++) Fig(d, Dibujos.Estrella, AMARILLO, -310f + k * 95f, 30f + (k == 1 ? 40f : 0f), 100f, 100f);
                Flecha(d, -20f, 40f, -90f);
                Personaje(d, skins[skins.Length - 2], 140f, 40f, 170f);
                Personaje(d, skins[skins.Length - 1], 320f, 40f, 170f);
                break;
            case 4:   // Botones: pausa y revivir
                Fig(d, Dibujos.Boton, Color.white, -200f, 40f, 190f, 180f);
                var ii = Txt(Fig(d, Dibujos.Cuadro, new Color(0, 0, 0, 0), -200f, 40f, 190f, 180f).rectTransform, "II", 80, OSCURO);
                Estirar(ii.rectTransform);
                Fig(d, Dibujos.Boton, MENTA, 180f, 40f, 340f, 170f);
                var rv = Txt(Fig(d, Dibujos.Cuadro, new Color(0, 0, 0, 0), 180f, 40f, 340f, 170f).rectTransform,
                             T("revivir_anuncio").Split('\n')[0], 60, VERDE_OSCURO);
                Estirar(rv.rectTransform);
                break;
        }
    }

    void JugarDesdeInicio()
    {
        if (!datos.tutorialVisto) AbrirTutorial(true);
        else Empezar();
    }

    void AbrirTutorial(bool antesDeJugar)
    {
        tutAntesDeJugar = antesDeJugar;
        tutPaso = 0;
        PintarTutorial();
        Mostrar("tutorial");
        Evento("tutorial_inicio", ("primera_vez", datos.tutorialVisto ? 0 : 1));
    }

    void PintarTutorial()
    {
        for (int i = 0; i < tutDibujos.Count; i++) tutDibujos[i].SetActive(i == tutPaso);
        for (int i = 0; i < tutPuntos.Count; i++) tutPuntos[i].color = i == tutPaso ? AMARILLO : new Color(1, 1, 1, 0.3f);
        txtTutorial.text = T("tut_" + (tutPaso + 1));
        bool ultimo = tutPaso == PASOS_TUTORIAL - 1;
        txtTutBoton.text = !ultimo ? T("siguiente") : tutAntesDeJugar ? T("a_jugar") : T("cerrar");
    }

    void SiguientePaso()
    {
        if (tutPaso < PASOS_TUTORIAL - 1) { tutPaso++; PintarTutorial(); return; }
        Evento("tutorial_completo");
        TerminarTutorial();
    }

    void TerminarTutorial()
    {
        datos.tutorialVisto = true;
        datos.Guardar();
        if (tutAntesDeJugar) { Empezar(); pista = 1; }   // primera partida con pistas
        else Volver("ajustes");
    }

    // Se llama al saltar: avanza las pistas de la primera partida
    void AvanzarPista()
    {
        if (pista == 1) pista = 2;
        else if (pista == 2 && saltos == 2) pista = 0;
    }

    void ActualizarTutorial()
    {
        // El dibujo del tutorial "respira" para que no se vea tieso
        if (panelActual == "tutorial" && tutPaso < tutDibujos.Count)
            tutDibujos[tutPaso].transform.localPosition = new Vector3(0f, Mathf.Sin(tiempo * 3f) * 10f, 0f);

        if (pista > 0 && tiempoPartida > 25f) pista = 0;   // si ya entendió, no molestamos más
        bool ver = pista > 0 && estado == Estado.Jugando;
        txtPista.gameObject.SetActive(ver);
        if (!ver) return;
        txtPista.text = T(pista == 1 ? "pista_saltar" : "pista_doble");
        txtPista.transform.localScale = Vector3.one * (1f + 0.06f * Mathf.Sin(tiempo * 8f));
    }
}
