using UnityEngine;
using UnityEngine.SceneManagement;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    private const string KEY_VOL_MUSICA = "LabCo_VolMusica";
    private const string KEY_VOL_SFX = "LabCo_VolSFX";

    [Header("Volúmenes Iniciales (si no hay guardado previo)")]
    [Range(0f, 1f)] [SerializeField] private float volumenMusica = 0.28f;
    [Range(0f, 1f)] [SerializeField] private float volumenSFX = 0.85f;

    [Header("Aceleración de Música en Recta Final")]
    [Tooltip("Velocidad/BPM máximos de la música cuando el reloj llega a 0 (1.18 = +18% BPM)")]
    [Range(1f, 1.4f)] [SerializeField] private float pitchMaximoUrgencia = 1.18f;

    [Header("Música de Fondo (Bucles)")]
    [SerializeField] private AudioClip bgmMenu;
    [SerializeField] private AudioClip bgmGameplay;

    [Header("Efectos de Interacción")]
    [SerializeField] private AudioClip sfxCoger;
    [SerializeField] private AudioClip sfxSoltar;
    [SerializeField] private AudioClip sfxLanzar;
    [SerializeField] private AudioClip sfxDispensador;
    [SerializeField] private AudioClip sfxBasura;

    [Header("Efectos de Química y Reactor")]
    [SerializeField] private AudioClip sfxVerterReactivo;
    [SerializeField] private AudioClip sfxReactorInicio;
    [SerializeField] private AudioClip sfxReactorBurbujeo;
    [SerializeField] private AudioClip sfxReactorListo;
    [SerializeField] private AudioClip sfxReactorPeligro;
    [SerializeField] private AudioClip sfxQuemado;

    [Header("Efectos de Entregas y Eventos")]
    [SerializeField] private AudioClip sfxEntregaOk;
    [SerializeField] private AudioClip sfxEntregaError;
    [SerializeField] private AudioClip sfxDemandaUrgente;
    [SerializeField] private AudioClip sfxRelojTic;

    [Header("Efectos de UI y Final")]
    [SerializeField] private AudioClip sfxUiClic;
    [SerializeField] private AudioClip sfxNivelCompletado;
    [SerializeField] private AudioClip sfxGameOver;

    private AudioSource canalMusica;
    private AudioSource canalSFX;
    private AudioSource canalBucleReactor;
    private bool silenciado = false;

    public float VolumenMusica => volumenMusica;
    public float VolumenSFX => volumenSFX;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        volumenMusica = PlayerPrefs.GetFloat(KEY_VOL_MUSICA, volumenMusica);
        volumenSFX = PlayerPrefs.GetFloat(KEY_VOL_SFX, volumenSFX);

        canalMusica = gameObject.AddComponent<AudioSource>();
        canalMusica.loop = true;
        canalMusica.playOnAwake = false;
        canalMusica.volume = volumenMusica;

        canalSFX = gameObject.AddComponent<AudioSource>();
        canalSFX.loop = false;
        canalSFX.playOnAwake = false;
        canalSFX.volume = volumenSFX;

        canalBucleReactor = gameObject.AddComponent<AudioSource>();
        canalBucleReactor.loop = true;
        canalBucleReactor.playOnAwake = false;
        canalBucleReactor.volume = volumenSFX * 0.45f;
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnEscenaCargada;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnEscenaCargada;
    }

    private void Start()
    {
        ActualizarMusicaPorEscena(SceneManager.GetActiveScene().name);
    }

    private void OnEscenaCargada(Scene escena, LoadSceneMode modo)
    {
        DetenerBurbujeoReactor();
        ResetearUrgenciaTiempo();
        ActualizarMusicaPorEscena(escena.name);
    }

    private void ActualizarMusicaPorEscena(string nombreEscena)
    {
        ResetearUrgenciaTiempo();

        bool esMenu = nombreEscena.ToLower().Contains("menu");
        AudioClip clipObjetivo = esMenu ? bgmMenu : bgmGameplay;

        if (clipObjetivo == null) return;
        if (canalMusica.clip == clipObjetivo && canalMusica.isPlaying) return;

        canalMusica.clip = clipObjetivo;
        canalMusica.volume = silenciado ? 0f : volumenMusica;
        canalMusica.Play();
    }

    /// <summary>
    /// Acelera progresivamente la música entre 1.06x y pitchMaximoUrgencia (factorUrgencia: 0 -> 1).
    /// </summary>
    public void ActualizarUrgenciaTiempo(float factorUrgencia)
    {
        if (canalMusica == null) return;
        float t = Mathf.Clamp01(factorUrgencia);
        float pitchObjetivo = Mathf.Lerp(1.06f, pitchMaximoUrgencia, t);
        canalMusica.pitch = Mathf.Lerp(canalMusica.pitch, pitchObjetivo, Time.deltaTime * 5f);
    }

    public void ResetearUrgenciaTiempo()
    {
        if (canalMusica != null)
            canalMusica.pitch = 1f;

        if (canalSFX != null)
            canalSFX.pitch = 1f;
    }

    public void SetVolumenMusica(float nuevoVolumen)
    {
        volumenMusica = Mathf.Clamp01(nuevoVolumen);
        silenciado = false;
        PlayerPrefs.SetFloat(KEY_VOL_MUSICA, volumenMusica);
        PlayerPrefs.Save();

        if (canalMusica != null)
            canalMusica.volume = volumenMusica;
    }

    public void SetVolumenSFX(float nuevoVolumen, bool reproducirMuestra = false)
    {
        volumenSFX = Mathf.Clamp01(nuevoVolumen);
        silenciado = false;
        PlayerPrefs.SetFloat(KEY_VOL_SFX, volumenSFX);
        PlayerPrefs.Save();

        if (canalSFX != null)
            canalSFX.volume = volumenSFX;

        if (canalBucleReactor != null)
            canalBucleReactor.volume = volumenSFX * 0.45f;

        if (reproducirMuestra && sfxUiClic != null && canalSFX != null)
        {
            canalSFX.pitch = 1f;
            canalSFX.PlayOneShot(sfxUiClic, volumenSFX);
        }
    }

    private void Reproducir(AudioClip clip, float escalaVolumen = 1f, float pitch = 1f)
    {
        if (silenciado || clip == null || canalSFX == null) return;
        canalSFX.pitch = pitch;
        canalSFX.PlayOneShot(clip, volumenSFX * escalaVolumen);
    }

    public void PlayCoger() => Reproducir(sfxCoger);
    public void PlaySoltar() => Reproducir(sfxSoltar);
    public void PlayLanzar() => Reproducir(sfxLanzar);
    public void PlayDispensador() => Reproducir(sfxDispensador);
    public void PlayBasura() => Reproducir(sfxBasura);
    public void PlayVerterReactivo() => Reproducir(sfxVerterReactivo);
    public void PlayReactorInicio() => Reproducir(sfxReactorInicio);
    public void PlayReactorListo() => Reproducir(sfxReactorListo);
    public void PlayReactorPeligro() => Reproducir(sfxReactorPeligro);
    public void PlayQuemado() => Reproducir(sfxQuemado);
    public void PlayEntregaOk() => Reproducir(sfxEntregaOk);
    public void PlayEntregaError() => Reproducir(sfxEntregaError);
    public void PlayDemandaUrgente() => Reproducir(sfxDemandaUrgente);
    public void PlayRelojTic(bool finalCritico = false) => Reproducir(sfxRelojTic, 1f, finalCritico ? 1.15f : 1f);
    public void PlayUiClic() => Reproducir(sfxUiClic);

    public void PlayNivelCompletado()
    {
        ResetearUrgenciaTiempo();
        Reproducir(sfxNivelCompletado);
    }

    public void PlayGameOver()
    {
        ResetearUrgenciaTiempo();
        Reproducir(sfxGameOver);
    }

    public void IniciarBurbujeoReactor()
    {
        if (sfxReactorBurbujeo == null || canalBucleReactor == null) return;
        if (canalBucleReactor.isPlaying) return;

        canalBucleReactor.clip = sfxReactorBurbujeo;
        canalBucleReactor.volume = silenciado ? 0f : volumenSFX * 0.45f;
        canalBucleReactor.Play();
    }

    public void DetenerBurbujeoReactor()
    {
        if (canalBucleReactor != null && canalBucleReactor.isPlaying)
            canalBucleReactor.Stop();
    }

    public void PausarAudioGameplay(bool pausado)
    {
        if (canalBucleReactor != null)
        {
            if (pausado) canalBucleReactor.Pause();
            else canalBucleReactor.UnPause();
        }
    }

    public void AlternarSilencio()
    {
        silenciado = !silenciado;
        if (canalMusica != null) canalMusica.volume = silenciado ? 0f : volumenMusica;
        if (canalBucleReactor != null) canalBucleReactor.volume = silenciado ? 0f : volumenSFX * 0.45f;
    }
}