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

    [Header("Agarre en Boca / Cuello")]
    [Tooltip("Nombre del objeto hijo dentro del prefab que marca dónde se agarra (ej. la boca del matraz)")]
    [SerializeField] private string nombrePuntoAgarre = "PuntoAgarre";
    [Tooltip("Desplazamiento usado si el prefab no tiene un hijo llamado PuntoAgarre")]
    [SerializeField] private Vector3 offsetAgarrePorDefecto = new Vector3(0f, -0.15f, 0f);

    [Header("Lanzamiento")]
    [SerializeField] private float fuerzaLanzamiento = 8.5f;
    [SerializeField] private float anguloElevacion = 0.25f;

    [Header("Animaciones de Mano")]
    [SerializeField] private bool vincularHoldPointAMano = true;
    [SerializeField] private Vector3 offsetEnMano = new Vector3(0.05f, 0.05f, 0.08f);
    [Tooltip("Tiempo en segundos que el matraz sigue a la mano al cogerlo antes de volver al frente")]
    [SerializeField] private float duracionAnimacionCoger = 0.25f;
    [Tooltip("Tiempo en segundos desde que empieza la animación hasta que suelta el matraz al lanzar")]
    [SerializeField] private float retrasoSoltarLanzamiento = 0.12f;

    private bool estaLanzando = false;
    private ItemRecogible objetoEnMano;
    private Animator animator;
    private Coroutine corrutinaCoger;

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

        if (EsTeclaInteractuarPulsada())
        {
            GestionarInteraccion();
        }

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
            return Input.GetKeyDown(KeyCode.Joystick1Button2) ||
                   Input.GetKeyDown(KeyCode.Joystick1Button1) ||
                   Input.GetKeyDown(KeyCode.Backspace);
        }
    }

    private void GestionarInteraccion()
    {
        Vector3 puntoDeteccion = transform.position + Vector3.up * 0.7f + transform.forward * distanciaFrontal;
        Collider[] detectados = Physics.OverlapSphere(puntoDeteccion, radioDeteccion, capaObjetos);

        MesaLaboratorio mesaCandidata = null;
        float distanciaMinima = float.MaxValue;
        bool candidataEsEntrega = false;

        foreach (Collider col in detectados)
        {
            MesaLaboratorio mesa = col.GetComponentInParent<MesaLaboratorio>();
            if (mesa != null)
            {
                Vector3 posSnap = mesa.SnapPoint.position;
                float distHorizontal = Vector2.Distance(
                    new Vector2(puntoDeteccion.x, puntoDeteccion.z),
                    new Vector2(posSnap.x, posSnap.z)
                );
                float diffVertical = Mathf.Abs(puntoDeteccion.y - posSnap.y);

                if (distHorizontal <= distanciaMaxSnap && diffVertical <= 1.35f)
                {
                    bool esEntrega = mesa is DeliveryStation;

                    if ((esEntrega && !candidataEsEntrega) ||
                        (esEntrega == candidataEsEntrega && distHorizontal < distanciaMinima))
                    {
                        distanciaMinima = distHorizontal;
                        mesaCandidata = mesa;
                        candidataEsEntrega = esEntrega;
                    }
                }
            }
        }

        if (mesaCandidata != null)
        {
            // 1. Mesa libre: colocar o entregar
            if (objetoEnMano != null && mesaCandidata.PuedeRecibirItem())
            {
                RestaurarHoldPoint();
                bool tieneSonidoPropio = (mesaCandidata is DeliveryStation) ||
                                         (mesaCandidata is BasuraLaboratorio) ||
                                         (mesaCandidata is ReactorQuimico);

                if (mesaCandidata.ColocarItem(objetoEnMano))
                {
                    objetoEnMano = null;
                    if (!tieneSonidoPropio)
                        AudioManager.Instance?.PlaySoltar();
                }
                return;
            }

            // 2. Mesa ocupada y manos vacías: retirar objeto
            if (objetoEnMano == null && mesaCandidata.EstaOcupada)
            {
                if (holdPoint == null) return;

                bool esDispensador = mesaCandidata is DispensadorItem;
                ItemRecogible itemObtenido = mesaCandidata.RetirarItem();
                if (itemObtenido != null)
                {
                    CogerItemEnMano(itemObtenido);
                    if (esDispensador)
                        AudioManager.Instance?.PlayDispensador();
                    else
                        AudioManager.Instance?.PlayCoger();
                }
                return;
            }

            // 3. Mesa ocupada y objeto en mano: verter reactivo
            if (objetoEnMano != null && mesaCandidata.EstaOcupada)
            {
                if (mesaCandidata.IntentarCombinarConItem(ref objetoEnMano))
                {
                    AudioManager.Instance?.PlayVerterReactivo();
                }
                return;
            }
        }

        // 4. Suelo
        if (objetoEnMano != null)
        {
            SoltarObjetoEnSuelo();
        }
        else
        {
            foreach (Collider col in detectados)
            {
                if (col.gameObject == gameObject || col.transform.IsChildOf(transform)) continue;

                ItemRecogible itemSuelo = col.GetComponentInParent<ItemRecogible>();
                if (itemSuelo != null)
                {
                    CogerItemEnMano(itemSuelo);
                    AudioManager.Instance?.PlayCoger();
                    return;
                }
            }
        }
    }

    private void CogerItemEnMano(ItemRecogible item)
    {
        if (item == null || holdPoint == null) return;

        objetoEnMano = item;
        objetoEnMano.Coger(holdPoint);

        Transform puntoAgarre = BuscarPuntoAgarre(objetoEnMano.transform, nombrePuntoAgarre);
        if (puntoAgarre != null)
        {
            objetoEnMano.transform.position += holdPoint.position - puntoAgarre.position;
        }
        else
        {
            objetoEnMano.transform.localPosition += offsetAgarrePorDefecto;
        }

        IniciarAnimacionCoger();
    }

    private Transform BuscarPuntoAgarre(Transform raiz, string nombreBuscado)
    {
        if (raiz == null || string.IsNullOrEmpty(nombreBuscado)) return null;

        foreach (Transform hijo in raiz.GetComponentsInChildren<Transform>(true))
        {
            if (hijo != raiz && hijo.name == nombreBuscado)
            {
                return hijo;
            }
        }
        return null;
    }

    private void IniciarAnimacionCoger()
    {
        if (animator != null)
        {
            animator.SetTrigger("Coger");
        }

        if (vincularHoldPointAMano && manoDerecha != null && holdPoint != null)
        {
            if (corrutinaCoger != null)
            {
                StopCoroutine(corrutinaCoger);
            }
            corrutinaCoger = StartCoroutine(EjecutarAnimacionCoger());
        }
    }

    private IEnumerator EjecutarAnimacionCoger()
    {
        VincularHoldPointAMano();

        if (duracionAnimacionCoger > 0f)
        {
            yield return new WaitForSeconds(duracionAnimacionCoger);
        }

        RestaurarHoldPoint();
    }

    private void VincularHoldPointAMano()
    {
        if (!vincularHoldPointAMano || manoDerecha == null || holdPoint == null) return;

        holdPoint.SetParent(manoDerecha, false);
        holdPoint.localPosition = offsetEnMano;
        holdPoint.localRotation = Quaternion.identity;
    }

    private void RestaurarHoldPoint()
    {
        if (corrutinaCoger != null)
        {
            StopCoroutine(corrutinaCoger);
            corrutinaCoger = null;
        }

        if (holdPoint != null && padreOriginalHoldPoint != null)
        {
            holdPoint.SetParent(padreOriginalHoldPoint, false);
            holdPoint.localPosition = posLocalOriginalHoldPoint;
            holdPoint.localRotation = rotLocalOriginalHoldPoint;
        }
    }

    private void SoltarObjetoEnSuelo()
    {
        if (objetoEnMano == null) return;

        RestaurarHoldPoint();

        ItemRecogible item = objetoEnMano;
        objetoEnMano = null;

        item.Soltar();
        AudioManager.Instance?.PlaySoltar();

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

        if (corrutinaCoger != null)
        {
            StopCoroutine(corrutinaCoger);
            corrutinaCoger = null;
        }

        VincularHoldPointAMano();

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
            AudioManager.Instance?.PlayLanzar();
        }

        RestaurarHoldPoint();
        estaLanzando = false;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = (rol == RolJugador.Jugador1) ? Color.yellow : Color.magenta;
        Vector3 puntoDeteccion = transform.position + Vector3.up * 0.7f + transform.forward * distanciaFrontal;
        Gizmos.DrawWireSphere(puntoDeteccion, radioDeteccion);
    }
}