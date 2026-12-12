using TMPro;
using UnityEngine;

/// <summary>
/// Peligro móvil del Nivel 3 (carro de carga, brazo giratorio...).
/// Va en un objeto con Collider "Is Trigger" y un Rigidbody kinematic.
/// Mientras un jugador está dentro del trigger lo empuja en la dirección en la
/// que se mueve el peligro (calculada a partir del movimiento real del objeto,
/// funciona igual con traslación que con rotación). Los objetos sueltos
/// (matraces, reactivos) también salen despedidos.
/// Opcional: rompe la racha de cero accidentes (cooldown para no repetirlo).
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class PeligroEmpuje : MonoBehaviour
{
    [Header("Empuje")]
    [SerializeField] private float velocidadEmpujeMin = 4.5f;
    [SerializeField] private float multiplicadorVelocidad = 1.4f;
    [SerializeField] private float velocidadEmpujeMax = 9f;
    [Tooltip("Empuje hacia fuera cuando el peligro está parado (para que no atrape al jugador)")]
    [SerializeField] private float empujeSalida = 3f;

    [Header("Penalización")]
    [SerializeField] private bool rompeRacha = true;
    [SerializeField] private float cooldownGolpe = 2.5f;
    [SerializeField] private string mensajeGolpe = "¡Golpe! Racha perdida";
    [SerializeField] private TMP_FontAsset fuentePopup;

    private Vector3 posAnterior;
    private Quaternion rotAnterior;
    private Vector3 velocidadLineal;
    private Vector3 velocidadAngular;
    private float proximoGolpe;

    private void Awake()
    {
        Rigidbody rb = GetComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;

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

    private void Start()
    {
        posAnterior = transform.position;
        rotAnterior = transform.rotation;
    }

    private void LateUpdate()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        velocidadLineal = (transform.position - posAnterior) / dt;

        Quaternion delta = transform.rotation * Quaternion.Inverse(rotAnterior);
        delta.ToAngleAxis(out float angulo, out Vector3 eje);
        if (angulo > 180f) angulo -= 360f;
        velocidadAngular = float.IsNaN(eje.x) ? Vector3.zero : eje * (angulo * Mathf.Deg2Rad / dt);

        posAnterior = transform.position;
        rotAnterior = transform.rotation;
    }

    private void OnTriggerStay(Collider other)
    {
        CharacterController jugador = other as CharacterController;
        if (jugador == null) jugador = other.GetComponent<CharacterController>();

        if (jugador != null)
        {
            EmpujarJugador(jugador);
            return;
        }

        ItemRecogible item = other.GetComponentInParent<ItemRecogible>();
        if (item != null)
        {
            Rigidbody rb = item.GetComponent<Rigidbody>();
            if (rb != null && !rb.isKinematic)
            {
                Vector3 dir = DireccionEmpuje(item.transform.position, out float fuerza);
                rb.AddForce(dir * fuerza * 2f + Vector3.up * 1.5f, ForceMode.Acceleration);
            }
        }
    }

    private void EmpujarJugador(CharacterController jugador)
    {
        Vector3 dir = DireccionEmpuje(jugador.transform.position, out float fuerza);
        jugador.Move(dir * fuerza * Time.deltaTime);

        if (rompeRacha && Time.time >= proximoGolpe)
        {
            proximoGolpe = Time.time + cooldownGolpe;
            OrderManager.Instance?.RomperRacha(mensajeGolpe);
            TextoFlotanteEntrega.Crear(jugador.transform.position + Vector3.up * 2.4f, "¡GOLPE!",
                new Color(0.96f, 0.30f, 0.30f, 1f), fuentePopup, 2.2f);
        }
    }

    private Vector3 DireccionEmpuje(Vector3 puntoMundo, out float fuerza)
    {
        Vector3 r = puntoMundo - transform.position;
        Vector3 v = velocidadLineal + Vector3.Cross(velocidadAngular, r);
        v.y = 0f;
        float velocidad = v.magnitude;

        if (velocidad > 0.2f)
        {
            fuerza = Mathf.Clamp(velocidad * multiplicadorVelocidad, velocidadEmpujeMin, velocidadEmpujeMax);
            return v / velocidad;
        }

        r.y = 0f;
        fuerza = empujeSalida;
        return r.sqrMagnitude > 0.001f ? r.normalized : transform.forward;
    }
}
