using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[System.Serializable]
public struct PerfilVisualVeiculoUI
{
    public TipoVeiculo tipoVeiculo;
    [Header("1. Arte do Veículo (ImageVeiculo)")]
    [Tooltip("Posição (Anchored Position) da imagem do veículo dentro do PanelPopUp.")]
    public Vector2 posicaoImagemVeiculo;
    [Tooltip("Escala proporcional da arte nativa do veículo (ex: 1.0 = tamanho original, 1.3 = 30% maior).")]
    public float escalaImagemVeiculo;

    [Header("2. Grade de Slots (ContainerGrid)")]
    [Tooltip("Posição (Anchored Position) da grade em relação ao canto superior esquerdo do ImageVeiculo.")]
    public Vector2 posicaoGrid;
    [Tooltip("Tamanho em pixels de cada quadrado da grade deste veículo.")]
    public float tamanhoCelulaPx;
}

public class InventarioUIController : MonoBehaviour
{
    public static InventarioUIController Instancia { get; private set; }

    [Header("Painéis e Visual do Veículo")]
    public GameObject painelPopUp;
    public RectTransform rectPanelPopUp;
    public RectTransform areaEsperaRect;
    public Image imagemFundoVeiculoTopView;
    public RectTransform containerGrid;
    public RectTransform containerItens;

    [Header("Prefabs e Escalas")]
    public GameObject prefabSlotQuad;
    public ItemUI2D prefabItemUI;
    [Tooltip("Tamanho fixo em pixels de cada unidade do item quando estiver na Área de Espera.")]
    public float tamanhoCelulaAreaEspera = 42f;

    [Header("Configuração Visual por Veículo (Editar no Inspector)")]
    public List<PerfilVisualVeiculoUI> perfisVisuais = new List<PerfilVisualVeiculoUI>()
    {
        new PerfilVisualVeiculoUI
        {
            tipoVeiculo = TipoVeiculo.Caminhao,
            posicaoImagemVeiculo = new Vector2(319f, -54f),
            escalaImagemVeiculo = 0.93f,
            posicaoGrid = new Vector2(28f, -170f),
            tamanhoCelulaPx = 44.5f
        },
        new PerfilVisualVeiculoUI
        {
            tipoVeiculo = TipoVeiculo.Carro,
            posicaoImagemVeiculo = new Vector2(290f, -80f),
            escalaImagemVeiculo = 1.25f,
            posicaoGrid = new Vector2(66f, -315f),
            tamanhoCelulaPx = 17.5f
        }
    };

    [Header("Ponto de Descarte 3D")]
    public Transform pontoDescarregarNoChao;

    [Header("Balão Flutuante (Opcional)")]
    public Transform alvoSeguirNaTela;
    public Vector3 offsetMundo = new Vector3(0f, 1.5f, 0f);
    public Vector2 offsetTelaPx = new Vector2(80f, 0f);

    [HideInInspector] public List<ItemArmazenado2D> itensEmEspera = new List<ItemArmazenado2D>();

    private InventarioVeiculo2D inventarioAtual;
    private float celulaAtualVeiculo = 44.5f;
    private List<GameObject> slotsGerados = new List<GameObject>();
    private List<ItemUI2D> itensUIGerados = new List<ItemUI2D>();

    public bool EstaAberto => painelPopUp != null && painelPopUp.activeSelf;

    private void Awake()
    {
        Instancia = this;
        if (painelPopUp != null) painelPopUp.SetActive(false);
    }

