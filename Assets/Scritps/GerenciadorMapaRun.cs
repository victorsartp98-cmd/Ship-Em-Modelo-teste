using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using TMPro;

public class GerenciadorMapaRun : MonoBehaviour
{
    public static GerenciadorMapaRun Instance { get; private set; }

    [Header("Configuração do Mapa e Presets")]
    [SerializeField] private List<PontoFixoMapa> pontosFixos;
    [SerializeField] private List<PresetEntregasSO> presetsDisponiveis;
    [SerializeField] private GameObject prefabPontoAmarelo;
    [SerializeField] private Transform containerPontosMapa;

    [Header("UI do Celular")]
    [SerializeField] private Transform containerListaCelular;
    [SerializeField] private GameObject prefabItemCelular;

    [Header("UI do Tooltip (Hover no Mapa)")]
    [SerializeField] private GameObject painelTooltip;
    [SerializeField] private TextMeshProUGUI textoTooltip;

    private List<EntregaAtiva> entregasDaRun = new List<EntregaAtiva>();
    private bool runEmAndamento = false;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        EsconderTooltip();
    }

    public void IniciarRun(int numeroPreset)
    {
        if (runEmAndamento)
        {
            Debug.LogWarning("Finalize todas as entregas da run atual antes de sortear novamente.");
            return;
        }

        PresetEntregasSO preset = presetsDisponiveis.FirstOrDefault(p => p.numeroPreset == numeroPreset);
        if (preset == null)
        {
            Debug.LogError($"Preset {numeroPreset} não encontrado!");
            return;
        }

        if (preset.itensDoPreset.Count > pontosFixos.Count)
        {
            Debug.LogError("Existem mais itens no preset do que pontos fixos no mapa!");
            return;
        }

        LimparUI();
        entregasDaRun.Clear();

        List<string> itensEmbaralhados = Embaralhar(new List<string>(preset.itensDoPreset));
        List<PontoFixoMapa> pontosEmbaralhados = Embaralhar(new List<PontoFixoMapa>(pontosFixos));

        for (int i = 0; i < itensEmbaralhados.Count; i++)
        {
            PontoFixoMapa pontoEscolhido = pontosEmbaralhados[i];
            string itemEscolhido = itensEmbaralhados[i];

            EntregaAtiva novaEntrega = new EntregaAtiva
            {
                ponto = pontoEscolhido,
                item = itemEscolhido,
                entregue = false
            };

            GameObject marcador = Instantiate(prefabPontoAmarelo, pontoEscolhido.posicaoNoMapaUI);
            marcador.GetComponent<RectTransform>().anchoredPosition = Vector2.zero;

            marcador.GetComponent<PontoAmareloUI>().Configurar(novaEntrega);
            novaEntrega.marcadorInstanciado = marcador;

            entregasDaRun.Add(novaEntrega);
        }

        runEmAndamento = true;
        AtualizarCelular();
    }

    // Conclui pela ID exata da doca/ponto no mapa
    public void ConcluirEntrega(string idPonto)
    {
        EntregaAtiva entrega = entregasDaRun.FirstOrDefault(e => e.ponto.idPonto == idPonto && !e.entregue);
        if (entrega == null) return;

        ProcessarConclusao(entrega);
    }

    // NOVO: Conclui automaticamente quando a ZonaEntregaDestino recebe a caixa correspondente
    public bool TentarConcluirPorItemEData(string idPontoDoca, string nomeItemEntregue)
    {
        if (!runEmAndamento) return false;

        // Procura se existe uma entrega ativa para essa doca específica e com esse item
        EntregaAtiva entrega = entregasDaRun.FirstOrDefault(e =>
            !e.entregue &&
            (string.IsNullOrEmpty(idPontoDoca) || e.ponto.idPonto.Equals(idPontoDoca, System.StringComparison.OrdinalIgnoreCase)) &&
            e.item.Equals(nomeItemEntregue, System.StringComparison.OrdinalIgnoreCase));

        if (entrega == null) return false;

        ProcessarConclusao(entrega);
        return true;
    }

    private void ProcessarConclusao(EntregaAtiva entrega)
    {
        entrega.entregue = true;

        if (entrega.marcadorInstanciado != null)
            Destroy(entrega.marcadorInstanciado);

        EsconderTooltip();
        AtualizarCelular();

        if (!entregasDaRun.Any(e => !e.entregue))
        {
            FinalizarRun();
        }
    }

    private void FinalizarRun()
    {
        runEmAndamento = false;
        entregasDaRun.Clear();
        Debug.Log("Run concluída! Novos presets liberados.");
    }

    private void AtualizarCelular()
    {
        foreach (Transform child in containerListaCelular)
            Destroy(child.gameObject);

        foreach (var entrega in entregasDaRun.Where(e => !e.entregue))
        {
            GameObject itemUI = Instantiate(prefabItemCelular, containerListaCelular);
            TextMeshProUGUI texto = itemUI.GetComponentInChildren<TextMeshProUGUI>();

            texto.text = $"<b>{entrega.ponto.nomeCliente}</b>\n{entrega.ponto.nomeRua}";
        }
    }

    public void MostrarTooltip(EntregaAtiva dados, Vector2 posicaoTela)
    {
        if (painelTooltip == null) return;
        painelTooltip.SetActive(true);
        painelTooltip.transform.position = posicaoTela + new Vector2(15f, -15f);

        if (textoTooltip != null)
        {
            textoTooltip.text = $"<b>Cliente:</b> {dados.ponto.nomeCliente}\n" +
                                $"<b>Rua:</b> {dados.ponto.nomeRua}\n" +
                                $"<b>Item:</b> {dados.item}";
        }
    }

    public void EsconderTooltip()
    {
        if (painelTooltip != null)
            painelTooltip.SetActive(false);
    }

    private void LimparUI()
    {
        if (pontosFixos != null)
        {
            foreach (var ponto in pontosFixos)
            {
                if (ponto.posicaoNoMapaUI != null)
                {
                    foreach (Transform child in ponto.posicaoNoMapaUI)
                        Destroy(child.gameObject);
                }
            }
        }

        if (containerListaCelular != null)
        {
            foreach (Transform child in containerListaCelular)
                Destroy(child.gameObject);
        }
    }

    private List<T> Embaralhar<T>(List<T> lista)
    {
        for (int i = lista.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (lista[i], lista[j]) = (lista[j], lista[i]);
        }
        return lista;
    }
}