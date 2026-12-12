using UnityEngine;

/// <summary>
/// Mueve un objeto entre puntos (raíles). Pon como hijas las estaciones
/// (MesaLaboratorio, DeliveryStation, Centrifugadora...). Los matraces colocados
/// quedan hijos del SnapPoint, así que viajan con la plataforma.
/// Los puntos deben ser objetos vacíos FUERA de la jerarquía de la plataforma.
/// </summary>
public class PlataformaMovil : MonoBehaviour
{
    [SerializeField] private Transform[] puntos;
    [SerializeField] private float velocidad = 1.5f;
    [SerializeField] private float esperaEnPunto = 1.2f;
    [Tooltip("true: A-B-C-B-A. false: A-B-C-A (circuito)")]
    [SerializeField] private bool idaYVuelta = true;

    private int indice;
    private int sentido = 1;
    private float espera;

    private void Start()
    {
        if (puntos != null && puntos.Length > 0)
            transform.position = puntos[0].position;
        indice = 0;
    }

    private void Update()
    {
        if (puntos == null || puntos.Length < 2 || Time.timeScale == 0f) return;

        if (espera > 0f) { espera -= Time.deltaTime; return; }

        int objetivo = SiguienteIndice();
        transform.position = Vector3.MoveTowards(transform.position, puntos[objetivo].position, velocidad * Time.deltaTime);

        if ((transform.position - puntos[objetivo].position).sqrMagnitude < 0.0001f)
        {
            indice = objetivo;
            espera = esperaEnPunto;
            if (idaYVuelta && (indice == puntos.Length - 1 || indice == 0)) sentido *= -1;
        }
    }

    private int SiguienteIndice()
    {
        if (!idaYVuelta) return (indice + 1) % puntos.Length;
        int s = indice + sentido;
        if (s < 0 || s >= puntos.Length) { sentido *= -1; s = indice + sentido; }
        return s;
    }

    private void OnDrawGizmos()
    {
        if (puntos == null) return;
        Gizmos.color = Color.cyan;
        for (int i = 0; i < puntos.Length; i++)
        {
            if (puntos[i] == null) continue;
            Gizmos.DrawWireSphere(puntos[i].position, 0.2f);
            if (i + 1 < puntos.Length && puntos[i + 1] != null)
                Gizmos.DrawLine(puntos[i].position, puntos[i + 1].position);
        }
    }
}
