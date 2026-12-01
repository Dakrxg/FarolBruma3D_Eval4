using UnityEngine;

/// <summary>
/// Obstáculo dinámico: patrulla de ida y vuelta entre su posición inicial (A)
/// y A + desplazamiento (B), de forma continua. Rigidbody kinematic.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class ObstaculoPatrulla : MonoBehaviour
{
    public Vector3 desplazamiento = new Vector3(8f, 0f, 0f);
    public float velocidad = 3f;

    private Rigidbody rb;
    private Vector3 puntoA;
    private Vector3 puntoB;
    private bool haciaB = true;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        puntoA = transform.position;
        puntoB = puntoA + desplazamiento;
    }

    private void FixedUpdate()
    {
        Vector3 objetivo = haciaB ? puntoB : puntoA;
        Vector3 nueva = Vector3.MoveTowards(rb.position, objetivo, velocidad * Time.fixedDeltaTime);
        rb.MovePosition(nueva);

        if ((nueva - objetivo).sqrMagnitude < 0.0001f) haciaB = !haciaB;
    }
}
