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
    [SerializeField] private Color colorPulsoDemanda = new Color(1f, 0.82f, 0.35f, 0.92f);

    private TMP_Text textoPuntuacion;
    private OrderManager orderManager;

    private int ultimaPuntuacionMostrada = -1;
    private float escalaAnimacion = 1f;
    private Color colorBaseTarjeta;
    private bool tieneColorBase = false;

    private void Awake()
    {
        textoPuntuacion = GetComponent<TMP_Text>();
        if (textoPuntuacion != null)
        {
            textoPuntuacion.enableAutoSizing = true;
            textoPuntuacion.fontSizeMin = 11f;
            textoPuntuacion.fontSizeMax = 19f;
            textoPuntuacion.overflowMode = TextOverflowModes.Truncate;
        }

        if (fondoTarjeta == null && transform.parent != null)
        {
            fondoTarjeta = transform.parent.GetComponent<Image>();
        }

        if (fondoTarjeta != null)
        {
            colorBaseTarjeta = fondoTarjeta.color;
            tieneColorBase = true;
        }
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

        // Efecto "pop" al sumar puntos
        int puntosActuales = orderManager.PuntuacionVisible;
        if (ultimaPuntuacionMostrada != -1 && puntosActuales > ultimaPuntuacionMostrada)
        {
            escalaAnimacion = 1.2f;
        }
        ultimaPuntuacionMostrada = puntosActuales;

        escalaAnimacion = Mathf.Lerp(escalaAnimacion, 1f, Time.deltaTime * 10f);
        transform.localScale = Vector3.one * escalaAnimacion;

        // Pulso visual en el fondo de la tarjeta durante Demanda Urgente (x2)
        if (fondoTarjeta != null && tieneColorBase)
        {
            if (orderManager.EsDemandaUrgenteActiva)
            {
                float pulso = Mathf.PingPong(Time.time * 3f, 1f);
                fondoTarjeta.color = Color.Lerp(colorBaseTarjeta, colorPulsoDemanda, pulso * 0.65f);
            }
            else
            {
                fondoTarjeta.color = Color.Lerp(fondoTarjeta.color, colorBaseTarjeta, Time.deltaTime * 8f);
            }
        }

        // Construcción del texto
        string cabeceraPuntos = $"{puntosActuales} / {orderManager.PuntuacionObjetivo} PTS";

        if (orderManager.EsDemandaUrgenteActiva)
        {
            int segundosRestantes = Mathf.CeilToInt(orderManager.TiempoRestanteDemanda);
            cabeceraPuntos += $" <color=#92400E>[x{orderManager.MultiplicadorActual} • {segundosRestantes}s]</color>";
        }

        string lineaRacha = $"Racha: {orderManager.RachaLimpia} (+{orderManager.BonoRachaActual} pts)";
        string colorHexEvento = ObtenerColorHexEvento(orderManager.TipoUltimoEvento);
        string lineaEvento = $"<color={colorHexEvento}>{orderManager.UltimoEvento}</color>";

        if (textoRachaOpcional == null && textoEstadoOpcional == null)
        {
            textoPuntuacion.text = $"{cabeceraPuntos}\n<size=78%>{lineaRacha}\n{lineaEvento}</size>";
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
                return "#14532D"; // Verde bosque oscuro
            case OrderManager.TipoFeedbackUI.Negativo:
                return "#991B1B"; // Rojo carmesí oscuro
            case OrderManager.TipoFeedbackUI.DemandaUrgente:
                return "#92400E"; // Ámbar tostado oscuro
            default:
                return "#1E293B"; // Gris pizarra oscuro
        }
    }
}