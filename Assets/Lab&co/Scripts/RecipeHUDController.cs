using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class RecipeHUDController : MonoBehaviour
{
    [Header("Tamaño General del HUD")]
    [Tooltip("Factor de escala de toda la tarjeta de recetas (1.70 = +33% respecto al tamaño anterior)")]
    [SerializeField] private float escalaTarjeta = 1.70f;
    [SerializeField] private float margenIzquierdoPantalla = 24f;

    [Header("Referencias Opcionales (se autodetectan si se dejan vacías)")]
    [SerializeField] private TMP_Text tituloReceta;
    [SerializeField] private GameObject[] filasIngredientes = new GameObject[4];

    [Header("Iconos Visuales de Receta")]
    [SerializeField] private Sprite spriteMatraz;
    [SerializeField] private Sprite spriteReactivoVerde;
    [SerializeField] private Sprite spriteReactivoAzul;
    [SerializeField] private Sprite spriteReactor;
    [SerializeField] private Sprite spriteEntrega;

    private OrderManager.TipoReceta ultimaRecetaMostrada = (OrderManager.TipoReceta)(-1);

    private readonly Image[] iconoPrincipal = new Image[4];
    private readonly Image[] iconoSecundario = new Image[4];
    private readonly TMP_Text[] textoOperador = new TMP_Text[4];
    private readonly TMP_Text[] textoNumeroPaso = new TMP_Text[4];
    private Image fondoHeaderTitulo;

    private void Awake()
    {
        OcultarSeccionPuntosAntigua();
        CompactarTarjetaRecetas();
        AplicarEscalaHUD();
        EstilizarTarjetaBase();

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
                    PrepararFilaVisual(i, filasIngredientes[i]);
                }
            }
        }
    }

    private void OcultarSeccionPuntosAntigua()
    {
        Transform divider = transform.Find("RecipeDivider");
        if (divider != null)
            divider.gameObject.SetActive(false);

        Transform panel = transform.Find("IngredientsPanel");
        if (panel != null)
        {
            Transform progress = panel.Find("RecipeProgress");
            if (progress != null)
                progress.gameObject.SetActive(false);
        }
    }

    private void CompactarTarjetaRecetas()
    {
        RectTransform rtHUD = GetComponent<RectTransform>();
        if (rtHUD != null)
        {
            rtHUD.sizeDelta = new Vector2(215f, 304f);
        }

        Transform panel = transform.Find("IngredientsPanel");
        if (panel != null)
        {
            RectTransform rtPanel = panel.GetComponent<RectTransform>();
            if (rtPanel != null)
            {
                rtPanel.anchorMin = new Vector2(0f, 1f);
                rtPanel.anchorMax = new Vector2(1f, 1f);
                rtPanel.pivot = new Vector2(0.5f, 1f);
                rtPanel.anchoredPosition = new Vector2(0f, -68f);
                rtPanel.sizeDelta = new Vector2(-20f, 224f);
            }

            float[] posicionesY = { -33f, -86f, -139f, -192f };
            for (int i = 0; i < 4; i++)
            {
                Transform row = panel.Find($"IngredientRow_{i + 1}");
                if (row != null)
                {
                    RectTransform rtRow = row.GetComponent<RectTransform>();
                    if (rtRow != null)
                    {
                        rtRow.anchoredPosition = new Vector2(0f, posicionesY[i]);
                        rtRow.sizeDelta = new Vector2(-10f, 46f);
                    }
                }
            }
        }
    }

    private void AplicarEscalaHUD()
    {
        RectTransform rt = GetComponent<RectTransform>();
        if (rt == null) return;

        float ancho = rt.sizeDelta.x > 0f ? rt.sizeDelta.x : 215f;
        float alto = rt.sizeDelta.y > 0f ? rt.sizeDelta.y : 304f;

        float escala = Mathf.Max(0.8f, escalaTarjeta);

        // Limitar proporcionalmente en ventanas pequeñas para no invadir la zona jugable
        if (Screen.width > 0 && Screen.height > 0)
        {
            float maxPorAncho = (Screen.width * 0.21f) / ancho;
            float maxPorAlto = (Screen.height * 0.56f) / alto;
            escala = Mathf.Min(escala, maxPorAncho, maxPorAlto);
        }

        rt.anchorMin = new Vector2(0f, 0.5f);
        rt.anchorMax = new Vector2(0f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);

        transform.localScale = Vector3.one * escala;
        rt.anchoredPosition = new Vector2(
            margenIzquierdoPantalla + (ancho * 0.5f * escala),
            0f
        );
    }

    private void EstilizarTarjetaBase()
    {
        Image fondoHUD = GetComponent<Image>();
        if (fondoHUD != null)
        {
            fondoHUD.color = new Color(0.07f, 0.095f, 0.15f, 0.94f);
        }

        Transform panel = transform.Find("IngredientsPanel");
        if (panel != null)
        {
            Image imgPanel = panel.GetComponent<Image>();
            if (imgPanel != null)
            {
                imgPanel.color = new Color(0.11f, 0.145f, 0.22f, 0.92f);
            }
        }
    }

    private void AjustarEncuadreTitulo()
    {
        if (tituloReceta == null) return;

        Transform tHeader = transform.Find("RecipeHeaderBg");
        if (tHeader == null)
        {
            GameObject goHeader = new GameObject("RecipeHeaderBg", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            goHeader.transform.SetParent(transform, false);
            goHeader.transform.SetAsFirstSibling();
            tHeader = goHeader.transform;
        }

        RectTransform rtHeader = tHeader.GetComponent<RectTransform>();
        rtHeader.anchorMin = new Vector2(0f, 1f);
        rtHeader.anchorMax = new Vector2(1f, 1f);
        rtHeader.pivot = new Vector2(0.5f, 1f);
        rtHeader.anchoredPosition = new Vector2(0f, -6f);
        rtHeader.sizeDelta = new Vector2(-12f, 54f);

        fondoHeaderTitulo = tHeader.GetComponent<Image>();
        fondoHeaderTitulo.color = new Color(0.02f, 0.52f, 0.78f, 1f);
        fondoHeaderTitulo.raycastTarget = false;

        RectTransform rt = tituloReceta.rectTransform;
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(0f, -33f);
        rt.sizeDelta = new Vector2(-16f, 50f);

        tituloReceta.margin = Vector4.zero;
        tituloReceta.color = Color.white;
        tituloReceta.enableAutoSizing = true;
        tituloReceta.fontSizeMin = 16f;
        tituloReceta.fontSizeMax = 24f;
        tituloReceta.fontStyle = FontStyles.Bold;
        tituloReceta.textWrappingMode = TextWrappingModes.Normal;
        tituloReceta.overflowMode = TextOverflowModes.Overflow;
        tituloReceta.alignment = TextAlignmentOptions.Center;
        tituloReceta.lineSpacing = -10f;
    }

    private void PrepararFilaVisual(int indice, GameObject fila)
    {
        Image fondoFila = fila.GetComponent<Image>();
        if (fondoFila != null)
        {
            fondoFila.color = new Color(0.15f, 0.20f, 0.30f, 0.96f);
        }

        Transform tNombre = fila.transform.Find("IngredientName");
        if (tNombre != null)
        {
            tNombre.gameObject.SetActive(false);
        }

        TMP_FontAsset fuenteBase = tituloReceta != null ? tituloReceta.font : null;

        Transform tCant = fila.transform.Find("IngredientQuantity");
        if (tCant != null)
        {
            RectTransform rtCant = tCant.GetComponent<RectTransform>();
            if (rtCant != null)
            {
                rtCant.anchorMin = new Vector2(0f, 0.5f);
                rtCant.anchorMax = new Vector2(0f, 0.5f);
                rtCant.pivot = new Vector2(0.5f, 0.5f);
                rtCant.anchoredPosition = new Vector2(18f, 0f);
                rtCant.sizeDelta = new Vector2(24f, 28f);
            }

            TMP_Text txtCant = tCant.GetComponent<TMP_Text>();
            if (txtCant != null)
            {
                if (fuenteBase != null) txtCant.font = fuenteBase;
                txtCant.margin = Vector4.zero;
                txtCant.color = new Color(0.98f, 0.80f, 0.08f, 1f);
                txtCant.enableAutoSizing = true;
                txtCant.fontSizeMin = 15f;
                txtCant.fontSizeMax = 21f;
                txtCant.fontStyle = FontStyles.Bold;
                txtCant.textWrappingMode = TextWrappingModes.NoWrap;
                txtCant.alignment = TextAlignmentOptions.Center;
                textoNumeroPaso[indice] = txtCant;
            }
        }

        Transform tIcon = fila.transform.Find("IngredientIcon");
        if (tIcon != null)
        {
            RectTransform rtIcon = tIcon.GetComponent<RectTransform>();
            if (rtIcon != null)
            {
                rtIcon.anchorMin = new Vector2(0.5f, 0.5f);
                rtIcon.anchorMax = new Vector2(0.5f, 0.5f);
                rtIcon.pivot = new Vector2(0.5f, 0.5f);
                rtIcon.anchoredPosition = new Vector2(10f, 0f);
                rtIcon.sizeDelta = new Vector2(42f, 42f);
            }

            Image img = tIcon.GetComponent<Image>();
            if (img != null)
            {
                if (indice == 0 && spriteMatraz == null && img.sprite != null)
                    spriteMatraz = img.sprite;
                if (indice == 1 && spriteReactivoVerde == null && img.sprite != null)
                    spriteReactivoVerde = img.sprite;

                img.preserveAspect = true;
                img.color = Color.white;
                iconoPrincipal[indice] = img;
            }
        }

        Transform tOp = fila.transform.Find("OperatorSymbol");
        if (tOp == null)
        {
            GameObject goOp = new GameObject("OperatorSymbol", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            goOp.transform.SetParent(fila.transform, false);
            tOp = goOp.transform;
        }

        RectTransform rtOp = tOp.GetComponent<RectTransform>();
        rtOp.anchorMin = new Vector2(0.5f, 0.5f);
        rtOp.anchorMax = new Vector2(0.5f, 0.5f);
        rtOp.pivot = new Vector2(0.5f, 0.5f);
        rtOp.anchoredPosition = new Vector2(12f, 0f);
        rtOp.sizeDelta = new Vector2(22f, 32f);

        TMP_Text txtOp = tOp.GetComponent<TMP_Text>();
        if (fuenteBase != null) txtOp.font = fuenteBase;
        txtOp.color = new Color(0.85f, 0.92f, 1f, 1f);
        txtOp.alignment = TextAlignmentOptions.Center;
        txtOp.enableAutoSizing = true;
        txtOp.fontSizeMin = 16f;
        txtOp.fontSizeMax = 23f;
        txtOp.fontStyle = FontStyles.Bold;
        txtOp.raycastTarget = false;
        textoOperador[indice] = txtOp;

        Transform tIcon2 = fila.transform.Find("IngredientIcon2");
        if (tIcon2 == null)
        {
            GameObject goIcon2 = new GameObject("IngredientIcon2", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            goIcon2.transform.SetParent(fila.transform, false);
            tIcon2 = goIcon2.transform;
        }

        RectTransform rtIcon2 = tIcon2.GetComponent<RectTransform>();
        rtIcon2.anchorMin = new Vector2(0.5f, 0.5f);
        rtIcon2.anchorMax = new Vector2(0.5f, 0.5f);
        rtIcon2.pivot = new Vector2(0.5f, 0.5f);
        rtIcon2.anchoredPosition = new Vector2(46f, 0f);
        rtIcon2.sizeDelta = new Vector2(40f, 40f);

        Image img2 = tIcon2.GetComponent<Image>();
        img2.preserveAspect = true;
        img2.raycastTarget = false;
        iconoSecundario[indice] = img2;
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
                if (tituloReceta != null) tituloReceta.text = "RECETA 001\n<size=72%>ESTÁNDAR</size>";
                if (fondoHeaderTitulo != null) fondoHeaderTitulo.color = new Color(0.02f, 0.55f, 0.80f, 1f);

                ConfigurarFilaVisual(0, "1", "", spriteMatraz, null);
                ConfigurarFilaVisual(1, "2", "+", spriteReactivoVerde, null);
                ConfigurarFilaVisual(2, "3", "→", spriteReactor, null);
                ConfigurarFilaVisual(3, "4", "→", spriteEntrega, null);
                break;

            case OrderManager.TipoReceta.SintesisBinaria:
                if (tituloReceta != null) tituloReceta.text = "RECETA 002\n<size=72%>BINARIA</size>";
                if (fondoHeaderTitulo != null) fondoHeaderTitulo.color = new Color(0.58f, 0.20f, 0.78f, 1f);

                ConfigurarFilaVisual(0, "1", "", spriteMatraz, null);
                ConfigurarFilaVisual(1, "2", "+", spriteReactivoVerde, spriteReactivoAzul);
                ConfigurarFilaVisual(2, "3", "→", spriteReactor, null);
                ConfigurarFilaVisual(3, "4", "→", spriteEntrega, null);
                break;

            case OrderManager.TipoReceta.SueroCatalizado:
                if (tituloReceta != null) tituloReceta.text = "RECETA 003\n<size=72%>CATALIZADA</size>";
                if (fondoHeaderTitulo != null) fondoHeaderTitulo.color = new Color(0.82f, 0.48f, 0.04f, 1f);

                ConfigurarFilaVisual(0, "1", "", spriteMatraz, null);
                ConfigurarFilaVisual(1, "2", "+", spriteReactivoVerde, null);
                ConfigurarFilaVisual(2, "3", "→", spriteReactor, null);
                ConfigurarFilaVisual(3, "4", "→", spriteReactivoAzul, spriteEntrega);
                break;
        }
    }

    private void ConfigurarFilaVisual(int indice, string numPaso, string operador, Sprite icon1, Sprite icon2)
    {
        if (indice < 0 || indice >= filasIngredientes.Length || filasIngredientes[indice] == null)
            return;

        filasIngredientes[indice].SetActive(true);

        if (textoNumeroPaso[indice] != null)
            textoNumeroPaso[indice].text = numPaso;

        Image img1 = iconoPrincipal[indice];
        Image img2 = iconoSecundario[indice];
        TMP_Text txtOp = textoOperador[indice];

        bool tieneDosIconos = (icon2 != null);

        if (img1 != null)
        {
            img1.sprite = icon1;
            img1.color = Color.white;
            RectTransform rt1 = img1.rectTransform;
            if (tieneDosIconos)
            {
                rt1.anchoredPosition = new Vector2(-18f, 0f);
                rt1.sizeDelta = new Vector2(38f, 38f);
            }
            else
            {
                rt1.anchoredPosition = string.IsNullOrEmpty(operador) ? new Vector2(10f, 0f) : new Vector2(18f, 0f);
                rt1.sizeDelta = new Vector2(44f, 44f);
            }
        }

        if (txtOp != null)
        {
            txtOp.text = operador;
            txtOp.gameObject.SetActive(!string.IsNullOrEmpty(operador));
            txtOp.rectTransform.anchoredPosition = tieneDosIconos
                ? new Vector2(13f, 0f)
                : new Vector2(-16f, 0f);
        }

        if (img2 != null)
        {
            img2.gameObject.SetActive(tieneDosIconos);
            if (tieneDosIconos)
            {
                img2.sprite = icon2;
                img2.color = Color.white;
                img2.rectTransform.anchoredPosition = new Vector2(45f, 0f);
                img2.rectTransform.sizeDelta = new Vector2(38f, 38f);
            }
        }
    }
}