using UnityEngine;
using UnityEngine.UI;

// =====================================================================
//  SALTO ARCOÍRIS: POLÍTICA DE PRIVACIDAD
//
//  Google Play la exige porque el juego tiene anuncios, compras y estadísticas.
//  Está en español y en inglés (según el idioma del juego).
//  Se muestra dentro del juego (Ajustes > Política de privacidad) y la misma
//  política está como página web en PoliticaPrivacidad/index.html, que hay que
//  subir a internet (GitHub Pages, Google Sites, etc.) para pegar su enlace en
//  Play Console. Si cambias algo aquí, cámbialo también allá.
//
// =====================================================================
public partial class Juego
{
    const string DESARROLLADOR = "IsaGa";
    const string CORREO = "isagapro@gmail.com";

    string TextoPrivacidad() => ingles ? PRIVACIDAD_EN : PRIVACIDAD_ES;

    const string PRIVACIDAD_ES =
        "Última actualización: 3 de diciembre de 2026\n\n" +
        "Salto Arcoíris es un juego de " + DESARROLLADOR + ". Esta política explica qué información se usa cuando juegas.\n\n" +

        "1. Lo que se guarda en tu celular\n" +
        "Tu récord, nivel máximo, estrellas, personajes, compras, premios diarios y ajustes (sonido, música, vibración e idioma) " +
        "se guardan solo en tu dispositivo. No pedimos cuenta, nombre, correo ni ningún dato personal.\n\n" +

        "2. Anuncios\n" +
        "El juego muestra anuncios de Google AdMob. Para mostrarlos y medirlos, Google puede recopilar información de tu " +
        "dispositivo, como el ID de publicidad, la dirección IP, el modelo del celular, el idioma y cómo interactúas con los " +
        "anuncios. Google usa esta información según su propia política: https://policies.google.com/privacy\n" +
        "Puedes restablecer tu ID de publicidad o pedir que no se usen anuncios personalizados en los ajustes de tu celular " +
        "(Ajustes > Google > Anuncios). Si compras \"Quitar anuncios\" dejarás de ver los anuncios entre partidas; los anuncios " +
        "con recompensa solo aparecen si tú decides verlos.\n\n" +

        "3. Estadísticas de uso\n" +
        "El juego no usa herramientas propias de estadísticas ni de seguimiento. Google Play puede darnos estadísticas " +
        "generales y anónimas (por ejemplo, número de descargas o cierres inesperados de la app), según la política de " +
        "privacidad de Google.\n\n" +

        "4. Compras\n" +
        "Las compras se hacen por medio de Google Play, usando el sistema de compras de Unity (Unity In-App Purchasing). " +
        "Nosotros no recibimos ni guardamos los datos de tu tarjeta ni de tu cuenta de pago; solo recibimos la confirmación " +
        "de que la compra se hizo, para darte lo que compraste. Para procesar las compras y detectar errores, Unity puede " +
        "recopilar el historial de compras, un identificador del usuario y del dispositivo, la ubicación aproximada y datos " +
        "de diagnóstico y rendimiento de la app, según su propia política de privacidad.\n\n" +

        "5. Niños\n" +
        "Este juego no está dirigido a menores de 13 años y no recopilamos a sabiendas datos personales de niños.\n\n" +

        "6. Borrar tus datos\n" +
        "Puedes borrar los datos del juego en cualquier momento desinstalándolo o borrando sus datos desde los ajustes de tu " +
        "celular. Las compras de Google Play se pueden recuperar con la misma cuenta de Google.\n\n" +

        "7. Cambios\n" +
        "Si cambiamos esta política, publicaremos la nueva versión aquí con su fecha.\n\n" +

        "8. Contacto\n" +
        "Si tienes preguntas sobre esta política o sobre tus datos, escríbenos a " + CORREO + ".";

    const string PRIVACIDAD_EN =
        "Last updated: December 3, 2026\n\n" +
        "Rainbow Jump (Salto Arcoíris) is a game by " + DESARROLLADOR + ". This policy explains what information is used when you play.\n\n" +

