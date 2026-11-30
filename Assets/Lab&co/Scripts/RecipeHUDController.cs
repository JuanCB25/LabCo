using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class RecipeHUDController : MonoBehaviour
{
    [Header("Referencias Opcionales (se autodetectan si se dejan vacías)")]
    [SerializeField] private TMP_Text tituloReceta;
    [SerializeField] private GameObject[] filasIngredientes = new GameObject[4];

    [Header("Sprites Opcionales para Pasos")]
    [Tooltip("Si se deja vacío, toma automáticamente el sprite del Matraz de la fila 1")]
    [SerializeField] private Sprite spriteMatraz;
    [Tooltip("Si se deja vacío, toma automáticamente el sprite del Reactivo de la fila 2")]
    [SerializeField] private Sprite spriteReactivo;
    [SerializeField] private Sprite spriteReactor;
    [SerializeField] private Sprite spriteEntrega;

    private OrderManager.TipoReceta ultimaRecetaMostrada = (OrderManager.TipoReceta)(-1);

    private void Awake()
    {
        if (tituloReceta == null)
        {
            Transform t = transform.Find("RecipeTitle");
            if (t != null) tituloReceta = t.GetComponent<TMP_Text>();
        }

        AjustarEncuadreTitulo();

        Transform panel = transform.Find("IngredientsPanel");
        if (panel != null)
        {
            for (int i = 0; i < 4; i++)
            {
                if (filasIngredientes[i] == null)
                {
                    Transform row = panel.Find($"IngredientRow_{i + 1}");
                    if (row != null) filasIngredientes[i] = row.gameObject;
                }

                if (filasIngredientes[i] != null)
                {
                    // Guardar los sprites originales antes de modificar la tarjeta
                    Image imgIcono = filasIngredientes[i].transform.Find("IngredientIcon")?.GetComponent<Image>();
                    if (imgIcono != null && imgIcono.sprite != null)
                    {
                        if (i == 0 && spriteMatraz == null) spriteMatraz = imgIcono.sprite;
                        if (i == 1 && spriteReactivo == null) spriteReactivo = imgIcono.sprite;
                    }

                    AjustarEncuadreFila(filasIngredientes[i]);
                }
            }
        }
    }

    private void AjustarEncuadreTitulo()
    {
        if (tituloReceta == null) return;

        RectTransform rt = tituloReceta.rectTransform;
        rt.anchoredPosition = new Vector2(0f, -31f);
        rt.sizeDelta = new Vector2(-16f, 36f);

        tituloReceta.enableAutoSizing = true;
        tituloReceta.fontSizeMin = 12f;
        tituloReceta.fontSizeMax = 18f;
        tituloReceta.textWrappingMode = TextWrappingModes.NoWrap;
        tituloReceta.overflowMode = TextOverflowModes.Ellipsis;
        tituloReceta.alignment = TextAlignmentOptions.Center;
    }

    private void AjustarEncuadreFila(GameObject fila)
    {
        // Icono a la izquierda
        Transform tIcon = fila.transform.Find("IngredientIcon");
        if (tIcon != null)
        {
            RectTransform rtIcon = tIcon.GetComponent<RectTransform>();
            if (rtIcon != null)
            {
                rtIcon.anchoredPosition = new Vector2(24f, 0f);
                rtIcon.sizeDelta = new Vector2(30f, 30f);
            }
        }

        // Número de paso (1º, 2º, 3º, 4º) a la derecha
        Transform tCant = fila.transform.Find("IngredientQuantity");
        if (tCant != null)
        {
            RectTransform rtCant = tCant.GetComponent<RectTransform>();
            if (rtCant != null)
            {
                rtCant.anchoredPosition = new Vector2(-8f, 0f);
                rtCant.sizeDelta = new Vector2(28f, 24f);
            }

            TMP_Text txtCant = tCant.GetComponent<TMP_Text>();
            if (txtCant != null)
            {
                txtCant.enableAutoSizing = true;
                txtCant.fontSizeMin = 11f;
                txtCant.fontSizeMax = 15f;
                txtCant.textWrappingMode = TextWrappingModes.NoWrap;
                txtCant.alignment = TextAlignmentOptions.MidlineRight;
            }
        }

        // Nombre del paso en el hueco central sin pisar icono ni número
        Transform tNombre = fila.transform.Find("IngredientName");
        if (tNombre != null)
        {
            RectTransform rtNombre = tNombre.GetComponent<RectTransform>();
            if (rtNombre != null)
            {
                rtNombre.anchorMin = new Vector2(0f, 0.5f);
                rtNombre.anchorMax = new Vector2(1f, 0.5f);
                rtNombre.anchoredPosition = new Vector2(4f, 0f);
                rtNombre.sizeDelta = new Vector2(-80f, 26f);
            }

            TMP_Text txtNombre = tNombre.GetComponent<TMP_Text>();
            if (txtNombre != null)
            {
                txtNombre.enableAutoSizing = true;
                txtNombre.fontSizeMin = 10f;
                txtNombre.fontSizeMax = 14f;
                txtNombre.textWrappingMode = TextWrappingModes.NoWrap;
                txtNombre.overflowMode = TextOverflowModes.Ellipsis;
                txtNombre.alignment = TextAlignmentOptions.MidlineLeft;
            }
        }
    }

    private void Update()
    {
        if (OrderManager.Instance == null) return;

        OrderManager.TipoReceta actual = OrderManager.Instance.RecetaActualPedida;
        if (actual != ultimaRecetaMostrada)
        {
            ultimaRecetaMostrada = actual;
            ActualizarTarjeta(actual);
        }
    }

    private void ActualizarTarjeta(OrderManager.TipoReceta receta)
    {
        switch (receta)
        {
            case OrderManager.TipoReceta.CompuestoEstandar:
                if (tituloReceta != null) tituloReceta.text = "RECETA 001 • ESTÁNDAR";
                ConfigurarFila(0, true, "Matraz", "1º", spriteMatraz, Color.white);
                ConfigurarFila(1, true, "React. Verde", "2º", spriteReactivo, Color.white);
                ConfigurarFila(2, true, "Reactor", "3º", spriteReactor, new Color(1f, 0.65f, 0f));
                ConfigurarFila(3, true, "Entregar", "4º", spriteEntrega, new Color(0f, 0.85f, 1f));
                break;

            case OrderManager.TipoReceta.SintesisBinaria:
                if (tituloReceta != null) tituloReceta.text = "RECETA 002 • BINARIA";
                ConfigurarFila(0, true, "Matraz", "1º", spriteMatraz, Color.white);
                ConfigurarFila(1, true, "Verde + Azul", "2º", spriteReactivo, Color.white);
                ConfigurarFila(2, true, "Reactor", "3º", spriteReactor, new Color(0.9f, 0.2f, 0.95f));
                ConfigurarFila(3, true, "Entregar", "4º", spriteEntrega, new Color(0.2f, 0.9f, 0.4f));
                break;

            case OrderManager.TipoReceta.SueroCatalizado:
                if (tituloReceta != null) tituloReceta.text = "RECETA 003 • CATALIZADA";
                ConfigurarFila(0, true, "Matraz", "1º", spriteMatraz, Color.white);
                ConfigurarFila(1, true, "React. Verde", "2º", spriteReactivo, Color.white);
                ConfigurarFila(2, true, "Reactor", "3º", spriteReactor, new Color(1f, 0.65f, 0f));
                ConfigurarFila(3, true, "+ React. Azul", "4º", spriteReactivo, new Color(0.35f, 0.65f, 1f));
                break;
        }
    }

    private void ConfigurarFila(int indice, bool activa, string nombre, string paso, Sprite sprite, Color tinteIcono)
    {
        if (indice < 0 || indice >= filasIngredientes.Length || filasIngredientes[indice] == null)
            return;

        GameObject fila = filasIngredientes[indice];
        fila.SetActive(activa);
        if (!activa) return;

        Transform tNombre = fila.transform.Find("IngredientName");
        if (tNombre != null)
        {
            TMP_Text txt = tNombre.GetComponent<TMP_Text>();
            if (txt != null) txt.text = nombre;
        }

        Transform tCant = fila.transform.Find("IngredientQuantity");
        if (tCant != null)
        {
            TMP_Text txt = tCant.GetComponent<TMP_Text>();
            if (txt != null) txt.text = paso;
        }

        Transform tIcon = fila.transform.Find("IngredientIcon");
        if (tIcon != null)
        {
            Image img = tIcon.GetComponent<Image>();
            if (img != null)
            {
                img.sprite = sprite;
                img.preserveAspect = true;
                img.color = tinteIcono;
            }
        }
    }
}