    private void LateUpdate()
    {
        if (painelPopUp != null && painelPopUp.activeSelf)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            if (alvoSeguirNaTela != null)
            {
                Camera cam = Camera.main;
                if (cam != null)
                {
                    Vector3 posTela = cam.WorldToScreenPoint(alvoSeguirNaTela.position + offsetMundo);
                    RectTransform rt = painelPopUp.GetComponent<RectTransform>();
                    float maxX = Screen.width - rt.rect.width - 20f;
                    float maxY = Screen.height - (rt.rect.height / 2f) - 20f;
                    float minY = (rt.rect.height / 2f) + 20f;

                    posTela.x = Mathf.Clamp(posTela.x + offsetTelaPx.x, 20f, Mathf.Max(20f, maxX));
                    posTela.y = Mathf.Clamp(posTela.y + offsetTelaPx.y, minY, Mathf.Max(minY, maxY));

                    painelPopUp.transform.position = posTela;
                }
            }
        }
    }

    public PerfilVisualVeiculoUI ObterPerfilVisual(TipoVeiculo tipo)
    {
        foreach (var perfil in perfisVisuais)
        {
            if (perfil.tipoVeiculo == tipo)
                return perfil;
        }

        return new PerfilVisualVeiculoUI
        {
            tipoVeiculo = tipo,
            posicaoImagemVeiculo = new Vector2(300f, -60f),
            escalaImagemVeiculo = 1f,
            posicaoGrid = Vector2.zero,
            tamanhoCelulaPx = 40f
        };
    }

    public void AbrirInventario(InventarioVeiculo2D inventario, Transform pontoSaida3D)
    {
        inventarioAtual = inventario;
        if (pontoSaida3D != null) pontoDescarregarNoChao = pontoSaida3D;

        if (inventarioAtual.trailerController != null)
            inventarioAtual.trailerController.bloqueadoPorOrganizacao = true;

        painelPopUp.SetActive(true);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        ConstruirVisualGrid();
    }

    public void FecharInventario()
    {
        if (inventarioAtual != null && itensEmEspera.Count > 0)
        {
            Vector3 posSaida = pontoDescarregarNoChao != null ? pontoDescarregarNoChao.position : inventarioAtual.transform.position;
            Quaternion rotSaida = pontoDescarregarNoChao != null ? pontoDescarregarNoChao.rotation : Quaternion.identity;

            foreach (var itemEspera in itensEmEspera)
            {
                inventarioAtual.DevolverItemCompletoParaMundo(itemEspera, posSaida, rotSaida);
            }
            itensEmEspera.Clear();
        }

        if (inventarioAtual != null && inventarioAtual.trailerController != null)
            inventarioAtual.trailerController.bloqueadoPorOrganizacao = false;

        painelPopUp.SetActive(false);
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        inventarioAtual = null;
    }

    public void ConstruirVisualGrid()
    {
        foreach (var s in slotsGerados) Destroy(s);
        slotsGerados.Clear();

        if (inventarioAtual == null) return;

        PerfilVisualVeiculoUI perfil = ObterPerfilVisual(inventarioAtual.tipoVeiculo);
        celulaAtualVeiculo = perfil.tamanhoCelulaPx;

        if (imagemFundoVeiculoTopView != null)
        {
            if (inventarioAtual.spriteTopViewPadrao != null)
                imagemFundoVeiculoTopView.sprite = inventarioAtual.spriteTopViewPadrao;

            imagemFundoVeiculoTopView.preserveAspect = true;
            imagemFundoVeiculoTopView.SetNativeSize();
            imagemFundoVeiculoTopView.rectTransform.anchoredPosition = perfil.posicaoImagemVeiculo;
            float escala = perfil.escalaImagemVeiculo > 0.01f ? perfil.escalaImagemVeiculo : 1f;
            imagemFundoVeiculoTopView.rectTransform.localScale = new Vector3(escala, escala, 1f);
        }

        float invEscala = (perfil.escalaImagemVeiculo > 0.01f) ? (1f / perfil.escalaImagemVeiculo) : 1f;
        containerGrid.localScale = new Vector3(invEscala, invEscala, 1f);
        containerItens.localScale = new Vector3(invEscala, invEscala, 1f);

        containerGrid.anchorMin = new Vector2(0, 1);
        containerGrid.anchorMax = new Vector2(0, 1);
        containerGrid.pivot = new Vector2(0, 1);
        containerGrid.anchoredPosition = perfil.posicaoGrid;

        containerItens.anchorMin = new Vector2(0, 1);
        containerItens.anchorMax = new Vector2(0, 1);
        containerItens.pivot = new Vector2(0, 1);
        containerItens.anchoredPosition = perfil.posicaoGrid;

        int cols = inventarioAtual.ColunasAtuais;
        int lins = inventarioAtual.LinhasAtuais;

        Vector2 tamanhoTotalGrid = new Vector2(cols * celulaAtualVeiculo, lins * celulaAtualVeiculo);
        containerGrid.sizeDelta = tamanhoTotalGrid;
        containerItens.sizeDelta = tamanhoTotalGrid;

        for (int y = 0; y < lins; y++)
        {
            for (int x = 0; x < cols; x++)
            {
                GameObject slot = Instantiate(prefabSlotQuad, containerGrid);
                RectTransform rt = slot.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0, 1);
                rt.anchorMax = new Vector2(0, 1);
                rt.pivot = new Vector2(0, 1);
                rt.sizeDelta = new Vector2(celulaAtualVeiculo, celulaAtualVeiculo);
                rt.anchoredPosition = new Vector2(x * celulaAtualVeiculo, -y * celulaAtualVeiculo);
                slotsGerados.Add(slot);
            }
        }

        RedesenharTodosOsItens();
    }

    public void RedesenharTodosOsItens()
    {
        foreach (var i in itensUIGerados)
        {
            if (i != null) Destroy(i.gameObject);
        }
        itensUIGerados.Clear();

        if (inventarioAtual == null) return;

        // 1. Itens dentro do veículo (usam o containerItens e o tamanho de célula do veículo)
        foreach (var item in inventarioAtual.ItensGuardados)
        {
            ItemUI2D ui = Instantiate(prefabItemUI, containerItens);
            ui.Configurar(item, inventarioAtual, this, celulaAtualVeiculo, tamanhoCelulaAreaEspera, false);
            itensUIGerados.Add(ui);
        }

        // 2. Itens na Área de Espera (usam o areaEsperaRect como pai e tamanho fixo legível)
        Transform paiEspera = areaEsperaRect != null ? (Transform)areaEsperaRect : containerItens;
        foreach (var itemEspera in itensEmEspera)
        {
            ItemUI2D ui = Instantiate(prefabItemUI, paiEspera);
            ui.Configurar(itemEspera, inventarioAtual, this, celulaAtualVeiculo, tamanhoCelulaAreaEspera, true);
            itensUIGerados.Add(ui);
        }
    }

    public void DescarregarItemParaMundo(ItemArmazenado2D item)
    {
        if (inventarioAtual == null || pontoDescarregarNoChao == null) return;

        inventarioAtual.RemoverUmaUnidadeParaMundo(item, pontoDescarregarNoChao.position, Quaternion.identity);
        RedesenharTodosOsItens();
    }
}