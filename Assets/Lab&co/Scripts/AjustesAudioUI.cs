using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class AjustesAudioUI : MonoBehaviour
{
    [Header("Sliders y Porcentajes")]
    [SerializeField] private Slider sliderMusica;
    [SerializeField] private TMP_Text textoPorcentajeMusica;
    [SerializeField] private Slider sliderSFX;
    [SerializeField] private TMP_Text textoPorcentajeSFX;

    [Header("Navegación")]
    [SerializeField] private Button botonVolver;

    private float cooldownMando = 0f;
    private float cooldownMuestraSFX = 0f;

    private void Awake()
    {
        if (sliderMusica != null)
        {
            sliderMusica.minValue = 0f;
            sliderMusica.maxValue = 1f;
            sliderMusica.onValueChanged.AddListener(OnCambioMusica);
        }

        if (sliderSFX != null)
        {
            sliderSFX.minValue = 0f;
            sliderSFX.maxValue = 1f;
            sliderSFX.onValueChanged.AddListener(OnCambioSFX);
        }
    }

    private void OnEnable()
    {
        SincronizarValoresDesdeAudio();

        if (EventSystem.current != null && sliderMusica != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.SetSelectedGameObject(sliderMusica.gameObject);
        }
    }

    public void SincronizarValoresDesdeAudio()
    {
        float volM = AudioManager.Instance != null
            ? AudioManager.Instance.VolumenMusica
            : PlayerPrefs.GetFloat("LabCo_VolMusica", 0.28f);

        float volS = AudioManager.Instance != null
            ? AudioManager.Instance.VolumenSFX
            : PlayerPrefs.GetFloat("LabCo_VolSFX", 0.85f);

        if (sliderMusica != null) sliderMusica.SetValueWithoutNotify(volM);
        if (sliderSFX != null) sliderSFX.SetValueWithoutNotify(volS);

        ActualizarTextoPorcentaje(textoPorcentajeMusica, volM);
        ActualizarTextoPorcentaje(textoPorcentajeSFX, volS);
    }

    private void Update()
    {
        if (cooldownMuestraSFX > 0f)
            cooldownMuestraSFX -= Time.unscaledDeltaTime;

        if (EventSystem.current == null) return;

        GameObject sel = EventSystem.current.currentSelectedGameObject;
        if (sel == null || !sel.activeInHierarchy)
        {
            if (sliderMusica != null)
            {
                EventSystem.current.SetSelectedGameObject(sliderMusica.gameObject);
                sel = sliderMusica.gameObject;
            }
        }

        // Respaldo de navegación para mandos genéricos si New Input System no los mapea como Gamepad
        if (Gamepad.current == null && sel != null)
        {
            if (cooldownMando > 0f)
            {
                cooldownMando -= Time.unscaledDeltaTime;
                return;
            }

            float v = Input.GetAxisRaw("Mando_Vertical");
            float h = Input.GetAxisRaw("Mando_Horizontal");

            if (Mathf.Abs(h) > 0.5f)
            {
                Slider s = sel.GetComponent<Slider>();
                if (s != null)
                {
                    float paso = Mathf.Sign(h) * 0.1f;
                    s.value = Mathf.Clamp01(Mathf.Round((s.value + paso) * 10f) / 10f);
                    cooldownMando = 0.16f;
                    return;
                }
            }

            if (Mathf.Abs(v) > 0.5f)
            {
                Selectable actual = sel.GetComponent<Selectable>();
                if (actual != null)
                {
                    Selectable sig = v > 0.5f ? actual.FindSelectableOnUp() : actual.FindSelectableOnDown();
                    if (sig != null && sig.gameObject.activeInHierarchy)
                    {
                        EventSystem.current.SetSelectedGameObject(sig.gameObject);
                        cooldownMando = 0.22f;
                    }
                }
            }

            if (Input.GetKeyDown(KeyCode.Joystick1Button0))
            {
                Button btn = sel.GetComponent<Button>();
                if (btn != null && btn.interactable)
                {
                    btn.onClick.Invoke();
                }
            }
        }
    }

    private void OnCambioMusica(float valor)
    {
        ActualizarTextoPorcentaje(textoPorcentajeMusica, valor);
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.SetVolumenMusica(valor);
        }
        else
        {
            PlayerPrefs.SetFloat("LabCo_VolMusica", Mathf.Clamp01(valor));
            PlayerPrefs.Save();
        }
    }

    private void OnCambioSFX(float valor)
    {
        ActualizarTextoPorcentaje(textoPorcentajeSFX, valor);
        bool sonarMuestra = cooldownMuestraSFX <= 0f;
        if (sonarMuestra) cooldownMuestraSFX = 0.18f;

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.SetVolumenSFX(valor, sonarMuestra);
        }
        else
        {
            PlayerPrefs.SetFloat("LabCo_VolSFX", Mathf.Clamp01(valor));
            PlayerPrefs.Save();
        }
    }

    private void ActualizarTextoPorcentaje(TMP_Text etiqueta, float valor)
    {
        if (etiqueta == null) return;
        etiqueta.text = $"{Mathf.RoundToInt(valor * 100f)}%";
    }
}