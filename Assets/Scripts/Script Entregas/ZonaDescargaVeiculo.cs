using UnityEngine;
using UnityEngine.InputSystem;

public class ZonaDescargaVeiculo : MonoBehaviour
{
    [Header("Referências do Veículo")]
    public InventarioVeiculo2D inventarioAlvo;
    public Transform pontoSaidaCaixas3D;

    [Header("Interação com o Jogador")]
    public float distanciaInteracao = 4.5f;

    [Header("Automação")]
    public bool absorverCaixasSoltasNoTrigger = false;

    private Transform jogador;
    // Evita que dois veículos abram/fechem o menu no mesmo clique de Tab
    private static int ultimoFrameAlternado = -1;

    private void Start()
    {
        if (inventarioAlvo == null)
            inventarioAlvo = GetComponentInParent<InventarioVeiculo2D>();

        LocalizarJogador();
    }

    private void LocalizarJogador()
    {
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            jogador = playerObj.transform;
            return;
        }

        PlayerMovement pm = FindFirstObjectByType<PlayerMovement>();
        if (pm != null)
            jogador = pm.transform;
    }

    private void Update()
    {
        if (Keyboard.current == null || inventarioAlvo == null) return;

        if (Keyboard.current.tabKey.wasPressedThisFrame)
        {
            // Se outro ZonaDescargaVeiculo já processou o Tab neste frame, ignora
            if (ultimoFrameAlternado == Time.frameCount) return;

            if (InventarioUIController.Instancia == null) return;

            // 1. Se o inventário já está aberto, qualquer Tab fecha imediatamente (sem precisar se afastar)
            if (InventarioUIController.Instancia.EstaAberto)
            {
                ultimoFrameAlternado = Time.frameCount;
                InventarioUIController.Instancia.FecharInventario();
                return;
            }

            // 2. Se está fechado, só abre se este veículo for o mais próximo dentro do alcance
            if (JogadorEstaPerto() && EhOVeiculoMaisProximo())
            {
                ultimoFrameAlternado = Time.frameCount;
                AbrirPopUpInventario();
            }
        }
    }

    private float ObterDistanciaJogador()
    {
        if (jogador == null) LocalizarJogador();
        if (jogador == null) return float.MaxValue;

        Transform pontoRef = pontoSaidaCaixas3D != null ? pontoSaidaCaixas3D : transform;
        return Vector3.Distance(jogador.position, pontoRef.position);
    }

    private bool JogadorEstaPerto()
    {
        return ObterDistanciaJogador() <= distanciaInteracao;
    }

    private bool EhOVeiculoMaisProximo()
    {
        float minhaDist = ObterDistanciaJogador();
        ZonaDescargaVeiculo[] todasZonas = FindObjectsByType<ZonaDescargaVeiculo>(FindObjectsSortMode.None);

        foreach (var zona in todasZonas)
        {
            if (zona == this || !zona.isActiveAndEnabled) continue;
            if (zona.ObterDistanciaJogador() < minhaDist)
                return false;
        }
        return true;
    }

    public void AbrirPopUpInventario()
    {
        if (inventarioAlvo == null || InventarioUIController.Instancia == null) return;

        Transform saida = pontoSaidaCaixas3D != null ? pontoSaidaCaixas3D : transform;
        InventarioUIController.Instancia.AbrirInventario(inventarioAlvo, saida);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!absorverCaixasSoltasNoTrigger || inventarioAlvo == null) return;

        BoxItem caixa = other.GetComponentInParent<BoxItem>();
        if (caixa != null && !caixa.EstaColetada && !caixa.Entregue)
        {
            inventarioAlvo.TentarAdicionarCaixa3D(caixa);
        }
    }
}