using UnityEngine;

// Efectos y música generados con código. Más adelante puedes cambiarlos por
// archivos .wav u .ogg de verdad (por ejemplo de freesound.org o hechos en jsfxr).
public static class Sonidos
{
    const int SR = 44100; // muestras por segundo

    public static AudioClip Salto, Salto2, Estrella, Choque, Mundo, Boton, Compra;
    public static AudioClip[] Musica;

    static readonly int[] MELODIA = { 0, 4, 7, 12, 7, 4, 0, 4, 2, 5, 9, 14, 9, 5, 2, 5 };
    static readonly int[] BAJO = { 0, 0, 2, 2 };

    public static void Preparar(float[] tonosPorMundo)
    {
        Salto = Barrido("salto", 420f, 756f, 0.15f, Cuadrada, 0.22f);
        Salto2 = Barrido("salto2", 640f, 1150f, 0.15f, Cuadrada, 0.22f);
        Choque = Barrido("choque", 220f, 55f, 0.45f, Sierra, 0.35f);
        Boton = Barrido("boton", 700f, 700f, 0.05f, Triangular, 0.3f);
        Estrella = Notas("estrella", new[] { 988f, 1319f }, 0.06f, 0.14f, Triangular, 0.4f);
        Mundo = Notas("mundo", new[] { 523f, 659f, 784f, 1047f }, 0.09f, 0.18f, Triangular, 0.35f);
        Compra = Notas("compra", new[] { 784f, 988f, 1175f, 1568f }, 0.07f, 0.12f, Cuadrada, 0.16f);

        // Una canción en bucle por mundo: misma melodía, distinto tono y velocidad
        Musica = new AudioClip[tonosPorMundo.Length];
        for (int i = 0; i < tonosPorMundo.Length; i++)
            Musica[i] = Melodia("musica" + i, 330f * Mathf.Pow(2f, tonosPorMundo[i] / 12f), 0.15f - i * 0.008f);
    }

    // Formas de onda básicas (como en las consolas retro)
    static float Triangular(float p) { p -= Mathf.Floor(p); return 4f * Mathf.Abs(p - 0.5f) - 1f; }
    static float Cuadrada(float p) { p -= Mathf.Floor(p); return p < 0.5f ? 1f : -1f; }
    static float Sierra(float p) { p -= Mathf.Floor(p); return 2f * p - 1f; }

    // Suma un tono (que puede subir o bajar de f0 a f1) dentro de un arreglo de audio
    static void Agregar(float[] buf, int inicio, float f0, float f1, float dur, System.Func<float, float> onda, float vol)
    {
        int len = (int)(SR * dur);
        double fase = 0;
        for (int i = 0; i < len && inicio + i < buf.Length; i++)
        {
            float t = (float)i / len;
            float f = f0 * Mathf.Pow(f1 / f0, t);
            fase += f / SR;
            float envolvente = (1f - t) * (1f - t) * Mathf.Min(1f, i / 200f);
            buf[inicio + i] += onda((float)fase) * envolvente * vol;
        }
    }

    static AudioClip Clip(string nombre, float[] buf)
    {
        var c = AudioClip.Create(nombre, buf.Length, 1, SR, false);
        c.SetData(buf, 0);
        return c;
    }

    static AudioClip Barrido(string n, float f0, float f1, float dur, System.Func<float, float> onda, float vol)
    {
        var b = new float[(int)(SR * dur)];
        Agregar(b, 0, f0, f1, dur, onda, vol);
        return Clip(n, b);
    }

    static AudioClip Notas(string n, float[] fs, float cada, float dur, System.Func<float, float> onda, float vol)
    {
        var b = new float[(int)(SR * (cada * (fs.Length - 1) + dur)) + 1];
        for (int i = 0; i < fs.Length; i++) Agregar(b, (int)(SR * cada * i), fs[i], fs[i], dur, onda, vol);
        return Clip(n, b);
    }

    static AudioClip Melodia(string n, float baseF, float paso)
    {
        int porPaso = (int)(SR * paso);
        var b = new float[porPaso * 16];
        for (int s = 0; s < 16; s++)
        {
            float f = baseF * Mathf.Pow(2f, MELODIA[s] / 12f);
            Agregar(b, s * porPaso, f, f, paso * 0.9f, Triangular, 0.16f);
            if (s % 4 == 0)
            {
                float fb = baseF / 2f * Mathf.Pow(2f, BAJO[s / 4] / 12f);
                Agregar(b, s * porPaso, fb, fb, paso * 3.5f, Triangular, 0.3f);
            }
        }
        return Clip(n, b);
    }
}
