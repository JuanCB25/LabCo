using System.Collections;
using TMPro;
using UnityEngine;

public class MatrazQuimico : MonoBehaviour
{
    public enum EstadoMatraz
    {
        Vacio,
        ConReactivoVerde,     // Verde sin cocinar (Nivel 1 y base de Nivel 2)
        MezclaBinariaCruda,   // Verde + Azul sin cocinar (Receta 2 pre-reactor)
        CocinadoEstandar,     // Verde cocinado (Receta 1, o paso intermedio de Receta 3)
        CocinadoBinario,      // Verde + Azul cocinado (Receta 2 lista)
        CocinadoCatalizado,   // Verde cocinado + Azul post-reactor (Receta 3 lista)
        Quemado
    }

    [Header("Estado Actual")]
    [SerializeField] private EstadoMatraz estadoActual = EstadoMatraz.Vacio;

    [Header("Visual del Líquido Interior")]
    [Tooltip("Malla hija que representa el líquido dentro del matraz")]
    [SerializeField] private GameObject objetoLiquido;
    [SerializeField] private MeshRenderer rendererLiquido;

    [Header("Colores por Estado")]
    [SerializeField] private Color colorReactivoVerde = new Color(0.15f, 0.95f, 0.25f, 0.9f);
    [SerializeField] private Color colorMezclaBinariaCruda = new Color(0.55f, 0.35f, 0.95f, 0.9f);
    [SerializeField] private Color colorCocinado = new Color(0f, 0.85f, 1f, 0.95f);
    [SerializeField] private Color colorCocinadoBinario = new Color(0.9f, 0.15f, 0.95f, 0.95f);
    [SerializeField] private Color colorCocinadoCatalizado = new Color(1f, 0.8f, 0.1f, 0.95f);
    [SerializeField] private Color colorQuemado = new Color(0.12f, 0.1f, 0.1f, 0.98f);

    [Header("Etiqueta Flotante de Estado")]
    [SerializeField] private bool mostrarEtiquetaEstado = true;
    [SerializeField] private float alturaEtiquetaMundo = 0.44f;
    [SerializeField] private float adelantoCamaraMundo = 0.24f;
    [SerializeField] private float tamanoEtiqueta = 1.35f;

    [Header("Efectos y Animación de Quemado")]
    [Tooltip("Sistema de partículas de humo negro hijo del matraz")]
    [SerializeField] private ParticleSystem particulasHumoNegro;
    [SerializeField] private float duracionSacudida = 0.45f;
    [SerializeField] private float intensidadSacudida = 0.06f;

    private MaterialPropertyBlock propBlock;
    private Coroutine corrutinaAnimacion;
    private float tiempoDesdeCoccion = 0f;
    private TextMeshPro etiquetaEstado;

    public EstadoMatraz EstadoActual => estadoActual;
    public bool EstaVacio => estadoActual == EstadoMatraz.Vacio;
    public bool TieneReactivo => estadoActual == EstadoMatraz.ConReactivoVerde || estadoActual == EstadoMatraz.MezclaBinariaCruda;
    public bool EstaCocinado => estadoActual == EstadoMatraz.CocinadoEstandar ||
                                estadoActual == EstadoMatraz.CocinadoBinario ||
                                estadoActual == EstadoMatraz.CocinadoCatalizado;
    public bool EstaQuemado => estadoActual == EstadoMatraz.Quemado;
    public float TiempoDesdeCoccion => tiempoDesdeCoccion;

    void Awake()
    {
        propBlock = new MaterialPropertyBlock();
        InicializarEtiquetaFlotante();
        ActualizarVisual();
    }

    void Update()
    {
        if (EstaCocinado)
        {
            tiempoDesdeCoccion += Time.deltaTime;
        }
    }

    void LateUpdate()
    {
        if (etiquetaEstado != null && etiquetaEstado.gameObject.activeSelf && Camera.main != null)
        {
            Transform cam = Camera.main.transform;
            etiquetaEstado.transform.rotation = cam.rotation;
            etiquetaEstado.transform.position = transform.position
                                                + Vector3.up * alturaEtiquetaMundo
                                                - cam.forward * adelantoCamaraMundo;
        }
    }

