using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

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

    private readonly List<Graphic> elementosInteriores = new List<Graphic>();
    private readonly List<float> alphasOriginales = new List<float>();

    private void Awake()
    {
        canvasGroup = GetComponent<CanvasGroup>();

        if (soloUnaVezPorSesion && splashYaMostrado)
        {
            gameObject.SetActive(false);
            return;
        }

        splashYaMostrado = true;

        // Mantener el fondo del SplashPanel 100% opaco desde el primer frame para tapar el menú
        canvasGroup.alpha = 1f;
        canvasGroup.blocksRaycasts = true;
        canvasGroup.interactable = true;

        // Preparar solo los elementos hijos (logo, textos) para hacer su fade-in
        elementosInteriores.Clear();
        alphasOriginales.Clear();

        foreach (Graphic g in GetComponentsInChildren<Graphic>(true))
        {
            if (g.gameObject == gameObject) continue;

            elementosInteriores.Add(g);
            alphasOriginales.Add(g.color.a);

            Color c = g.color;
            c.a = 0f;
            g.color = c;
        }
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

    private void ActualizarAlphaContenido(float factor)
    {
        for (int i = 0; i < elementosInteriores.Count; i++)
        {
            Graphic g = elementosInteriores[i];
            if (g == null) continue;

            Color c = g.color;
            c.a = alphasOriginales[i] * factor;
            g.color = c;
        }
    }

    private IEnumerator ReproducirSplash()
    {
        // Esperar 1 frame para absorber el pico de carga inicial del .exe
        yield return null;

        // 1. Fade In solo del logo (el fondo oscuro sigue tapando el menú)
        float t = 0f;
        while (t < duracionFadeIn && !saltado)
        {
            t += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            ActualizarAlphaContenido(Mathf.Clamp01(t / Mathf.Max(0.01f, duracionFadeIn)));
            yield return null;
        }
        ActualizarAlphaContenido(1f);

        // 2. Mantener logo en pantalla
        t = 0f;
        while (t < duracionVisible && !saltado)
        {
            t += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            yield return null;
        }

        // 3. Fade Out completo (fondo + logo) hacia el menú principal
        float duracionSalida = saltado ? 0.2f : Mathf.Max(0.01f, duracionFadeOut);
        float alphaInicial = canvasGroup.alpha;
        t = 0f;

        while (t < duracionSalida)
        {
            t += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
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