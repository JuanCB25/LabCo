using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameOverManager : MonoBehaviour
{
    [Header("Panel de final de partida")]
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private GameObject panelRecetas;
    [SerializeField] private TMP_Text tituloPanel;
    [SerializeField] private GameObject botonContinuar;
    [SerializeField] private TMP_Text mensajeFinal;

    [Header("Escenas")]
    [SerializeField] private string mainMenuSceneName = "mainMenu";
    [SerializeField] private string siguienteNivelSceneName = "Level02_Sotano";

    [Header("Progresión")]
    [SerializeField] private int nivelActual = 1;

    [Header("Mensajes de final")]
    [SerializeField] private GameObject gameOverMessage;
    [SerializeField] private GameObject levelCompleteMessage;

    private float cooldownNavegacion = 0f;

    private void Awake()
    {
        AutodetectarReferencias();
        CentrarInterfazFinal();
    }

    private void Start()
    {
        Time.timeScale = 1f;

        if (gameOverPanel != null)
            gameOverPanel.SetActive(false);

        if (botonContinuar != null)
            botonContinuar.SetActive(false);
    }

    private void AutodetectarReferencias()
    {
        if (panelRecetas == null)
        {
            GameObject hud = GameObject.Find("RecipeHUD");
            if (hud != null) panelRecetas = hud;
        }

        if (gameOverPanel == null) return;

        Transform raiz = gameOverPanel.transform;

        if (tituloPanel == null)
        {
            Transform t = raiz.Find("TitleText");
            if (t != null) tituloPanel = t.GetComponent<TMP_Text>();
        }

        if (botonContinuar == null)
        {
            Transform t = raiz.Find("ContinueButton");
            if (t != null) botonContinuar = t.gameObject;
        }

        if (gameOverMessage == null)
        {
            Transform t = raiz.Find("GameOverMessage") ?? raiz.Find("MessageText");
            if (t != null) gameOverMessage = t.gameObject;
        }

        if (levelCompleteMessage == null)
        {
            Transform t = raiz.Find("LevelCompleteMessage");
            if (t != null) levelCompleteMessage = t.gameObject;
        }

        if (mensajeFinal == null && gameOverMessage != null)
        {
            mensajeFinal = gameOverMessage.GetComponent<TMP_Text>();
        }
    }

    private void CentrarInterfazFinal()
    {
        if (gameOverPanel == null) return;

        RectTransform rtPanel = gameOverPanel.GetComponent<RectTransform>();
        if (rtPanel != null)
        {
            rtPanel.anchorMin = Vector2.zero;
            rtPanel.anchorMax = Vector2.one;
            rtPanel.pivot = new Vector2(0.5f, 0.5f);
            rtPanel.anchoredPosition = Vector2.zero;
            rtPanel.sizeDelta = Vector2.zero;
        }

        if (tituloPanel != null)
        {
            CentrarTexto(tituloPanel, 175f, 920f, 100f);
        }

        if (gameOverMessage != null)
        {
            TMP_Text txt = gameOverMessage.GetComponent<TMP_Text>();
            if (txt != null) CentrarTexto(txt, 80f, 860f, 90f);
        }

        if (levelCompleteMessage != null)
        {
            TMP_Text txt = levelCompleteMessage.GetComponent<TMP_Text>();
            if (txt != null) CentrarTexto(txt, 80f, 860f, 90f);
        }

        if (mensajeFinal != null)
        {
            CentrarTexto(mensajeFinal, 80f, 860f, 90f);
        }

        foreach (Button btn in gameOverPanel.GetComponentsInChildren<Button>(true))
        {
            RectTransform rtBtn = btn.GetComponent<RectTransform>();
            if (rtBtn != null)
            {
                rtBtn.anchorMin = new Vector2(0.5f, 0.5f);
                rtBtn.anchorMax = new Vector2(0.5f, 0.5f);
                rtBtn.pivot = new Vector2(0.5f, 0.5f);
                rtBtn.anchoredPosition = new Vector2(0f, rtBtn.anchoredPosition.y);
            }
        }
    }

    private void CentrarTexto(TMP_Text texto, float posY, float ancho, float alto)
    {
        RectTransform rt = texto.rectTransform;
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(0f, posY);
        rt.sizeDelta = new Vector2(ancho, alto);

        texto.margin = Vector4.zero;
        texto.alignment = TextAlignmentOptions.Center;
    }

    private void OcultarHUDRecetas()
    {
        if (panelRecetas == null)
        {
            panelRecetas = GameObject.Find("RecipeHUD");
        }

        if (panelRecetas != null)
        {
            panelRecetas.SetActive(false);
        }
    }

    private void Update()
    {
        if (gameOverPanel == null || !gameOverPanel.activeSelf || EventSystem.current == null)
            return;

        GameObject seleccionado = EventSystem.current.currentSelectedGameObject;
        if (seleccionado == null || !seleccionado.activeInHierarchy)
        {
            SeleccionarPrimerBotonActivo();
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
                        EventSystem.current.SetSelectedGameObject(siguiente.gameObject);
                        cooldownNavegacion = 0.22f;
                    }
                }
            }

            if (Input.GetKeyDown(KeyCode.Joystick1Button0))
            {
                Button btn = seleccionado.GetComponent<Button>();
                if (btn != null && btn.interactable)
                    btn.onClick.Invoke();
            }
        }
    }

    private void SeleccionarPrimerBotonActivo()
    {
        if (EventSystem.current == null || gameOverPanel == null) return;

        if (botonContinuar != null && botonContinuar.activeInHierarchy)
        {
            EventSystem.current.SetSelectedGameObject(botonContinuar);
            return;
        }

        Button primerBoton = gameOverPanel.GetComponentInChildren<Button>(false);
        if (primerBoton != null)
        {
            EventSystem.current.SetSelectedGameObject(primerBoton.gameObject);
        }
    }

    // FINAL POR TIEMPO AGOTADO
    public void ShowGameOver()
    {
        AutodetectarReferencias();
        CentrarInterfazFinal();
        OcultarHUDRecetas();

        gameOverPanel.SetActive(true);

        if (tituloPanel != null)
        {
            tituloPanel.text = "GAME OVER";
            tituloPanel.color = new Color(0.97f, 0.44f, 0.44f, 1f);
        }

        if (gameOverMessage != null)
            gameOverMessage.SetActive(true);

        if (levelCompleteMessage != null)
            levelCompleteMessage.SetActive(false);

        if (botonContinuar != null)
            botonContinuar.SetActive(false);

        if (mensajeFinal != null)
            mensajeFinal.text = "Te han pillado en el laboratorio. Se ha terminado el tiempo.";

        AudioManager.Instance?.DetenerBurbujeoReactor();
        AudioManager.Instance?.PlayGameOver();

        Time.timeScale = 0f;
        SeleccionarPrimerBotonActivo();
    }

    // FINAL POR COMPLETAR EL NIVEL
    public void ShowLevelComplete()
    {
        AutodetectarReferencias();
        CentrarInterfazFinal();
        OcultarHUDRecetas();

        gameOverPanel.SetActive(true);

        if (tituloPanel != null)
        {
            tituloPanel.text = "¡NIVEL SUPERADO!";
            tituloPanel.color = new Color(0.29f, 0.87f, 0.50f, 1f);
        }

        if (gameOverMessage != null)
            gameOverMessage.SetActive(false);

        if (levelCompleteMessage != null)
            levelCompleteMessage.SetActive(true);

        if (botonContinuar != null)
            botonContinuar.SetActive(true);

        int nivelDesbloqueado = PlayerPrefs.GetInt("LabCo_NivelMaxDesbloqueado", 1);
        int nuevoNivelDesbloqueado = nivelActual + 1;

        if (mensajeFinal != null)
            mensajeFinal.text = "¡Pedido entregado correctamente! Has desbloqueado el siguiente nivel.";

        if (nuevoNivelDesbloqueado > nivelDesbloqueado)
        {
            PlayerPrefs.SetInt("LabCo_NivelMaxDesbloqueado", nuevoNivelDesbloqueado);
            PlayerPrefs.Save();
        }

        AudioManager.Instance?.DetenerBurbujeoReactor();

        Time.timeScale = 0f;
        SeleccionarPrimerBotonActivo();
    }

    // REINTENTAR NIVEL
    public void RetryLevel()
    {
        AudioManager.Instance?.PlayUiClic();
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    // VOLVER AL MENÚ
    public void GoToMainMenu()
    {
        AudioManager.Instance?.PlayUiClic();
        Time.timeScale = 1f;
        string escenaDestino = Application.CanStreamedLevelBeLoaded(mainMenuSceneName)
            ? mainMenuSceneName
            : "mainMenu";
        SceneManager.LoadScene(escenaDestino);
    }

    // CONTINUAR AL SIGUIENTE NIVEL
    public void ContinueToNextLevel()
    {
        AudioManager.Instance?.PlayUiClic();
        Time.timeScale = 1f;

        if (string.IsNullOrEmpty(siguienteNivelSceneName))
        {
            Debug.LogError("No se ha asignado la escena del siguiente nivel.");
            return;
        }

        SceneManager.LoadScene(siguienteNivelSceneName);
    }
}