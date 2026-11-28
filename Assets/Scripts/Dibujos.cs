using UnityEngine;

// Crea las figuras del juego con código (círculo, caja, pico, estrella, colinas, botones).
// Así no necesitas dibujar ni importar imágenes para empezar. Todas son blancas
// y se pintan del color que quieras con SpriteRenderer.color o Image.color.
public static class Dibujos
{
    public static Sprite Circulo, Cuadro, Redondeado, Triangulo, Estrella, Franja, Boton;
    public static Sprite Corona, AnilloAtras, AnilloFrente;   // accesorios de los personajes especiales
    public static Sprite[] Colinas = new Sprite[3];
    static bool listo;
    static Vector2[] puntasEstrella;

    public static void Preparar()
    {
        if (listo && Circulo != null) return;
        listo = true;

        Circulo = Forma(64, (x, y) => Suave(0.5f - Vector2.Distance(new Vector2(x, y), new Vector2(0.5f, 0.5f)), 64));
        Cuadro = Forma(8, (x, y) => 1f);
        Redondeado = Forma(64, (x, y) => Suave(DistRedondeado(x, y, 0.18f), 64));
        Triangulo = Forma(64, (x, y) => Suave((1f - y) * 0.5f - Mathf.Abs(x - 0.5f), 64));

        puntasEstrella = new Vector2[10];
        for (int i = 0; i < 10; i++)
        {
            float a = Mathf.PI / 2f + i * Mathf.PI / 5f;
            float r = i % 2 == 0 ? 0.48f : 0.21f;
            puntasEstrella[i] = new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r);
        }
        Estrella = Forma(64, (x, y) => EnEstrella(x - 0.5f, y - 0.5f) ? 1f : 0f);

        // Franja inclinada del suelo; el punto de apoyo está arriba al centro
        Franja = Forma(32, (x, y) => { float s = (1f - y) * 0.5f; return (x >= s && x <= s + 0.5f) ? 1f : 0f; },
                       new Vector2(0.5f, 1f));

        // Botón redondeado que se estira sin deformar las esquinas ("9-slice")
        Boton = Forma(64, (x, y) => Suave(DistRedondeado(x, y, 0.44f), 64), null, -1, new Vector4(28, 28, 28, 28));

        // Corona de 3 picos (personaje Oro)
        Corona = Forma(64, (x, y) =>
        {
            float lado = Mathf.Min(x - 0.04f, 0.96f - x);
            float t = Mathf.Min(Mathf.Abs(x - 0.12f), Mathf.Min(Mathf.Abs(x - 0.5f), Mathf.Abs(x - 0.88f)));
            float techo = Mathf.Max(0.45f, 1f - t * 2.4f);
            return Suave(Mathf.Min(Mathf.Min(lado, (techo - y) * 0.45f), y - 0.02f), 64);
        });

        // Anillo de planeta (personaje Galaxia), partido en dos: la mitad de atrás va detrás del cuerpo
        AnilloAtras = Forma(128, (x, y) => y > 0.5f ? Anillo(x, y) : 0f);
        AnilloFrente = Forma(128, (x, y) => y <= 0.5f ? Anillo(x, y) : 0f);

        // Tres capas de colinas que se repiten sin cortes de lado a lado
        int[] k1 = { 2, 3, 4 };
        int[] k2 = { 5, 7, 9 };
        for (int c = 0; c < 3; c++)
        {
            int a = k1[c], b = k2[c];
            float fase = c * 1.3f;
            Colinas[c] = Forma(256, (x, y) =>
            {
                float h = 0.55f + 0.25f * Mathf.Sin(2f * Mathf.PI * a * x + fase) + 0.12f * Mathf.Sin(2f * Mathf.PI * b * x + fase * 2f);
                return Mathf.Clamp01((h - y) * 64f + 0.5f);
            }, new Vector2(0f, 0f), 64);
        }
    }

    // Crea una textura n x alto, píxel por píxel, y la convierte en Sprite de 1 unidad de ancho
    static Sprite Forma(int n, System.Func<float, float, float> alfa, Vector2? pivote = null, int alto = -1, Vector4? borde = null)
    {
        int h = alto > 0 ? alto : n;
        var tex = new Texture2D(n, h, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        var px = new Color32[n * h];
        for (int j = 0; j < h; j++)
            for (int i = 0; i < n; i++)
            {
                float v = Mathf.Clamp01(alfa((i + 0.5f) / n, (j + 0.5f) / h));
                px[j * n + i] = new Color32(255, 255, 255, (byte)(v * 255f));
            }
        tex.SetPixels32(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, n, h), pivote ?? new Vector2(0.5f, 0.5f), n, 0,
                             SpriteMeshType.FullRect, borde ?? Vector4.zero);
    }

    static float Anillo(float x, float y)
    {
        float r = Vector2.Distance(new Vector2(x, y), new Vector2(0.5f, 0.5f));
        return Suave(0.07f - Mathf.Abs(r - 0.4f), 128);
    }

    // Bordes suaves (antialias)
    static float Suave(float distancia, int tam) => Mathf.Clamp01(distancia * tam + 0.5f);

    static float DistRedondeado(float x, float y, float r)
    {
        float qx = Mathf.Abs(x - 0.5f) - (0.5f - r);
        float qy = Mathf.Abs(y - 0.5f) - (0.5f - r);
        float fuera = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0f);
        return r - fuera;
    }

    static bool EnEstrella(float x, float y)
    {
        bool dentro = false;
        for (int i = 0, j = 9; i < 10; j = i++)
        {
            Vector2 a = puntasEstrella[i], b = puntasEstrella[j];
            if ((a.y > y) != (b.y > y) && x < (b.x - a.x) * (y - a.y) / (b.y - a.y) + a.x) dentro = !dentro;
        }
        return dentro;
    }
}