    private void InicializarEtiquetaFlotante()
    {
        if (!mostrarEtiquetaEstado) return;

        GameObject go = new GameObject("EtiquetaCompuesto");
        go.transform.SetParent(transform, false);

        // Compensar la escala del prefab (ej. 2x) para mantener escala mundial 1:1
        Vector3 escalaPadre = transform.lossyScale;
        go.transform.localScale = new Vector3(
            escalaPadre.x != 0f ? 1.5f / escalaPadre.x : 1.5f,
            escalaPadre.y != 0f ? 1.5f / escalaPadre.y : 1.5f,
            escalaPadre.z != 0f ? 1.5f / escalaPadre.z : 1.5f
        );

        etiquetaEstado = go.AddComponent<TextMeshPro>();
        RecipeHUDController hud = FindFirstObjectByType<RecipeHUDController>();
        if (hud != null)
        {
            TMP_Text t = hud.GetComponentInChildren<TMP_Text>(true);
            if (t != null && t.font != null) etiquetaEstado.font = t.font;
        }

        etiquetaEstado.fontSize = tamanoEtiqueta;
        etiquetaEstado.fontStyle = FontStyles.Bold;
        etiquetaEstado.alignment = TextAlignmentOptions.Center;
        etiquetaEstado.outlineWidth = 0.24f;
        etiquetaEstado.outlineColor = new Color32(13, 18, 26, 255);
        etiquetaEstado.textWrappingMode = TextWrappingModes.NoWrap;

        RectTransform rt = etiquetaEstado.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(3.2f, 0.8f);
        go.SetActive(false);
    }

    public bool AgregarReactivoVerde()
    {
        if (estadoActual != EstadoMatraz.Vacio) return false;

        estadoActual = EstadoMatraz.ConReactivoVerde;
        tiempoDesdeCoccion = 0f;
        ActualizarVisual();
        return true;
    }

    public bool AgregarReactivoAzul()
    {
        if (estadoActual == EstadoMatraz.ConReactivoVerde)
        {
            estadoActual = EstadoMatraz.MezclaBinariaCruda;
            tiempoDesdeCoccion = 0f;
            ActualizarVisual();
            return true;
        }

        if (estadoActual == EstadoMatraz.CocinadoEstandar)
        {
            estadoActual = EstadoMatraz.CocinadoCatalizado;
            tiempoDesdeCoccion = 0f;
            ActualizarVisual();
            return true;
        }

        return false;
    }

    public void LlenarConReactivo()
    {
        AgregarReactivoVerde();
    }

    public void CompletarCoccion()
    {
        if (estadoActual == EstadoMatraz.ConReactivoVerde)
        {
            estadoActual = EstadoMatraz.CocinadoEstandar;
            tiempoDesdeCoccion = 0f;
            ActualizarVisual();
        }
        else if (estadoActual == EstadoMatraz.MezclaBinariaCruda)
        {
            estadoActual = EstadoMatraz.CocinadoBinario;
            tiempoDesdeCoccion = 0f;
            ActualizarVisual();
        }
    }

    public void Quemar()
    {
        if (estadoActual == EstadoMatraz.Vacio || estadoActual == EstadoMatraz.Quemado) return;

        estadoActual = EstadoMatraz.Quemado;
        ActualizarVisual();

        if (OrderManager.Instance != null)
        {
            OrderManager.Instance.RomperRacha("¡Lote quemado en el reactor!");
        }

        if (corrutinaAnimacion != null) StopCoroutine(corrutinaAnimacion);
        corrutinaAnimacion = StartCoroutine(AnimacionQuemado());
    }

    public void Vaciar()
    {
        if (estadoActual == EstadoMatraz.Vacio) return;

        if (corrutinaAnimacion != null)
        {
            StopCoroutine(corrutinaAnimacion);
            corrutinaAnimacion = null;
            if (transform.parent != null) transform.localPosition = Vector3.zero;
        }

        estadoActual = EstadoMatraz.Vacio;
        tiempoDesdeCoccion = 0f;
        ActualizarVisual();
    }

