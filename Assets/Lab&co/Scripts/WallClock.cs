using TMPro;
using UnityEngine;

public class WallClock : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private GameTimer gameTimer;
    [SerializeField] private TMP_Text clockDisplay;

    [Header("Alerta Últimos Segundos")]
    [SerializeField] private float umbralUrgenciaSegundos = 20f;
    [SerializeField] private Color colorUrgenciaAlt = new Color(0.98f, 0.80f, 0.08f, 1f); // Amarillo #FACC15

    private string previousTime = "";
    private Color colorBaseReloj = Color.red;
    private Vector3 escalaBaseReloj = Vector3.one;
    private float pulsoEscala = 0f;

    private void Awake()
    {
        if (clockDisplay != null)
        {
            colorBaseReloj = clockDisplay.color;
            escalaBaseReloj = clockDisplay.transform.localScale;
        }
    }

    private void Update()
    {
        if (gameTimer == null || clockDisplay == null)
            return;

        float remaining = gameTimer.RemainingTime;
        int totalSeconds = Mathf.CeilToInt(remaining);

        int minutes = totalSeconds / 60;
        int seconds = totalSeconds % 60;

        string formattedTime = string.Format("{0:00}:{1:00}", minutes, seconds);

        if (formattedTime != previousTime)
        {
            clockDisplay.text = formattedTime;
            previousTime = formattedTime;

            if (remaining > 0f && remaining <= umbralUrgenciaSegundos)
            {
                pulsoEscala = 1f;
            }
        }

        if (remaining > 0f && remaining <= umbralUrgenciaSegundos)
        {
            float velocidadParpadeo = remaining <= 10f ? 8f : 4f;
            float tColor = Mathf.PingPong(Time.time * velocidadParpadeo, 1f);
            clockDisplay.color = Color.Lerp(colorBaseReloj, colorUrgenciaAlt, tColor);

            pulsoEscala = Mathf.Lerp(pulsoEscala, 0f, Time.deltaTime * 8f);
            clockDisplay.transform.localScale = escalaBaseReloj * (1f + pulsoEscala * 0.16f);
        }
        else
        {
            clockDisplay.color = colorBaseReloj;
            clockDisplay.transform.localScale = escalaBaseReloj;
        }
    }
}