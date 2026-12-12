using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Estación de cocción ACTIVA (Nivel 3). Sustituye al ReactorQuimico.
/// La presión sube sola; hay que ventearla pulsando la tecla de operador
/// para mantenerla en la zona verde. Solo se cocina mientras está en zona.
/// Si llega a 1 -> el lote explota (matraz.Quemar()).
/// Reutiliza MatrazQuimico / OrderManager / DeliveryStation sin cambios.
/// </summary>
public class CentrifugadoraActiva : MesaLaboratorio
{
    [Header("Cocción activa")]
    [SerializeField] private float tiempoEnZonaParaCocinar = 4f;
    [SerializeField] private float velocidadSubidaPresion = 0.22f;
    [SerializeField] private float inestabilidad = 0.12f;
    [SerializeField] private float descargaPorPulsacion = 0.28f;
    [SerializeField, Range(0f, 1f)] private float zonaMin = 0.35f;
    [SerializeField, Range(0f, 1f)] private float zonaMax = 0.70f;
    [SerializeField] private float tiempoAntesDeQuemarse = 5f;

    [Header("Operador (quién puede ventear)")]
    [SerializeField] private float radioOperador = 1.8f;
    [SerializeField] private KeyCode teclaJugador1 = KeyCode.F;
    [SerializeField] private KeyCode teclaJugador2 = KeyCode.RightControl;
    [SerializeField] private KeyCode botonMando = KeyCode.Joystick1Button3;

    [Header("Colores")]
    [SerializeField] private Color colorBajo = new Color(1f, 0.65f, 0f, 0.8f);
    [SerializeField] private Color colorZona = new Color(0.1f, 1f, 0.3f, 0.9f);
    [SerializeField] private Color colorAlto = new Color(1f, 0.1f, 0.1f, 0.95f);
    [SerializeField] private Color colorListo = new Color(0.1f, 1f, 0.3f, 0.85f);
    [SerializeField] private Color colorQuemado = new Color(0.25f, 0.05f, 0.05f, 0.9f);

    [Header("UI opcional (Canvas World Space)")]
    [SerializeField] private GameObject contenedorBarras;
    [SerializeField] private Image rellenoProgreso;
    [SerializeField] private Image rellenoPresion;

    [Header("Feedback")]
    [SerializeField] private TMP_FontAsset fuentePopup;
    [SerializeField] private Vector3 offsetPopup = new Vector3(0f, 0.65f, -0.55f);
    [SerializeField] private float tamanoTextoPopup = 1.95f;

    private MatrazQuimico matraz;
    private TextMeshPro etiquetaPresion;
    private InteraccionJugador[] jugadores;
    private float presion;
    private float progreso;      // segundos acumulados en zona
    private float tiempoListo;   // segundos desde que está cocinado
    private bool avisoPeligro;
    private float semilla;

    protected override void Awake()
    {
        base.Awake();
        semilla = Random.value * 100f;
        if (contenedorBarras != null) contenedorBarras.SetActive(false);

        if (indicadorVisual == null)
        {
            foreach (MeshRenderer r in GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r.name == "IndicadorVisual") { indicadorVisual = r; break; }
            }
        }

        if (fuentePopup == null)
        {
            RecipeHUDController hud = FindFirstObjectByType<RecipeHUDController>();
            if (hud != null)
            {
                TMP_Text t = hud.GetComponentInChildren<TMP_Text>(true);
                if (t != null) fuentePopup = t.font;
            }
        }

