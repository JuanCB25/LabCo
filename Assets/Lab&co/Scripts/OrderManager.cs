using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class OrderManager : MonoBehaviour
{
    public enum TipoFeedbackUI
    {
        Neutral,
        Positivo,
        Negativo,
        DemandaUrgente
    }

    public enum TipoReceta
    {
        CompuestoEstandar,
        SintesisBinaria,
        SueroCatalizado
    }

    public static OrderManager Instance { get; private set; }

    [Header("Recetas Activas en este Nivel")]
    [Tooltip("Nivel 1: CompuestoEstandar. Nivel 2: CompuestoEstandar, SintesisBinaria y SueroCatalizado")]
    [SerializeField] private List<TipoReceta> recetasDisponibles = new List<TipoReceta>
    {
        TipoReceta.CompuestoEstandar
    };
    [SerializeField] private bool ordenAleatorio = false;

    [Header("Estado del Pedido")]
    [SerializeField] private int pedidoActual = 1;
    [SerializeField] private bool pedidoCompletado = false;

    [Header("Objetivo del Nivel")]
    [SerializeField] private int puntuacionObjetivo = 200;

    [Header("Puntuación Base y Pureza")]
    [SerializeField] private int puntosBaseEntrega = 10;
    [SerializeField] private int bonoRecetaCompleja = 5;
    [SerializeField] private int bonoPurezaMaxima = 5;
    [SerializeField] private int bonoPurezaMedia = 2;
    [SerializeField] private float limitePurezaMaxima = 4f;
    [SerializeField] private float limitePurezaMedia = 8f;

    [Header("Racha de Cero Accidentes")]
    [SerializeField] private int puntosPorRacha = 2;
    [SerializeField] private int topeBonoRacha = 10;

    [Header("Penalizaciones")]
    [SerializeField] private int penalizacionSinCocinar = -25;
    [SerializeField] private int penalizacionQuemado = -50;
    [SerializeField] private int penalizacionRecetaIncorrecta = -15;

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
    private int indiceRecetaActual = 0;
    private TipoReceta recetaActualPedida = TipoReceta.CompuestoEstandar;

    private float temporizadorDemanda = 0f;
    private float tiempoRestanteDemanda = 0f;

    private string ultimoEvento = "Listo para producir";
    private TipoFeedbackUI tipoUltimoEvento = TipoFeedbackUI.Neutral;
    private float tiempoVisibleEvento = 0f;

    public int PedidoActual => pedidoActual;
    public bool PedidoCompletado => pedidoCompletado;
    public int PuntuacionActual => puntuacionActual;
    public int PuntuacionObjetivo => puntuacionObjetivo;
    public int PuntuacionVisible => puntuacionActual;
    public TipoReceta RecetaActualPedida => recetaActualPedida;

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

        if (recetasDisponibles == null)
            recetasDisponibles = new List<TipoReceta>();

        string nombreEscena = SceneManager.GetActiveScene().name;
        if (recetasDisponibles.Count <= 1 && (nombreEscena.Contains("Level02") || nombreEscena.Contains("Nivel2")))
        {
            recetasDisponibles = new List<TipoReceta>
            {
                TipoReceta.CompuestoEstandar,
                TipoReceta.SintesisBinaria,
                TipoReceta.SueroCatalizado
            };
        }
        else if (recetasDisponibles.Count == 0)
        {
            recetasDisponibles.Add(TipoReceta.CompuestoEstandar);
        }

        SeleccionarSiguienteReceta(inicial: true);
    }

    private void Update()
    {
        if (pedidoCompletado)
            return;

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
                    ultimoEvento = $"Pedido: {ObtenerNombreCortoReceta(recetaActualPedida)}";
                    tipoUltimoEvento = TipoFeedbackUI.Neutral;
                }
            }
        }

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

    private void SeleccionarSiguienteReceta(bool inicial = false)
    {
        if (recetasDisponibles == null || recetasDisponibles.Count == 0)
        {
            recetaActualPedida = TipoReceta.CompuestoEstandar;
            return;
        }

        if (ordenAleatorio && recetasDisponibles.Count > 1)
        {
            int nuevoIndice = Random.Range(0, recetasDisponibles.Count);
            if (!inicial && nuevoIndice == indiceRecetaActual)
            {
                nuevoIndice = (nuevoIndice + 1) % recetasDisponibles.Count;
            }
            indiceRecetaActual = nuevoIndice;
        }
        else
        {
            indiceRecetaActual = inicial ? 0 : (indiceRecetaActual + 1) % recetasDisponibles.Count;
        }

        recetaActualPedida = recetasDisponibles[indiceRecetaActual];
    }

    private bool CoincideConRecetaPedida(MatrazQuimico.EstadoMatraz estadoMatraz)
    {
        switch (recetaActualPedida)
        {
            case TipoReceta.CompuestoEstandar:
                return estadoMatraz == MatrazQuimico.EstadoMatraz.CocinadoEstandar;
            case TipoReceta.SintesisBinaria:
                return estadoMatraz == MatrazQuimico.EstadoMatraz.CocinadoBinario;
            case TipoReceta.SueroCatalizado:
                return estadoMatraz == MatrazQuimico.EstadoMatraz.CocinadoCatalizado;
            default:
                return false;
        }
    }

    public static string ObtenerNombreCortoReceta(TipoReceta receta)
    {
        switch (receta)
        {
            case TipoReceta.SintesisBinaria:
                return "Síntesis Binaria";
            case TipoReceta.SueroCatalizado:
                return "Suero Catalizado";
            default:
                return "Compuesto Estándar";
        }
    }

    private void ActivarDemandaUrgente()
    {
        multiplicadorActual = Mathf.Max(2, multiplicadorDemanda);
        tiempoRestanteDemanda = duracionDemandaUrgente;
        temporizadorDemanda = 0f;

        AudioManager.Instance?.PlayDemandaUrgente();
        RegistrarMensajeUI($"¡DEMANDA DEL BROKER! PUNTOS x{multiplicadorActual}", TipoFeedbackUI.DemandaUrgente, 3.5f);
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
            if (!CoincideConRecetaPedida(matraz.EstadoActual))
            {
                puntuacionActual += penalizacionRecetaIncorrecta;
                AudioManager.Instance?.PlayEntregaError();
                RomperRacha($"¡FÓRMULA ERRÓNEA! Se pedía {ObtenerNombreCortoReceta(recetaActualPedida)} ({penalizacionRecetaIncorrecta} PTS)");
                return true;
            }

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

            int bonoComplejidad = (recetaActualPedida != TipoReceta.CompuestoEstandar) ? bonoRecetaCompleja : 0;
            int bonoRacha = BonoRachaActual;
            int puntosGanados = (puntosBaseEntrega + bonoComplejidad + bonoPureza + bonoRacha) * multiplicadorActual;

            puntuacionActual += puntosGanados;
            rachaLimpia++;
            pedidoActual++;

            string tagMulti = EsDemandaUrgenteActiva ? $" [x{multiplicadorActual}]" : "";
            RegistrarMensajeUI($"+{puntosGanados} PTS ({etiquetaPureza}){tagMulti}", TipoFeedbackUI.Positivo, 3f);

            if (puntuacionActual >= puntuacionObjetivo)
            {
                FinalizarPedido();
            }
            else
            {
                AudioManager.Instance?.PlayEntregaOk();
                SeleccionarSiguienteReceta();
            }

            return true;
        }

        int penalizacion = matraz.EstaQuemado ? penalizacionQuemado : penalizacionSinCocinar;
        puntuacionActual += penalizacion;
        AudioManager.Instance?.PlayEntregaError();
        RomperRacha(matraz.EstaQuemado ? $"¡RESIDUO QUEMADO! {penalizacion} PTS" : $"¡SIN PROCESAR! {penalizacion} PTS");

        return true;
    }

    public bool RegistrarEntrega(MatrazQuimico.EstadoMatraz estado)
    {
        if (pedidoCompletado || estado == MatrazQuimico.EstadoMatraz.Vacio)
            return false;

        bool esCocinado = estado == MatrazQuimico.EstadoMatraz.CocinadoEstandar ||
                          estado == MatrazQuimico.EstadoMatraz.CocinadoBinario ||
                          estado == MatrazQuimico.EstadoMatraz.CocinadoCatalizado;

        if (esCocinado)
        {
            int puntosGanados = (puntosBaseEntrega + BonoRachaActual) * multiplicadorActual;
            puntuacionActual += puntosGanados;
            rachaLimpia++;
            RegistrarMensajeUI($"+{puntosGanados} PTS", TipoFeedbackUI.Positivo, 3f);

            if (puntuacionActual >= puntuacionObjetivo)
                FinalizarPedido();
            else
                AudioManager.Instance?.PlayEntregaOk();

            return true;
        }

        int penalizacion = (estado == MatrazQuimico.EstadoMatraz.Quemado) ? penalizacionQuemado : penalizacionSinCocinar;
        puntuacionActual += penalizacion;
        AudioManager.Instance?.PlayEntregaError();
        RomperRacha($"¡ENTREGA FALLIDA! {penalizacion} PTS");
        return true;
    }

    public void RomperRacha(string motivo)
    {
        rachaLimpia = 0;
        RegistrarMensajeUI(motivo, TipoFeedbackUI.Negativo, 4.5f);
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
        AudioManager.Instance?.PlayNivelCompletado();

        if (tapaCaja != null)
            tapaCaja.SetActive(true);

        if (gameOverManager != null)
            gameOverManager.ShowLevelComplete();
    }

    public bool CompletarPedido()
    {
        return RegistrarEntrega(MatrazQuimico.EstadoMatraz.CocinadoEstandar);
    }
}