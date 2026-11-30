using UnityEngine;

public class BasuraLaboratorio : MesaLaboratorio
{
    [Header("Configuración de Basura")]
    [Tooltip("Si está activo, permite vaciar también matraces con reactivo o cocinados, no solo quemados")]
    [SerializeField] private bool permitirVaciarCualquierContenido = true;

    [Tooltip("Si está activo, destruye reactivos verdes sueltos si se tiran aquí")]
    [SerializeField] private bool destruirReactivosSueltos = true;

    [Header("Feedback Opcional")]
    [SerializeField] private ParticleSystem particulasDescarte;
    [SerializeField] private AudioSource sonidoBasura;

    public override bool EstaOcupada => false;
    public override bool PuedeRecibirItem() => true;
    public override ItemRecogible RetirarItem() => null;
    public override bool IntentarCombinarConItem(ref ItemRecogible itemEntrante) => false;

    public override bool ColocarItem(ItemRecogible item)
    {
        if (item == null) return false;

        if (item.Tipo == ItemRecogible.TipoItem.Matraz)
        {
            MatrazQuimico matraz = item.GetComponent<MatrazQuimico>();
            if (matraz != null && !matraz.EstaVacio)
            {
                if (permitirVaciarCualquierContenido || matraz.EstaQuemado)
                {
                    if (OrderManager.Instance != null)
                    {
                        string motivo = matraz.EstaQuemado
                            ? "Residuo quemado descartado"
                            : "¡Reactivo desperdiciado en la basura!";
                        OrderManager.Instance.RomperRacha(motivo);
                    }

                    matraz.Vaciar();
                    ReproducirFeedback();
                }
            }

            return false;
        }

        if (destruirReactivosSueltos && item.Tipo == ItemRecogible.TipoItem.ReactivoVerde)
        {
            if (OrderManager.Instance != null)
            {
                OrderManager.Instance.RomperRacha("¡Precursor tirado a la basura!");
            }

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
    }

    protected override void ActualizarIndicador() { }
}