        CrearEtiquetaPresion();
    }

    private void OnDestroy()
    {
        if (etiquetaPresion != null) Destroy(etiquetaPresion.gameObject);
    }

    // Medidor de presión en texto (se ve aunque no haya barras de UI)
    private void CrearEtiquetaPresion()
    {
        GameObject go = new GameObject("EtiquetaPresion");
        etiquetaPresion = go.AddComponent<TextMeshPro>();
        if (fuentePopup != null) etiquetaPresion.font = fuentePopup;
        etiquetaPresion.fontSize = 2f;
        etiquetaPresion.fontStyle = FontStyles.Bold;
        etiquetaPresion.alignment = TextAlignmentOptions.Center;
        etiquetaPresion.richText = true;
        etiquetaPresion.outlineWidth = 0.24f;
        etiquetaPresion.outlineColor = new Color32(13, 18, 26, 255);
        etiquetaPresion.textWrappingMode = TextWrappingModes.NoWrap;
        etiquetaPresion.rectTransform.sizeDelta = new Vector2(4f, 1f);
        go.SetActive(false);
    }

    private void LateUpdate()
    {
        if (etiquetaPresion == null || !etiquetaPresion.gameObject.activeSelf || Camera.main == null) return;
        Transform cam = Camera.main.transform;
        etiquetaPresion.transform.rotation = cam.rotation;
        etiquetaPresion.transform.position = SnapPoint.position + Vector3.up * 1.0f - cam.forward * 0.3f;
    }

    private string TextoMedidor(Color estado)
    {
        const int n = 12;
        int aguja = Mathf.Clamp((int)(presion * n), 0, n - 1);
        var sb = new System.Text.StringBuilder("[");
        for (int i = 0; i < n; i++)
        {
            float v = (i + 0.5f) / n;
            bool zona = v >= zonaMin && v <= zonaMax;
            if (i == aguja) sb.Append("<color=#" + ColorUtility.ToHtmlStringRGB(estado) + ">#</color>");
            else if (zona) sb.Append("<color=#33FF66>=</color>");
            else sb.Append("<color=#888888>-</color>");
        }
        sb.Append("]");
        return "PRESIÓN\n" + sb;
    }

    private void Start()
    {
        jugadores = FindObjectsByType<InteraccionJugador>(FindObjectsSortMode.None);
    }

    private void Update()
    {
        if (matraz == null || Time.timeScale == 0f) return;

        Vector3 posPopup = SnapPoint.position + offsetPopup;

        if (matraz.TieneReactivo) ProcesarCoccion(posPopup);
        else if (matraz.EstaCocinado) ProcesarEsperaRetirada(posPopup);
        else if (matraz.EstaQuemado) PintarIndicador(colorQuemado);
    }

    // FASE 1: mantener la presión en la zona verde
    private void ProcesarCoccion(Vector3 posPopup)
    {
        float ruido = (Mathf.PerlinNoise(Time.time * 0.9f, semilla) - 0.5f) * 2f * inestabilidad;
        presion += (velocidadSubidaPresion + ruido) * Time.deltaTime;

        if (OperadorPulsa())
        {
            presion -= descargaPorPulsacion;
            AudioManager.Instance?.PlayVerterReactivo();
        }
        presion = Mathf.Max(0f, presion);

        bool enZona = presion >= zonaMin && presion <= zonaMax;
        if (enZona) progreso += Time.deltaTime;

        Color c = presion < zonaMin ? colorBajo : (enZona ? colorZona : colorAlto);
        PintarIndicador(c);
        ActualizarBarras(progreso / tiempoEnZonaParaCocinar, presion, c);
        if (etiquetaPresion != null)
        {
            etiquetaPresion.gameObject.SetActive(true);
            etiquetaPresion.text = TextoMedidor(c);
        }

        if (presion > zonaMax && !avisoPeligro)
        {
            avisoPeligro = true;
            TextoFlotanteEntrega.Crear(posPopup, "¡PRESIÓN!", new Color(0.96f, 0.25f, 0.25f, 1f), fuentePopup, tamanoTextoPopup);
            AudioManager.Instance?.PlayReactorPeligro();
        }
        if (presion <= zonaMax) avisoPeligro = false;

        if (presion >= 1f)
        {
            Explotar(posPopup);
            return;
        }

        if (progreso >= tiempoEnZonaParaCocinar)
        {
            matraz.CompletarCoccion();
            if (etiquetaPresion != null) etiquetaPresion.gameObject.SetActive(false);
            tiempoListo = 0f;
            avisoPeligro = false;
            PintarIndicador(colorListo);
            ActualizarBarras(0f, 0f, colorListo);
            TextoFlotanteEntrega.Crear(posPopup, "¡LISTO!", new Color(0.13f, 0.90f, 0.45f, 1f), fuentePopup, tamanoTextoPopup);
            AudioManager.Instance?.DetenerBurbujeoReactor();
            AudioManager.Instance?.PlayReactorListo();
        }
    }

    // FASE 2: cocinado, hay que retirarlo antes de que se queme
    private void ProcesarEsperaRetirada(Vector3 posPopup)
    {
        tiempoListo += Time.deltaTime;
        float max = Mathf.Max(0.1f, tiempoAntesDeQuemarse);
        float p = tiempoListo / max;

        if (p < 0.5f)
        {
            PintarIndicador(colorListo);
        }
        else
        {
            if (!avisoPeligro)
            {
                avisoPeligro = true;
                TextoFlotanteEntrega.Crear(posPopup, "¡SE QUEMA!", new Color(0.96f, 0.25f, 0.25f, 1f), fuentePopup, tamanoTextoPopup);
                AudioManager.Instance?.PlayReactorPeligro();
            }
            bool pulso = Mathf.PingPong(Time.time * 8f, 1f) > 0.5f;
            PintarIndicador(pulso ? colorAlto : colorListo);
            matraz.transform.position = SnapPoint.position + new Vector3(Mathf.Sin(Time.time * 45f) * 0.03f, 0f, 0f);
        }

        if (tiempoListo >= max) Explotar(posPopup);
    }

    private void Explotar(Vector3 posPopup)
    {
        matraz.transform.position = SnapPoint.position;
        if (etiquetaPresion != null) etiquetaPresion.gameObject.SetActive(false);
        matraz.Quemar();
        PintarIndicador(colorQuemado);
        ActualizarBarras(1f, 1f, colorQuemado);
        TextoFlotanteEntrega.Crear(posPopup, "¡QUEMADO!", new Color(0.85f, 0.25f, 0.25f, 1f), fuentePopup, tamanoTextoPopup);
        AudioManager.Instance?.DetenerBurbujeoReactor();
        AudioManager.Instance?.PlayQuemado();
    }

    private bool OperadorPulsa()
    {
        if (!Input.GetKeyDown(teclaJugador1) && !Input.GetKeyDown(teclaJugador2) && !Input.GetKeyDown(botonMando))
            return false;
        return HayOperadorCerca();
    }

    private bool HayOperadorCerca()
    {
        if (jugadores == null || jugadores.Length == 0)
            jugadores = FindObjectsByType<InteraccionJugador>(FindObjectsSortMode.None);

        Vector2 centro = new Vector2(SnapPoint.position.x, SnapPoint.position.z);
        foreach (InteraccionJugador j in jugadores)
        {
            if (j == null) continue;
            Vector2 p = new Vector2(j.transform.position.x, j.transform.position.z);
            if (Vector2.Distance(p, centro) <= radioOperador) return true;
        }
        return false;
    }

    public override bool ColocarItem(ItemRecogible item)
    {
        if (item == null || EstaOcupada) return false;

        MatrazQuimico m = item.GetComponent<MatrazQuimico>();
        if (m == null || !m.TieneReactivo)
        {
            string aviso = m == null ? "¡USA UN MATRAZ!" : (m.EstaVacio ? "¡MATRAZ VACÍO!" : "¡YA ESTÁ PROCESADO!");
            TextoFlotanteEntrega.Crear(SnapPoint.position + offsetPopup, aviso, new Color(0.98f, 0.80f, 0.08f, 1f), fuentePopup, tamanoTextoPopup);
            return false;
        }

        if (!base.ColocarItem(item)) return false;

        matraz = m;
        presion = 0f;
        progreso = 0f;
        tiempoListo = 0f;
        avisoPeligro = false;
        if (contenedorBarras != null) contenedorBarras.SetActive(true);
        ActualizarIndicador();
        AudioManager.Instance?.PlayReactorInicio();
        AudioManager.Instance?.IniciarBurbujeoReactor();
        return true;
    }

    public override ItemRecogible RetirarItem()
    {
        if (matraz != null) matraz.transform.position = SnapPoint.position;
        matraz = null;
        presion = progreso = tiempoListo = 0f;
        avisoPeligro = false;
        if (contenedorBarras != null) contenedorBarras.SetActive(false);
        if (etiquetaPresion != null) etiquetaPresion.gameObject.SetActive(false);
        AudioManager.Instance?.DetenerBurbujeoReactor();
        return base.RetirarItem();
    }

    public override bool IntentarCombinarConItem(ref ItemRecogible itemEntrante) => false;

    protected override void ActualizarIndicador()
    {
        if (matraz == null) { base.ActualizarIndicador(); return; }
        if (matraz.TieneReactivo) PintarIndicador(colorBajo);
        else if (matraz.EstaCocinado) PintarIndicador(colorListo);
        else if (matraz.EstaQuemado) PintarIndicador(colorQuemado);
    }

    private void PintarIndicador(Color color)
    {
        if (indicadorVisual == null) return;
        if (propBlock == null) propBlock = new MaterialPropertyBlock();
        indicadorVisual.GetPropertyBlock(propBlock);
        propBlock.SetColor("_BaseColor", color);
        indicadorVisual.SetPropertyBlock(propBlock);
    }

    private void ActualizarBarras(float prog, float pres, Color color)
    {
        if (rellenoProgreso != null)
        {
            rellenoProgreso.fillAmount = Mathf.Clamp01(prog);
            rellenoProgreso.color = rellenoPresion != null ? colorZona : color;
        }
        if (rellenoPresion != null)
        {
            rellenoPresion.fillAmount = Mathf.Clamp01(pres);
            rellenoPresion.color = color;
        }
    }
}
