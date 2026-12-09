using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    public enum RolJugador { Jugador1, Jugador2 }

    [Header("Configuración del Jugador")]
    [SerializeField] private RolJugador rol = RolJugador.Jugador1;

    [Header("Referencia de Cámara (opcional, usa Main Camera si está vacía)")]
    [SerializeField] private Transform camaraReferencia;

    [Header("Movimiento Base")]
    [SerializeField] private float velocidadNormal = 4.4f;
    [SerializeField] private float suavizadoAceleracion = 12f;
    [SerializeField] private float suavizadoGiro = 14f;

    [Header("Dash / Impulso Arcade")]
    [SerializeField] private float velocidadDash = 12.5f;
    [SerializeField] private float duracionDash = 0.22f;
    [SerializeField] private float cooldownDash = 0.70f;
    [Tooltip("Desviación aleatoria en grados para que el dash no sea 100% quirúrgico")]
    [SerializeField] private float desviacionMaxGrados = 7f;
    [Tooltip("Inercia residual tras acabar el impulso (0 = frena en seco, 0.85 = derrape largo)")]
    [Range(0f, 0.95f)] [SerializeField] private float inerciaPostDash = 0.72f;

    [Header("Mando (Jugador 2)")]
    [SerializeField] private float deadzoneMando = 0.2f;

    [Header("Gravedad, Suelo y Anti-Caída")]
    [SerializeField] private float gravedad = -20f;
    [SerializeField] private float fuerzaPegadoSuelo = -2f;
    [SerializeField] private float alturaMaxEscalon = 0.35f;
    [SerializeField] private float alturaMinimaCaida = 1.2f;

    private CharacterController controller;
    private Animator animator;
    private Vector3 velocidadVertical;
    private Vector3 velocidadHorizontalActual;
    private float velocidadAnimacion;

    private bool estaHaciendoDash = false;
    private float tiempoRestanteDash = 0f;
    private float tiempoCooldownDash = 0f;
    private Vector3 direccionDashActual;
    private Vector3 escalaBaseModelo = Vector3.one;

    private Vector3 ultimaPosicionSegura;
    private bool tienePosicionSegura = false;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        animator = GetComponentInChildren<Animator>();
        if (animator != null)
        {
            escalaBaseModelo = animator.transform.localScale;
        }
    }

    void Start()
    {
        controller.stepOffset = Mathf.Max(alturaMaxEscalon, 0.35f);

        if (camaraReferencia == null && Camera.main != null)
        {
            camaraReferencia = Camera.main.transform;
        }

        ultimaPosicionSegura = transform.position;
        tienePosicionSegura = true;
    }

    void Update()
    {
        if (Time.timeScale == 0f) return;

        Mover();
        ComprobarCaidaAlVacio();
    }

    private void Mover()
    {
        if (tiempoCooldownDash > 0f)
            tiempoCooldownDash -= Time.deltaTime;

        float horizontal = 0f;
        float vertical = 0f;
        bool pulsaDash = false;

        if (rol == RolJugador.Jugador1)
        {
            if (Input.GetKey(KeyCode.W)) vertical += 1f;
            if (Input.GetKey(KeyCode.S)) vertical -= 1f;
            if (Input.GetKey(KeyCode.D)) horizontal += 1f;
            if (Input.GetKey(KeyCode.A)) horizontal -= 1f;

            pulsaDash = Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.Space);
        }
        else
        {
            horizontal = Input.GetAxisRaw("Mando_Horizontal");
            vertical = Input.GetAxisRaw("Mando_Vertical");

            if (Mathf.Abs(horizontal) < deadzoneMando && Mathf.Abs(vertical) < deadzoneMando)
            {
                horizontal = 0f;
                vertical = 0f;
                if (Input.GetKey(KeyCode.UpArrow)) vertical += 1f;
                if (Input.GetKey(KeyCode.DownArrow)) vertical -= 1f;
                if (Input.GetKey(KeyCode.RightArrow)) horizontal += 1f;
                if (Input.GetKey(KeyCode.LeftArrow)) horizontal -= 1f;
            }

            pulsaDash = Input.GetKeyDown(KeyCode.Joystick1Button5) ||
                        Input.GetKeyDown(KeyCode.Joystick1Button4) ||
                        Input.GetKeyDown(KeyCode.RightShift);
        }

        Vector3 direccionInput = CalcularDireccionRelativaACamara(horizontal, vertical);
        if (direccionInput.magnitude > 1f)
            direccionInput.Normalize();

        // Iniciar impulso de Dash
        if (pulsaDash && !estaHaciendoDash && tiempoCooldownDash <= 0f)
        {
            IniciarDash(direccionInput);
        }

        if (estaHaciendoDash)
        {
            tiempoRestanteDash -= Time.deltaTime;
            float progreso = 1f - Mathf.Clamp01(tiempoRestanteDash / Mathf.Max(0.01f, duracionDash));

            // Curva de impulso: arranque explosivo que decae hacia el final del dash
            float factorCurva = Mathf.Lerp(1.15f, 0.65f, progreso);
            velocidadHorizontalActual = direccionDashActual * (velocidadDash * factorCurva);

            // Estiramiento visual sutil del modelo (squash & stretch)
            if (animator != null)
            {
                float estiramiento = Mathf.Sin(progreso * Mathf.PI) * 0.14f;
                animator.transform.localScale = new Vector3(
                    escalaBaseModelo.x * (1f - estiramiento * 0.5f),
                    escalaBaseModelo.y * (1f - estiramiento * 0.4f),
                    escalaBaseModelo.z * (1f + estiramiento)
                );
            }

            if (tiempoRestanteDash <= 0f)
            {
                estaHaciendoDash = false;
                // Conservar parte de la velocidad para generar inercia/derrape al frenar
                velocidadHorizontalActual *= inerciaPostDash;
                if (animator != null)
                    animator.transform.localScale = escalaBaseModelo;
            }
        }
        else
        {
            Vector3 velocidadObjetivo = direccionInput * velocidadNormal;
            float factorInercia = direccionInput.sqrMagnitude > 0.01f
                ? suavizadoAceleracion
                : suavizadoAceleracion * 0.7f;

            velocidadHorizontalActual = Vector3.Lerp(
                velocidadHorizontalActual,
                velocidadObjetivo,
                Time.deltaTime * factorInercia
            );
        }

        Vector3 direccionMirada = estaHaciendoDash ? direccionDashActual : velocidadHorizontalActual;
        direccionMirada.y = 0f;
        if (direccionMirada.sqrMagnitude > 0.04f)
        {
            Quaternion rotacionObjetivo = Quaternion.LookRotation(direccionMirada.normalized);
            float velGiro = estaHaciendoDash ? suavizadoGiro * 1.6f : suavizadoGiro;
            transform.rotation = Quaternion.Slerp(transform.rotation, rotacionObjetivo, Time.deltaTime * velGiro);
        }

        if (controller.isGrounded)
        {
            velocidadVertical.y = fuerzaPegadoSuelo;

            if (transform.position.y > alturaMinimaCaida + 0.3f)
            {
                ultimaPosicionSegura = transform.position;
                tienePosicionSegura = true;
            }
        }
        else
        {
            velocidadVertical.y += gravedad * Time.deltaTime;
        }

        Vector3 movimientoFinal = (velocidadHorizontalActual + velocidadVertical) * Time.deltaTime;
        controller.Move(movimientoFinal);

        if (animator != null)
        {
            float objetivoSpeed = velocidadHorizontalActual.magnitude;
            velocidadAnimacion = Mathf.Lerp(velocidadAnimacion, objetivoSpeed, Time.deltaTime * 14f);
            animator.SetFloat("Speed", velocidadAnimacion);
        }
    }

    private void IniciarDash(Vector3 direccionInput)
    {
        Vector3 dirBase = direccionInput.sqrMagnitude > 0.01f
            ? direccionInput.normalized
            : transform.forward;

        // Añadir ligera imprecisión angular aleatoria (-desviacionMaxGrados .. +desviacionMaxGrados)
        float anguloDesvio = Random.Range(-desviacionMaxGrados, desviacionMaxGrados);
        direccionDashActual = (Quaternion.Euler(0f, anguloDesvio, 0f) * dirBase).normalized;

        estaHaciendoDash = true;
        tiempoRestanteDash = duracionDash;
        tiempoCooldownDash = cooldownDash;

        AudioManager.Instance?.PlayLanzar();
    }

    private void ComprobarCaidaAlVacio()
    {
        if (!tienePosicionSegura) return;

        if (transform.position.y < alturaMinimaCaida)
        {
            estaHaciendoDash = false;
            velocidadHorizontalActual = Vector3.zero;
            if (animator != null) animator.transform.localScale = escalaBaseModelo;

            controller.enabled = false;
            transform.position = ultimaPosicionSegura + Vector3.up * 0.1f;
            velocidadVertical = Vector3.zero;
            controller.enabled = true;
        }
    }

    private Vector3 CalcularDireccionRelativaACamara(float horizontal, float vertical)
    {
        if (camaraReferencia == null && Camera.main != null)
        {
            camaraReferencia = Camera.main.transform;
        }

        if (camaraReferencia == null)
        {
            return new Vector3(horizontal, 0f, vertical);
        }

        Vector3 adelanteCamara = camaraReferencia.forward;
        adelanteCamara.y = 0f;
        if (adelanteCamara.sqrMagnitude > 0.001f) adelanteCamara.Normalize();

        Vector3 derechaCamara = camaraReferencia.right;
        derechaCamara.y = 0f;
        if (derechaCamara.sqrMagnitude > 0.001f) derechaCamara.Normalize();

        return adelanteCamara * vertical + derechaCamara * horizontal;
    }

    private void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (hit.collider.GetComponentInParent<ItemRecogible>() != null)
        {
            Physics.IgnoreCollision(controller, hit.collider, true);
        }
    }

    public void ConfigurarRol(RolJugador nuevoRol)
    {
        rol = nuevoRol;
    }

    private void OnFootstep(AnimationEvent animationEvent) { }
    private void OnLand(AnimationEvent animationEvent) { }
}