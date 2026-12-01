using UnityEngine;

/// <summary>
/// Va en el Jugador. Detecta contactos y avisa al JuegoManager:
///  - Trigger con tag "Coleccionable"  -> moneda
///  - Trigger con tag "BonusTiempo"    -> suma segundos al reloj
///  - Colisión con tag "Peligro"       -> pierde 1 vida
/// </summary>
public class Recolector : MonoBehaviour
{
    public JuegoManager manager;

    private void Awake()
    {
        if (manager == null) manager = FindFirstObjectByType<JuegoManager>();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Coleccionable"))
        {
            manager.RecogerMoneda(other.GetComponentInParent<Moneda>());
        }
        else if (other.CompareTag("BonusTiempo"))
        {
            manager.SumarTiempo(other.gameObject);
        }
    }

    private void OnCollisionEnter(Collision colision)
    {
        if (colision.collider.CompareTag("Peligro"))
        {
            manager.PerderVida("Chocaste con un obstáculo");
        }
    }
}
