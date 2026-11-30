using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

[RequireComponent(typeof(CanvasGroup))]
public class SplashScreenController : MonoBehaviour
{
    [Header("Tiempos (Segundos)")]
    [SerializeField] private float duracionFadeIn = 0.6f;
    [SerializeField] private float duracionVisible = 1.6f;
    [SerializeField] private float duracionFadeOut = 0.6f;

    [Header("Comportamiento")]
    [Tooltip("Si está activo, solo se muestra la primera vez que se abre el juego en la sesión")]
    [SerializeField] private bool soloUnaVezPorSesion = true;
    [SerializeField] private bool permitirSaltarConTecla = true;

    [Header("Foco al Terminar (Opcional)")]
    [SerializeField] private GameObject botonInicialMenu;

    private static bool splashYaMostrado = false;
    private CanvasGroup canvasGroup;
    private bool saltado = false;

    private void Awake()
    {
        canvasGroup = GetComponent<CanvasGroup>();

        if (soloUnaVezPorSesion && splashYaMostrado)
        {
            gameObject.SetActive(false);
            return;
        }

        splashYaMostrado = true;
        canvasGroup.alpha = 0f;
        canvasGroup.blocksRaycasts = true;
        canvasGroup.interactable = true;
    }

    private void Start()
    {
        StartCoroutine(ReproducirSplash());
    }

    private void Update()
    {
        if (!permitirSaltarConTecla || saltado) return;

        if (Input.anyKeyDown || Input.GetMouseButtonDown(0) ||
            Input.GetKeyDown(KeyCode.Joystick1Button0) ||
            Input.GetKeyDown(KeyCode.Joystick1Button7))
        {
            saltado = true;
        }
    }

    private IEnumerator ReproducirSplash()
    {
        // 1. Fade In
        float t = 0f;
        while (t < duracionFadeIn && !saltado)
        {
            t += Time.unscaledDeltaTime;
            canvasGroup.alpha = Mathf.Clamp01(t / Mathf.Max(0.01f, duracionFadeIn));
            yield return null;
        }
        canvasGroup.alpha = 1f;

        // 2. Mantener logo / título en pantalla
        t = 0f;
        while (t < duracionVisible && !saltado)
        {
            t += Time.unscaledDeltaTime;
            yield return null;
        }

        // 3. Fade Out hacia el menú principal
        float duracionSalida = saltado ? 0.2f : Mathf.Max(0.01f, duracionFadeOut);
        float alphaInicial = canvasGroup.alpha;
        t = 0f;

        while (t < duracionSalida)
        {
            t += Time.unscaledDeltaTime;
            canvasGroup.alpha = Mathf.Lerp(alphaInicial, 0f, t / duracionSalida);
            yield return null;
        }

        canvasGroup.alpha = 0f;
        canvasGroup.blocksRaycasts = false;

        if (botonInicialMenu != null && EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(botonInicialMenu);
        }

        gameObject.SetActive(false);
    }
}