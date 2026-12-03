using UnityEngine;

public class AndarSozinho : MonoBehaviour
{
    [Header("Detecção do Jogador")]
    public Transform jogador;
    public float distanciaDeteccao = 12.0f;
    public float distanciaParadaCombate = 6.0f;
    public float alturaOlhos = 1.2f;

    [Header("Arma")]
    [Tooltip("Arraste APENAS o objeto da arma que está dentro da mão do policial")]
    public GameObject armaNaMao;
    public float atrasoAparecerArma = 0.25f;

    [Header("Configurações de Patrulha")]
    public Transform[] pontos;
    public float velocidade = 3.0f;
    public float velocidadeGiro = 7.0f;
    public float distanciaParaTrocar = 0.4f;
    public float tempoEspera = 3.0f;

    private int pontoAtual = 0;
    private Animator anim;
    private bool esperando = false;
    private float cronometro = 0f;
    private float cronometroArma = 0f;
    private bool emPosicaoDeTiro = false;
    private int estadoAtual = -1;
    private bool estaMorto = false;

    void Start()
    {
        foreach (Animator a in GetComponentsInChildren<Animator>(true))
        {
            if (a.runtimeAnimatorController != null)
            {
                anim = a;
                break;
            }
        }

        if (jogador == null)
        {
            GameObject objPlayer = GameObject.FindGameObjectWithTag("Player");
            if (objPlayer != null) jogador = objPlayer.transform;
        }

        if (armaNaMao != null && (anim == null || armaNaMao != anim.gameObject))
        {
            armaNaMao.SetActive(false);
        }
    }

    void Update()
    {
        // Se morreu, trava tudo para não voltar para SacarArma ou Patrulha
        if (estaMorto) return;

        if (jogador != null)
        {
            Vector3 posPolicial = new Vector3(transform.position.x, 0f, transform.position.z);
            Vector3 posPlayer = new Vector3(jogador.position.x, 0f, jogador.position.z);
            float distanciaPlayer = Vector3.Distance(posPolicial, posPlayer);

            if (distanciaPlayer <= distanciaDeteccao && TemVisaoDoJogador())
            {
                FocarNoJogador(distanciaPlayer);
                return;
            }
        }

        FazerPatrulha();
    }

    public void Morrer()
    {
        if (estaMorto) return;
        estaMorto = true;

        // Esconde a arma da mão na hora
        if (armaNaMao != null)
            armaNaMao.SetActive(false);

        // Coloca Estado em -1 e inicia a animação Death imediatamente no frame 0
        if (anim != null)
        {
            estadoAtual = -1;
            anim.SetInteger("Estado", -1);
            anim.SetTrigger("Death");
            anim.Play("Death", 0, 0f);
        }
    }

    bool TemVisaoDoJogador()
    {
        Vector3 origemOlhos = transform.position + Vector3.up * alturaOlhos;

        Vector3 destinoOlhos = jogador.position + Vector3.up * alturaOlhos;
        CharacterController ccSergio = jogador.GetComponentInChildren<CharacterController>();
        if (ccSergio != null)
        {
            destinoOlhos = jogador.position + ccSergio.center;
        }

        Vector3 direcao = (destinoOlhos - origemOlhos).normalized;
        origemOlhos += direcao * 0.5f;

        if (Physics.Raycast(origemOlhos, direcao, out RaycastHit hit, distanciaDeteccao, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            if (hit.transform == jogador || hit.transform.IsChildOf(jogador) || hit.transform.CompareTag("Player"))
            {
                Debug.DrawLine(origemOlhos, hit.point, Color.green);
                return true;
            }
            else
            {
                Debug.DrawLine(origemOlhos, hit.point, Color.red);
                return false;
            }
        }
        return false;
    }

    void FocarNoJogador(float distanciaPlayer)
    {
        esperando = false;
        cronometro = 0f;

        GirarPara(jogador.position);

        if (distanciaPlayer <= distanciaParadaCombate)
        {
            emPosicaoDeTiro = true;
        }
        else if (distanciaPlayer > distanciaParadaCombate + 0.6f)
        {
            emPosicaoDeTiro = false;
        }

        if (!emPosicaoDeTiro)
        {
            MudarEstado(1);
            ControlarArma(false);
            MoverPara(jogador.position);
        }
        else
        {
            MudarEstado(2);
            ControlarArma(true);
        }
    }

    void FazerPatrulha()
    {
        emPosicaoDeTiro = false;
        ControlarArma(false);

        if (pontos == null || pontos.Length == 0)
        {
            MudarEstado(0);
            return;
        }

        if (esperando)
        {
            MudarEstado(0);
            cronometro += Time.deltaTime;

            if (cronometro >= tempoEspera)
            {
                esperando = false;
                cronometro = 0f;
                pontoAtual = (pontoAtual + 1) % pontos.Length;
            }
            return;
        }

        MudarEstado(1);

        Transform alvo = pontos[pontoAtual];
        GirarPara(alvo.position);
        MoverPara(alvo.position);

        Vector3 destinoPlano = new Vector3(alvo.position.x, transform.position.y, alvo.position.z);
        if (Vector3.Distance(transform.position, destinoPlano) <= distanciaParaTrocar)
        {
            esperando = true;
        }
    }

    void MudarEstado(int novoEstado)
    {
        if (anim == null || estaMorto || estadoAtual == novoEstado) return;

        estadoAtual = novoEstado;
        anim.SetInteger("Estado", novoEstado);
    }

    void ControlarArma(bool mostrar)
    {
        if (armaNaMao == null) return;
        if (anim != null && armaNaMao == anim.gameObject) return;

        if (!mostrar)
        {
            cronometroArma = 0f;
            if (armaNaMao.activeSelf) armaNaMao.SetActive(false);
            return;
        }

        if (!armaNaMao.activeSelf)
        {
            cronometroArma += Time.deltaTime;
            if (cronometroArma >= atrasoAparecerArma)
            {
                armaNaMao.SetActive(true);
            }
        }
    }

    void GirarPara(Vector3 posicaoAlvo)
    {
        Vector3 destino = new Vector3(posicaoAlvo.x, transform.position.y, posicaoAlvo.z);
        Vector3 direcao = (destino - transform.position).normalized;

        if (direcao != Vector3.zero)
        {
            Quaternion rotacaoAlvo = Quaternion.LookRotation(direcao);
            transform.rotation = Quaternion.Slerp(transform.rotation, rotacaoAlvo, velocidadeGiro * Time.deltaTime);
        }
    }

    void MoverPara(Vector3 posicaoAlvo)
    {
        Vector3 destino = new Vector3(posicaoAlvo.x, transform.position.y, posicaoAlvo.z);
        transform.position = Vector3.MoveTowards(transform.position, destino, velocidade * Time.deltaTime);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, distanciaDeteccao);

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, distanciaParadaCombate);
    }
}