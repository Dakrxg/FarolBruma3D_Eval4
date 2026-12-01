using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Cerebro del juego (Evaluación 4). Controla:
///  - Vidas (3) y reaparición en el último Checkpoint            -> Criterio B
///  - Monedas, compuerta del Escenario 2 y victoria              -> Criterio C
///  - Temporizador en cuenta regresiva y bonificadores de tiempo -> Criterio D
///  - HUD (TextMeshPro) en tiempo real                           -> Criterio E
///  - Paneles de Victoria / Derrota y botón Reiniciar            -> Criterio F
/// </summary>
public class JuegoManager : MonoBehaviour
{
    [Header("Reglas")]
    public int vidasIniciales = 3;
    public float tiempoInicial = 180f;      // segundos (cámbialo para probar la derrota por tiempo)
    public float segundosBonus = 15f;       // lo que suma cada ítem bonificador
    public float invulnerabilidad = 0.8f;   // evita perder 2 vidas por el mismo golpe

    [Header("Referencias")]
    public Movimiento jugador;
    public Compuerta compuerta;

    [Header("HUD (TextMeshPro)")]
    public TMP_Text textoMonedas;
    public TMP_Text textoVidas;
    public TMP_Text textoTiempo;
    public TMP_Text textoCompuerta;
    public TMP_Text textoAviso;

    [Header("Pantallas de fin")]
    public GameObject panelVictoria;
    public GameObject panelDerrota;
    public TMP_Text resumenVictoria;
    public TMP_Text resumenDerrota;

    [Header("Audio")]
    public AudioClip sonidoMoneda;
    public AudioClip sonidoBonus;
    public AudioClip sonidoDanio;
    public AudioClip sonidoCheckpoint;
    public AudioClip sonidoCompuerta;
    public AudioClip sonidoVictoria;
    public AudioClip sonidoDerrota;

    private int vidas;
    private int monedas;
    private int monedasEsc1;
    private int totalEsc1;
    private int totalMonedas;
    private float tiempo;
    private Vector3 puntoReaparicion;
    private bool terminado;
    private bool compuertaAbierta;
    private float proximoDanio;
    private float ocultarAvisoEn;
    private AudioSource fuenteAudio;

    private void Awake()
    {
        Time.timeScale = 1f;                       // por si la partida anterior terminó en pausa
        fuenteAudio = GetComponent<AudioSource>();
        vidas = vidasIniciales;
        tiempo = tiempoInicial;
    }

    private void Start()
    {
        // Contamos cuántas monedas hay en cada escenario
        Moneda[] todas = FindObjectsByType<Moneda>(FindObjectsSortMode.None);
        foreach (Moneda m in todas)
        {
            totalMonedas++;
            if (m.escenario == 1) totalEsc1++;
        }

        puntoReaparicion = jugador.transform.position;   // Checkpoint inicial = punto de partida

        if (panelVictoria != null) panelVictoria.SetActive(false);
        if (panelDerrota != null) panelDerrota.SetActive(false);

        ActualizarHUD();
        MostrarAviso("Recolecta las monedas del Escenario 1 para abrir la compuerta", 5f);
        Debug.Log("[INICIO] Monedas totales: " + totalMonedas + " (Escenario 1: " + totalEsc1 +
                  ") | Vidas: " + vidas + " | Tiempo: " + tiempo + " s");
    }

    private void Update()
    {
        if (terminado) return;

        // Cuenta regresiva continua
        tiempo -= Time.deltaTime;
        if (tiempo <= 0f)
        {
            tiempo = 0f;
            ActualizarHUD();
            Derrota("¡Se acabó el tiempo!");
            return;
        }

        ActualizarTiempo();

        if (textoAviso != null && Time.time > ocultarAvisoEn) textoAviso.text = "";
    }

    // ------------------------------------------------------------ MONEDAS Y BONUS

    public void RecogerMoneda(Moneda moneda)
    {
        if (terminado || moneda == null) return;

        moneda.gameObject.SetActive(false);
        monedas++;
        if (moneda.escenario == 1) monedasEsc1++;

        Debug.Log("[MONEDA] Escenario " + moneda.escenario + " | Monedas: " + monedas + "/" + totalMonedas);
        Sonar(sonidoMoneda);

        // Desbloqueo condicional: se abre al juntar TODAS las monedas del Escenario 1
        if (!compuertaAbierta && monedasEsc1 >= totalEsc1)
        {
            AbrirCompuerta();
        }

        ActualizarHUD();

        if (monedas >= totalMonedas)
        {
            Victoria();
        }
    }

