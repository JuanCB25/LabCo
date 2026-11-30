using UnityEngine;

[RequireComponent(typeof(Collider))]
public class MesaLaboratorio : MonoBehaviour
{
    [Header("Anclaje")]
    [Tooltip("Objeto vacío hijo donde reposará el matraz")]
    [SerializeField] private Transform snapPoint;

    [Header("Indicador Visual")]
    [SerializeField] protected MeshRenderer indicadorVisual;
    [SerializeField] protected Color colorDisponible = new Color(0f, 1f, 0.8f, 0.4f);
    [SerializeField] protected Color colorOcupado = new Color(1f, 0.2f, 0.2f, 0.15f);

    protected MaterialPropertyBlock propBlock;
    protected ItemRecogible itemActual;

    public Transform SnapPoint => snapPoint != null ? snapPoint : transform;

    protected virtual void Awake()
    {
        propBlock = new MaterialPropertyBlock();
        ActualizarIndicador();
    }

    public virtual bool EstaOcupada
    {
        get
        {
            if (itemActual != null && itemActual.transform.parent != SnapPoint)
            {
                itemActual = null;
            }
            return itemActual != null;
        }
    }

    public virtual bool PuedeRecibirItem() => !EstaOcupada;

    public virtual bool ColocarItem(ItemRecogible item)
    {
        if (item == null || EstaOcupada) return false;

        itemActual = item;
        itemActual.transform.SetParent(SnapPoint, true);
        itemActual.transform.position = SnapPoint.position;
        itemActual.transform.rotation = Quaternion.Euler(0f, SnapPoint.eulerAngles.y, 0f);

        if (itemActual.EscalaOriginal != Vector3.zero)
            itemActual.transform.localScale = itemActual.EscalaOriginal;

        Rigidbody rb = itemActual.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.isKinematic = true;
            rb.useGravity = false;
        }

        Collider[] colliders = itemActual.GetComponentsInChildren<Collider>();
        foreach (Collider c in colliders) c.enabled = false;

        ActualizarIndicador();
        return true;
    }

    public virtual ItemRecogible RetirarItem()
    {
        if (itemActual == null) return null;

        ItemRecogible itemRetirado = itemActual;
        itemActual = null;

        itemRetirado.transform.SetParent(null);

        ActualizarIndicador();
        return itemRetirado;
    }

    public virtual bool IntentarCombinarConItem(ref ItemRecogible itemEntrante)
    {
        if (itemActual == null || itemEntrante == null) return false;

        // Caso 1: Matraz en la mesa + reactivo en la mano del jugador
        if (itemActual.Tipo == ItemRecogible.TipoItem.Matraz)
        {
            MatrazQuimico matraz = itemActual.GetComponent<MatrazQuimico>();
            if (matraz != null && IntentarAplicarReactivo(matraz, itemEntrante.Tipo))
            {
                Destroy(itemEntrante.gameObject);
                itemEntrante = null;
                return true;
            }
        }

        // Caso 2: Reactivo en la mesa + matraz en la mano del jugador
        if (itemEntrante.Tipo == ItemRecogible.TipoItem.Matraz)
        {
            MatrazQuimico matraz = itemEntrante.GetComponent<MatrazQuimico>();
            if (matraz != null && IntentarAplicarReactivo(matraz, itemActual.Tipo))
            {
                ItemRecogible reactivoConsumido = RetirarItem();
                if (reactivoConsumido != null) Destroy(reactivoConsumido.gameObject);
                return true;
            }
        }

        return false;
    }

    private bool IntentarAplicarReactivo(MatrazQuimico matraz, ItemRecogible.TipoItem tipoReactivo)
    {
        if (tipoReactivo == ItemRecogible.TipoItem.ReactivoVerde)
        {
            return matraz.AgregarReactivoVerde();
        }

        if (tipoReactivo == ItemRecogible.TipoItem.ReactivoAzul)
        {
            return matraz.AgregarReactivoAzul();
        }

        return false;
    }

    protected virtual void ActualizarIndicador()
    {
        if (indicadorVisual == null) return;

        if (propBlock == null) propBlock = new MaterialPropertyBlock();

        indicadorVisual.GetPropertyBlock(propBlock);
        Color colorFinal = EstaOcupada ? colorOcupado : colorDisponible;
        propBlock.SetColor("_BaseColor", colorFinal);
        indicadorVisual.SetPropertyBlock(propBlock);
    }
}