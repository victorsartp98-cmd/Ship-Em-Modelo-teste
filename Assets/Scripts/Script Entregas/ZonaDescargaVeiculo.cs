using UnityEngine;

public class ZonaDescargaVeiculo : MonoBehaviour
{
    [Header("Referências do Veículo")]
    public InventarioVeiculo2D inventarioAlvo;
    [Tooltip("Ponto vazio atrás do veículo onde a caixa 3D reaparece se for removida do inventário 2D.")]
    public Transform pontoSaidaCaixas3D;

    [Header("Automação")]
    [Tooltip("Se ativado, qualquer caixa solta dentro deste trigger entra automaticamente no inventário 2D.")]
    public bool absorverCaixasSoltasNoTrigger = false;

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