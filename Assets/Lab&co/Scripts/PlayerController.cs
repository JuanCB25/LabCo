using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    public enum RolJugador { Jugador1, Jugador2 }

    [Header("Configuración del Jugador")]
    [SerializeField] private RolJugador rol = RolJugador.Jugador1;

    [Header("Velocidades")]
    [SerializeField] private float velocidadNormal = 5f;
    [SerializeField] private float velocidadEsprint = 8f;
    [SerializeField] private float velocidadRotacion = 14f;

    [Header("Mando (Jugador 2)")]
    [SerializeField] private float deadzoneMando = 0.2f;

    [Header("Gravedad, Suelo y Colisiones")]
    [SerializeField] private float gravedad = -20f;
    [SerializeField] private float fuerzaPegadoSuelo = -2f;
    [Tooltip("Evita que el jugador trepe encima de matraces u objetos del suelo")]
    [SerializeField] private float alturaMaxEscalon = 0.05f;

    private CharacterController controller;
    private Animator animator;
    private Vector3 velocidadVertical;
    private float velocidadAnimacion;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        controller.stepOffset = alturaMaxEscalon;
        animator = GetComponentInChildren<Animator>();
    }

    void Update()
    {
        if (Time.timeScale == 0f) return;
        Mover();
    }

    private void Mover()
    {
        float horizontal = 0f;
        float vertical = 0f;
        bool estaEsprintando = false;

        if (rol == RolJugador.Jugador1)
        {
            if (Input.GetKey(KeyCode.W)) vertical += 1f;
            if (Input.GetKey(KeyCode.S)) vertical -= 1f;
            if (Input.GetKey(KeyCode.D)) horizontal += 1f;
            if (Input.GetKey(KeyCode.A)) horizontal -= 1f;

            estaEsprintando = Input.GetKey(KeyCode.LeftShift);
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

            estaEsprintando = Input.GetKey(KeyCode.Joystick1Button5) ||
                              Input.GetKey(KeyCode.Joystick1Button4) ||
                              Input.GetKey(KeyCode.RightShift);
        }

        Vector3 direccionPlana = new Vector3(horizontal, 0f, vertical);

        if (direccionPlana.magnitude > 1f)
        {
            direccionPlana.Normalize();
        }

        float velocidadActual = estaEsprintando ? velocidadEsprint : velocidadNormal;
        Vector3 movimientoHorizontal = direccionPlana * velocidadActual;

        if (direccionPlana.sqrMagnitude > 0.001f)
        {
            Quaternion rotacionObjetivo = Quaternion.LookRotation(direccionPlana);
            transform.rotation = Quaternion.Slerp(transform.rotation, rotacionObjetivo, Time.deltaTime * velocidadRotacion);
        }

        if (controller.isGrounded)
        {
            velocidadVertical.y = fuerzaPegadoSuelo;
        }
        else
        {
            velocidadVertical.y += gravedad * Time.deltaTime;
        }

        Vector3 movimientoFinal = (movimientoHorizontal + velocidadVertical) * Time.deltaTime;
        controller.Move(movimientoFinal);

        if (animator != null)
        {
            float objetivoSpeed = movimientoHorizontal.magnitude;
            velocidadAnimacion = Mathf.Lerp(velocidadAnimacion, objetivoSpeed, Time.deltaTime * 12f);
            animator.SetFloat("Speed", velocidadAnimacion);
        }
    }

    private void OnControllerColliderHit(ControllerColliderHit hit)
    {
        // Si el jugador cae o queda encima de un matraz, lo desliza hacia un lado para evitar que se quede subido
        if (hit.normal.y > 0.5f && hit.collider.GetComponentInParent<ItemRecogible>() != null)
        {
            Vector3 direccionDesvio = transform.position - hit.collider.bounds.center;
            direccionDesvio.y = 0f;

            if (direccionDesvio.sqrMagnitude < 0.001f)
            {
                direccionDesvio = -transform.forward;
            }

            direccionDesvio.Normalize();
            controller.Move(direccionDesvio * velocidadNormal * Time.deltaTime);
        }
    }

    public void ConfigurarRol(RolJugador nuevoRol)
    {
        rol = nuevoRol;
    }

    // Receptores para los eventos incrustados en Walk_N y Run_N de Starter Assets
    private void OnFootstep(AnimationEvent animationEvent)
    {
    }

    private void OnLand(AnimationEvent animationEvent)
    {
    }
}