using UnityEngine;

public class PolicialTiro : MonoBehaviour
{
    [Header("Configurações de Tiro")]
    [Tooltip("Dano causado por cada disparo")]
    public float danoPorTiro = 15f;

    [Tooltip("Tempo de espera após a arma aparecer na mão para disparar o 1º tiro")]
    [Range(0f, 5f)]
    public float atrasoPrimeiroTiro = 1.5f;

    [Tooltip("Tempo em segundos entre os tiros seguintes")]
    [Range(0.1f, 5f)]
    public float intervaloEntreTiros = 1.2f;

    [Tooltip("Chance de acertar a mira (0 a 100%)")]
    [Range(0f, 100f)]
    public float precisaoTiro = 80f;

    [Header("Referências")]
    [Tooltip("Arraste a arma da mão do policial (mesma do script AndarSozinho)")]
    public GameObject armaNaMao;

    [Tooltip("Arraste o Prefab da bala da aba Project")]
    public GameObject prefabBala;

    [Tooltip("Arraste o objeto vazio PontoDisparo que está na ponta da arma")]
    public Transform pontoDisparo;

    [Header("Áudio")]
    [Tooltip("Referência ao script PolicialAudio")]
    public PolicialAudio audioPolicial;

    private Transform alvoJogador;
    private float cronometroTiro = 0f;
    private bool jaDeuPrimeiroTiro = false;
    private bool jogoIniciado = false;

    void Start()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");

        if (player != null)
        {
            alvoJogador = player.transform;
        }

        // Localiza automaticamente o PolicialAudio, se necessário
        if (audioPolicial == null)
        {
            audioPolicial = GetComponentInChildren<PolicialAudio>();

            if (audioPolicial == null)
                audioPolicial = GetComponentInParent<PolicialAudio>();
        }

        // Pequena trava de segurança para não disparar no 1º frame ao apertar Play
        Invoke(nameof(LiberarCombate), 0.5f);
    }

    void LiberarCombate()
    {
        jogoIniciado = true;
    }

    void Update()
    {
        if (!jogoIniciado) return;

        // Só conta o tempo se a arma estiver ativa na mão
        if (armaNaMao != null && armaNaMao.activeInHierarchy)
        {
            cronometroTiro += Time.deltaTime;

            if (!jaDeuPrimeiroTiro)
            {
                if (cronometroTiro >= atrasoPrimeiroTiro)
                {
                    Atirar();
                    jaDeuPrimeiroTiro = true;
                    cronometroTiro = 0f;
                }
            }
            else
            {
                if (cronometroTiro >= intervaloEntreTiros)
                {
                    Atirar();
                    cronometroTiro = 0f;
                }
            }
        }
        else
        {
            cronometroTiro = 0f;
            jaDeuPrimeiroTiro = false;
        }
    }

    void Atirar()
    {
        if (prefabBala == null || pontoDisparo == null || alvoJogador == null)
            return;

        // Mira na altura do peito do Sérgio
        Vector3 alvoMira = alvoJogador.position + Vector3.up * 1.0f;
        Vector3 direcaoTiro = (alvoMira - pontoDisparo.position).normalized;

        if (Random.Range(0f, 100f) > precisaoTiro)
        {
            direcaoTiro += new Vector3(
                Random.Range(-0.25f, 0.25f),
                Random.Range(-0.1f, 0.2f),
                Random.Range(-0.25f, 0.25f)
            );

            direcaoTiro.Normalize();
        }

        Quaternion rotacaoBala = Quaternion.LookRotation(direcaoTiro);

        GameObject novaBala = Instantiate(
            prefabBala,
            pontoDisparo.position,
            rotacaoBala
        );

        // Reproduz o som uma única vez por disparo
        if (audioPolicial != null)
        {
            audioPolicial.PlayPoliceShot();
        }

        BalaPolicial scriptBala = novaBala.GetComponent<BalaPolicial>();

        if (scriptBala != null)
        {
            scriptBala.dano = danoPorTiro;
        }
    }
}
