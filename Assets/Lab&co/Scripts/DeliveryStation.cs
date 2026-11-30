using UnityEngine;

public class DeliveryStation : MesaLaboratorio
{
    [Header("Validación de Entrega")]
    [Tooltip("Si está activo, rechaza matraces con reactivo verde sin pasar por el reactor en vez de penalizar y destruirlos")]
    [SerializeField] private bool rechazarSinCocinar = true;

    public override bool ColocarItem(ItemRecogible item)
    {
        if (item == null || EstaOcupada)
            return false;

        MatrazQuimico matraz = item.GetComponent<MatrazQuimico>();
        if (matraz == null)
            return false;

        if (matraz.EstaVacio)
            return false;

        if (rechazarSinCocinar && matraz.TieneReactivo)
        {
            Debug.Log("[DeliveryStation] El compuesto aún no ha pasado por el reactor.");
            return false;
        }

        if (OrderManager.Instance == null)
        {
            Debug.LogError("No se encuentra el OrderManager en la escena.");
            return false;
        }

        if (!OrderManager.Instance.RegistrarEntrega(matraz))
            return false;

        Destroy(item.gameObject);
        return true;
    }
}