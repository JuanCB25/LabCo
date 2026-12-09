using System.Collections;
using TMPro;
using UnityEngine;

public class DeliveryStation : MesaLaboratorio
{
    [Header("Validación de Entrega")]
    [Tooltip("Si está activo, rechaza matraces con reactivo verde sin pasar por el reactor en vez de penalizar y destruirlos")]
    [SerializeField] private bool rechazarSinCocinar = true;

    [Header("Feedback Visual de Entrega")]
    [SerializeField] private TMP_FontAsset fuentePopup;
    [SerializeField] private Vector3 offsetPopup = new Vector3(0f, 0.65f, 0f);

    private Vector3 escalaOriginalCaja;
    private Vector3 posicionOriginalCaja;
    private Coroutine corrutinaAnimacion;
    private float cooldownAvisoCrudo = 0f;

    protected override void Awake()
    {
        base.Awake();
        escalaOriginalCaja = transform.localScale;
        posicionOriginalCaja = transform.localPosition;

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

    private void Update()
    {
        if (cooldownAvisoCrudo > 0f)
            cooldownAvisoCrudo -= Time.deltaTime;
    }

    public override bool ColocarItem(ItemRecogible item)
    {
        if (item == null || EstaOcupada)
            return false;

        MatrazQuimico matraz = item.GetComponent<MatrazQuimico>();
        if (matraz == null || matraz.EstaVacio)
            return false;

        Vector3 origenPopup = SnapPoint.position + offsetPopup;

        if (rechazarSinCocinar && matraz.TieneReactivo)
        {
            if (cooldownAvisoCrudo <= 0f)
            {
                cooldownAvisoCrudo = 1f;
                TextoFlotanteEntrega.Crear(origenPopup, "¡FALTA REACTOR!", new Color(0.98f, 0.80f, 0.08f, 1f), fuentePopup);
                IniciarAnimacionCaja(positiva: false);
            }
            return false;
        }

        if (OrderManager.Instance == null)
        {
            Debug.LogError("No se encuentra el OrderManager en la escena.");
            return false;
        }

        if (!OrderManager.Instance.RegistrarEntrega(matraz))
            return false;

        bool esPositiva = OrderManager.Instance.TipoUltimoEvento == OrderManager.TipoFeedbackUI.Positivo;
        Color colorPopup = esPositiva
            ? new Color(0.13f, 0.90f, 0.45f, 1f)  // Verde brillante
            : new Color(0.96f, 0.30f, 0.30f, 1f); // Rojo alerta

        TextoFlotanteEntrega.Crear(origenPopup, OrderManager.Instance.UltimoEvento, colorPopup, fuentePopup);
        IniciarAnimacionCaja(esPositiva);

        Destroy(item.gameObject);
        return true;
    }

    private void IniciarAnimacionCaja(bool positiva)
    {
        if (corrutinaAnimacion != null)
        {
            StopCoroutine(corrutinaAnimacion);
            transform.localScale = escalaOriginalCaja;
            transform.localPosition = posicionOriginalCaja;
        }

        corrutinaAnimacion = StartCoroutine(AnimarFeedbackCaja(positiva));
    }

    private IEnumerator AnimarFeedbackCaja(bool positiva)
    {
        Color colorFlash = positiva
            ? new Color(0.13f, 0.90f, 0.45f, 1f)
            : new Color(0.96f, 0.25f, 0.25f, 1f);

        PintarIndicadorDirecto(colorFlash);

        float duracion = 0.28f;
        float t = 0f;

        while (t < duracion)
        {
            t += Time.deltaTime;
            float p = t / duracion;

            if (positiva)
            {
                float salto = Mathf.Sin(p * Mathf.PI) * 0.14f;
                transform.localScale = escalaOriginalCaja * (1f + salto);
            }
            else
            {
                float vibracion = Mathf.Sin(p * Mathf.PI * 5f) * 0.08f * (1f - p);
                transform.localPosition = posicionOriginalCaja + new Vector3(vibracion, 0f, 0f);
            }

            yield return null;
        }

        transform.localScale = escalaOriginalCaja;
        transform.localPosition = posicionOriginalCaja;
        ActualizarIndicador();
        corrutinaAnimacion = null;
    }

    private void PintarIndicadorDirecto(Color color)
    {
        if (indicadorVisual == null) return;
        if (propBlock == null) propBlock = new MaterialPropertyBlock();

        indicadorVisual.GetPropertyBlock(propBlock);
        propBlock.SetColor("_BaseColor", color);
        indicadorVisual.SetPropertyBlock(propBlock);
    }
}