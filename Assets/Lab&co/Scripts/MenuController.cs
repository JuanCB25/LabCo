using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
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

    [Header("Animación Visual")]
    [SerializeField] private float amplitudFlotacionTitulo = 6f;
    [SerializeField] private float velocidadFlotacionTitulo = 2f;
    [SerializeField] private float escalaBotonSeleccionado = 1.08f;

    [Header("Panel de credenciales")]
    [SerializeField] private GameObject panel_creditos;


    private int indiceNivelSeleccionado = 0;
    private Vector2 posicionBaseTitulo;
    private bool tieneTitulo = false;

    private void Start()
    {
         if (panel_creditos != null)
        {
            panel_creditos.SetActive(false);
        }
        Time.timeScale = 1f;
         if (panel_creditos != null)
        {
            panel_creditos.SetActive(false);
        }

        if (tituloTransform != null)
        {
            posicionBaseTitulo = tituloTransform.anchoredPosition;
            tieneTitulo = true;
        }

        if (textoBotonNivel != null)
        {
            textoBotonNivel.enableAutoSizing = true;
            textoBotonNivel.fontSizeMin = 12f;
            textoBotonNivel.fontSizeMax = 26f;
            textoBotonNivel.textWrappingMode = TextWrappingModes.NoWrap;
            textoBotonNivel.margin = new Vector4(12f, 4f, 12f, 4f);
        }

        if (botonInicialMando != null && EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(botonInicialMando);
        }

        ActualizarTextoNivel();
        
    }

    private void Update()
    {
        if (panel_creditos != null && panel_creditos.activeSelf)
        {
            // Cerrar con Enter o Enter del teclado numerico
            if (Input.GetKeyDown(KeyCode.Return) ||
                Input.GetKeyDown(KeyCode.KeypadEnter))
            {
                CerrarCreditos();
            }

            // Cerrar haciendo clic en cualquier parte
            if (Input.GetMouseButtonDown(0))
            {
                CerrarCreditos();
            }

            // No ejecutar ninguna otra accion del menu
            return;
        }
        if (tieneTitulo)
        {
            float offsetY = Mathf.Sin(Time.time * velocidadFlotacionTitulo) * amplitudFlotacionTitulo;
            tituloTransform.anchoredPosition = posicionBaseTitulo + new Vector2(0f, offsetY);
        }

        if (botonesAnimados != null && EventSystem.current != null)
        {
            GameObject seleccionado = EventSystem.current.currentSelectedGameObject;

            foreach (Button btn in botonesAnimados)
            {
                if (btn == null) continue;
                bool estaActivo = (seleccionado == btn.gameObject);
                Vector3 escalaObjetivo = estaActivo ? Vector3.one * escalaBotonSeleccionado : Vector3.one;
                btn.transform.localScale = Vector3.Lerp(btn.transform.localScale, escalaObjetivo, Time.deltaTime * 12f);
            }
        }
    }

    public void PlayGame()
    {
         if (panel_creditos != null && panel_creditos.activeSelf)
        {
            return;
        }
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
    public void creditos()
    {
        if (panel_creditos != null)
        {
            panel_creditos.SetActive(true);
        }
    }

    // Ocultar el panel de creditos
    public void CerrarCreditos()
    {
        if (panel_creditos != null)
        {
            panel_creditos.SetActive(false);
        }
    }
}