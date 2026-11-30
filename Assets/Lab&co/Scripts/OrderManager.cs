using UnityEngine;

public class OrderManager : MonoBehaviour
{
    public enum TipoFeedbackUI
    {
        Neutral,
        Positivo,
        Negativo,
        DemandaUrgente
    }

    public static OrderManager Instance { get; private set; }

    [Header("Estado del Pedido")]
    [SerializeField] private int pedidoActual = 1;
    [SerializeField] private bool pedidoCompletado = false;

    [Header("Objetivo del Nivel")]
    [SerializeField] private int puntuacionObjetivo = 50;

    [Header("Puntuación Base y Pureza")]
    [SerializeField] private int puntosBaseEntrega = 10;
    [SerializeField] private int bonoPurezaMaxima = 5;   // <= 4s desde cocción
    [SerializeField] private int bonoPurezaMedia = 2;    // <= 8s desde cocción
    [SerializeField] private float limitePurezaMaxima = 4f;
    [SerializeField] private float limitePurezaMedia = 8f;

    [Header("Racha de Cero Accidentes")]
    [SerializeField] private int puntosPorRacha = 2;
    [SerializeField] private int topeBonoRacha = 10;

    [Header("Penalizaciones")]
    [SerializeField] private int penalizacionSinCocinar = -25;
    [SerializeField] private int penalizacionQuemado = -50;

    [Header("Eventos de Demanda Urgente (x2)")]
    [SerializeField] private bool activarEventosDemanda = true;
    [SerializeField] private float intervaloEntreDemandas = 35f;
    [SerializeField] private float duracionDemandaUrgente = 15f;
    [SerializeField] private int multiplicadorDemanda = 2;

    [Header("Caja de Entrega")]
    [SerializeField] private GameObject tapaCaja;

    [Header("Final del Nivel")]
    [SerializeField] private GameOverManager gameOverManager;

    private int puntuacionActual = 0;
    private int rachaLimpia = 0;
    private int multiplicadorActual = 1;

    private float temporizadorDemanda = 0f;
    private float tiempoRestanteDemanda = 0f;

    private string ultimoEvento = "Listo para producir";
    private TipoFeedbackUI tipoUltimoEvento = TipoFeedbackUI.Neutral;
    private float tiempoVisibleEvento = 0f;

    public int PedidoActual => pedidoActual;
    public bool PedidoCompletado => pedidoCompletado;
    public int PuntuacionActual => puntuacionActual;
    public int PuntuacionObjetivo => puntuacionObjetivo;
    public int PuntuacionVisible => Mathf.Max(0, puntuacionActual);

    public int RachaLimpia => rachaLimpia;
    public int BonoRachaActual => Mathf.Min(rachaLimpia * puntosPorRacha, topeBonoRacha);
    public int MultiplicadorActual => multiplicadorActual;
    public bool EsDemandaUrgenteActiva => multiplicadorActual > 1;
    public float TiempoRestanteDemanda => tiempoRestanteDemanda;
    public string UltimoEvento => ultimoEvento;
    public TipoFeedbackUI TipoUltimoEvento => tipoUltimoEvento;

    private void Awake()
    {
        if (tapaCaja != null)
            tapaCaja.SetActive(false);

        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        if (gameOverManager == null)
            gameOverManager = FindFirstObjectByType<GameOverManager>();
    }

    private void Update()
    {
        if (pedidoCompletado)
            return;

        // Temporizador de mensajes temporales en pantalla
        if (tiempoVisibleEvento > 0f)
        {
            tiempoVisibleEvento -= Time.deltaTime;
            if (tiempoVisibleEvento <= 0f)
            {
                if (EsDemandaUrgenteActiva)
                {
                    ultimoEvento = $"¡DEMANDA URGENTE x{multiplicadorActual}!";
                    tipoUltimoEvento = TipoFeedbackUI.DemandaUrgente;
                }
                else
                {
                    ultimoEvento = "Broker en línea";
                    tipoUltimoEvento = TipoFeedbackUI.Neutral;
                }
            }
        }

        // Ciclo automático de Demanda Urgente (x2)
        if (!activarEventosDemanda)
            return;

        if (!EsDemandaUrgenteActiva)
        {
            temporizadorDemanda += Time.deltaTime;
            if (temporizadorDemanda >= intervaloEntreDemandas)
            {
                ActivarDemandaUrgente();
            }
        }
        else
        {
            tiempoRestanteDemanda -= Time.deltaTime;
            if (tiempoRestanteDemanda <= 0f)
            {
                FinalizarDemandaUrgente();
            }
        }
    }

    private void ActivarDemandaUrgente()
    {
        multiplicadorActual = Mathf.Max(2, multiplicadorDemanda);
        tiempoRestanteDemanda = duracionDemandaUrgente;
        temporizadorDemanda = 0f;

        RegistrarMensajeUI($"¡DEMANDA DEL BROKER! PUNTOS x{multiplicadorActual}", TipoFeedbackUI.DemandaUrgente, 3.5f);
        Debug.Log($"[Broker] ¡Demanda urgente activada! Multiplicador x{multiplicadorActual} durante {duracionDemandaUrgente}s.");
    }

