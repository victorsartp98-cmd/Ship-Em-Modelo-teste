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

    private void Start()
    {
        if (inventarioAlvo == null)
            inventarioAlvo = GetComponentInParent<InventarioVeiculo2D>();

        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
            jogador = playerObj.transform;
    }

    private void Update()
    {
        if (Keyboard.current == null || inventarioAlvo == null) return;

        if (Keyboard.current.tabKey.wasPressedThisFrame)
        {
            if (InventarioUIController.Instancia == null)
            {
                Debug.LogWarning("InventarioUIController.Instancia não encontrado na cena!");
                return;
            }

            if (InventarioUIController.Instancia.EstaAberto)
            {
                InventarioUIController.Instancia.FecharInventario();
                return;
            }

            if (JogadorEstaPerto())
            {
                AbrirPopUpInventario();
            }
        }
    }

    private bool JogadorEstaPerto()
    {
        if (jogador == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null) jogador = playerObj.transform;
        }
        if (jogador == null) return false;

        Transform pontoRef = pontoSaidaCaixas3D != null ? pontoSaidaCaixas3D : transform;
        return Vector3.Distance(jogador.position, pontoRef.position) <= distanciaInteracao;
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