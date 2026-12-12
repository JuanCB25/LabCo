using UnityEngine;

/// <summary>
/// Cinta transportadora: arrastra los ItemRecogible sueltos (matraces, reactivos)
/// en la dirección del eje Z (azul) del objeto. Necesita un Collider NO trigger
/// en la superficie. Opcional: renderer para animar la textura.
/// </summary>
[RequireComponent(typeof(Collider))]
public class CintaTransportadora : MonoBehaviour
{
    [SerializeField] private float velocidad = 1.2f;
    [SerializeField] private bool invertir = false;

    [Header("Visual (opcional)")]
    [SerializeField] private Renderer visualCinta;
    [SerializeField] private float escalaScrollTextura = 0.5f;

    private Material matVisual;
    private float offset;

    private void Start()
    {
        if (visualCinta != null) matVisual = visualCinta.material;
    }

    private Vector3 Direccion => (invertir ? -transform.forward : transform.forward).normalized;

    private void Update()
    {
        if (matVisual == null) return;
        offset += velocidad * escalaScrollTextura * Time.deltaTime * (invertir ? -1f : 1f);
        matVisual.SetTextureOffset("_BaseMap", new Vector2(0f, offset));
    }

    private void OnCollisionStay(Collision col)
    {
        Rigidbody rb = col.rigidbody;
        if (rb == null || rb.isKinematic) return;
        if (col.gameObject.GetComponentInParent<ItemRecogible>() == null) return;

        Vector3 v = rb.linearVelocity;
        Vector3 objetivo = Direccion * velocidad;
        rb.linearVelocity = new Vector3(objetivo.x, v.y, objetivo.z);
    }
}
