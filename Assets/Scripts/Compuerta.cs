using System.Collections;
using UnityEngine;

/// <summary>
/// Compuerta que bloquea el acceso al Escenario 2. Empieza cerrada y el JuegoManager
/// llama a Abrir() cuando se recolectan todas las monedas del Escenario 1.
/// </summary>
public class Compuerta : MonoBehaviour
{
    public float descenso = 3.6f;    // cuánto baja al abrirse
    public float duracion = 1.2f;

    public void Abrir()
    {
        StartCoroutine(Bajar());
    }

    private IEnumerator Bajar()
    {
        // Sin colliders el jugador ya puede pasar mientras baja
        foreach (Collider c in GetComponentsInChildren<Collider>()) c.enabled = false;

        Vector3 inicio = transform.position;
        Vector3 fin = inicio + Vector3.down * descenso;
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / duracion;
            transform.position = Vector3.Lerp(inicio, fin, t);
            yield return null;
        }
        gameObject.SetActive(false);
    }
}
