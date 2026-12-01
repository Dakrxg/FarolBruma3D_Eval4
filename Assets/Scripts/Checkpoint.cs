using UnityEngine;

/// <summary>
/// Punto de control. Al tocarlo el jugador se guarda como nuevo punto de reaparición
/// y la bandera cambia de color. Funciona una sola vez por checkpoint.
/// </summary>
public class Checkpoint : MonoBehaviour
{
    public string mensaje = "Checkpoint guardado";
    public Renderer bandera;
    public Material materialActivo;
    public Vector3 offsetReaparicion = new Vector3(0f, 0.6f, 0f);

    private bool activado;
    private JuegoManager manager;

    private void Awake()
    {
        manager = FindFirstObjectByType<JuegoManager>();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (activado || !other.CompareTag("Player")) return;
        activado = true;

        if (bandera != null && materialActivo != null) bandera.sharedMaterial = materialActivo;
        manager.ActivarCheckpoint(transform.position + offsetReaparicion, mensaje);
    }
}
