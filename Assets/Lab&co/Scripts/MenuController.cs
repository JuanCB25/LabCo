using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MenuController : MonoBehaviour
{
    [Header("Escenas de Niveles")]
    [SerializeField] private string[] escenasNiveles = { "Level01_Sotano", "Level02_Sotano" };
    [SerializeField] private string[] nombresNiveles = { "NIVEL 1: SÓTANO", "NIVEL 2: SÓTANO" };

    [Header("Referencias UI Opcionales")]
    [SerializeField] private TMP_Text textoBotonNivel;
    [SerializeField] private RectTransform tituloTransform;
    [SerializeField] private GameObject botonInicialMando;
    [SerializeField] private Button[] botonesAnimados;

    [Header("Panel de Créditos")]
    [SerializeField] private GameObject panelCreditos;
    [SerializeField] private GameObject botonAbrirCreditosMando;
    [Tooltip("Opcional: recuadro interior de créditos si Panel Creditos ocupa toda la pantalla")]
    [SerializeField] private RectTransform areaVentanaCreditos;

    [Header("Animación Visual")]
    [SerializeField] private float amplitudFlotacionTitulo = 6f;
    [SerializeField] private float velocidadFlotacionTitulo = 2f;
    [SerializeField] private float escalaBotonSeleccionado = 1.15f;

    private int indiceNivelSeleccionado = 0;
    private Vector2 posicionBaseTitulo;
    private bool tieneTitulo = false;
    private float cooldownNavegacion = 0f;
    private int frameAperturaCreditos = -1;
    private readonly List<Button> todosLosBotonesMenu = new List<Button>();

    private void Start()
    {
        Time.timeScale = 1f;

        if (tituloTransform != null)
        {
            posicionBaseTitulo = tituloTransform.anchoredPosition;
            tieneTitulo = true;
        }

        if (panelCreditos != null)
        {
            panelCreditos.SetActive(false);
        }

        RegistrarBotonesAnimables();

        if (textoBotonNivel != null)
        {
            textoBotonNivel.enableAutoSizing = true;
            textoBotonNivel.fontSizeMin = 12f;
            textoBotonNivel.fontSizeMax = 26f;
            textoBotonNivel.textWrappingMode = TextWrappingModes.NoWrap;
            textoBotonNivel.margin = new Vector4(12f, 4f, 12f, 4f);
        }

        SeleccionarObjetoUI(botonInicialMando);
        ActualizarTextoNivel();
    }

    private void RegistrarBotonesAnimables()
    {
        todosLosBotonesMenu.Clear();

        if (botonesAnimados != null)
        {
            foreach (Button b in botonesAnimados)
            {
                if (b != null && !todosLosBotonesMenu.Contains(b))
                    todosLosBotonesMenu.Add(b);
            }
        }

        AgregarBotonSiExiste(botonInicialMando);
        AgregarBotonSiExiste(botonAbrirCreditosMando);
    }

    private void AgregarBotonSiExiste(GameObject go)
    {
        if (go == null) return;
        Button btn = go.GetComponent<Button>();
        if (btn != null && !todosLosBotonesMenu.Contains(btn))
        {
            todosLosBotonesMenu.Add(btn);
        }
    }

    private void Update()
    {
        if (tieneTitulo)
        {
            float offsetY = Mathf.Sin(Time.unscaledTime * velocidadFlotacionTitulo) * amplitudFlotacionTitulo;
            tituloTransform.anchoredPosition = posicionBaseTitulo + new Vector2(0f, offsetY);
        }

        if (EventSystem.current == null) return;

        // No robar el foco mientras el SplashScreen siga activo
        SplashScreenController splashActivo = FindFirstObjectByType<SplashScreenController>();
        if (splashActivo != null && splashActivo.gameObject.activeInHierarchy)
            return;

        // Modo Créditos abierto: bloquear fondo y cerrar con Círculo/B, Escape o clic fuera
        if (panelCreditos != null && panelCreditos.activeSelf)
        {
            if (EventSystem.current.currentSelectedGameObject != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
            }

            if (Time.frameCount > frameAperturaCreditos)
            {
                bool cerrarPorTeclaOMando =
                    Input.GetKeyDown(KeyCode.Escape) ||
                    Input.GetKeyDown(KeyCode.Backspace) ||
                    Input.GetKeyDown(KeyCode.Joystick1Button1) ||
                    (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame);

                if (cerrarPorTeclaOMando || ClicFueraDeCreditos())
                {
                    CerrarCreditos();
                }
            }
            return;
        }

        // Recuperar foco automáticamente si el jugador hizo clic fuera con el ratón
        GameObject seleccionado = EventSystem.current.currentSelectedGameObject;
        if (seleccionado == null || !seleccionado.activeInHierarchy)
        {
            SeleccionarObjetoUI(botonInicialMando);
            seleccionado = EventSystem.current.currentSelectedGameObject;
        }

        // Respaldo de navegación para mandos genéricos que no detecta el New Input System
        if (Gamepad.current == null)
        {
            ProcesarNavegacionLegacy(seleccionado);
        }

        // Animación visual del botón seleccionado
        foreach (Button btn in todosLosBotonesMenu)
        {
            if (btn == null || !btn.gameObject.activeInHierarchy) continue;
            bool estaActivo = (seleccionado == btn.gameObject);
            Vector3 escalaObjetivo = estaActivo ? Vector3.one * escalaBotonSeleccionado : Vector3.one;
            btn.transform.localScale = Vector3.Lerp(btn.transform.localScale, escalaObjetivo, Time.unscaledDeltaTime * 12f);
        }
    }

    private bool ClicFueraDeCreditos()
    {
        if (!Input.GetMouseButtonDown(0) || panelCreditos == null) return false;

        RectTransform ventana = ObtenerRectVentanaCreditos();
        if (ventana == null) return true;

        Canvas canvasPadre = panelCreditos.GetComponentInParent<Canvas>();
        Camera cam = (canvasPadre != null && canvasPadre.renderMode != RenderMode.ScreenSpaceOverlay)
            ? canvasPadre.worldCamera
            : null;

        return !RectTransformUtility.RectangleContainsScreenPoint(ventana, Input.mousePosition, cam);
    }

    private RectTransform ObtenerRectVentanaCreditos()
    {
        if (areaVentanaCreditos != null) return areaVentanaCreditos;
        if (panelCreditos == null) return null;

        RectTransform rtPanel = panelCreditos.GetComponent<RectTransform>();
        if (rtPanel != null && rtPanel.childCount > 0)
        {
            bool esPantallaCompleta = rtPanel.anchorMin == Vector2.zero && rtPanel.anchorMax == Vector2.one;
            if (esPantallaCompleta)
            {
                RectTransform primerHijo = rtPanel.GetChild(0) as RectTransform;
                if (primerHijo != null) return primerHijo;
            }
        }

        return rtPanel;
    }

    private void ProcesarNavegacionLegacy(GameObject seleccionado)
    {
        if (seleccionado == null) return;

        if (cooldownNavegacion > 0f)
        {
            cooldownNavegacion -= Time.unscaledDeltaTime;
        }
        else
        {
            float v = Input.GetAxisRaw("Mando_Vertical");
            float h = Input.GetAxisRaw("Mando_Horizontal");
            Selectable actual = seleccionado.GetComponent<Selectable>();

            if (actual != null)
            {
                Selectable siguiente = null;
                if (v > 0.5f) siguiente = actual.FindSelectableOnUp();
                else if (v < -0.5f) siguiente = actual.FindSelectableOnDown();
                else if (h > 0.5f) siguiente = actual.FindSelectableOnRight();
                else if (h < -0.5f) siguiente = actual.FindSelectableOnLeft();

                if (siguiente != null && siguiente.gameObject.activeInHierarchy)
                {
                    SeleccionarObjetoUI(siguiente.gameObject);
                    cooldownNavegacion = 0.22f;
                }
            }
        }

        if (Input.GetKeyDown(KeyCode.Joystick1Button0))
        {
            Button btn = seleccionado.GetComponent<Button>();
            if (btn != null && btn.interactable)
            {
                btn.onClick.Invoke();
            }
        }
    }

    private void SeleccionarObjetoUI(GameObject objetivo)
    {
        if (objetivo == null || !objetivo.activeInHierarchy || EventSystem.current == null) return;
        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(objetivo);
    }

    public void AbrirCreditos()
    {
        frameAperturaCreditos = Time.frameCount;
        if (panelCreditos != null) panelCreditos.SetActive(true);
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }

    public void CerrarCreditos()
    {
        if (panelCreditos != null) panelCreditos.SetActive(false);
        SeleccionarObjetoUI(botonAbrirCreditosMando != null ? botonAbrirCreditosMando : botonInicialMando);
    }

    public void PlayGame()
    {
        string escenaObjetivo = "Level01_Sotano";
        if (escenasNiveles != null && indiceNivelSeleccionado < escenasNiveles.Length)
        {
            escenaObjetivo = escenasNiveles[indiceNivelSeleccionado];
        }

        SceneManager.LoadScene(escenaObjetivo);
    }

    public void CambiarNivel()
    {
        if (escenasNiveles == null || escenasNiveles.Length == 0) return;

        int nivelMaxDesbloqueado = PlayerPrefs.GetInt("LabCo_NivelMaxDesbloqueado", 1);
        int maxIndicePermitido = Mathf.Clamp(nivelMaxDesbloqueado - 1, 0, escenasNiveles.Length - 1);

        if (maxIndicePermitido == 0)
        {
            indiceNivelSeleccionado = (indiceNivelSeleccionado + 1) % escenasNiveles.Length;
        }
        else
        {
            indiceNivelSeleccionado = (indiceNivelSeleccionado + 1) % (maxIndicePermitido + 1);
        }

        ActualizarTextoNivel();
    }

    private void ActualizarTextoNivel()
    {
        if (textoBotonNivel == null || nombresNiveles == null || nombresNiveles.Length == 0) return;

        int idx = Mathf.Clamp(indiceNivelSeleccionado, 0, nombresNiveles.Length - 1);
        textoBotonNivel.text = nombresNiveles[idx];
    }

    public void ExitGame()
    {
        Debug.Log("Cerrando Lab & co...");

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}