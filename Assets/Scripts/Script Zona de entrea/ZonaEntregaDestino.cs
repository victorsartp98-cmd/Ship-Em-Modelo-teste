using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ZonaEntregaDestino : MonoBehaviour
{
    [Header("Identificação do Cliente / Doca")]
    public string nomePontoEntrega = "Doca Cliente A";

    [Header("Filtro Opcional")]
    public bool filtrarPorItemEspecifico = false;
    public DadosItemCarga itemAceito;

    [Header("Comportamento ao Entregar")]
    public float delayConfirmacao = 0.4f;
    public bool destruirCaixaAposEntrega = true;

    private readonly HashSet<BoxItem> caixasEmProcessamento = new HashSet<BoxItem>();

    private void OnTriggerEnter(Collider other)
    {
        VerificarCollider(other);
    }

    private void OnTriggerStay(Collider other)
    {
        VerificarCollider(other);
    }

    private void VerificarCollider(Collider other)
    {
        BoxItem caixa = other.GetComponentInParent<BoxItem>();
        if (caixa == null || caixa.Entregue || caixa.EstaColetada) return;
        if (caixasEmProcessamento.Contains(caixa)) return;

        // Verifica o filtro opcional lendo o DadosItemCarga do BoxItem (se existir)
        DadosItemCarga dadosDaCaixa = ObterDadosItem(caixa);
        if (filtrarPorItemEspecifico && itemAceito != null && dadosDaCaixa != itemAceito)
            return;

        caixasEmProcessamento.Add(caixa);
        StartCoroutine(ConfirmarEntregaCoroutine(caixa));
    }

    private IEnumerator ConfirmarEntregaCoroutine(BoxItem caixa)
    {
        yield return new WaitForSeconds(delayConfirmacao);

        if (caixa == null || caixa.Entregue || caixa.EstaColetada)
        {
            caixasEmProcessamento.Remove(caixa);
            yield break;
        }

        caixa.Entregue = true;

        // Registra no GerenciadorEntregas
        if (GerenciadorEntregas.Instancia != null)
        {
            GerenciadorEntregas.Instancia.SendMessage("RegistrarEntregaCaixa", caixa, SendMessageOptions.DontRequireReceiver);
        }

        // Atualiza diretamente o texto "Caixas entregues: X" no Canvas
        AtualizarTextoContadorUI();

        caixasEmProcessamento.Remove(caixa);

        if (destruirCaixaAposEntrega)
            Destroy(caixa.gameObject);
    }

    private DadosItemCarga ObterDadosItem(BoxItem caixa)
    {
        var campo = caixa.GetType().GetField("dadosItemCarga") ?? caixa.GetType().GetField("dados") ?? caixa.GetType().GetField("dadosCarga");
        if (campo != null)
            return campo.GetValue(caixa) as DadosItemCarga;
        return null;
    }

    private static int totalEntreguesUI = 0;

    private void AtualizarTextoContadorUI()
    {
        totalEntreguesUI++;

        // Procura o objeto "Caixas entregues" na cena e atualiza o texto (TMP ou Text legado)
        GameObject objTexto = GameObject.Find("Caixas entregues");
        if (objTexto != null)
        {
            var tmp = objTexto.GetComponentInChildren<TMPro.TMP_Text>();
            if (tmp != null)
                tmp.text = $"Caixas\nentregues:\n{totalEntreguesUI}";

            var uiText = objTexto.GetComponentInChildren<UnityEngine.UI.Text>();
            if (uiText != null)
                uiText.text = $"Caixas\nentregues:\n{totalEntreguesUI}";
        }
    }
}