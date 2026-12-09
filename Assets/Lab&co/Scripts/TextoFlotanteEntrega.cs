using TMPro;
using UnityEngine;

public class TextoFlotanteEntrega : MonoBehaviour
{
    private TextMeshPro tmp;
    private float duracion = 1.15f;
    private float velocidadSubida = 0.85f;
    private float tiempo = 0f;
    private Color colorInicial;

    public static void Crear(Vector3 posicionMundo, string mensaje, Color color, TMP_FontAsset fuente = null, float tamanoFuente = 2.4f)
    {
        GameObject go = new GameObject("PopupEntrega3D");
        go.transform.position = posicionMundo;

        TextMeshPro texto = go.AddComponent<TextMeshPro>();
        if (fuente != null) texto.font = fuente;
        texto.text = mensaje;
        texto.fontSize = tamanoFuente;
        texto.fontStyle = FontStyles.Bold;
        texto.alignment = TextAlignmentOptions.Center;
        texto.color = color;
        texto.outlineWidth = 0.22f;
        texto.outlineColor = new Color32(13, 18, 26, 255); // #0D121A
        texto.textWrappingMode = TextWrappingModes.NoWrap;

        RectTransform rt = texto.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(4.5f, 1.2f);

        TextoFlotanteEntrega popup = go.AddComponent<TextoFlotanteEntrega>();
        popup.tmp = texto;
        popup.colorInicial = color;
        popup.AlinearConCamara();
    }

    private void Update()
    {
        tiempo += Time.deltaTime;
        float progreso = Mathf.Clamp01(tiempo / duracion);

        float factorSubida = 1f - (progreso * 0.55f);
        transform.position += Vector3.up * (velocidadSubida * factorSubida * Time.deltaTime);

        float escala = progreso < 0.15f
            ? Mathf.Lerp(0.75f, 1.08f, progreso / 0.15f)
            : Mathf.Lerp(1.08f, 1f, (progreso - 0.15f) / 0.85f);
        transform.localScale = Vector3.one * escala;

        AlinearConCamara();

        if (tmp != null)
        {
            Color c = colorInicial;
            c.a = progreso < 0.6f ? 1f : Mathf.Lerp(1f, 0f, (progreso - 0.6f) / 0.4f);
            tmp.color = c;
        }

        if (tiempo >= duracion)
        {
            Destroy(gameObject);
        }
    }

    private void AlinearConCamara()
    {
        if (Camera.main != null)
        {
            transform.rotation = Camera.main.transform.rotation;
        }
    }
}