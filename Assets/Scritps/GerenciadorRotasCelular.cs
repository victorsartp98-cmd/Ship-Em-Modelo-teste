using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class GerenciadorRotasCelular : MonoBehaviour
{
    [Header("LISTA DE ENTREGAS")]
    public List<DadosEntrega> entregas = new List<DadosEntrega>();

    [Header("ITENS DA ROTA SORTEADA")]
    public List<ItemEntrega> ordemEntregasAtual = new List<ItemEntrega>();

    [Header("ENTREGA ATUAL")]
    public int indiceEntregaAtual = 0;

    [Header("TEXTOS DO CELULAR")]
    public TMP_Text nomeCliente;
    public TMP_Text endereco;
    public TMP_Text informacoesEntrega;

    private int ultimoIndiceExibido = -1;

    void Start()
    {
        MostrarEntregaAtual();
    }

    void Update()
    {
        if (indiceEntregaAtual != ultimoIndiceExibido)
        {
            MostrarEntregaAtual();
        }
    }

    public void DefinirOrdemEntregas(List<ItemEntrega> novaOrdem)
    {
        ordemEntregasAtual = new List<ItemEntrega>(novaOrdem);
        indiceEntregaAtual = 0;
        MostrarEntregaAtual();
    }

    public void MostrarEntregaAtual()
    {
        if (entregas == null || entregas.Count == 0)
        {
            Debug.LogWarning("Nenhuma entrega cadastrada!");
            return;
        }

        if (indiceEntregaAtual < 0 ||
            indiceEntregaAtual >= entregas.Count)
        {
            Debug.LogWarning("Indice de entrega invalido!");
            return;
        }

        DadosEntrega entrega = entregas[indiceEntregaAtual];

        if (entrega == null)
        {
            Debug.LogWarning("Dados da entrega nao encontrados!");
            return;
        }

        if (nomeCliente != null)
        {
            nomeCliente.text = "CLIENTE: " + entrega.nomeCliente;
        }

        if (endereco != null)
        {
            endereco.text = entrega.endereco;
        }

        string textoItem = "NENHUM";
        if (ordemEntregasAtual != null && indiceEntregaAtual < ordemEntregasAtual.Count)
        {
            textoItem = ordemEntregasAtual[indiceEntregaAtual].ToString().ToUpper();
        }

        if (informacoesEntrega != null)
        {
            informacoesEntrega.text =
                "ITEM: " + textoItem +
                "\nCATEGORIA: " + entrega.categoria.ToString().ToUpper() +
                "\nLEGALIDADE: " + entrega.legalidade.ToString().ToUpper() +
                "\n" + entrega.observacoes;
        }

        ultimoIndiceExibido = indiceEntregaAtual;

        Debug.Log("Entrega atual: " + entrega.nomeCliente + " | Item: " + textoItem);
    }

    public void SelecionarEntrega(int indice)
    {
        if (entregas == null ||
            indice < 0 ||
            indice >= entregas.Count)
        {
            Debug.LogWarning("Entrega nao encontrada!");
            return;
        }

        indiceEntregaAtual = indice;

        MostrarEntregaAtual();
    }

    [ContextMenu("Testar Proxima Entrega")]
    public void ProximaEntrega()
    {
        if (entregas == null || entregas.Count == 0)
        {
            Debug.LogWarning("Nenhuma entrega cadastrada!");
            return;
        }

        if (indiceEntregaAtual + 1 < entregas.Count)
        {
            indiceEntregaAtual++;
            MostrarEntregaAtual();
        }
        else
        {
            Debug.Log("Todas as entregas da rota foram concluidas!");
        }
    }
}