    private void ActualizarVisual()
    {
        ActualizarEtiquetaFlotante();

        if (particulasHumoNegro != null)
        {
            if (estadoActual == EstadoMatraz.Quemado)
            {
                if (!particulasHumoNegro.isPlaying)
                    particulasHumoNegro.Play();
            }
            else
            {
                if (particulasHumoNegro.isPlaying)
                    particulasHumoNegro.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        if (objetoLiquido == null) return;

        if (estadoActual == EstadoMatraz.Vacio)
        {
            objetoLiquido.SetActive(false);
            return;
        }

        objetoLiquido.SetActive(true);

        if (rendererLiquido != null)
        {
            if (propBlock == null) propBlock = new MaterialPropertyBlock();

            Color colorObjetivo = colorReactivoVerde;
            switch (estadoActual)
            {
                case EstadoMatraz.ConReactivoVerde:
                    colorObjetivo = colorReactivoVerde;
                    break;
                case EstadoMatraz.MezclaBinariaCruda:
                    colorObjetivo = colorMezclaBinariaCruda;
                    break;
                case EstadoMatraz.CocinadoEstandar:
                    colorObjetivo = colorCocinado;
                    break;
                case EstadoMatraz.CocinadoBinario:
                    colorObjetivo = colorCocinadoBinario;
                    break;
                case EstadoMatraz.CocinadoCatalizado:
                    colorObjetivo = colorCocinadoCatalizado;
                    break;
                case EstadoMatraz.Quemado:
                    colorObjetivo = colorQuemado;
                    break;
            }

            rendererLiquido.GetPropertyBlock(propBlock);
            propBlock.SetColor("_BaseColor", colorObjetivo);
            rendererLiquido.SetPropertyBlock(propBlock);
        }
    }

    private void ActualizarEtiquetaFlotante()
    {
        if (etiquetaEstado == null) return;

        switch (estadoActual)
        {
            case EstadoMatraz.CocinadoEstandar:
                etiquetaEstado.text = "ESTÁNDAR";
                etiquetaEstado.color = new Color(0f, 0.85f, 1f, 1f);
                etiquetaEstado.gameObject.SetActive(true);
                break;
            case EstadoMatraz.CocinadoBinario:
                etiquetaEstado.text = "BINARIO";
                etiquetaEstado.color = new Color(0.95f, 0.45f, 1f, 1f);
                etiquetaEstado.gameObject.SetActive(true);
                break;
            case EstadoMatraz.CocinadoCatalizado:
                etiquetaEstado.text = "CATALIZADO";
                etiquetaEstado.color = new Color(0.98f, 0.80f, 0.08f, 1f);
                etiquetaEstado.gameObject.SetActive(true);
                break;
            case EstadoMatraz.Quemado:
                etiquetaEstado.text = "QUEMADO";
                etiquetaEstado.color = new Color(0.96f, 0.30f, 0.30f, 1f);
                etiquetaEstado.gameObject.SetActive(true);
                break;
            default:
                etiquetaEstado.gameObject.SetActive(false);
                break;
        }
    }

    private IEnumerator AnimacionQuemado()
    {
        Vector3 posicionLocalBase = transform.localPosition;
        Vector3 escalaBase = transform.localScale;
        float tiempo = 0f;

        while (tiempo < duracionSacudida)
        {
            tiempo += Time.deltaTime;
            float progreso = tiempo / duracionSacudida;
            float amortiguacion = 1f - progreso;

            float offsetX = Mathf.Sin(tiempo * 55f) * intensidadSacudida * amortiguacion;
            float offsetZ = Mathf.Cos(tiempo * 48f) * intensidadSacudida * amortiguacion;
            transform.localPosition = posicionLocalBase + new Vector3(offsetX, 0f, offsetZ);

            float factorEscala = 1f + Mathf.Sin(progreso * Mathf.PI) * 0.22f;
            transform.localScale = escalaBase * factorEscala;

            yield return null;
        }

        transform.localPosition = posicionLocalBase;
        transform.localScale = escalaBase;
        corrutinaAnimacion = null;
    }
}