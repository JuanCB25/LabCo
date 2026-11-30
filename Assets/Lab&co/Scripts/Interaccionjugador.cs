using System.Collections;
using UnityEngine;

public class InteraccionJugador : MonoBehaviour
{
    public enum RolJugador { Jugador1, Jugador2 }

    [Header("Identificación")]
    [SerializeField] private RolJugador rol = RolJugador.Jugador1;

    [Header("Referencias")]
    [SerializeField] private Transform holdPoint;

    [Header("Detección")]
    [SerializeField] private float distanciaFrontal = 0.5f;
    [SerializeField] private float radioDeteccion = 0.5f;
    [SerializeField] private float distanciaMaxSnap = 0.9f;
    [SerializeField] private LayerMask capaObjetos;

    [Header("Lanzamiento")]
    [SerializeField] private float fuerzaLanzamiento = 8.5f;
    [SerializeField] private float anguloElevacion = 0.25f;

    [Header("Animación de Lanzamiento")]
    [SerializeField] private bool vincularHoldPointAMano = true;
    [SerializeField] private Vector3 offsetEnMano = new Vector3(0.05f, 0.05f, 0.08f);
    [Tooltip("Tiempo en segundos desde que empieza la animación hasta que suelta el matraz")]
    [SerializeField] private float retrasoSoltarLanzamiento = 0.10f;

    private bool estaLanzando = false;
    private ItemRecogible objetoEnMano;
    private Animator animator;

    private Transform manoDerecha;
    private Transform padreOriginalHoldPoint;
    private Vector3 posLocalOriginalHoldPoint;
    private Quaternion rotLocalOriginalHoldPoint;

    void Awake()
    {
        animator = GetComponentInChildren<Animator>();
    }

    void Start()
    {
        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }

        if (animator != null)
        {
            manoDerecha = animator.GetBoneTransform(HumanBodyBones.RightHand);
        }

