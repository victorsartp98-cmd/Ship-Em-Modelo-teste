using UnityEngine;

public class SocoSergio : MonoBehaviour
{
    public int danoDoSoco = 25;
    public Animator animatorSergio; // Arraste o SergioConcluido aqui no Inspector

    void OnTriggerEnter(Collider other)
    {
        // Só causa dano se o Sérgio estiver tocando o estado de ataque no Animator
        if (animatorSergio != null && animatorSergio.GetCurrentAnimatorStateInfo(0).IsName("Attack"))
        {
            VidaPolicial policial = other.GetComponent<VidaPolicial>();

            // Procura também no objeto pai caso o colisor esteja em um osso do policial
            if (policial == null)
            {
                policial = other.GetComponentInParent<VidaPolicial>();
            }

            if (policial != null)
            {
                policial.TomarDano(danoDoSoco);
            }
        }
    }
}