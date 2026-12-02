using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class RecipeProgressUI : MonoBehaviour
{
    [Header("Textos Opcionales Separados")]
    [SerializeField] private TMP_Text textoRachaOpcional;
    [SerializeField] private TMP_Text textoEstadoOpcional;

    [Header("Feedback Visual de Tarjeta")]
    [Tooltip("Si se deja vacío, toma automáticamente la imagen de IngredientsPanel")]
    [SerializeField] private Image fondoTarjeta;
    [SerializeField] private Color colorPulsoDemanda = new Color(0.85f, 0.55f, 0.08f, 0.95f);

    private TMP_Text textoPuntuacion;
    private OrderManager orderManager;

    private int ultimaPuntuacionMostrada = -1;
    private float escalaAnimacion = 1f;
    private Color colorBaseTarjeta;
    private bool tieneColorBase = false;

    private void Awake()
    {
        if (fondoTarjeta == null && transform.parent != null)
        {
            fondoTarjeta = transform.parent.GetComponent<Image>();
        }

        if (fondoTarjeta != null)
        {
            colorBaseTarjeta = fondoTarjeta.color;
            tieneColorBase = true;
        }

        textoPuntuacion = GetComponent<TMP_Text>();
        if (textoPuntuacion != null)
        {
            RectTransform rt = textoPuntuacion.rectTransform;
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0f, 33f);
            rt.sizeDelta = new Vector2(-10f, 56f);

            textoPuntuacion.margin = Vector4.zero;
            textoPuntuacion.color = Color.white;
            textoPuntuacion.alignment = TextAlignmentOptions.Center;
            textoPuntuacion.enableAutoSizing = true;
            textoPuntuacion.fontSizeMin = 12f;
            textoPuntuacion.fontSizeMax = 18.5f;
            textoPuntuacion.lineSpacing = -4f;
            textoPuntuacion.overflowMode = TextOverflowModes.Truncate;
        }

        if (textoRachaOpcional != null)
            textoRachaOpcional.alignment = TextAlignmentOptions.Center;

        if (textoEstadoOpcional != null)
            textoEstadoOpcional.alignment = TextAlignmentOptions.Center;

        AjustarLineaSeparadora();
    }

    private void AjustarLineaSeparadora()
    {
        Transform panel = transform.parent;
        if (panel == null) return;

        Image linea = BuscarLineaEnContenedor(panel);
        if (linea == null && panel.parent != null)
        {
            linea = BuscarLineaEnContenedor(panel.parent);
        }

        if (linea == null) return;

        linea.color = new Color(0.28f, 0.36f, 0.50f, 0.9f);
        RectTransform rtLinea = linea.rectTransform;
        RectTransform rtPanel = panel as RectTransform;

        if (rtLinea.parent == panel)
        {
            rtLinea.anchorMin = new Vector2(0f, 0f);
            rtLinea.anchorMax = new Vector2(1f, 0f);
            rtLinea.pivot = new Vector2(0.5f, 0.5f);
            rtLinea.anchoredPosition = new Vector2(0f, 66f);
            rtLinea.sizeDelta = new Vector2(-12f, 2f);
        }
        else if (rtPanel != null)
        {
            float bordeInferiorPanel = rtPanel.anchoredPosition.y - (rtPanel.rect.height * rtPanel.pivot.y);
            rtLinea.anchorMin = new Vector2(0.5f, 0.5f);
            rtLinea.anchorMax = new Vector2(0.5f, 0.5f);
            rtLinea.pivot = new Vector2(0.5f, 0.5f);
            rtLinea.anchoredPosition = new Vector2(rtPanel.anchoredPosition.x, bordeInferiorPanel + 66f);
            rtLinea.sizeDelta = new Vector2(rtPanel.rect.width - 12f, 2f);
        }
    }

    private Image BuscarLineaEnContenedor(Transform contenedor)
    {
        for (int i = 0; i < contenedor.childCount; i++)
        {
            Transform hijo = contenedor.GetChild(i);
            if (hijo == transform) continue;
            if (hijo.name.StartsWith("IngredientRow")) continue;

            Image img = hijo.GetComponent<Image>();
            if (img == null || img == fondoTarjeta) continue;

            RectTransform rt = img.rectTransform;
            float alto = rt.rect.height > 0f ? rt.rect.height : rt.sizeDelta.y;
            float ancho = rt.rect.width > 0f ? rt.rect.width : rt.sizeDelta.x;

            if (alto > 0f && alto <= 10f && (ancho >= 80f || rt.anchorMin.x != rt.anchorMax.x))
            {
                return img;
            }
        }
        return null;
    }

    private void Start()
    {
        orderManager = OrderManager.Instance;
    }

    private void Update()
    {
        if (orderManager == null)
        {
            orderManager = OrderManager.Instance;
        }

        if (orderManager == null || textoPuntuacion == null)
            return;

        int puntosActuales = orderManager.PuntuacionVisible;
        if (ultimaPuntuacionMostrada != -1 && puntosActuales > ultimaPuntuacionMostrada)
        {
            escalaAnimacion = 1.18f;
        }
        ultimaPuntuacionMostrada = puntosActuales;

        escalaAnimacion = Mathf.Lerp(escalaAnimacion, 1f, Time.deltaTime * 10f);
        transform.localScale = Vector3.one * escalaAnimacion;

        if (fondoTarjeta != null && tieneColorBase)
        {
            if (orderManager.EsDemandaUrgenteActiva)
            {
                float pulso = Mathf.PingPong(Time.time * 3f, 1f);
                fondoTarjeta.color = Color.Lerp(colorBaseTarjeta, colorPulsoDemanda, pulso * 0.55f);
            }
            else
            {
                fondoTarjeta.color = Color.Lerp(fondoTarjeta.color, colorBaseTarjeta, Time.deltaTime * 8f);
            }
        }

        string cabeceraPuntos = $"<color=#38BDF8><b>{puntosActuales} / {orderManager.PuntuacionObjetivo} PTS</b></color>";

        if (orderManager.EsDemandaUrgenteActiva)
        {
            int segundosRestantes = Mathf.CeilToInt(orderManager.TiempoRestanteDemanda);
            cabeceraPuntos += $" <color=#FACC15>[x{orderManager.MultiplicadorActual} • {segundosRestantes}s]</color>";
        }

        string lineaRacha = $"<color=#CBD5E1>Racha: {orderManager.RachaLimpia} (+{orderManager.BonoRachaActual})</color>";
        string colorHexEvento = ObtenerColorHexEvento(orderManager.TipoUltimoEvento);
        string lineaEvento = $"<color={colorHexEvento}>{orderManager.UltimoEvento}</color>";

        if (textoRachaOpcional == null && textoEstadoOpcional == null)
        {
            textoPuntuacion.text = $"{cabeceraPuntos}\n<size=83%>{lineaRacha}\n{lineaEvento}</size>";
        }
        else
        {
            textoPuntuacion.text = cabeceraPuntos;
            if (textoRachaOpcional != null) textoRachaOpcional.text = lineaRacha;
            if (textoEstadoOpcional != null) textoEstadoOpcional.text = lineaEvento;
        }
    }

    private string ObtenerColorHexEvento(OrderManager.TipoFeedbackUI tipo)
    {
        switch (tipo)
        {
            case OrderManager.TipoFeedbackUI.Positivo:
                return "#4ADE80"; // Verde brillante
            case OrderManager.TipoFeedbackUI.Negativo:
                return "#F87171"; // Rojo coral
            case OrderManager.TipoFeedbackUI.DemandaUrgente:
                return "#FACC15"; // Amarillo alerta
            default:
                return "#94A3B8"; // Gris azulado claro
        }
    }
}