        if (holdPoint != null)
        {
            padreOriginalHoldPoint = holdPoint.parent;
            posLocalOriginalHoldPoint = holdPoint.localPosition;
            rotLocalOriginalHoldPoint = holdPoint.localRotation;
        }
    }

    void Update()
    {
        if (Time.timeScale == 0f || estaLanzando) return;

        // Tecla de Interacción (Coger / Colocar / Soltar)
        if (EsTeclaInteractuarPulsada())
        {
            GestionarInteraccion();
        }

        // Tecla de Lanzar
        if (EsTeclaLanzarPulsada() && objetoEnMano != null)
        {
            LanzarObjeto();
        }
    }

    private bool EsTeclaInteractuarPulsada()
    {
        if (rol == RolJugador.Jugador1)
        {
            return Input.GetKeyDown(KeyCode.E);
        }
        else
        {
            // Mando: Botón A (Xbox) / Cruz X (PlayStation) + respaldo Enter
            return Input.GetKeyDown(KeyCode.Joystick1Button0) ||
                   Input.GetKeyDown(KeyCode.Return) ||
                   Input.GetKeyDown(KeyCode.KeypadEnter);
        }
    }

    private bool EsTeclaLanzarPulsada()
    {
        if (rol == RolJugador.Jugador1)
        {
            return Input.GetKeyDown(KeyCode.C);
        }
        else
        {
            // Mando: Botón X (Xbox) / Cuadrado (PS) o Botón B (Xbox) / Círculo (PS) + respaldo Backspace
            return Input.GetKeyDown(KeyCode.Joystick1Button2) ||
                   Input.GetKeyDown(KeyCode.Joystick1Button1) ||
                   Input.GetKeyDown(KeyCode.Backspace);
        }
    }

    private void GestionarInteraccion()
    {
        Vector3 puntoDeteccion = transform.position + Vector3.up * 0.7f + transform.forward * distanciaFrontal;
        Collider[] detectados = Physics.OverlapSphere(puntoDeteccion, radioDeteccion, capaObjetos);

        // 1. PRIORIDAD: Buscar mesa cercana
        MesaLaboratorio mesaCandidata = null;
        float distanciaMinima = float.MaxValue;

        foreach (Collider col in detectados)
        {
            MesaLaboratorio mesa = col.GetComponentInParent<MesaLaboratorio>();
            if (mesa != null)
            {
                float distAlSnap = Vector3.Distance(puntoDeteccion, mesa.SnapPoint.position);
                if (distAlSnap <= distanciaMaxSnap && distAlSnap < distanciaMinima)
                {
                    distanciaMinima = distAlSnap;
                    mesaCandidata = mesa;
                }
            }
        }

        if (mesaCandidata != null)
        {
            // 1. Mesa libre: intentar colocar el objeto que llevamos
            if (objetoEnMano != null && mesaCandidata.PuedeRecibirItem())
            {
                if (mesaCandidata.ColocarItem(objetoEnMano))
                {
                    objetoEnMano = null;
                }
                return;
            }

            // 2. Mesa ocupada y manos vacías: retirar objeto
            if (objetoEnMano == null && mesaCandidata.EstaOcupada)
            {
                if (holdPoint == null) return;

                ItemRecogible itemObtenido = mesaCandidata.RetirarItem();
                if (itemObtenido != null)
                {
                    objetoEnMano = itemObtenido;
                    objetoEnMano.Coger(holdPoint);
                }
                return;
            }

            // 3. Mesa ocupada y tenemos objeto en mano: intentar combinar (vertido)
            if (objetoEnMano != null && mesaCandidata.EstaOcupada)
            {
                mesaCandidata.IntentarCombinarConItem(ref objetoEnMano);
                return;
            }
        }

        // 2. SEGUNDA OPCIÓN: Suelo
        if (objetoEnMano != null)
        {
            SoltarObjetoEnSuelo();
        }
        else
        {
            foreach (Collider col in detectados)
            {
                // Ignorar colisiones consigo mismo o sus propios hijos
                if (col.gameObject == gameObject || col.transform.IsChildOf(transform)) continue;

                ItemRecogible itemSuelo = col.GetComponentInParent<ItemRecogible>();
                if (itemSuelo != null)
                {
                    objetoEnMano = itemSuelo;
                    objetoEnMano.Coger(holdPoint);
                    return;
                }
            }
        }
    }

    private void SoltarObjetoEnSuelo()
    {
        if (objetoEnMano == null) return;

        ItemRecogible item = objetoEnMano;
        objetoEnMano = null;

        item.Soltar();

        // Posicionar por delante de la cápsula del jugador para evitar expulsión física por solapamiento
        item.transform.position = transform.position + transform.forward * 0.65f + Vector3.up * 0.85f;

        Rigidbody rb = item.GetComponent<Rigidbody>();
        if (rb != null && !rb.isKinematic)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }
    }

    private void LanzarObjeto()
    {
        if (estaLanzando || objetoEnMano == null) return;
        StartCoroutine(EjecutarLanzamientoConAnimacion());
    }

    private IEnumerator EjecutarLanzamientoConAnimacion()
    {
        estaLanzando = true;

        if (vincularHoldPointAMano && manoDerecha != null && holdPoint != null)
        {
            holdPoint.SetParent(manoDerecha, false);
            holdPoint.localPosition = offsetEnMano;
            holdPoint.localRotation = Quaternion.identity;
        }

        if (animator != null)
        {
            animator.SetTrigger("Lanzar");
        }

        if (retrasoSoltarLanzamiento > 0f)
        {
            yield return new WaitForSeconds(retrasoSoltarLanzamiento);
        }

        if (objetoEnMano != null)
        {
            ItemRecogible item = objetoEnMano;
            objetoEnMano = null;

            Rigidbody rb = item.GetComponent<Rigidbody>();
            if (rb != null && !rb.isKinematic)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }

            Vector3 dirLanzamiento = (transform.forward + Vector3.up * anguloElevacion).normalized;
            item.Lanzar(dirLanzamiento, fuerzaLanzamiento);
        }

        if (holdPoint != null && padreOriginalHoldPoint != null)
        {
            holdPoint.SetParent(padreOriginalHoldPoint, false);
            holdPoint.localPosition = posLocalOriginalHoldPoint;
            holdPoint.localRotation = rotLocalOriginalHoldPoint;
        }

        estaLanzando = false;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = (rol == RolJugador.Jugador1) ? Color.yellow : Color.magenta;
        Vector3 puntoDeteccion = transform.position + Vector3.up * 0.7f + transform.forward * distanciaFrontal;
        Gizmos.DrawWireSphere(puntoDeteccion, radioDeteccion);
    }
}