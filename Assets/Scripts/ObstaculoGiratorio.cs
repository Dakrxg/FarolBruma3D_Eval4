using UnityEngine;

/// <summary>
/// Obstáculo dinámico: aspa que gira sin parar (grados por segundo en cada eje).
/// Se mueve con el motor de físicas para empujar/golpear correctamente al jugador.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class ObstaculoGiratorio : MonoBehaviour
{
    public Vector3 velocidadGiro = new Vector3(0f, 90f, 0f);

    private Rigidbody rb;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    private void FixedUpdate()
    {
        rb.MoveRotation(rb.rotation * Quaternion.Euler(velocidadGiro * Time.fixedDeltaTime));
    }
}
