using UnityEngine;

public class GatilhoEntrega : MonoBehaviour
{
    public string idPonto;

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            GerenciadorMapaRun.Instance.ConcluirEntrega(idPonto);
        }
    }
}