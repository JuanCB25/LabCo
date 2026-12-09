using TMPro;
using UnityEngine;

public class BasuraLaboratorio : MesaLaboratorio
{
    [Header("Configuración de Basura")]
    [Tooltip("Si está activo, permite vaciar también matraces con reactivo o cocinados, no solo quemados")]
    [SerializeField] private bool permitirVaciarCualquierContenido = true;

    [Tooltip("Si está activo, destruye reactivos sueltos (verdes o azules) si se tiran aquí")]
    [SerializeField] private bool destruirReactivosSueltos = true;

    [Header("Feedback Opcional")]
    [SerializeField] private ParticleSystem particulasDescarte;
    [SerializeField] private AudioSource sonidoBasura;
    [SerializeField] private TMP_FontAsset fuentePopup;
    [SerializeField] private Vector3 offsetPopup = new Vector3(0.35f, 0.55f, -0.65f);
    [SerializeField] private float tamanoTextoPopup = 1.75f;

    protected override void Awake()
    {
        base.Awake();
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

    public override bool EstaOcupada => false;
    public override bool PuedeRecibirItem() => true;
    public override ItemRecogible RetirarItem() => null;
    public override bool IntentarCombinarConItem(ref ItemRecogible itemEntrante) => false;

    public override bool ColocarItem(ItemRecogible item)
    {
        if (item == null) return false;

        Vector3 posPopup = SnapPoint.position + offsetPopup;

        if (item.Tipo == ItemRecogible.TipoItem.Matraz)
        {
            MatrazQuimico matraz = item.GetComponent<MatrazQuimico>();
            if (matraz != null && !matraz.EstaVacio)
            {
                if (permitirVaciarCualquierContenido || matraz.EstaQuemado)
                {
                    bool estabaQuemado = matraz.EstaQuemado;

                    if (OrderManager.Instance != null)
                    {
                        string motivo = estabaQuemado
                            ? "Residuo quemado descartado"
                            : "¡Reactivo desperdiciado en la basura!";
                        OrderManager.Instance.RomperRacha(motivo);
                    }

                    TextoFlotanteEntrega.Crear(
                        posPopup,
                        estabaQuemado ? "VACIADO" : "¡DESPERDICIADO!",
                        estabaQuemado ? new Color(0.80f, 0.86f, 0.95f, 1f) : new Color(0.96f, 0.30f, 0.30f, 1f),
                        fuentePopup,
                        tamanoTextoPopup
                    );

                    matraz.Vaciar();
                    ReproducirFeedback();
                }
            }

            return false;
        }

        bool esReactivoSuelto = item.Tipo == ItemRecogible.TipoItem.ReactivoVerde ||
                                item.Tipo == ItemRecogible.TipoItem.ReactivoAzul;

        if (destruirReactivosSueltos && esReactivoSuelto)
        {
            if (OrderManager.Instance != null)
            {
                OrderManager.Instance.RomperRacha("¡Reactivo tirado a la basura!");
            }

            TextoFlotanteEntrega.Crear(
                posPopup,
                "¡DESPERDICIADO!",
                new Color(0.96f, 0.30f, 0.30f, 1f),
                fuentePopup,
                tamanoTextoPopup
            );

            ReproducirFeedback();
            Destroy(item.gameObject);
            return true;
        }

        return false;
    }

    private void ReproducirFeedback()
    {
        if (particulasDescarte != null) particulasDescarte.Play();
        if (sonidoBasura != null) sonidoBasura.Play();
        AudioManager.Instance?.PlayBasura();
    }

    protected override void ActualizarIndicador() { }
}