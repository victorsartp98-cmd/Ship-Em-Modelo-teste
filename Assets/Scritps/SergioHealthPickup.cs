
using UnityEngine;

public class SergioHealthPickup : MonoBehaviour
{
    [Header("Recuperação")]
    public float quantidadeRecuperada = 25f;

    private bool coletado = false;

    void OnTriggerEnter(Collider other)
    {
        if (coletado)
            return;

        SergioHealth health = other.GetComponent<SergioHealth>();

        if (health == null)
            health = other.GetComponentInParent<SergioHealth>();

        if (health == null)
            return;

        if (!health.EstaVivo)
            return;

        if (health.VidaAtual >= health.VidaMaxima)
            return;

        health.RecuperarVida(quantidadeRecuperada);

        coletado = true;

        Debug.Log("Item de recuperação coletado!");

        Destroy(gameObject);
    }
}
