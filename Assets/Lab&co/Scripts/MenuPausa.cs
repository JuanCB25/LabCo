using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

public class MenuPausa : MonoBehaviour
{
    [Header("Paneles UI")]
    [Tooltip("Panel raíz del menú de pausa")]
    [SerializeField] private GameObject pausePanel;
    [Tooltip("Contenedor con los botones principales (Reanudar, Controles, Reiniciar, Menú)")]
    [SerializeField] private GameObject panelBotonesPrincipales;
    [Tooltip("Subpanel con la guía de controles de Jugador 1 y Jugador 2")]
    [SerializeField] private GameObject panelControles;

    [Header("Referencias Externas")]
    [Tooltip("HUD de recetas que se oculta mientras está pausado")]
    [SerializeField] private GameObject panelRecetasHUD;
    [Tooltip("Panel de Game Over para evitar pausar cuando la partida ya ha terminado")]
    [SerializeField] private GameObject gameOverPanel;

    [Header("Navegación con Mando")]
    [SerializeField] private GameObject botonReanudarMando;
    [SerializeField] private GameObject botonVolverControlesMando;

    [Header("Escenas")]
    [SerializeField] private string mainMenuSceneName = "mainMenu";

    private bool estaPausado = false;

    public bool EstaPausado => estaPausado;

    private void Start()
    {
        estaPausado = false;
        Time.timeScale = 1f;

        if (pausePanel != null) pausePanel.SetActive(false);
        if (panelControles != null) panelControles.SetActive(false);
    }

    private void Update()
    {
        // No permitir pausar si ya saltó la pantalla de Victoria o Game Over
        if (gameOverPanel != null && gameOverPanel.activeSelf)
            return;

        // Tecla Escape (teclado) o botón Start / Options (mando)
        bool pulsarPausa = Input.GetKeyDown(KeyCode.Escape) ||
                           Input.GetKeyDown(KeyCode.Joystick1Button7);

        if (pulsarPausa)
        {
            if (estaPausado)
            {
                // Si está abierta la pantalla de controles, vuelve primero a los botones de pausa
                if (panelControles != null && panelControles.activeSelf)
                {
                    CerrarControles();
                }
                else
                {
                    ReanudarPartida();
                }
            }
            else
            {
                PausarPartida();
            }
        }
        // Botón B / Círculo en mando para retroceder dentro de la pausa
        else if (estaPausado && Input.GetKeyDown(KeyCode.Joystick1Button1))
        {
            if (panelControles != null && panelControles.activeSelf)
            {
                CerrarControles();
            }
            else
            {
                ReanudarPartida();
            }
        }
    }

    public void PausarPartida()
    {
        estaPausado = true;
        Time.timeScale = 0f;

        if (pausePanel != null) pausePanel.SetActive(true);
        if (panelBotonesPrincipales != null) panelBotonesPrincipales.SetActive(true);
        if (panelControles != null) panelControles.SetActive(false);
        if (panelRecetasHUD != null) panelRecetasHUD.SetActive(false);

        SeleccionarBotonMando(botonReanudarMando);
    }

    public void ReanudarPartida()
    {
        estaPausado = false;
        Time.timeScale = 1f;

        if (pausePanel != null) pausePanel.SetActive(false);
        if (panelControles != null) panelControles.SetActive(false);
        if (panelRecetasHUD != null) panelRecetasHUD.SetActive(true);

        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }
    }

    public void AbrirControles()
    {
        if (panelBotonesPrincipales != null) panelBotonesPrincipales.SetActive(false);
        if (panelControles != null) panelControles.SetActive(true);

        SeleccionarBotonMando(botonVolverControlesMando);
    }

    public void CerrarControles()
    {
        if (panelControles != null) panelControles.SetActive(false);
        if (panelBotonesPrincipales != null) panelBotonesPrincipales.SetActive(true);

        SeleccionarBotonMando(botonReanudarMando);
    }

    public void ReiniciarNivel()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void VolverAlMenuPrincipal()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(mainMenuSceneName);
    }

    private void SeleccionarBotonMando(GameObject objetivo)
    {
        if (objetivo != null && EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.SetSelectedGameObject(objetivo);
        }
    }
}