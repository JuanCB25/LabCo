using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class PrepararSpriteBoton
{
    [MenuItem("Assets/Lab & Co/Convertir en Boton 9-Slice Transparente", false, 20)]
    public static void ConvertirSprite()
    {
        Object seleccionado = Selection.activeObject;
        string ruta = AssetDatabase.GetAssetPath(seleccionado);
        if (string.IsNullOrEmpty(ruta)) return;

        TextureImporter importer = AssetImporter.GetAtPath(ruta) as TextureImporter;
        if (importer == null)
        {
            Debug.LogWarning("Selecciona una imagen en la ventana Project.");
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

        // Color gris exterior tomado de la esquina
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
                if (diff < 0.24f)
                {
                    visitado[nIdx] = true;
                    cola.Enqueue(new Vector2Int(nx, ny));
                }
            }
        }

        // Recortar al contorno exacto del botón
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

        int margen = 4;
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

        // Restaurar importación original
        importer.isReadable = eraReadable;
        importer.textureCompression = compresionPrevia;
        importer.SaveAndReimport();

        AssetDatabase.Refresh();

        // Configurar el nuevo PNG como Sprite 9-Slice (protegiendo esquinas y tornillos)
        TextureImporter impSalida = AssetImporter.GetAtPath(rutaSalida) as TextureImporter;
        if (impSalida != null)
        {
            impSalida.textureType = TextureImporterType.Sprite;
            impSalida.spriteImportMode = SpriteImportMode.Single;
            impSalida.alphaIsTransparency = true;
            // Vector4(Left, Bottom, Right, Top)
            impSalida.spriteBorder = new Vector4(
                Mathf.Round(cropW * 0.16f),
                Mathf.Round(cropH * 0.25f),
                Mathf.Round(cropW * 0.16f),
                Mathf.Round(cropH * 0.20f)
            );
            impSalida.SaveAndReimport();
        }

        Selection.activeObject = AssetDatabase.LoadAssetAtPath<Sprite>(rutaSalida);
        Debug.Log($"Sprite limpio y 9-Slice creado en: {rutaSalida}");
    }
}