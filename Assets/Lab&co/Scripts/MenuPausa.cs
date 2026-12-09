using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MenuPausa : MonoBehaviour
{
    [Header("Paneles UI")]
    [Tooltip("Panel raíz del menú de pausa")]
    [SerializeField] private GameObject pausePanel;
    [Tooltip("Contenedor con los botones principales (Reanudar, Controles, Ajustes, Reiniciar, Menú)")]
    [SerializeField] private GameObject panelBotonesPrincipales;
    [Tooltip("Subpanel con la guía de controles de Jugador 1 y Jugador 2")]
    [SerializeField] private GameObject panelControles;
    [Tooltip("Subpanel con los sliders de volumen de música y efectos")]
    [SerializeField] private GameObject panelAjustesAudio;

    [Header("Referencias Externas")]
    [Tooltip("HUD de recetas que se oculta mientras está pausado")]
    [SerializeField] private GameObject panelRecetasHUD;
    [Tooltip("Panel de Game Over para evitar pausar cuando la partida ya ha terminado")]
    [SerializeField] private GameObject gameOverPanel;

    [Header("Navegación con Mando")]
    [SerializeField] private GameObject botonReanudarMando;
    [SerializeField] private GameObject botonVolverControlesMando;
    [SerializeField] private float escalaBotonActivo = 1.08f;

    [Header("Escenas")]
    [SerializeField] private string mainMenuSceneName = "mainMenu";

    private bool estaPausado = false;
    private float cooldownNavegacion = 0f;
    private Button[] botonesPausa;

    public bool EstaPausado => estaPausado;

    private void Start()
    {
        estaPausado = false;
        Time.timeScale = 1f;

        if (pausePanel != null)
        {
            botonesPausa = pausePanel.GetComponentsInChildren<Button>(true);
            pausePanel.SetActive(false);
            TMPro.TMP_Text txtControles = panelControles.GetComponentInChildren<TMPro.TMP_Text>(true);
            if (txtControles != null && txtControles.text.Contains("Esprintar"))
            {
                txtControles.text = txtControles.text
                    .Replace("Esprintar: <b>Shift Izq.</b>", "Dash: <b>Shift Izq. / Espacio</b>")
                    .Replace("Esprintar: <b>RB / R1</b>", "Dash: <b>RB / R1</b>");
            }        
        }

        if (panelControles != null) panelControles.SetActive(false);
        if (panelAjustesAudio != null) panelAjustesAudio.SetActive(false);
    }

    private void Update()
    {
        if (gameOverPanel != null && gameOverPanel.activeSelf)
            return;

        bool pulsarPausa = Input.GetKeyDown(KeyCode.Escape) ||
                           Input.GetKeyDown(KeyCode.Joystick1Button7) ||
                           (Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame);

        if (pulsarPausa)
        {
            if (estaPausado)
            {
                if (panelAjustesAudio != null && panelAjustesAudio.activeSelf)
                    CerrarAjustesAudio();
                else if (panelControles != null && panelControles.activeSelf)
                    CerrarControles();
                else
                    ReanudarPartida();
            }
            else
            {
                PausarPartida();
            }
            return;
        }

        if (!estaPausado) return;

        bool pulsarAtras = Input.GetKeyDown(KeyCode.Joystick1Button1) ||
                           (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame);

        if (pulsarAtras)
        {
            if (panelAjustesAudio != null && panelAjustesAudio.activeSelf)
                CerrarAjustesAudio();
            else if (panelControles != null && panelControles.activeSelf)
                CerrarControles();
            else
                ReanudarPartida();
            return;
        }

        // Si el subpanel de ajustes de audio está abierto, él gestiona sus propios sliders
        if (panelAjustesAudio != null && panelAjustesAudio.activeSelf)
            return;

        GestionarNavegacionPausa();
    }

    private void GestionarNavegacionPausa()
    {
        if (EventSystem.current == null) return;

        GameObject seleccionado = EventSystem.current.currentSelectedGameObject;
        if (seleccionado == null || !seleccionado.activeInHierarchy)
        {
            if (panelControles != null && panelControles.activeSelf)
                SeleccionarBotonMando(botonVolverControlesMando);
            else
                SeleccionarBotonMando(botonReanudarMando);

            seleccionado = EventSystem.current.currentSelectedGameObject;
        }

        if (Gamepad.current == null && seleccionado != null)
        {
            if (cooldownNavegacion > 0f)
            {
                cooldownNavegacion -= Time.unscaledDeltaTime;
            }
            else
            {
                float v = Input.GetAxisRaw("Mando_Vertical");
                Selectable actual = seleccionado.GetComponent<Selectable>();
                if (actual != null)
                {
                    Selectable siguiente = null;
                    if (v > 0.5f) siguiente = actual.FindSelectableOnUp();
                    else if (v < -0.5f) siguiente = actual.FindSelectableOnDown();

                    if (siguiente != null && siguiente.gameObject.activeInHierarchy)
                    {
                        SeleccionarBotonMando(siguiente.gameObject);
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
                    return;
                }
            }
        }

        if (botonesPausa != null)
        {
            foreach (Button btn in botonesPausa)
            {
                if (btn == null || !btn.gameObject.activeInHierarchy) continue;
                bool activo = (seleccionado == btn.gameObject);
                Vector3 objetivo = activo ? Vector3.one * escalaBotonActivo : Vector3.one;
                btn.transform.localScale = Vector3.Lerp(btn.transform.localScale, objetivo, Time.unscaledDeltaTime * 14f);
            }
        }
    }

    public void PausarPartida()
    {
        AudioManager.Instance?.PlayUiClic();
        AudioManager.Instance?.PausarAudioGameplay(true);
        estaPausado = true;
        Time.timeScale = 0f;

        if (pausePanel != null) pausePanel.SetActive(true);
        if (panelBotonesPrincipales != null) panelBotonesPrincipales.SetActive(true);
        if (panelControles != null) panelControles.SetActive(false);
        if (panelAjustesAudio != null) panelAjustesAudio.SetActive(false);
        if (panelRecetasHUD != null) panelRecetasHUD.SetActive(false);

        if (botonReanudarMando == null && panelBotonesPrincipales != null)
        {
            Button primerBoton = panelBotonesPrincipales.GetComponentInChildren<Button>(false);
            if (primerBoton != null) botonReanudarMando = primerBoton.gameObject;
        }

        SeleccionarBotonMando(botonReanudarMando);
    }

    public void ReanudarPartida()
    {
        AudioManager.Instance?.PlayUiClic();
        AudioManager.Instance?.PausarAudioGameplay(false);
        estaPausado = false;
        Time.timeScale = 1f;

        if (pausePanel != null) pausePanel.SetActive(false);
        if (panelControles != null) panelControles.SetActive(false);
        if (panelAjustesAudio != null) panelAjustesAudio.SetActive(false);
        if (panelRecetasHUD != null) panelRecetasHUD.SetActive(true);

        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }
    }

    public void AbrirControles()
    {
        AudioManager.Instance?.PlayUiClic();
        if (panelBotonesPrincipales != null) panelBotonesPrincipales.SetActive(false);
        if (panelAjustesAudio != null) panelAjustesAudio.SetActive(false);
        if (panelControles != null) panelControles.SetActive(true);

        if (botonVolverControlesMando == null && panelControles != null)
        {
            Button btnVolver = panelControles.GetComponentInChildren<Button>(false);
            if (btnVolver != null) botonVolverControlesMando = btnVolver.gameObject;
        }

        SeleccionarBotonMando(botonVolverControlesMando);
    }

    public void CerrarControles()
    {
        AudioManager.Instance?.PlayUiClic();
        if (panelControles != null) panelControles.SetActive(false);
        if (panelBotonesPrincipales != null) panelBotonesPrincipales.SetActive(true);

        SeleccionarBotonMando(botonReanudarMando);
    }

    public void AbrirAjustesAudio()
    {
        AudioManager.Instance?.PlayUiClic();
        if (panelBotonesPrincipales != null) panelBotonesPrincipales.SetActive(false);
        if (panelControles != null) panelControles.SetActive(false);
        if (panelAjustesAudio != null) panelAjustesAudio.SetActive(true);
    }

    public void CerrarAjustesAudio()
    {
        AudioManager.Instance?.PlayUiClic();
        if (panelAjustesAudio != null) panelAjustesAudio.SetActive(false);
        if (panelBotonesPrincipales != null) panelBotonesPrincipales.SetActive(true);

        SeleccionarBotonMando(botonReanudarMando);
    }

    public void ReiniciarNivel()
    {
        AudioManager.Instance?.PlayUiClic();
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void VolverAlMenuPrincipal()
    {
        AudioManager.Instance?.PlayUiClic();
        Time.timeScale = 1f;
        SceneManager.LoadScene(mainMenuSceneName);
    }

    private void SeleccionarBotonMando(GameObject objetivo)
    {
        if (objetivo != null && objetivo.activeInHierarchy && EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.SetSelectedGameObject(objetivo);
        }
    }
}