        "1. What is saved on your phone\n" +
        "Your best score, top level, stars, characters, purchases, daily rewards and settings (sound, music, vibration and " +
        "language) are stored only on your device. We do not ask for an account, name, email or any personal data.\n\n" +

        "2. Ads\n" +
        "The game shows ads from Google AdMob. To show and measure them, Google may collect information from your device, such " +
        "as the advertising ID, IP address, device model, language and how you interact with ads. Google uses this information " +
        "under its own policy: https://policies.google.com/privacy\n" +
        "You can reset your advertising ID or opt out of personalized ads in your phone settings (Settings > Google > Ads). If " +
        "you buy \"Remove ads\" you will no longer see ads between games; rewarded ads only appear if you choose to watch them.\n\n" +

        "3. Usage statistics\n" +
        "The game does not use its own analytics or tracking tools. Google Play may give us general, anonymous statistics " +
        "(for example, number of downloads or app crashes), under Google's privacy policy.\n\n" +

        "4. Purchases\n" +
        "Purchases are made through Google Play, using Unity's purchasing system (Unity In-App Purchasing). We do not " +
        "receive or store your card or payment account details; we only receive confirmation that the purchase was made, " +
        "so we can give you what you bought. To process purchases and detect errors, Unity may collect purchase history, " +
        "a user and device identifier, approximate location, and app diagnostics and performance data, under its own " +
        "privacy policy.\n\n" +

        "5. Children\n" +
        "This game is not directed at children under 13 and we do not knowingly collect personal data from children.\n\n" +

        "6. Deleting your data\n" +
        "You can delete the game data at any time by uninstalling it or clearing its data in your phone settings. Google Play " +
        "purchases can be restored with the same Google account.\n\n" +

        "7. Changes\n" +
        "If we change this policy, we will publish the new version here with its date.\n\n" +

        "8. Contact\n" +
        "If you have questions about this policy or your data, write to us at " + CORREO + ".";

    void CrearPanelPrivacidad()
    {
        var c = Panel("privacidad", new Color(0.23f, 0.05f, 0.25f, 0.95f));
        TxtCol(c, T("privacidad_titulo"), 90, Color.white, 120);

        // Zona con scroll para el texto largo
        var vista = NuevoRT("Vista", c);
        var le = vista.gameObject.AddComponent<LayoutElement>(); le.preferredWidth = 880; le.preferredHeight = 1240;
        var fondo = vista.gameObject.AddComponent<Image>(); fondo.sprite = Dibujos.Boton; fondo.type = Image.Type.Sliced;
        fondo.color = new Color(1, 1, 1, 0.08f);
        vista.gameObject.AddComponent<RectMask2D>();

        var contenido = NuevoRT("Contenido", vista);
        contenido.anchorMin = new Vector2(0, 1); contenido.anchorMax = new Vector2(1, 1); contenido.pivot = new Vector2(0.5f, 1);
        contenido.offsetMin = contenido.offsetMax = Vector2.zero;
        var v = contenido.gameObject.AddComponent<VerticalLayoutGroup>();
        v.padding = new RectOffset(40, 40, 36, 36);
        v.childControlWidth = true; v.childControlHeight = true;
        v.childForceExpandWidth = true; v.childForceExpandHeight = false;
        contenido.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var t = Txt(contenido, TextoPrivacidad(), 36, Color.white, TextAnchor.UpperLeft);
        t.fontStyle = FontStyle.Normal;
        t.lineSpacing = 1.1f;

        var scroll = vista.gameObject.AddComponent<ScrollRect>();
        scroll.content = contenido; scroll.viewport = vista;
        scroll.horizontal = false; scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 40f;

        Btn(c, T("cerrar"), AMARILLO, OSCURO, () => Volver("ajustes"));
    }

    void AbrirPrivacidad() => Mostrar("privacidad");
}