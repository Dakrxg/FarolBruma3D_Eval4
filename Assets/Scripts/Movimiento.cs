using UnityEngine;

/// <summary>
/// Jugador (esfera con Rigidbody). Movimiento por físicas, salto controlado y sprint (Eval 3).
/// En la Eval 4 la caída al vacío descuenta una vida y el JuegoManager lo reubica en el Checkpoint.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(AudioSource))]
public class Movimiento : MonoBehaviour
{
    [Header("Movimiento")]
    public float velocidad = 14f;            // fuerza que se aplica al mover
    public float velocidadMaxima = 7f;       // tope de rapidez horizontal
    public float frenado = 4f;               // freno suave cuando no se presiona nada

    [Header("Sprint (mantener Shift)")]
    public float multiplicadorSprint = 1.7f;

    [Header("Salto (Espacio)")]
    public float fuerzaSalto = 6.5f;
    public float toleranciaSuelo = 0.15f;

    [Header("Caída al vacío")]
    public float limiteCaida = -10f;

    [Header("Estado")]
    public bool controlActivo = true;        // false cuando la partida terminó
    public JuegoManager manager;

    [Header("Audio")]
    public AudioClip sonidoSalto;

    private Rigidbody rb;
    private AudioSource fuenteAudio;
    private Vector3 puntoInicio;
    private float radio;
    private bool saltoPedido;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        fuenteAudio = GetComponent<AudioSource>();
        puntoInicio = transform.position;
        if (manager == null) manager = FindFirstObjectByType<JuegoManager>();

        SphereCollider sc = GetComponent<SphereCollider>();
        radio = (sc != null ? sc.radius : 0.5f) * transform.lossyScale.x;
    }

    private void Update()
    {
        if (!controlActivo) return;

        if (Entrada.SaltoPresionado() && EstaEnSuelo())
        {
            saltoPedido = true;
        }

        if (transform.position.y < limiteCaida)
        {
            // Caer al vacío cuesta 1 vida (ignora la espera de invulnerabilidad)
            if (manager != null) manager.PerderVida("Caíste al vacío", true);
            else ReaparecerEn(puntoInicio);
        }
    }

    private void FixedUpdate()
    {
        if (!controlActivo) return;

        float h = Entrada.Horizontal();
        float v = Entrada.Vertical();

        Vector3 direccion = new Vector3(h, 0f, v);
        if (direccion.sqrMagnitude > 1f) direccion.Normalize();

        float factor = Entrada.SprintPresionado() ? multiplicadorSprint : 1f;

        rb.AddForce(direccion * velocidad * factor);

        Vector3 velHorizontal = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
        float maxima = velocidadMaxima * factor;
        if (velHorizontal.magnitude > maxima)
        {
            velHorizontal = velHorizontal.normalized * maxima;
            rb.linearVelocity = new Vector3(velHorizontal.x, rb.linearVelocity.y, velHorizontal.z);
        }

        if (direccion.sqrMagnitude < 0.01f && EstaEnSuelo())
        {
            rb.AddForce(-velHorizontal * frenado);
        }

        if (saltoPedido)
        {
            saltoPedido = false;
            if (EstaEnSuelo())
            {
                rb.AddForce(Vector3.up * fuerzaSalto, ForceMode.Impulse);
                if (sonidoSalto != null) fuenteAudio.PlayOneShot(sonidoSalto);
            }
        }
    }

    private bool EstaEnSuelo()
    {
        float distancia = radio * 0.1f + toleranciaSuelo;
        return Physics.SphereCast(transform.position, radio * 0.9f, Vector3.down,
                                  out RaycastHit golpe, distancia, ~0,
                                  QueryTriggerInteraction.Ignore);
    }

    /// <summary>Reubica al jugador SIN conservar impulso (velocidad lineal y angular en cero).</summary>
    public void ReaparecerEn(Vector3 posicion)
    {
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.position = posicion;
        transform.position = posicion;
        saltoPedido = false;
    }
}
