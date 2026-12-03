using UnityEngine;

public class BalaPolicial : MonoBehaviour
{
    public float velocidade = 25f;
    public float tempoDeVida = 3f;
    [HideInInspector] public float dano = 15f;

    private SergioHealth vidaSergio;
    private bool jaAcertou = false;

    void Start()
    {
        Destroy(gameObject, tempoDeVida);
        vidaSergio = FindFirstObjectByType<SergioHealth>();
    }

    void Update()
    {
        transform.Translate(Vector3.forward * velocidade * Time.deltaTime);

        // Checagem extra de segurança: se a bala chegar a menos de 0.7m do centro do Sérgio, aplica o dano mesmo se o Collider falhar
        if (!jaAcertou && vidaSergio != null && vidaSergio.EstaVivo)
        {
            Vector3 centroSergio = vidaSergio.transform.position + Vector3.up * 1.0f;
            if (Vector3.Distance(transform.position, centroSergio) <= 0.75f)
            {
                AplicarDano();
            }
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (jaAcertou) return;

        // Ignora o policial e outras balas
        if (other.CompareTag("Enemy") || other.GetComponentInParent<AndarSozinho>() != null || other.GetComponent<BalaPolicial>() != null)
            return;

        // Se encostar no Sérgio (ou em qualquer collider com a Tag Player)
        if (other.CompareTag("Player") || other.transform.root.CompareTag("Player") || other.GetComponentInParent<SergioHealth>() != null)
        {
            AplicarDano();
            return;
        }

        if (!other.isTrigger)
        {
            Destroy(gameObject);
        }
    }

    void AplicarDano()
    {
        if (jaAcertou || vidaSergio == null) return;
        jaAcertou = true;

        vidaSergio.ReceberDano(dano);
        Debug.Log("Bala acertou o Sérgio! Vida atual: " + vidaSergio.VidaAtual);
        Destroy(gameObject);
    }
}