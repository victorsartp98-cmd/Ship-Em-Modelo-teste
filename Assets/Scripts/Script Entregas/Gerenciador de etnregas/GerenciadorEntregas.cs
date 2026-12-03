using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class GerenciadorEntregas : MonoBehaviour
{
    public static GerenciadorEntregas Instancia { get; private set; }

    [Header("HUD Temporário (Opcional até criar o Celular)")]
    public TextMeshProUGUI textoContadorHUD;

    // Dados prontos para o futuro aplicativo do Celular ler
    public int TotalCaixasEntregues { get; private set; } = 0;
    public float PesoTotalEntregue { get; private set; } = 0f;
    public Dictionary<string, int> EntregasPorItem { get; private set; } = new Dictionary<string, int>();

    private void Awake()
    {
        Instancia = this;
        AtualizarTextoHUD();
    }

    public void RegistrarEntrega(BoxItem caixa)
    {
        if (caixa == null) return;

        TotalCaixasEntregues++;

        string nomeChave = caixa.dadosCarga != null ? caixa.dadosCarga.nomeExibicao : caixa.gameObject.name;
        float peso = caixa.dadosCarga != null ? caixa.dadosCarga.pesoUnitario : (caixa.TryGetComponent<Rigidbody>(out var rb) ? rb.mass : 1f);

        PesoTotalEntregue += peso;

        if (EntregasPorItem.ContainsKey(nomeChave))
            EntregasPorItem[nomeChave]++;
        else
            EntregasPorItem[nomeChave] = 1;

        AtualizarTextoHUD();
        Debug.Log($"Entrega concluída: {nomeChave} | Total entregue: {TotalCaixasEntregues}");
    }

    private void AtualizarTextoHUD()
    {
        if (textoContadorHUD != null)
        {
            textoContadorHUD.text = $"Caixas entregues:\n{TotalCaixasEntregues}";
        }
    }
}