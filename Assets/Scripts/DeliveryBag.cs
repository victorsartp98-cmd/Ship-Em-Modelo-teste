using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

[System.Serializable]
public class PedidoEntrega
{
    public string idDestino;
    public string descricao;
    public float valorRecompensa = 15f;
    [Range(0f, 100f)] public float integridade = 100f;
}

[RequireComponent(typeof(Rigidbody))]
public class DeliveryBag : MonoBehaviour
{
    [Header("Configurações da Bag")]
    [SerializeField] private GameObject visualBag;
    [SerializeField] private int capacidadeMaxima = 3;
    [SerializeField] private float pesoPorPedido = 4f;

    [Header("Dano por Batida (Física)")]
    [Tooltip("Velocidade mínima de impacto para chacoalhar/danificar os pedidos.")]
    [SerializeField] private float impactoMinimoDano = 4.5f;
    [SerializeField] private float multiplicadorDano = 3.5f;

    [Header("Pedidos Atuais na Bag")]
    [SerializeField] private List<PedidoEntrega> pedidosNaBag = new List<PedidoEntrega>();

    [Header("Eventos (Para UI e Sons)")]
    public UnityEvent onBagAtualizada;
    public UnityEvent<PedidoEntrega> onPedidoEntregue;
    public UnityEvent onPedidoDanificado;

    private Rigidbody rb;
    private float massaOriginalMoto;

    public int QuantidadeAtual => pedidosNaBag.Count;
    public int CapacidadeMaxima => capacidadeMaxima;
    public bool EstaCheia => pedidosNaBag.Count >= capacidadeMaxima;
    public IReadOnlyList<PedidoEntrega> Pedidos => pedidosNaBag;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        massaOriginalMoto = rb.mass;
    }

    public void EquiparBag(bool equipada)
    {
        if (visualBag != null)
            visualBag.SetActive(equipada);
    }

    public bool AdicionarPedido(PedidoEntrega novoPedido)
    {
        if (EstaCheia)
        {
            Debug.Log("A bag está cheia! Entregue um pedido antes de pegar outro.");
            return false;
        }

        pedidosNaBag.Add(novoPedido);
        AtualizarPesoMoto();
        onBagAtualizada?.Invoke();

        Debug.Log($"Pedido coletado: {novoPedido.descricao} | Destino: {novoPedido.idDestino} ({pedidosNaBag.Count}/{capacidadeMaxima})");
        return true;
    }

    public bool EntregarPedido(string idDestino, out PedidoEntrega pedidoEntregue, out float pagamentoFinal)
    {
        pedidoEntregue = null;
        pagamentoFinal = 0f;

        for (int i = 0; i < pedidosNaBag.Count; i++)
        {
            if (pedidosNaBag[i].idDestino == idDestino)
            {
                pedidoEntregue = pedidosNaBag[i];
                pedidosNaBag.RemoveAt(i);

                // Calcula o pagamento proporcional à integridade da entrega
                float fatorQualidade = Mathf.Clamp01(pedidoEntregue.integridade / 100f);
                pagamentoFinal = Mathf.Round(pedidoEntregue.valorRecompensa * fatorQualidade * 100f) / 100f;

                AtualizarPesoMoto();
                onPedidoEntregue?.Invoke(pedidoEntregue);
                onBagAtualizada?.Invoke();

                Debug.Log($"Entrega concluída! Integridade: {pedidoEntregue.integridade:F0}% | Ganho: R$ {pagamentoFinal:F2}");
                return true;
            }
        }

        return false;
    }

    public bool PossuiPedidoPara(string idDestino)
    {
        for (int i = 0; i < pedidosNaBag.Count; i++)
        {
            if (pedidosNaBag[i].idDestino == idDestino)
                return true;
        }
        return false;
    }

    private void AtualizarPesoMoto()
    {
        rb.mass = massaOriginalMoto + (pedidosNaBag.Count * pesoPorPedido);
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (pedidosNaBag.Count == 0) return;

        float forcaImpacto = collision.relativeVelocity.magnitude;
        if (forcaImpacto < impactoMinimoDano) return;

        float dano = (forcaImpacto - impactoMinimoDano) * multiplicadorDano;

        for (int i = 0; i < pedidosNaBag.Count; i++)
        {
            pedidosNaBag[i].integridade = Mathf.Max(0f, pedidosNaBag[i].integridade - dano);
        }

        onPedidoDanificado?.Invoke();
        onBagAtualizada?.Invoke();
        Debug.Log($"Impacto na moto! Integridade dos pedidos reduzida em {dano:F1}%.");
    }
}