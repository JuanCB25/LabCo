using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ReactorQuimico : MesaLaboratorio
{
    [Header("Tiempos del Reactor (Segundos)")]
    [SerializeField] private float tiempoCoccion = 4f;
    [SerializeField] private float tiempoAntesDeQuemarse = 5f;

    [Header("Colores de Estado del Reactor")]
    [SerializeField] private Color colorProcesando = new Color(1f, 0.65f, 0f, 0.7f);
    [SerializeField] private Color colorListo = new Color(0.1f, 1f, 0.3f, 0.85f);
    [SerializeField] private Color colorPeligro = new Color(1f, 0.1f, 0.1f, 0.9f);
    [SerializeField] private Color colorQuemado = new Color(0.25f, 0.05f, 0.05f, 0.9f);

    [Header("UI Progreso Opcional (Canvas World Space)")]
    [SerializeField] private GameObject contenedorBarra;
    [SerializeField] private Image rellenoBarra;

    [Header("Feedback Visual Flotante")]
    [SerializeField] private TMP_FontAsset fuentePopup;
    [SerializeField] private Vector3 offsetPopup = new Vector3(0f, 0.65f, -0.55f);
    [SerializeField] private float tamanoTextoPopup = 1.95f;

    private MatrazQuimico matrazEnReactor;
    private float temporizador = 0f;
    private bool avisoPeligroMostrado = false;
    private float cooldownAvisoInvalido = 0f;

    protected override void Awake()
    {
        base.Awake();
        if (contenedorBarra != null) contenedorBarra.SetActive(false);

        if (fuentePopup == null)
        {
            RecipeHUDController hud = FindFirstObjectByType<RecipeHUDController>();
            if (hud != null)
            {
                TMP_Text t = hud.GetComponentInChildren<TMP_Text>(true);
                if (t != null) fuentePopup = t.font;
            }
        }
    }

    void Update()
    {
        if (cooldownAvisoInvalido > 0f)
            cooldownAvisoInvalido -= Time.deltaTime;

        if (matrazEnReactor == null) return;

        Vector3 posPopup = SnapPoint.position + offsetPopup;

        // FASE 1: Cocinando
        if (matrazEnReactor.TieneReactivo)
        {
            temporizador += Time.deltaTime;

            float progresoCoccion = temporizador / tiempoCoccion;
            ActualizarBarraUI(progresoCoccion, colorProcesando);
            PintarIndicador(colorProcesando);

            if (temporizador >= tiempoCoccion)
            {
                matrazEnReactor.CompletarCoccion();
                temporizador = 0f;
                avisoPeligroMostrado = false;

                ActualizarBarraUI(0f, colorListo);
                PintarIndicador(colorListo);
                TextoFlotanteEntrega.Crear(posPopup, "¡LISTO!", new Color(0.13f, 0.90f, 0.45f, 1f), fuentePopup, tamanoTextoPopup);

                AudioManager.Instance?.DetenerBurbujeoReactor();
                AudioManager.Instance?.PlayReactorListo();
            }
        }
        // FASE 2: Cocinado, esperando a que se retire
        else if (matrazEnReactor.EstaCocinado)
        {
            temporizador += Time.deltaTime;

            float tiempoMaximo = Mathf.Max(0.1f, tiempoAntesDeQuemarse);
            float progresoQuemado = temporizador / tiempoMaximo;

            if (progresoQuemado < 0.5f)
            {
                ActualizarBarraUI(progresoQuemado, colorListo);
                PintarIndicador(colorListo);
            }
            else
            {
                ActualizarBarraUI(progresoQuemado, colorPeligro);

                if (!avisoPeligroMostrado)
                {
                    avisoPeligroMostrado = true;
                    TextoFlotanteEntrega.Crear(posPopup, "¡SE QUEMA!", new Color(0.96f, 0.25f, 0.25f, 1f), fuentePopup, tamanoTextoPopup);
                    AudioManager.Instance?.PlayReactorPeligro();
                }

                bool pulso = Mathf.PingPong(Time.time * 8f, 1f) > 0.5f;
                PintarIndicador(pulso ? colorPeligro : colorListo);

                float vibracion = Mathf.Sin(Time.time * 45f) * 0.03f;
                matrazEnReactor.transform.position = SnapPoint.position + new Vector3(vibracion, 0f, 0f);
            }

            if (temporizador >= tiempoMaximo)
            {
                matrazEnReactor.transform.position = SnapPoint.position;
                matrazEnReactor.Quemar();

                ActualizarBarraUI(1f, colorQuemado);
                PintarIndicador(colorQuemado);
                TextoFlotanteEntrega.Crear(posPopup, "¡QUEMADO!", new Color(0.85f, 0.25f, 0.25f, 1f), fuentePopup, tamanoTextoPopup);

                AudioManager.Instance?.DetenerBurbujeoReactor();
                AudioManager.Instance?.PlayQuemado();
            }
        }
        // FASE 3: Matraz quemado
        else if (matrazEnReactor.EstaQuemado)
        {
            ActualizarBarraUI(1f, colorQuemado);
            PintarIndicador(colorQuemado);
        }
    }

    public override bool ColocarItem(ItemRecogible item)
    {
        if (item == null || EstaOcupada) return false;

        MatrazQuimico matraz = item.GetComponent<MatrazQuimico>();
        if (matraz == null || !matraz.TieneReactivo)
        {
            if (cooldownAvisoInvalido <= 0f)
            {
                cooldownAvisoInvalido = 1f;
                string aviso = matraz == null
                    ? "¡USA UN MATRAZ!"
                    : (matraz.EstaVacio ? "¡MATRAZ VACÍO!" : "¡YA ESTÁ PROCESADO!");
                TextoFlotanteEntrega.Crear(SnapPoint.position + offsetPopup, aviso, new Color(0.98f, 0.80f, 0.08f, 1f), fuentePopup, tamanoTextoPopup);
            }
            return false;
        }

        if (base.ColocarItem(item))
        {
            matrazEnReactor = matraz;
            temporizador = 0f;
            avisoPeligroMostrado = false;
            if (contenedorBarra != null) contenedorBarra.SetActive(true);
            ActualizarIndicador();

            AudioManager.Instance?.PlayReactorInicio();
            AudioManager.Instance?.IniciarBurbujeoReactor();
            return true;
        }

        return false;
    }

    public override ItemRecogible RetirarItem()
    {
        if (matrazEnReactor != null)
        {
            matrazEnReactor.transform.position = SnapPoint.position;
        }

        matrazEnReactor = null;
        temporizador = 0f;
        avisoPeligroMostrado = false;
        if (contenedorBarra != null) contenedorBarra.SetActive(false);

        AudioManager.Instance?.DetenerBurbujeoReactor();
        return base.RetirarItem();
    }

    public override bool IntentarCombinarConItem(ref ItemRecogible itemEntrante) => false;

    protected override void ActualizarIndicador()
    {
        if (matrazEnReactor == null)
        {
            base.ActualizarIndicador();
            return;
        }

        if (matrazEnReactor.TieneReactivo) PintarIndicador(colorProcesando);
        else if (matrazEnReactor.EstaCocinado) PintarIndicador(colorListo);
        else if (matrazEnReactor.EstaQuemado) PintarIndicador(colorQuemado);
    }

    private void PintarIndicador(Color color)
    {
        if (indicadorVisual == null) return;
        if (propBlock == null) propBlock = new MaterialPropertyBlock();

        indicadorVisual.GetPropertyBlock(propBlock);
        propBlock.SetColor("_BaseColor", color);
        indicadorVisual.SetPropertyBlock(propBlock);
    }

    private void ActualizarBarraUI(float porcentaje, Color color)
    {
        if (rellenoBarra == null) return;
        rellenoBarra.fillAmount = Mathf.Clamp01(porcentaje);
        rellenoBarra.color = color;
    }
}