    public void SumarTiempo(GameObject bonus)
    {
        if (terminado) return;

        bonus.SetActive(false);
        tiempo += segundosBonus;
        Debug.Log("[BONUS] +" + segundosBonus + " s | Tiempo restante: " + Mathf.CeilToInt(tiempo) + " s");
        Sonar(sonidoBonus);
        MostrarAviso("+" + segundosBonus + " segundos", 1.5f);
        ActualizarTiempo();
    }

    private void AbrirCompuerta()
    {
        compuertaAbierta = true;
        if (compuerta != null) compuerta.Abrir();
        Sonar(sonidoCompuerta);
        MostrarAviso("¡Compuerta abierta! Avanza al Escenario 2", 4f);
        Debug.Log("[COMPUERTA] Escenario 1 completo: la compuerta se abrió.");
    }

    // ------------------------------------------------------------ VIDAS Y CHECKPOINTS

    public void PerderVida(string causa, bool ignorarEspera = false)
    {
        if (terminado) return;
        if (!ignorarEspera && Time.time < proximoDanio) return;
        proximoDanio = Time.time + invulnerabilidad;

        vidas--;
        Debug.Log("[VIDA] -1 por: " + causa + " | Vidas restantes: " + vidas);
        Sonar(sonidoDanio);

        if (vidas <= 0)
        {
            vidas = 0;
            ActualizarHUD();
            Derrota("Te quedaste sin vidas");
            return;
        }

        // Reaparece en el último checkpoint SIN impulso previo
        jugador.ReaparecerEn(puntoReaparicion);
        MostrarAviso(causa + "  (-1 vida)", 2f);
        ActualizarHUD();
    }

    public void ActivarCheckpoint(Vector3 posicion, string mensaje)
    {
        puntoReaparicion = posicion;
        Sonar(sonidoCheckpoint);
        MostrarAviso(mensaje, 3f);
        Debug.Log("[CHECKPOINT] Nuevo punto de reaparición: " + posicion);
    }

    // ------------------------------------------------------------ FIN DE PARTIDA

    private void Victoria()
    {
        if (terminado) return;
        terminado = true;
        Debug.Log("[VICTORIA] ¡Todas las monedas recolectadas!");
        Sonar(sonidoVictoria);

        if (resumenVictoria != null)
            resumenVictoria.text = "Monedas: " + monedas + " / " + totalMonedas +
                                   "\nVidas restantes: " + vidas +
                                   "\nTiempo restante: " + FormatoReloj(tiempo);
        TerminarPartida(panelVictoria);
    }

    private void Derrota(string motivo)
    {
        if (terminado) return;
        terminado = true;
        Debug.Log("[DERROTA] " + motivo);
        Sonar(sonidoDerrota);

        if (resumenDerrota != null)
            resumenDerrota.text = motivo +
                                  "\n\nMonedas: " + monedas + " / " + totalMonedas;
        TerminarPartida(panelDerrota);
    }

    private void TerminarPartida(GameObject panel)
    {
        if (jugador != null) jugador.controlActivo = false;   // el jugador ya no responde
        if (panel != null) panel.SetActive(true);
        Time.timeScale = 0f;                                  // congela obstáculos, física y reloj
    }

    // Lo llama el botón "Reiniciar partida" de los paneles
    public void Reiniciar()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    // ------------------------------------------------------------ HUD

    private void ActualizarHUD()
    {
        if (textoMonedas != null) textoMonedas.text = "Monedas: " + monedas + " / " + totalMonedas;
        if (textoVidas != null) textoVidas.text = "Vidas: " + vidas;

        if (textoCompuerta != null)
        {
            textoCompuerta.text = compuertaAbierta
                ? "Compuerta ABIERTA: ve al Escenario 2"
                : "Compuerta cerrada: faltan " + (totalEsc1 - monedasEsc1) + " monedas del Escenario 1";
        }

        ActualizarTiempo();
    }

    private void ActualizarTiempo()
    {
        if (textoTiempo == null) return;
        textoTiempo.text = "Tiempo: " + FormatoReloj(tiempo);
        textoTiempo.color = tiempo <= 20f ? new Color(1f, 0.35f, 0.3f) : Color.white;
    }

    private string FormatoReloj(float segundos)
    {
        int s = Mathf.CeilToInt(segundos);          // números enteros, sin decimales
        return (s / 60).ToString("00") + ":" + (s % 60).ToString("00");
    }

    private void MostrarAviso(string mensaje, float segundos)
    {
        if (textoAviso == null) return;
        textoAviso.text = mensaje;
        ocultarAvisoEn = Time.time + segundos;
    }

    private void Sonar(AudioClip clip)
    {
        if (clip != null && fuenteAudio != null) fuenteAudio.PlayOneShot(clip);
    }
}
