using UnityEngine;
using UnityEngine.SceneManagement;

public class MenuController : MonoBehaviour
{
    [Header("Panel de Creditos")]
    [SerializeField] private GameObject panel_creditos;
    private void Start()
    {
        if (panel_creditos != null){
            panel_creditos.SetActive(false);
        }
    }
    private void Update()
    {
        // Si el panel de creditos esta visible bloqueamos las acciones del menu.
        if (panel_creditos != null && panel_creditos.activeSelf)
        {
            // Cerrar con Enter o Enter del teclado numerico
            if (Input.GetKeyDown(KeyCode.Return) ||Input.GetKeyDown(KeyCode.KeypadEnter)){
                CerrarCreditos();
            }

            // Cerrar haciendo clic en cualquier parte
            if (Input.GetMouseButtonDown(0)) {
                CerrarCreditos();
            }
            return;
        }

        // Aqui puedes añadir otras acciones del menu
    
    }
    

    //cargar el primer nivel del videojuego
    public void PlayGame(){
        // Evitar jugar si los creditos estan abiertos
        if (panel_creditos != null && panel_creditos.activeSelf){
            return;
        }
        SceneManager.LoadScene("Level01_Sotano");
    }

    //salir del videojuego
    public void ExitGame(){
        if (panel_creditos != null && panel_creditos.activeSelf){
            return;
        }
        Debug.Log("Cerrando Lab & co...");

    #if UNITY_EDITOR
            //si estamos probando desde Unity, salimos del modo play
            UnityEditor.EditorApplication.isPlaying = false;
    #else
            //si es el juego ejecutable, cerramos la aplicacion
            Application.Quit();
    #endif
    }
    public void creditos(){
        if (panel_creditos != null)
        {
            panel_creditos.SetActive(true);
        }
    }
    public void CerrarCreditos()
    {
        if (panel_creditos != null)
        {
            panel_creditos.SetActive(false);
        }
    }
}
