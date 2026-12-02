using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class PrepararSpriteBoton
{
    [MenuItem("Lab & Co/1. Limpiar Fondo de Imagen Seleccionada (Logo o Boton)", false, 10)]
    [MenuItem("Assets/Lab & Co/Limpiar Fondo de Imagen (Logo o Boton)", false, 20)]
    public static void LimpiarFondoImagen()
    {
        Object seleccionado = Selection.activeObject;
        string ruta = AssetDatabase.GetAssetPath(seleccionado);
        if (string.IsNullOrEmpty(ruta))
        {
            EditorUtility.DisplayDialog("Lab & Co", "Selecciona primero la imagen del logo o del botón en la ventana Project.", "Vale");
            return;
        }

        TextureImporter importer = AssetImporter.GetAtPath(ruta) as TextureImporter;
        if (importer == null)
        {
            EditorUtility.DisplayDialog("Lab & Co", "El archivo seleccionado no es una textura válida.", "Vale");
            return;
        }

        bool eraReadable = importer.isReadable;
        TextureImporterCompression compresionPrevia = importer.textureCompression;

        importer.isReadable = true;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();

        Texture2D origen = AssetDatabase.LoadAssetAtPath<Texture2D>(ruta);
        int w = origen.width;
        int h = origen.height;
        Color[] pixeles = origen.GetPixels();

        // Color exterior tomado de la esquina superior izquierda
        Color fondo = pixeles[2 * w + 2];
        bool[] visitado = new bool[w * h];
        Queue<Vector2Int> cola = new Queue<Vector2Int>();

        Vector2Int[] esquinas = {
            new Vector2Int(0, 0),
            new Vector2Int(w - 1, 0),
            new Vector2Int(0, h - 1),
            new Vector2Int(w - 1, h - 1)
        };

        foreach (Vector2Int e in esquinas)
        {
            int idx = e.y * w + e.x;
            visitado[idx] = true;
            cola.Enqueue(e);
        }

        int[] dx = { -1, 1, 0, 0 };
        int[] dy = { 0, 0, -1, 1 };

        while (cola.Count > 0)
        {
            Vector2Int p = cola.Dequeue();
            int idx = p.y * w + p.x;
            pixeles[idx] = Color.clear;

            for (int i = 0; i < 4; i++)
            {
                int nx = p.x + dx[i];
                int ny = p.y + dy[i];
                if (nx < 0 || nx >= w || ny < 0 || ny >= h) continue;

                int nIdx = ny * w + nx;
                if (visitado[nIdx]) continue;

                Color c = pixeles[nIdx];
                float diff = Mathf.Abs(c.r - fondo.r) + Mathf.Abs(c.g - fondo.g) + Mathf.Abs(c.b - fondo.b);
                if (diff < 0.22f)
                {
                    visitado[nIdx] = true;
                    cola.Enqueue(new Vector2Int(nx, ny));
                }
            }
        }

        // Recortar al contorno exacto del gráfico
        int minX = w, minY = h, maxX = 0, maxY = 0;
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                if (pixeles[y * w + x].a > 0.1f)
                {
                    if (x < minX) minX = x;
                    if (x > maxX) maxX = x;
                    if (y < minY) minY = y;
                    if (y > maxY) maxY = y;
                }
            }
        }

        int margen = 6;
        minX = Mathf.Max(0, minX - margen);
        minY = Mathf.Max(0, minY - margen);
        maxX = Mathf.Min(w - 1, maxX + margen);
        maxY = Mathf.Min(h - 1, maxY + margen);

        int cropW = maxX - minX + 1;
        int cropH = maxY - minY + 1;

        Texture2D salida = new Texture2D(cropW, cropH, TextureFormat.RGBA32, false);
        for (int y = 0; y < cropH; y++)
        {
            for (int x = 0; x < cropW; x++)
            {
                salida.SetPixel(x, y, pixeles[(minY + y) * w + (minX + x)]);
            }
        }
        salida.Apply();

        string dir = Path.GetDirectoryName(ruta);
        string nombre = Path.GetFileNameWithoutExtension(ruta) + "_Clean.png";
        string rutaSalida = Path.Combine(dir, nombre).Replace("\\", "/");
        File.WriteAllBytes(rutaSalida, salida.EncodeToPNG());

        importer.isReadable = eraReadable;
        importer.textureCompression = compresionPrevia;
        importer.SaveAndReimport();

        AssetDatabase.Refresh();

        TextureImporter impSalida = AssetImporter.GetAtPath(rutaSalida) as TextureImporter;
        if (impSalida != null)
        {
            impSalida.textureType = TextureImporterType.Sprite;
            impSalida.spriteImportMode = SpriteImportMode.Single;
            impSalida.alphaIsTransparency = true;
            impSalida.spriteBorder = new Vector4(
                Mathf.Round(cropW * 0.16f),
                Mathf.Round(cropH * 0.25f),
                Mathf.Round(cropW * 0.16f),
                Mathf.Round(cropH * 0.20f)
            );
            impSalida.SaveAndReimport();
        }

        Selection.activeObject = AssetDatabase.LoadAssetAtPath<Sprite>(rutaSalida);
        Debug.Log($"[Lab & Co] Sprite limpio guardado en: {rutaSalida}");
    }

    [MenuItem("Lab & Co/2. Arreglar Estilo Menu Principal", false, 11)]
    public static void ArreglarMenuPrincipal()
    {
        Canvas canvas = Object.FindFirstObjectByType<Canvas>();
        if (canvas == null)
        {
            EditorUtility.DisplayDialog("Lab & Co", "Abre primero la escena mainMenu.unity.", "Vale");
            return;
        }

        Undo.RegisterFullObjectHierarchyUndo(canvas.gameObject, "Arreglar Estilo Menu Principal");

        // Buscar sprites limpios en el proyecto
        Sprite spriteBoton = BuscarSpritePorNombre("boton", "_Clean");
        if (spriteBoton == null) spriteBoton = BuscarSpritePorNombre("button", "_Clean");
        if (spriteBoton == null) spriteBoton = BuscarSpritePorNombre("watermarked_img_1610", "_Clean");

        Sprite spriteLogo = BuscarSpritePorNombre("logo", "_Clean");
        if (spriteLogo == null) spriteLogo = BuscarSpritePorNombre("watermarked_img_1263", "_Clean");
        if (spriteLogo == null) spriteLogo = BuscarSpritePorNombre("watermarked_img_9763", "_Clean");

        // 1. Arreglar Fondo (que ocupe el 100% sin recortar la izquierda)
        Transform tFondo = canvas.transform.Find("fondo");
        if (tFondo != null)
        {
            RectTransform rtFondo = tFondo.GetComponent<RectTransform>();
            rtFondo.anchorMin = Vector2.zero;
            rtFondo.anchorMax = Vector2.one;
            rtFondo.pivot = new Vector2(0.5f, 0.5f);
            rtFondo.offsetMin = Vector2.zero;
            rtFondo.offsetMax = Vector2.zero;
            rtFondo.localScale = Vector3.one;

            Image imgFondo = tFondo.GetComponent<Image>();
            if (imgFondo != null)
            {
                imgFondo.color = Color.white;
                imgFondo.preserveAspect = false;
            }
        }

        // 2. Arreglar Título / Logo superior
        Transform tTitulo = canvas.transform.Find("textoTItulo");
        if (tTitulo != null)
        {
            RectTransform rtTitulo = tTitulo.GetComponent<RectTransform>();
            rtTitulo.anchorMin = new Vector2(0.5f, 0.5f);
            rtTitulo.anchorMax = new Vector2(0.5f, 0.5f);
            rtTitulo.pivot = new Vector2(0.5f, 0.5f);
            rtTitulo.anchoredPosition = new Vector2(0f, 195f);

            if (spriteLogo != null)
            {
                TMP_Text tmpViejo = tTitulo.GetComponent<TMP_Text>();
                if (tmpViejo != null) Undo.DestroyObjectImmediate(tmpViejo);

                Image imgLogo = tTitulo.GetComponent<Image>();
                if (imgLogo == null) imgLogo = Undo.AddComponent<Image>(tTitulo.gameObject);

                imgLogo.sprite = spriteLogo;
                imgLogo.color = Color.white;
                imgLogo.preserveAspect = true;
                imgLogo.raycastTarget = false;
                rtTitulo.sizeDelta = new Vector2(560f, 290f);
            }
            else
            {
                rtTitulo.sizeDelta = new Vector2(720f, 130f);
                TMP_Text tmp = tTitulo.GetComponent<TMP_Text>();
                if (tmp != null)
                {
                    tmp.text = "LAB & CO.";
                    tmp.color = new Color(0.30f, 0.95f, 0.35f, 1f);
                    tmp.alignment = TextAlignmentOptions.Center;
                    tmp.enableAutoSizing = true;
                    tmp.fontSizeMin = 48f;
                    tmp.fontSizeMax = 96f;
                    tmp.fontStyle = FontStyles.Bold;
                    AplicarContornoUI(tTitulo.gameObject, 4f);
                }
            }
        }

        // 3. Arreglar cada botón (proporción 9-Slice, color y texto blanco con contorno)
        foreach (Button btn in canvas.GetComponentsInChildren<Button>(true))
        {
            string nombre = btn.name.ToLower();
            RectTransform rt = btn.GetComponent<RectTransform>();
            Image img = btn.GetComponent<Image>();

            if (img != null && spriteBoton != null)
            {
                img.sprite = spriteBoton;
                img.type = Image.Type.Sliced;
                img.fillCenter = true;
                img.pixelsPerUnitMultiplier = 3.2f;
            }

            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1f, 0.96f, 0.78f, 1f);
            cb.selectedColor = new Color(1f, 0.96f, 0.78f, 1f);
            cb.pressedColor = new Color(0.80f, 0.80f, 0.80f, 1f);
            btn.colors = cb;

            float maxFont = 28f;

            if (nombre.Contains("play"))
            {
                ConfigurarRectCentro(rt, new Vector2(0f, -20f), new Vector2(360f, 76f));
                if (img != null) img.color = new Color(0.13f, 0.77f, 0.37f, 1f); // Verde vivo
                maxFont = 34f;
            }
            else if (nombre.Contains("level") || nombre.Contains("nivel"))
            {
                ConfigurarRectCentro(rt, new Vector2(0f, -106f), new Vector2(330f, 64f));
                if (img != null) img.color = new Color(0.17f, 0.77f, 0.66f, 1f); // Turquesa mesa
                maxFont = 25f;
            }
            else if (nombre.Contains("credit"))
            {
                ConfigurarRectCentro(rt, new Vector2(0f, -184f), new Vector2(330f, 64f));
                if (img != null) img.color = new Color(0.23f, 0.51f, 0.96f, 1f); // Azul reactivo
                maxFont = 26f;
            }
            else if (nombre.Contains("exit") || nombre.Contains("salir"))
            {
                rt.anchorMin = new Vector2(1f, 1f);
                rt.anchorMax = new Vector2(1f, 1f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(-102f, -46f);
                rt.sizeDelta = new Vector2(155f, 54f);
                if (img != null) img.color = new Color(0.86f, 0.15f, 0.15f, 1f); // Rojo alarma
                maxFont = 24f;
            }

            TMP_Text txt = btn.GetComponentInChildren<TMP_Text>(true);
            if (txt != null)
            {
                RectTransform rtTxt = txt.rectTransform;
                rtTxt.anchorMin = Vector2.zero;
                rtTxt.anchorMax = Vector2.one;
                rtTxt.offsetMin = new Vector2(22f, 14f);
                rtTxt.offsetMax = new Vector2(-22f, -10f);

                txt.margin = Vector4.zero;
                txt.color = Color.white;
                txt.alignment = TextAlignmentOptions.Center;
                txt.enableAutoSizing = true;
                txt.fontSizeMin = 15f;
                txt.fontSizeMax = maxFont;
                txt.fontStyle = FontStyles.Bold;
                txt.textWrappingMode = TextWrappingModes.NoWrap;
                AplicarContornoUI(txt.gameObject, 2.2f);
            }
        }

        // 4. Ocultar el rectángulo gris vacío que quedaba debajo de CREDITS
        for (int i = 0; i < canvas.transform.childCount; i++)
        {
            Transform hijo = canvas.transform.GetChild(i);
            if (hijo.GetComponent<Button>() != null) continue;
            if (hijo.GetComponentInChildren<TMP_Text>(true) != null) continue;
            if (hijo.GetComponentInChildren<Button>(true) != null) continue;

            Image imgVacia = hijo.GetComponent<Image>();
            RectTransform rtVacia = hijo.GetComponent<RectTransform>();
            if (imgVacia != null && rtVacia != null && hijo.name.ToLower() != "fondo")
            {
                if (rtVacia.anchoredPosition.y < -180f && rtVacia.sizeDelta.y < 140f)
                {
                    hijo.gameObject.SetActive(false);
                }
            }
        }

        EditorSceneManager.MarkSceneDirty(canvas.gameObject.scene);
        Debug.Log("[Lab & Co] ¡Menú principal arreglado! Guarda la escena con Ctrl + S.");
    }

    private static void ConfigurarRectCentro(RectTransform rt, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    private static void AplicarContornoUI(GameObject go, float grosor)
    {
        Outline outline = go.GetComponent<Outline>();
        if (outline == null) outline = Undo.AddComponent<Outline>(go);
        outline.effectColor = new Color(0.06f, 0.08f, 0.11f, 0.95f);
        outline.effectDistance = new Vector2(grosor, -grosor);

        Shadow shadow = go.GetComponent<Shadow>();
        if (shadow == null) shadow = Undo.AddComponent<Shadow>(go);
        shadow.effectColor = new Color(0f, 0f, 0f, 0.75f);
        shadow.effectDistance = new Vector2(0f, -3f);
    }

    private static Sprite BuscarSpritePorNombre(string contiene1, string contiene2)
    {
        string[] guids = AssetDatabase.FindAssets("t:Sprite");
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            string file = Path.GetFileNameWithoutExtension(path).ToLower();
            if (file.Contains(contiene1) && file.Contains(contiene2))
            {
                return AssetDatabase.LoadAssetAtPath<Sprite>(path);
            }
        }
        return null;
    }
}