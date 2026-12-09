using TMPro;
using UnityEngine;

public class MarcadorPared : MonoBehaviour
{
    [Header("Textos 3D del Monitor")]
    [SerializeField] private TMP_Text textoPuntos;
    [SerializeField] private TMP_Text textoEstado;

    [Header("Barra de Progreso y Luces")]
    [SerializeField] private Transform pivoteBarraProgreso;
    [SerializeField] private MeshRenderer rendererMarco;
    [SerializeField] private MeshRenderer rendererBarra;

    [Header("Paleta LED Lab & Co")]
    [SerializeField] private Color colorNormal = new Color(0f, 0.83f, 1f, 1f);        // Cian #00D4FF
    [SerializeField] private Color colorPositivo = new Color(0.13f, 0.77f, 0.37f, 1f); // Verde #22C55E
    [SerializeField] private Color colorUrgente = new Color(0.98f, 0.80f, 0.08f, 1f);  // Amarillo #FACC15
    [SerializeField] private Color colorPeligro = new Color(0.94f, 0.27f, 0.27f, 1f);  // Rojo #EF4444

    private OrderManager orderManager;
    private MaterialPropertyBlock propBlock;

    private int ultimaPuntuacion = -1;
    private OrderManager.TipoFeedbackUI ultimoTipoEvento = OrderManager.TipoFeedbackUI.Neutral;
    private float temporizadorDestello = 0f;
    private Color colorDestelloActivo;
    private float progresoVisual = 0f;

    private void Awake()
    {
        propBlock = new MaterialPropertyBlock();
        colorDestelloActivo = colorNormal;
    }

    private void Start()
    {
        orderManager = OrderManager.Instance;
        ActualizarVisual(inmediato: true);
    }

    private void Update()
    {
        if (orderManager == null)
        {
            orderManager = OrderManager.Instance;
            if (orderManager == null) return;
        }

        ActualizarVisual(inmediato: false);
    }

    private void ActualizarVisual(bool inmediato)
    {
        int puntos = orderManager.PuntuacionVisible;
        int objetivo = Mathf.Max(1, orderManager.PuntuacionObjetivo);

        // Detectar subida o bajada de puntos para lanzar un destello en el marco
        if (ultimaPuntuacion != -1 && puntos != ultimaPuntuacion)
        {
            colorDestelloActivo = puntos > ultimaPuntuacion ? colorPositivo : colorPeligro;
            temporizadorDestello = 1.2f;
        }
        else if (orderManager.TipoUltimoEvento != ultimoTipoEvento &&
                 orderManager.TipoUltimoEvento == OrderManager.TipoFeedbackUI.Negativo)
        {
            colorDestelloActivo = colorPeligro;
            temporizadorDestello = 1.2f;
        }

        ultimaPuntuacion = puntos;
        ultimoTipoEvento = orderManager.TipoUltimoEvento;

        if (temporizadorDestello > 0f)
        {
            temporizadorDestello -= Time.deltaTime;
        }

        // Texto principal de puntuación
        if (textoPuntos != null)
        {
            textoPuntos.text = $"{puntos} <size=58%>/ {objetivo} PTS</size>";
            textoPuntos.color = temporizadorDestello > 0f
                ? colorDestelloActivo
                : (orderManager.EsDemandaUrgenteActiva ? colorUrgente : Color.white);
        }

        // Línea inferior: Demanda Urgente, evento reciente o racha actual
        if (textoEstado != null)
        {
            if (orderManager.EsDemandaUrgenteActiva)
            {
                int segs = Mathf.CeilToInt(orderManager.TiempoRestanteDemanda);
                textoEstado.text = $"DEMANDA x{orderManager.MultiplicadorActual} • {segs}s";
                textoEstado.color = colorUrgente;
            }
            else if (temporizadorDestello > 0f)
            {
                textoEstado.text = orderManager.UltimoEvento.ToUpper();
                textoEstado.color = colorDestelloActivo;
            }
            else
            {
                textoEstado.text = $"RACHA: {orderManager.RachaLimpia}  (+{orderManager.BonoRachaActual} PTS)";
                textoEstado.color = colorNormal;
            }
        }

        // Barra de progreso horizontal hacia el objetivo del nivel
        float progresoObjetivo = Mathf.Clamp01((float)puntos / objetivo);
        progresoVisual = inmediato
            ? progresoObjetivo
            : Mathf.Lerp(progresoVisual, progresoObjetivo, Time.deltaTime * 8f);

        if (pivoteBarraProgreso != null)
        {
            Vector3 escala = pivoteBarraProgreso.localScale;
            escala.x = Mathf.Max(0.001f, progresoVisual);
            pivoteBarraProgreso.localScale = escala;
        }

        // Color del marco LED y de la barra
        Color colorLED = colorNormal;
        if (temporizadorDestello > 0f)
        {
            colorLED = colorDestelloActivo;
        }
        else if (orderManager.EsDemandaUrgenteActiva)
        {
            float pulso = Mathf.PingPong(Time.time * 4f, 1f);
            colorLED = Color.Lerp(colorNormal, colorUrgente, pulso);
        }
        else if (progresoObjetivo >= 0.8f)
        {
            colorLED = colorPositivo;
        }

        AplicarColorRenderer(rendererMarco, colorLED);
        AplicarColorRenderer(rendererBarra, colorLED);
    }

    private void AplicarColorRenderer(MeshRenderer rend, Color color)
    {
        if (rend == null) return;
        if (propBlock == null) propBlock = new MaterialPropertyBlock();

        rend.GetPropertyBlock(propBlock);
        propBlock.SetColor("_BaseColor", color);
        rend.SetPropertyBlock(propBlock);
    }
}