    private void FinalizarDemandaUrgente()
    {
        multiplicadorActual = 1;
        tiempoRestanteDemanda = 0f;
        temporizadorDemanda = 0f;

        RegistrarMensajeUI("Demanda urgente finalizada", TipoFeedbackUI.Neutral, 2.5f);
    }

    public bool RegistrarEntrega(MatrazQuimico matraz)
    {
        if (matraz == null || pedidoCompletado || matraz.EstaVacio)
            return false;

        if (matraz.EstaCocinado)
        {
            int bonoPureza = 0;
            string etiquetaPureza = "ESTÁNDAR";

            if (matraz.TiempoDesdeCoccion <= limitePurezaMaxima)
            {
                bonoPureza = bonoPurezaMaxima;
                etiquetaPureza = "PUREZA MÁXIMA";
            }
            else if (matraz.TiempoDesdeCoccion <= limitePurezaMedia)
            {
                bonoPureza = bonoPurezaMedia;
                etiquetaPureza = "ESTABLE";
            }

            int bonoRacha = BonoRachaActual;
            int puntosGanados = (puntosBaseEntrega + bonoPureza + bonoRacha) * multiplicadorActual;

            puntuacionActual += puntosGanados;
            rachaLimpia++;

            string tagMulti = EsDemandaUrgenteActiva ? $" [x{multiplicadorActual}]" : "";
            RegistrarMensajeUI($"+{puntosGanados} PTS ({etiquetaPureza}){tagMulti}", TipoFeedbackUI.Positivo, 3f);

            Debug.Log($"[Entrega] +{puntosGanados} pts (Base {puntosBaseEntrega} + Pureza {bonoPureza} + Racha {bonoRacha} x{multiplicadorActual}) | Racha: {rachaLimpia} | Total: {puntuacionActual}/{puntuacionObjetivo}");

            if (puntuacionActual >= puntuacionObjetivo)
                FinalizarPedido();

            return true;
        }

        // Entregas erróneas (crudo o quemado)
        int penalizacion = matraz.EstaQuemado ? penalizacionQuemado : penalizacionSinCocinar;
        puntuacionActual = Mathf.Max(0, puntuacionActual + penalizacion);
        RomperRacha(matraz.EstaQuemado ? $"¡RESIDUO QUEMADO! {penalizacion} PTS" : $"¡SIN PROCESAR! {penalizacion} PTS");

        return true;
    }

    public bool RegistrarEntrega(MatrazQuimico.EstadoMatraz estado)
    {
        if (pedidoCompletado || estado == MatrazQuimico.EstadoMatraz.Vacio)
            return false;

        if (estado == MatrazQuimico.EstadoMatraz.Cocinado)
        {
            int puntosGanados = (puntosBaseEntrega + BonoRachaActual) * multiplicadorActual;
            puntuacionActual += puntosGanados;
            rachaLimpia++;
            RegistrarMensajeUI($"+{puntosGanados} PTS", TipoFeedbackUI.Positivo, 3f);

            if (puntuacionActual >= puntuacionObjetivo)
                FinalizarPedido();

            return true;
        }

        int penalizacion = (estado == MatrazQuimico.EstadoMatraz.Quemado) ? penalizacionQuemado : penalizacionSinCocinar;
        puntuacionActual = Mathf.Max(0, puntuacionActual + penalizacion);
        RomperRacha($"¡ENTREGA FALLIDA! {penalizacion} PTS");
        return true;
    }

    public void RomperRacha(string motivo)
    {
        rachaLimpia = 0;
        RegistrarMensajeUI(motivo, TipoFeedbackUI.Negativo, 3f);
        Debug.LogWarning($"[Racha Rota] {motivo}");
    }

    public void EstablecerMultiplicador(int nuevoMultiplicador)
    {
        multiplicadorActual = Mathf.Max(1, nuevoMultiplicador);
    }

    private void RegistrarMensajeUI(string mensaje, TipoFeedbackUI tipo, float duracion)
    {
        ultimoEvento = mensaje;
        tipoUltimoEvento = tipo;
        tiempoVisibleEvento = duracion;
    }

    private void FinalizarPedido()
    {
        if (pedidoCompletado)
            return;

        if (gameOverManager == null)
            gameOverManager = FindFirstObjectByType<GameOverManager>();

        pedidoCompletado = true;

        if (tapaCaja != null)
            tapaCaja.SetActive(true);

        if (gameOverManager != null)
            gameOverManager.ShowLevelComplete();
    }

    public bool CompletarPedido()
    {
        return RegistrarEntrega(MatrazQuimico.EstadoMatraz.Cocinado);
    }
}