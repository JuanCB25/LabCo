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
        string baseName = Path.GetFileNameWithoutExtension(ruta);
        string nombre = baseName + "_Clean.png";
        string rutaSalida = Path.Combine(dir, nombre).Replace("\\", "/");
        File.WriteAllBytes(rutaSalida, salida.EncodeToPNG());

        importer.isReadable = eraReadable;
        importer.textureCompression = compresionPrevia;
        importer.SaveAndReimport();

        AssetDatabase.Refresh();

        bool esBoton = baseName.ToLower().Contains("boton") || baseName.ToLower().Contains("button");
        TextureImporter impSalida = AssetImporter.GetAtPath(rutaSalida) as TextureImporter;
        if (impSalida != null)
        {
            impSalida.textureType = TextureImporterType.Sprite;
            impSalida.spriteImportMode = SpriteImportMode.Single;
            impSalida.alphaIsTransparency = true;
            impSalida.spriteBorder = esBoton
                ? new Vector4(Mathf.Round(cropW * 0.14f), Mathf.Round(cropH * 0.25f), Mathf.Round(cropW * 0.14f), Mathf.Round(cropH * 0.13f))
                : Vector4.zero;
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

        Sprite spriteLogo = BuscarSpritePorNombre("logo", "_clean");
        if (spriteLogo != null)
        {
            string rutaLogo = AssetDatabase.GetAssetPath(spriteLogo);
            TextureImporter impLogo = AssetImporter.GetAtPath(rutaLogo) as TextureImporter;
            if (impLogo != null && impLogo.spriteBorder != Vector4.zero)
            {
                impLogo.spriteBorder = Vector4.zero;
                impLogo.SaveAndReimport();
                spriteLogo = AssetDatabase.LoadAssetAtPath<Sprite>(rutaLogo);
            }
        }

        Sprite spriteBoton = ObtenerSpriteBotonCalibrado();
        TMP_FontAsset fuenteLabCo = BuscarFuenteLabCo();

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

        Transform tDuplicado = canvas.transform.Find("ImagenLogo");
        if (tDuplicado != null)
        {
            Undo.DestroyObjectImmediate(tDuplicado.gameObject);
        }

        Transform tTitulo = canvas.transform.Find("textoTItulo");
        if (tTitulo != null)
        {
            RectTransform rtTitulo = tTitulo.GetComponent<RectTransform>();
            rtTitulo.anchorMin = new Vector2(0.5f, 0.5f);
            rtTitulo.anchorMax = new Vector2(0.5f, 0.5f);
            rtTitulo.pivot = new Vector2(0.5f, 0.5f);
            rtTitulo.anchoredPosition = new Vector2(0f, 235f);
            rtTitulo.localScale = Vector3.one;

            if (spriteLogo != null)
            {
                TMP_Text tmpViejo = tTitulo.GetComponent<TMP_Text>();
                if (tmpViejo != null) Undo.DestroyObjectImmediate(tmpViejo);

                Image imgLogo = tTitulo.GetComponent<Image>();
                if (imgLogo == null) imgLogo = Undo.AddComponent<Image>(tTitulo.gameObject);

                imgLogo.sprite = spriteLogo;
                imgLogo.type = Image.Type.Simple;
                imgLogo.color = Color.white;
                imgLogo.preserveAspect = true;
                imgLogo.raycastTarget = false;
                rtTitulo.sizeDelta = new Vector2(680f, 320f);
            }
        }

        foreach (Button btn in canvas.GetComponentsInChildren<Button>(true))
        {
            string nombre = btn.name.ToLower();
            RectTransform rt = btn.GetComponent<RectTransform>();

            if (nombre.Contains("play"))
            {
                ConfigurarRectCentro(rt, new Vector2(0f, -35f), new Vector2(380f, 84f));
                EstilizarBotonLabCo(btn, spriteBoton, fuenteLabCo, new Color(0.13f, 0.77f, 0.37f, 1f), 34f);
            }
            else if (nombre.Contains("level") || nombre.Contains("nivel"))
            {
                ConfigurarRectCentro(rt, new Vector2(0f, -126f), new Vector2(360f, 72f));
                EstilizarBotonLabCo(btn, spriteBoton, fuenteLabCo, new Color(0.17f, 0.77f, 0.66f, 1f), 23f);
            }
            else if (nombre.Contains("credit"))
            {
                ConfigurarRectCentro(rt, new Vector2(0f, -208f), new Vector2(360f, 72f));
                EstilizarBotonLabCo(btn, spriteBoton, fuenteLabCo, new Color(0.23f, 0.51f, 0.96f, 1f), 24f);
            }
            else if (nombre.Contains("exit") || nombre.Contains("salir"))
            {
                rt.anchorMin = new Vector2(1f, 1f);
                rt.anchorMax = new Vector2(1f, 1f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(-106f, -48f);
                rt.sizeDelta = new Vector2(170f, 60f);
                EstilizarBotonLabCo(btn, spriteBoton, fuenteLabCo, new Color(0.86f, 0.15f, 0.15f, 1f), 22f);
            }
        }

        Transform tCredenciales = canvas.transform.Find("Panel_credenciales");
        if (tCredenciales != null)
        {
            RectTransform rtCred = tCredenciales.GetComponent<RectTransform>();
            rtCred.localScale = Vector3.one;
            ConfigurarRectCentro(rtCred, new Vector2(0f, -320f), new Vector2(640f, 64f));

            Image imgCred = tCredenciales.GetComponent<Image>();
            if (imgCred != null)
            {
                imgCred.sprite = null;
                imgCred.color = new Color(0.07f, 0.09f, 0.14f, 0.92f);
            }

            TMP_Text txtNombres = tCredenciales.GetComponentInChildren<TMP_Text>(true);
            if (txtNombres != null)
            {
                if (fuenteLabCo != null) txtNombres.font = fuenteLabCo;
                RectTransform rtNom = txtNombres.rectTransform;
                rtNom.localScale = Vector3.one;
                rtNom.anchorMin = Vector2.zero;
                rtNom.anchorMax = Vector2.one;
                rtNom.offsetMin = new Vector2(20f, 8f);
                rtNom.offsetMax = new Vector2(-20f, -8f);

                txtNombres.color = Color.white;
                txtNombres.alignment = TextAlignmentOptions.Center;
                txtNombres.enableAutoSizing = true;
                txtNombres.fontSizeMin = 16f;
                txtNombres.fontSizeMax = 26f;
            }
        }

        Transform tSplash = canvas.transform.Find("SplashPanel");
        if (tSplash != null)
        {
            RectTransform rtSplash = tSplash.GetComponent<RectTransform>();
            rtSplash.anchorMin = Vector2.zero;
            rtSplash.anchorMax = Vector2.one;
            rtSplash.pivot = new Vector2(0.5f, 0.5f);
            rtSplash.offsetMin = new Vector2(-20f, -20f);
            rtSplash.offsetMax = new Vector2(20f, 20f);

            Image imgSplash = tSplash.GetComponent<Image>();
            if (imgSplash != null)
            {
                imgSplash.sprite = null;
                imgSplash.color = new Color(0.035f, 0.043f, 0.102f, 1f);
            }

            Transform tSplashLogo = tSplash.Find("Logo");
            if (tSplashLogo != null)
            {
                RectTransform rtSplashLogo = tSplashLogo.GetComponent<RectTransform>();
                rtSplashLogo.anchorMin = new Vector2(0.5f, 0.5f);
                rtSplashLogo.anchorMax = new Vector2(0.5f, 0.5f);
                rtSplashLogo.anchoredPosition = Vector2.zero;
                rtSplashLogo.sizeDelta = new Vector2(1150f, 640f);
            }
        }

        EditorSceneManager.MarkSceneDirty(canvas.gameObject.scene);
        AssetDatabase.SaveAssets();
        Debug.Log("[Lab & Co] ¡Menú principal actualizado!");
    }

    [MenuItem("Lab & Co/3. Arreglar Estilo Pausa y Game Over (Nivel Actual)", false, 12)]
    public static void ArreglarPausaYGameOver()
    {
        MenuPausa menuPausa = Object.FindFirstObjectByType<MenuPausa>();
        GameOverManager gameOver = Object.FindFirstObjectByType<GameOverManager>();

        if (menuPausa == null && gameOver == null)
        {
            EditorUtility.DisplayDialog("Lab & Co", "Abre primero una escena de nivel (Level01_Sotano o Level02_Sotano).", "Vale");
            return;
        }

        Sprite spriteBoton = ObtenerSpriteBotonCalibrado();
        TMP_FontAsset fuenteLabCo = BuscarFuenteLabCo();

        // --- 1. ESTILIZAR MENÚ DE PAUSA Y CONTROLES ---
        Transform tPausePanel = menuPausa != null
            ? EncontrarTransformEnCanvas("PausePanel")
            : null;

        if (tPausePanel != null)
        {
            Undo.RegisterFullObjectHierarchyUndo(tPausePanel.gameObject, "Estilizar PausePanel");

            // Fondo general oscuro sin borde transparente
            RectTransform rtPause = tPausePanel.GetComponent<RectTransform>();
            rtPause.anchorMin = Vector2.zero;
            rtPause.anchorMax = Vector2.one;
            rtPause.offsetMin = new Vector2(-12f, -12f);
            rtPause.offsetMax = new Vector2(12f, 12f);

            Image imgPause = tPausePanel.GetComponent<Image>();
            if (imgPause != null)
            {
                imgPause.sprite = null;
                imgPause.color = new Color(0.04f, 0.055f, 0.09f, 0.90f);
            }

            // Tarjeta central de BotonesPausa
            Transform tBotonesPausa = tPausePanel.Find("BotonesPausa");
            if (tBotonesPausa != null)
            {
                RectTransform rtBox = tBotonesPausa.GetComponent<RectTransform>();
                ConfigurarRectCentro(rtBox, Vector2.zero, new Vector2(520f, 520f));

                Image imgCard = tBotonesPausa.GetComponent<Image>();
                if (imgCard == null) imgCard = Undo.AddComponent<Image>(tBotonesPausa.gameObject);
                imgCard.sprite = null;
                imgCard.color = new Color(0.08f, 0.11f, 0.17f, 0.96f);

                // Título PAUSA
                for (int i = 0; i < tBotonesPausa.childCount; i++)
                {
                    Transform hijo = tBotonesPausa.GetChild(i);
                    if (hijo.GetComponent<Button>() != null) continue;

                    TMP_Text txtTitulo = hijo.GetComponent<TMP_Text>();
                    if (txtTitulo != null)
                    {
                        if (fuenteLabCo != null) txtTitulo.font = fuenteLabCo;
                        ConfigurarRectCentro(txtTitulo.rectTransform, new Vector2(0f, 190f), new Vector2(440f, 70f));
                        txtTitulo.text = "PAUSA";
                        txtTitulo.color = new Color(0.98f, 0.80f, 0.08f, 1f); // Amarillo precaución
                        txtTitulo.alignment = TextAlignmentOptions.Center;
                        txtTitulo.enableAutoSizing = true;
                        txtTitulo.fontSizeMin = 32f;
                        txtTitulo.fontSizeMax = 56f;
                        txtTitulo.fontStyle = FontStyles.Bold;
                        AsegurarSombraTexto(txtTitulo.gameObject);
                    }
                }

                // Botones de Pausa
                foreach (Button btn in tBotonesPausa.GetComponentsInChildren<Button>(true))
                {
                    string n = btn.name.ToLower();
                    RectTransform rtBtn = btn.GetComponent<RectTransform>();

                    if (n.Contains("reanudar"))
                    {
                        ConfigurarRectCentro(rtBtn, new Vector2(0f, 85f), new Vector2(340f, 70f));
                        EstilizarBotonLabCo(btn, spriteBoton, fuenteLabCo, new Color(0.13f, 0.77f, 0.37f, 1f), 26f);
                    }
                    else if (n.Contains("control"))
                    {
                        ConfigurarRectCentro(rtBtn, new Vector2(0f, 2f), new Vector2(340f, 70f));
                        EstilizarBotonLabCo(btn, spriteBoton, fuenteLabCo, new Color(0.23f, 0.51f, 0.96f, 1f), 26f);
                    }
                    else if (n.Contains("reiniciar"))
                    {
                        ConfigurarRectCentro(rtBtn, new Vector2(0f, -81f), new Vector2(340f, 70f));
                        EstilizarBotonLabCo(btn, spriteBoton, fuenteLabCo, new Color(0.17f, 0.77f, 0.66f, 1f), 26f);
                    }
                    else if (n.Contains("menu"))
                    {
                        ConfigurarRectCentro(rtBtn, new Vector2(0f, -164f), new Vector2(340f, 70f));
                        EstilizarBotonLabCo(btn, spriteBoton, fuenteLabCo, new Color(0.86f, 0.15f, 0.15f, 1f), 24f);
                    }
                }
            }

            // Subpanel de Controles
            Transform tControles = tPausePanel.Find("PanelControles");
            if (tControles != null)
            {
                RectTransform rtCtrl = tControles.GetComponent<RectTransform>();
                ConfigurarRectCentro(rtCtrl, Vector2.zero, new Vector2(960f, 560f));

                Image imgCtrl = tControles.GetComponent<Image>();
                if (imgCtrl == null) imgCtrl = Undo.AddComponent<Image>(tControles.gameObject);
                imgCtrl.sprite = null;
                imgCtrl.color = new Color(0.08f, 0.11f, 0.17f, 0.97f);

                Transform tResumen = tControles.Find("ResumenControles");
                if (tResumen != null)
                {
                    TMP_Text txtResumen = tResumen.GetComponent<TMP_Text>();
                    if (txtResumen != null)
                    {
                        if (fuenteLabCo != null) txtResumen.font = fuenteLabCo;
                        ConfigurarRectCentro(txtResumen.rectTransform, new Vector2(0f, 45f), new Vector2(880f, 390f));
                        txtResumen.margin = Vector4.zero;
                        txtResumen.alignment = TextAlignmentOptions.Center;
                        txtResumen.enableAutoSizing = true;
                        txtResumen.fontSizeMin = 16f;
                        txtResumen.fontSizeMax = 24f;
                        AsegurarSombraTexto(txtResumen.gameObject);
                    }
                }

                Button btnVolver = tControles.GetComponentInChildren<Button>(true);
                if (btnVolver != null)
                {
                    ConfigurarRectCentro(btnVolver.GetComponent<RectTransform>(), new Vector2(0f, -215f), new Vector2(320f, 68f));
                    EstilizarBotonLabCo(btnVolver, spriteBoton, fuenteLabCo, new Color(0.17f, 0.77f, 0.66f, 1f), 26f);
                }
            }
        }

        // --- 2. ESTILIZAR PANTALLA DE GAME OVER / NIVEL SUPERADO ---
        Transform tGameOver = EncontrarTransformEnCanvas("GameOverPanel");
        if (tGameOver != null)
        {
            Undo.RegisterFullObjectHierarchyUndo(tGameOver.gameObject, "Estilizar GameOverPanel");

            RectTransform rtGO = tGameOver.GetComponent<RectTransform>();
            rtGO.anchorMin = Vector2.zero;
            rtGO.anchorMax = Vector2.one;
            rtGO.offsetMin = new Vector2(-12f, -12f);
            rtGO.offsetMax = new Vector2(12f, 12f);

            Image imgGO = tGameOver.GetComponent<Image>();
            if (imgGO != null)
            {
                imgGO.sprite = null;
                imgGO.color = new Color(0.04f, 0.055f, 0.09f, 0.90f);
            }

            // Crear tarjeta contenedor detrás de los elementos si no existe
            Transform tMarco = tGameOver.Find("MarcoModalFinal");
            if (tMarco == null)
            {
                GameObject goMarco = new GameObject("MarcoModalFinal", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                Undo.RegisterCreatedObjectUndo(goMarco, "Crear MarcoModalFinal");
                goMarco.transform.SetParent(tGameOver, false);
                goMarco.transform.SetAsFirstSibling();
                tMarco = goMarco.transform;
            }

            ConfigurarRectCentro(tMarco.GetComponent<RectTransform>(), Vector2.zero, new Vector2(820f, 540f));
            Image imgMarco = tMarco.GetComponent<Image>();
            imgMarco.sprite = null;
            imgMarco.color = new Color(0.08f, 0.11f, 0.17f, 0.97f);
            imgMarco.raycastTarget = false;

            // Título GAME OVER / ¡NIVEL SUPERADO!
            Transform tTitle = tGameOver.Find("TitleText");
            if (tTitle != null)
            {
                TMP_Text txtTitle = tTitle.GetComponent<TMP_Text>();
                if (txtTitle != null)
                {
                    if (fuenteLabCo != null) txtTitle.font = fuenteLabCo;
                    ConfigurarRectCentro(txtTitle.rectTransform, new Vector2(0f, 175f), new Vector2(760f, 95f));
                    txtTitle.margin = Vector4.zero;
                    txtTitle.alignment = TextAlignmentOptions.Center;
                    txtTitle.enableAutoSizing = true;
                    txtTitle.fontSizeMin = 36f;
                    txtTitle.fontSizeMax = 66f;
                    txtTitle.fontStyle = FontStyles.Bold;
                    AsegurarSombraTexto(txtTitle.gameObject);
                }
            }

            // Mensajes descriptivos
            string[] nombresMensajes = { "GameOverMessage", "MessageText", "LevelCompleteMessage" };
            foreach (string nm in nombresMensajes)
            {
                Transform tMsg = tGameOver.Find(nm);
                if (tMsg == null) continue;

                TMP_Text txtMsg = tMsg.GetComponent<TMP_Text>();
                if (txtMsg != null)
                {
                    if (fuenteLabCo != null) txtMsg.font = fuenteLabCo;
                    ConfigurarRectCentro(txtMsg.rectTransform, new Vector2(0f, 82f), new Vector2(740f, 80f));
                    txtMsg.margin = Vector4.zero;
                    txtMsg.color = new Color(0.92f, 0.95f, 1f, 1f);
                    txtMsg.alignment = TextAlignmentOptions.Center;
                    txtMsg.enableAutoSizing = true;
                    txtMsg.fontSizeMin = 18f;
                    txtMsg.fontSizeMax = 28f;
                    AsegurarSombraTexto(txtMsg.gameObject);
                }
            }

            // Botones finales
            foreach (Button btn in tGameOver.GetComponentsInChildren<Button>(true))
            {
                string n = btn.name.ToLower();
                RectTransform rtBtn = btn.GetComponent<RectTransform>();

                if (n.Contains("continue") || n.Contains("continuar"))
                {
                    ConfigurarRectCentro(rtBtn, new Vector2(0f, -12f), new Vector2(350f, 72f));
                    EstilizarBotonLabCo(btn, spriteBoton, fuenteLabCo, new Color(0.13f, 0.77f, 0.37f, 1f), 26f);
                }
                else if (n.Contains("retry") || n.Contains("reintentar"))
                {
                    ConfigurarRectCentro(rtBtn, new Vector2(0f, -94f), new Vector2(350f, 72f));
                    EstilizarBotonLabCo(btn, spriteBoton, fuenteLabCo, new Color(0.17f, 0.77f, 0.66f, 1f), 26f);
                }
                else if (n.Contains("menu"))
                {
                    ConfigurarRectCentro(rtBtn, new Vector2(0f, -176f), new Vector2(350f, 72f));
                    EstilizarBotonLabCo(btn, spriteBoton, fuenteLabCo, new Color(0.86f, 0.15f, 0.15f, 1f), 24f);
                }
            }
        }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        Debug.Log("[Lab & Co] ¡Menú de Pausa y Game Over estilizados con éxito! Guarda la escena con Ctrl + S.");
    }

    private static void EstilizarBotonLabCo(Button btn, Sprite spriteBoton, TMP_FontAsset fuente, Color colorInterior, float maxFont)
    {
        Image img = btn.GetComponent<Image>();
        if (img != null && spriteBoton != null)
        {
            img.sprite = spriteBoton;
            img.type = Image.Type.Sliced;
            img.fillCenter = true;
            img.pixelsPerUnitMultiplier = 6.5f;
            img.color = colorInterior;
        }

        ColorBlock cb = btn.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(1f, 0.96f, 0.78f, 1f);
        cb.selectedColor = new Color(1f, 0.96f, 0.78f, 1f);
        cb.pressedColor = new Color(0.80f, 0.80f, 0.80f, 1f);
        btn.colors = cb;

        TMP_Text txt = btn.GetComponentInChildren<TMP_Text>(true);
        if (txt != null)
        {
            Outline viejoOutline = txt.GetComponent<Outline>();
            if (viejoOutline != null) Undo.DestroyObjectImmediate(viejoOutline);

            if (fuente != null) txt.font = fuente;

            if (txt.fontSharedMaterial != null)
            {
                Undo.RecordObject(txt.fontSharedMaterial, "Color Blanco Fuente Boton");
                txt.fontSharedMaterial.SetColor("_FaceColor", Color.white);
                txt.fontSharedMaterial.SetColor("_OutlineColor", new Color(0.05f, 0.07f, 0.10f, 1f));
                txt.fontSharedMaterial.SetFloat("_OutlineWidth", 0.20f);
                EditorUtility.SetDirty(txt.fontSharedMaterial);
            }

            RectTransform rtTxt = txt.rectTransform;
            rtTxt.anchorMin = Vector2.zero;
            rtTxt.anchorMax = Vector2.one;
            rtTxt.offsetMin = new Vector2(24f, 21f);
            rtTxt.offsetMax = new Vector2(-24f, -12f);

            txt.margin = Vector4.zero;
            txt.color = Color.white;
            txt.alignment = TextAlignmentOptions.Center;
            txt.verticalAlignment = VerticalAlignmentOptions.Middle;
            txt.enableAutoSizing = true;
            txt.fontSizeMin = 12f;
            txt.fontSizeMax = maxFont;
            txt.fontStyle = FontStyles.Bold;
            txt.textWrappingMode = TextWrappingModes.NoWrap;

            AsegurarSombraTexto(txt.gameObject);
        }
    }

    private static void AsegurarSombraTexto(GameObject go)
    {
        Shadow sombra = go.GetComponent<Shadow>();
        if (sombra == null) sombra = Undo.AddComponent<Shadow>(go);
        sombra.effectColor = new Color(0.05f, 0.07f, 0.10f, 0.90f);
        sombra.effectDistance = new Vector2(1.5f, -1.5f);
    }

    private static Sprite ObtenerSpriteBotonCalibrado()
    {
        Sprite spriteBoton = BuscarSpritePorNombre("boton", "_clean");
        if (spriteBoton == null) spriteBoton = BuscarSpritePorNombre("button", "_clean");

        if (spriteBoton != null && spriteBoton.texture != null)
        {
            string rutaBoton = AssetDatabase.GetAssetPath(spriteBoton);
            TextureImporter impBoton = AssetImporter.GetAtPath(rutaBoton) as TextureImporter;
            if (impBoton != null)
            {
                float w = spriteBoton.texture.width;
                float h = spriteBoton.texture.height;
                Vector4 bordeExacto = new Vector4(
                    Mathf.Round(w * 0.14f),
                    Mathf.Round(h * 0.25f),
                    Mathf.Round(w * 0.14f),
                    Mathf.Round(h * 0.13f)
                );
                if (impBoton.spriteBorder != bordeExacto)
                {
                    impBoton.spriteBorder = bordeExacto;
                    impBoton.SaveAndReimport();
                    spriteBoton = AssetDatabase.LoadAssetAtPath<Sprite>(rutaBoton);
                }
            }
        }
        return spriteBoton;
    }

    private static TMP_FontAsset BuscarFuenteLabCo()
    {
        string[] fontGuids = AssetDatabase.FindAssets("Lab_Co t:TMP_FontAsset");
        foreach (string guid in fontGuids)
        {
            string fontPath = AssetDatabase.GUIDToAssetPath(guid);
            TMP_FontAsset fontAsset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(fontPath);
            if (fontAsset != null) return fontAsset;
        }
        return null;
    }

    private static Transform EncontrarTransformEnCanvas(string nombre)
    {
        foreach (Canvas c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            Transform t = c.transform.Find(nombre);
            if (t != null) return t;
        }
        return null;
    }

    private static void ConfigurarRectCentro(RectTransform rt, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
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

    [MenuItem("Lab & Co/4. Asignar Iconos al HUD de Recetas (Nivel Actual)", false, 13)]
    public static void AsignarIconosHUDRecetas()
    {
        RecipeHUDController hud = Object.FindFirstObjectByType<RecipeHUDController>();
        if (hud == null)
        {
            EditorUtility.DisplayDialog("Lab & Co", "No se encontró RecipeHUDController en la escena actual.", "Vale");
            return;
        }

        Undo.RecordObject(hud, "Asignar Iconos HUD Recetas");
        SerializedObject so = new SerializedObject(hud);

        so.FindProperty("spriteMatraz").objectReferenceValue = BuscarSpritePorNombre("icon_matraz", "_clean");
        so.FindProperty("spriteReactivoVerde").objectReferenceValue = BuscarSpritePorNombre("icon_reactivoverde", "_clean");
        so.FindProperty("spriteReactivoAzul").objectReferenceValue = BuscarSpritePorNombre("icon_reactivoazul", "_clean");
        so.FindProperty("spriteReactor").objectReferenceValue = BuscarSpritePorNombre("icon_reactor", "_clean");
        so.FindProperty("spriteEntrega").objectReferenceValue = BuscarSpritePorNombre("icon_entrega", "_clean");

        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(hud);
        EditorSceneManager.MarkSceneDirty(hud.gameObject.scene);
        Debug.Log("[Lab & Co] ¡Los 5 iconos visuales se han asignado al HUD de Recetas! Guarda con Ctrl + S.");
    }
    [MenuItem("Lab & Co/5. Crear Marcador LED en Pared (Nivel Actual)", false, 14)]
    public static void CrearMarcadorPared()
    {
        OrderManager orderManager = Object.FindFirstObjectByType<OrderManager>();
        if (orderManager == null)
        {
            EditorUtility.DisplayDialog("Lab & Co", "Abre primero una escena de nivel (Level01_Sotano o Level02_Sotano).", "Vale");
            return;
        }

        GameObject existente = GameObject.Find("MarcadorPared");
        if (existente != null)
        {
            Undo.DestroyObjectImmediate(existente);
        }

        TMP_FontAsset fuenteLabCo = BuscarFuenteLabCo();

        // Raíz montada en la pared derecha (x=9.68), justo encima/detrás de la caja de entrega
        GameObject raiz = new GameObject("MarcadorPared");
        Undo.RegisterCreatedObjectUndo(raiz, "Crear MarcadorPared");
        raiz.transform.position = new Vector3(9.66f, 5.15f, -4.35f);
        raiz.transform.rotation = Quaternion.Euler(0f, 90f, 0f);

        // 1. Carcasa metálica exterior
        GameObject carcasa = GameObject.CreatePrimitive(PrimitiveType.Cube);
        carcasa.name = "CarcasaMonitor";
        carcasa.transform.SetParent(raiz.transform, false);
        carcasa.transform.localPosition = Vector3.zero;
        carcasa.transform.localScale = new Vector3(3.4f, 1.85f, 0.16f);
        Object.DestroyImmediate(carcasa.GetComponent<Collider>());
        PintarCuboEditor(carcasa, new Color(0.11f, 0.14f, 0.20f, 1f));

        // 2. Marco LED luminoso
        GameObject marco = GameObject.CreatePrimitive(PrimitiveType.Cube);
        marco.name = "MarcoLED";
        marco.transform.SetParent(raiz.transform, false);
        marco.transform.localPosition = new Vector3(0f, 0f, -0.04f);
        marco.transform.localScale = new Vector3(3.24f, 1.69f, 0.12f);
        Object.DestroyImmediate(marco.GetComponent<Collider>());
        PintarCuboEditor(marco, new Color(0f, 0.83f, 1f, 1f));

        // 3. Pantalla interior oscura
        GameObject pantalla = GameObject.CreatePrimitive(PrimitiveType.Cube);
        pantalla.name = "PantallaFondo";
        pantalla.transform.SetParent(raiz.transform, false);
        pantalla.transform.localPosition = new Vector3(0f, 0f, -0.07f);
        pantalla.transform.localScale = new Vector3(3.08f, 1.53f, 0.10f);
        Object.DestroyImmediate(pantalla.GetComponent<Collider>());
        PintarCuboEditor(pantalla, new Color(0.05f, 0.07f, 0.11f, 1f));

        // 4. Carril oscuro de la barra de progreso
        GameObject fondoBarra = GameObject.CreatePrimitive(PrimitiveType.Cube);
        fondoBarra.name = "FondoBarraProgreso";
        fondoBarra.transform.SetParent(raiz.transform, false);
        fondoBarra.transform.localPosition = new Vector3(0f, -0.18f, -0.10f);
        fondoBarra.transform.localScale = new Vector3(2.70f, 0.18f, 0.06f);
        Object.DestroyImmediate(fondoBarra.GetComponent<Collider>());
        PintarCuboEditor(fondoBarra, new Color(0.14f, 0.19f, 0.28f, 1f));

        // 5. Pivote izquierdo + relleno luminoso de la barra de progreso
        GameObject pivoteBarra = new GameObject("PivoteBarraProgreso");
        pivoteBarra.transform.SetParent(raiz.transform, false);
        pivoteBarra.transform.localPosition = new Vector3(-1.33f, -0.18f, -0.12f);
        pivoteBarra.transform.localScale = new Vector3(0.001f, 1f, 1f);

        GameObject rellenoBarra = GameObject.CreatePrimitive(PrimitiveType.Cube);
        rellenoBarra.name = "RellenoBarraProgreso";
        rellenoBarra.transform.SetParent(pivoteBarra.transform, false);
        rellenoBarra.transform.localPosition = new Vector3(1.33f, 0f, 0f);
        rellenoBarra.transform.localScale = new Vector3(2.66f, 0.14f, 0.06f);
        Object.DestroyImmediate(rellenoBarra.GetComponent<Collider>());
        PintarCuboEditor(rellenoBarra, new Color(0f, 0.83f, 1f, 1f));

        // 6. Texto 3D principal (Puntos / Objetivo)
        TextMeshPro tmpPuntos = CrearTexto3DMonitor(
            raiz.transform, "TextoPuntos", "0 / 200 PTS",
            new Vector3(0f, 0.34f, -0.14f), new Vector2(2.9f, 0.75f), 4.6f, fuenteLabCo
        );

        // 7. Texto 3D secundario (Racha / Demanda Urgente)
        TextMeshPro tmpEstado = CrearTexto3DMonitor(
            raiz.transform, "TextoEstado", "RACHA: 0 (+0 PTS)",
            new Vector3(0f, -0.52f, -0.14f), new Vector2(2.9f, 0.45f), 2.3f, fuenteLabCo
        );

        // 8. Conectar componente MarcadorPared
        MarcadorPared marcador = raiz.AddComponent<MarcadorPared>();
        SerializedObject so = new SerializedObject(marcador);
        so.FindProperty("textoPuntos").objectReferenceValue = tmpPuntos;
        so.FindProperty("textoEstado").objectReferenceValue = tmpEstado;
        so.FindProperty("pivoteBarraProgreso").objectReferenceValue = pivoteBarra.transform;
        so.FindProperty("rendererMarco").objectReferenceValue = marco.GetComponent<MeshRenderer>();
        so.FindProperty("rendererBarra").objectReferenceValue = rellenoBarra.GetComponent<MeshRenderer>();
        so.ApplyModifiedProperties();

        Selection.activeGameObject = raiz;
        EditorSceneManager.MarkSceneDirty(raiz.scene);
        Debug.Log("[Lab & Co] ¡Marcador LED creado en la pared junto a la caja de entrega! Guarda con Ctrl + S.");
    }

    private static TextMeshPro CrearTexto3DMonitor(Transform padre, string nombre, string textoInicial, Vector3 posLocal, Vector2 tamano, float fontSize, TMP_FontAsset fuente)
    {
        GameObject go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        go.transform.localPosition = posLocal;
        go.transform.localRotation = Quaternion.identity;

        TextMeshPro tmp = go.AddComponent<TextMeshPro>();
        if (fuente != null) tmp.font = fuente;
        tmp.text = textoInicial;
        tmp.fontSize = fontSize;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;

        RectTransform rt = tmp.GetComponent<RectTransform>();
        rt.sizeDelta = tamano;

        return tmp;
    }

    private static void PintarCuboEditor(GameObject cubo, Color color)
    {
        MeshRenderer mr = cubo.GetComponent<MeshRenderer>();
        if (mr == null) return;
        Material mat = new Material(mr.sharedMaterial);
        mat.SetColor("_BaseColor", color);
        mr.sharedMaterial = mat;
    }

    [MenuItem("Lab & Co/6. Crear y Conectar AudioManager", false, 15)]
    public static void CrearYConectarAudioManager()
    {
        AudioManager manager = Object.FindFirstObjectByType<AudioManager>();
        if (manager == null)
        {
            GameObject go = new GameObject("AudioManager");
            Undo.RegisterCreatedObjectUndo(go, "Crear AudioManager");
            manager = go.AddComponent<AudioManager>();
        }

        Undo.RecordObject(manager, "Asignar Clips AudioManager");
        SerializedObject so = new SerializedObject(manager);

        so.FindProperty("bgmMenu").objectReferenceValue = BuscarAudioClip("bgm_menu");
        so.FindProperty("bgmGameplay").objectReferenceValue = BuscarAudioClip("bgm_gameplay");
        so.FindProperty("sfxCoger").objectReferenceValue = BuscarAudioClip("sfx_coger");
        so.FindProperty("sfxSoltar").objectReferenceValue = BuscarAudioClip("sfx_soltar");
        so.FindProperty("sfxLanzar").objectReferenceValue = BuscarAudioClip("sfx_lanzar");
        so.FindProperty("sfxDispensador").objectReferenceValue = BuscarAudioClip("sfx_dispensador");
        so.FindProperty("sfxBasura").objectReferenceValue = BuscarAudioClip("sfx_basura");
        so.FindProperty("sfxVerterReactivo").objectReferenceValue = BuscarAudioClip("sfx_verter_reactivo");
        so.FindProperty("sfxReactorInicio").objectReferenceValue = BuscarAudioClip("sfx_reactor_inicio");
        so.FindProperty("sfxReactorBurbujeo").objectReferenceValue = BuscarAudioClip("sfx_reactor_burbujeo");
        so.FindProperty("sfxReactorListo").objectReferenceValue = BuscarAudioClip("sfx_reactor_listo");
        so.FindProperty("sfxReactorPeligro").objectReferenceValue = BuscarAudioClip("sfx_reactor_peligro");
        so.FindProperty("sfxQuemado").objectReferenceValue = BuscarAudioClip("sfx_quemado");
        so.FindProperty("sfxEntregaOk").objectReferenceValue = BuscarAudioClip("sfx_entrega_ok");
        so.FindProperty("sfxEntregaError").objectReferenceValue = BuscarAudioClip("sfx_entrega_error");
        so.FindProperty("sfxDemandaUrgente").objectReferenceValue = BuscarAudioClip("sfx_demanda_urgente");
        so.FindProperty("sfxRelojTic").objectReferenceValue = BuscarAudioClip("sfx_reloj_tic");
        so.FindProperty("sfxUiClic").objectReferenceValue = BuscarAudioClip("sfx_ui_clic");
        so.FindProperty("sfxNivelCompletado").objectReferenceValue = BuscarAudioClip("sfx_nivel_completado");
        so.FindProperty("sfxGameOver").objectReferenceValue = BuscarAudioClip("sfx_game_over");

        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(manager);
        EditorSceneManager.MarkSceneDirty(manager.gameObject.scene);
        Debug.Log("[Lab & Co] ¡Los 20 clips de audio se han conectado al AudioManager! Guarda la escena con Ctrl + S.");
    }

    private static AudioClip BuscarAudioClip(string nombreArchivo)
    {
        string[] guids = AssetDatabase.FindAssets($"{nombreArchivo} t:AudioClip");
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (Path.GetFileNameWithoutExtension(path).Equals(nombreArchivo, System.StringComparison.OrdinalIgnoreCase))
            {
                return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            }
        }
        return null;
    }

    [MenuItem("Lab & Co/7. Crear Panel Ajustes Audio (Menu Principal)", false, 16)]
    public static void CrearPanelAjustesMenuPrincipal()
    {
        MenuController menu = Object.FindFirstObjectByType<MenuController>();
        Canvas canvas = Object.FindFirstObjectByType<Canvas>();
        if (menu == null || canvas == null)
        {
            EditorUtility.DisplayDialog("Lab & Co", "Abre primero la escena mainMenu.unity.", "Vale");
            return;
        }

        Sprite spriteBoton = ObtenerSpriteBotonCalibrado();
        TMP_FontAsset fuente = BuscarFuenteLabCo();

        // 1. Botón AJUSTES arriba a la izquierda (simétrico al botón SALIR de arriba a la derecha)
        Transform tBtnExistente = canvas.transform.Find("Button_Ajustes");
        if (tBtnExistente != null) Undo.DestroyObjectImmediate(tBtnExistente.gameObject);

        Button btnAjustes = CrearBotonEstilizadoEditor(
            canvas.transform, "Button_Ajustes", "AJUSTES",
            new Vector2(126f, -48f), new Vector2(210f, 60f),
            spriteBoton, fuente, new Color(0.95f, 0.55f, 0.08f, 1f), 22f,
            anchorFijo: new Vector2(0f, 1f)
        );
        UnityEditor.Events.UnityEventTools.AddPersistentListener(btnAjustes.onClick, menu.AbrirAjustesAudio);

        // 2. Panel modal de Ajustes de Audio
        Transform tPanelExistente = canvas.transform.Find("PanelAjustesAudio");
        if (tPanelExistente != null) Undo.DestroyObjectImmediate(tPanelExistente.gameObject);

        GameObject panel = ConstruirPanelAjustesAudio(canvas.transform, spriteBoton, fuente, cerrarCallback: menu.CerrarAjustesAudio);
        panel.SetActive(false);

        // 3. Conectar referencias en MenuController
        SerializedObject so = new SerializedObject(menu);
        so.FindProperty("panelAjustesAudio").objectReferenceValue = panel;
        so.FindProperty("botonAbrirAjustesMando").objectReferenceValue = btnAjustes.gameObject;
        so.ApplyModifiedProperties();

        EditorSceneManager.MarkSceneDirty(canvas.gameObject.scene);
        AssetDatabase.SaveAssets();
        Debug.Log("[Lab & Co] ¡Botón y Panel de Ajustes de Audio creados en mainMenu! Guarda con Ctrl + S.");
    }

    [MenuItem("Lab & Co/8. Crear Panel Ajustes Audio (Pausa Nivel Actual)", false, 17)]
    public static void CrearPanelAjustesEnPausa()
    {
        MenuPausa menuPausa = Object.FindFirstObjectByType<MenuPausa>();
        Transform tPausePanel = EncontrarTransformEnCanvas("PausePanel");
        if (menuPausa == null || tPausePanel == null)
        {
            EditorUtility.DisplayDialog("Lab & Co", "Abre primero una escena de nivel (Level01_Sotano o Level02_Sotano).", "Vale");
            return;
        }

        Sprite spriteBoton = ObtenerSpriteBotonCalibrado();
        TMP_FontAsset fuente = BuscarFuenteLabCo();

        Transform tBotonesPausa = tPausePanel.Find("BotonesPausa");
        if (tBotonesPausa != null)
        {
            Undo.RegisterFullObjectHierarchyUndo(tBotonesPausa.gameObject, "Añadir Boton Ajustes Pausa");
            RectTransform rtBox = tBotonesPausa.GetComponent<RectTransform>();
            ConfigurarRectCentro(rtBox, Vector2.zero, new Vector2(520f, 560f));

            // Reubicar el título PAUSA arriba
            for (int i = 0; i < tBotonesPausa.childCount; i++)
            {
                Transform hijo = tBotonesPausa.GetChild(i);
                if (hijo.GetComponent<Button>() != null) continue;
                TMP_Text txt = hijo.GetComponent<TMP_Text>();
                if (txt != null)
                {
                    ConfigurarRectCentro(txt.rectTransform, new Vector2(0f, 215f), new Vector2(440f, 65f));
                }
            }

            // Eliminar Btn_Ajustes anterior si ya existía
            Transform tPrev = tBotonesPausa.Find("Btn_Ajustes");
            if (tPrev != null) Undo.DestroyObjectImmediate(tPrev.gameObject);

            // Reacomodar los 4 botones existentes para hacer hueco al 5º botón (AJUSTES)
            foreach (Button b in tBotonesPausa.GetComponentsInChildren<Button>(true))
            {
                string n = b.name.ToLower();
                RectTransform rtB = b.GetComponent<RectTransform>();
                if (n.Contains("reanudar"))
                    ConfigurarRectCentro(rtB, new Vector2(0f, 122f), new Vector2(340f, 64f));
                else if (n.Contains("control"))
                    ConfigurarRectCentro(rtB, new Vector2(0f, 46f), new Vector2(340f, 64f));
                else if (n.Contains("reiniciar"))
                    ConfigurarRectCentro(rtB, new Vector2(0f, -106f), new Vector2(340f, 64f));
                else if (n.Contains("menu"))
                    ConfigurarRectCentro(rtB, new Vector2(0f, -182f), new Vector2(340f, 64f));
            }

            Button btnAjustes = CrearBotonEstilizadoEditor(
                tBotonesPausa, "Btn_Ajustes", "AJUSTES",
                new Vector2(0f, -30f), new Vector2(340f, 64f),
                spriteBoton, fuente, new Color(0.95f, 0.55f, 0.08f, 1f), 25f
            );
            UnityEditor.Events.UnityEventTools.AddPersistentListener(btnAjustes.onClick, menuPausa.AbrirAjustesAudio);
        }

        Transform tPanelExistente = tPausePanel.Find("PanelAjustesAudio");
        if (tPanelExistente != null) Undo.DestroyObjectImmediate(tPanelExistente.gameObject);

        GameObject panel = ConstruirPanelAjustesAudio(tPausePanel, spriteBoton, fuente, cerrarCallback: menuPausa.CerrarAjustesAudio);
        panel.SetActive(false);

        SerializedObject so = new SerializedObject(menuPausa);
        so.FindProperty("panelAjustesAudio").objectReferenceValue = panel;
        so.ApplyModifiedProperties();

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        Debug.Log("[Lab & Co] ¡Ajustes de Audio añadidos al Menú de Pausa! Guarda con Ctrl + S.");
    }

    private static GameObject ConstruirPanelAjustesAudio(Transform padre, Sprite spriteBoton, TMP_FontAsset fuente, UnityEngine.Events.UnityAction cerrarCallback)
    {
        GameObject overlay = new GameObject("PanelAjustesAudio", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        Undo.RegisterCreatedObjectUndo(overlay, "Crear PanelAjustesAudio");
        overlay.transform.SetParent(padre, false);

        RectTransform rtOverlay = overlay.GetComponent<RectTransform>();
        rtOverlay.anchorMin = Vector2.zero;
        rtOverlay.anchorMax = Vector2.one;
        rtOverlay.offsetMin = new Vector2(-12f, -12f);
        rtOverlay.offsetMax = new Vector2(12f, 12f);

        Image imgOverlay = overlay.GetComponent<Image>();
        imgOverlay.color = new Color(0.035f, 0.05f, 0.085f, 0.90f);

        // Tarjeta central
        GameObject tarjeta = new GameObject("TarjetaAjustes", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        tarjeta.transform.SetParent(overlay.transform, false);
        ConfigurarRectCentro(tarjeta.GetComponent<RectTransform>(), Vector2.zero, new Vector2(720f, 460f));
        tarjeta.GetComponent<Image>().color = new Color(0.08f, 0.11f, 0.17f, 0.98f);

        // Título
        TMP_Text titulo = CrearEtiquetaEditor(tarjeta.transform, "TituloAjustes", "AJUSTES DE SONIDO", new Vector2(0f, 165f), new Vector2(640f, 65f), fuente, 42f, new Color(0f, 0.83f, 1f, 1f), TextAlignmentOptions.Center);
        AsegurarSombraTexto(titulo.gameObject);

        // Fila 1: MÚSICA
        CrearEtiquetaEditor(tarjeta.transform, "LabelMusica", "MÚSICA", new Vector2(-215f, 65f), new Vector2(190f, 45f), fuente, 28f, Color.white, TextAlignmentOptions.Left);
        TMP_Text txtPctMusica = CrearEtiquetaEditor(tarjeta.transform, "PctMusica", "28%", new Vector2(245f, 65f), new Vector2(110f, 45f), fuente, 28f, new Color(0.98f, 0.80f, 0.08f, 1f), TextAlignmentOptions.Right);
        Slider sliderMusica = CrearSliderEditor(tarjeta.transform, "SliderMusica", new Vector2(20f, 65f), new Vector2(300f, 34f), new Color(0f, 0.83f, 1f, 1f));

        // Fila 2: EFECTOS (SFX)
        CrearEtiquetaEditor(tarjeta.transform, "LabelSFX", "EFECTOS", new Vector2(-215f, -25f), new Vector2(190f, 45f), fuente, 28f, Color.white, TextAlignmentOptions.Left);
        TMP_Text txtPctSFX = CrearEtiquetaEditor(tarjeta.transform, "PctSFX", "85%", new Vector2(245f, -25f), new Vector2(110f, 45f), fuente, 28f, new Color(0.98f, 0.80f, 0.08f, 1f), TextAlignmentOptions.Right);
        Slider sliderSFX = CrearSliderEditor(tarjeta.transform, "SliderSFX", new Vector2(20f, -25f), new Vector2(300f, 34f), new Color(0.13f, 0.77f, 0.37f, 1f));

        // Botón VOLVER
        Button btnVolver = CrearBotonEstilizadoEditor(
            tarjeta.transform, "Btn_VolverAudio", "VOLVER",
            new Vector2(0f, -145f), new Vector2(300f, 68f),
            spriteBoton, fuente, new Color(0.17f, 0.77f, 0.66f, 1f), 26f
        );
        UnityEditor.Events.UnityEventTools.AddPersistentListener(btnVolver.onClick, cerrarCallback);

        // Navegación explícita arriba/abajo para mando y teclado
        Navigation navM = sliderMusica.navigation;
        navM.mode = Navigation.Mode.Explicit;
        navM.selectOnDown = sliderSFX;
        sliderMusica.navigation = navM;

        Navigation navS = sliderSFX.navigation;
        navS.mode = Navigation.Mode.Explicit;
        navS.selectOnUp = sliderMusica;
        navS.selectOnDown = btnVolver;
        sliderSFX.navigation = navS;

        Navigation navV = btnVolver.navigation;
        navV.mode = Navigation.Mode.Explicit;
        navV.selectOnUp = sliderSFX;
        btnVolver.navigation = navV;

        // Conectar componente AjustesAudioUI
        AjustesAudioUI ui = overlay.AddComponent<AjustesAudioUI>();
        SerializedObject soUI = new SerializedObject(ui);
        soUI.FindProperty("sliderMusica").objectReferenceValue = sliderMusica;
        soUI.FindProperty("textoPorcentajeMusica").objectReferenceValue = txtPctMusica;
        soUI.FindProperty("sliderSFX").objectReferenceValue = sliderSFX;
        soUI.FindProperty("textoPorcentajeSFX").objectReferenceValue = txtPctSFX;
        soUI.FindProperty("botonVolver").objectReferenceValue = btnVolver;
        soUI.ApplyModifiedProperties();

        return overlay;
    }

    private static TMP_Text CrearEtiquetaEditor(Transform padre, string nombre, string texto, Vector2 pos, Vector2 size, TMP_FontAsset fuente, float fontSize, Color color, TextAlignmentOptions align)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        go.transform.SetParent(padre, false);
        ConfigurarRectCentro(go.GetComponent<RectTransform>(), pos, size);

        TMP_Text tmp = go.GetComponent<TMP_Text>();
        if (fuente != null) tmp.font = fuente;
        tmp.text = texto;
        tmp.fontSize = fontSize;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = color;
        tmp.alignment = align;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        return tmp;
    }

    private static Slider CrearSliderEditor(Transform padre, string nombre, Vector2 pos, Vector2 size, Color colorRelleno)
    {
        GameObject goSlider = new GameObject(nombre, typeof(RectTransform), typeof(Slider));
        goSlider.transform.SetParent(padre, false);
        RectTransform rtSlider = goSlider.GetComponent<RectTransform>();
        ConfigurarRectCentro(rtSlider, pos, size);

        // Fondo oscuro del carril
        GameObject bg = new GameObject("Background", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        bg.transform.SetParent(goSlider.transform, false);
        RectTransform rtBg = bg.GetComponent<RectTransform>();
        rtBg.anchorMin = new Vector2(0f, 0.25f);
        rtBg.anchorMax = new Vector2(1f, 0.75f);
        rtBg.offsetMin = Vector2.zero;
        rtBg.offsetMax = Vector2.zero;
        bg.GetComponent<Image>().color = new Color(0.16f, 0.21f, 0.31f, 1f);

        // Área de relleno
        GameObject fillArea = new GameObject("Fill Area", typeof(RectTransform));
        fillArea.transform.SetParent(goSlider.transform, false);
        RectTransform rtFillArea = fillArea.GetComponent<RectTransform>();
        rtFillArea.anchorMin = new Vector2(0f, 0.25f);
        rtFillArea.anchorMax = new Vector2(1f, 0.75f);
        rtFillArea.offsetMin = new Vector2(4f, 0f);
        rtFillArea.offsetMax = new Vector2(-4f, 0f);

        GameObject fill = new GameObject("Fill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        fill.transform.SetParent(fillArea.transform, false);
        RectTransform rtFill = fill.GetComponent<RectTransform>();
        rtFill.anchorMin = Vector2.zero;
        rtFill.anchorMax = Vector2.one;
        rtFill.offsetMin = Vector2.zero;
        rtFill.offsetMax = Vector2.zero;
        fill.GetComponent<Image>().color = colorRelleno;

        // Área del tirador
        GameObject handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
        handleArea.transform.SetParent(goSlider.transform, false);
        RectTransform rtHandleArea = handleArea.GetComponent<RectTransform>();
        rtHandleArea.anchorMin = Vector2.zero;
        rtHandleArea.anchorMax = Vector2.one;
        rtHandleArea.offsetMin = new Vector2(12f, 0f);
        rtHandleArea.offsetMax = new Vector2(-12f, 0f);

        GameObject handle = new GameObject("Handle", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        handle.transform.SetParent(handleArea.transform, false);
        RectTransform rtHandle = handle.GetComponent<RectTransform>();
        rtHandle.sizeDelta = new Vector2(26f, 38f);
        Image imgHandle = handle.GetComponent<Image>();
        imgHandle.color = Color.white;

        Slider slider = goSlider.GetComponent<Slider>();
        slider.fillRect = rtFill;
        slider.handleRect = rtHandle;
        slider.targetGraphic = imgHandle;
        slider.direction = Slider.Direction.LeftToRight;

        ColorBlock cb = slider.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(0.98f, 0.80f, 0.08f, 1f);
        cb.selectedColor = new Color(0.98f, 0.80f, 0.08f, 1f);
        cb.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
        slider.colors = cb;

        return slider;
    }

    private static Button CrearBotonEstilizadoEditor(Transform padre, string nombre, string etiqueta, Vector2 pos, Vector2 size, Sprite spriteBoton, TMP_FontAsset fuente, Color colorInterior, float maxFont, Vector2? anchorFijo = null)
    {
        GameObject goBtn = new GameObject(nombre, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        goBtn.transform.SetParent(padre, false);

        RectTransform rt = goBtn.GetComponent<RectTransform>();
        if (anchorFijo.HasValue)
        {
            rt.anchorMin = anchorFijo.Value;
            rt.anchorMax = anchorFijo.Value;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }
        else
        {
            ConfigurarRectCentro(rt, pos, size);
        }

        GameObject goTxt = new GameObject("Text (TMP)", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        goTxt.transform.SetParent(goBtn.transform, false);
        goTxt.GetComponent<TMP_Text>().text = etiqueta;

        Button btn = goBtn.GetComponent<Button>();
        EstilizarBotonLabCo(btn, spriteBoton, fuente, colorInterior, maxFont);
        return btn;
    }
}