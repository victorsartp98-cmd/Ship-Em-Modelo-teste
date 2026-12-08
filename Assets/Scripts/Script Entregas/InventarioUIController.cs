using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class InventarioUIController : MonoBehaviour
{
    public static InventarioUIController Instancia { get; private set; }

    [Header("Painéis e Visual do Veículo")]
    public GameObject painelPopUp;
    public RectTransform rectPanelPopUp;      // Arraste o PanelPopUp aqui
    public RectTransform areaEsperaRect;      // Arraste o painel AreaEspera aqui
    public Image imagemFundoVeiculoTopView;
    public RectTransform containerGrid;
    public RectTransform containerItens;

    [Header("Prefabs e Tamanho da Célula")]
    public GameObject prefabSlotQuad;
    public ItemUI2D prefabItemUI;
    public float tamanhoCelulaPx = 44.5f;

    [Header("Ponto de Descarte 3D")]
    public Transform pontoDescarregarNoChao;

    [Header("Balão Flutuante (Opcional)")]
    public Transform alvoSeguirNaTela;
    public Vector3 offsetMundo = new Vector3(0f, 1.5f, 0f);
    public Vector2 offsetTelaPx = new Vector2(80f, 0f);

    [HideInInspector] public List<ItemArmazenado2D> itensEmEspera = new List<ItemArmazenado2D>();

    private InventarioVeiculo2D inventarioAtual;
    private List<GameObject> slotsGerados = new List<GameObject>();
    private List<ItemUI2D> itensUIGerados = new List<ItemUI2D>();

    public bool EstaAberto => painelPopUp != null && painelPopUp.activeSelf;

    [System.Serializable]
    public struct ConfigVisualVeiculoUI
    {
        public TipoVeiculo tipoVeiculo;
        public float tamanhoCelulaPx;
        public Vector2 posicaoGrid; // anchoredPosition do ContainerGrid e ContainerItens
    }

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
            // ... resto do código do LateUpdate

            if (painelPopUp != null && painelPopUp.activeSelf && alvoSeguirNaTela != null)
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
        // Devolve para o mundo 3D tudo que ficou na Área de Espera ao fechar o menu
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

        RedesenharTodosOsItens();

        if (inventarioAtual == null) return;

        if (imagemFundoVeiculoTopView != null && inventarioAtual.spriteTopViewPadrao != null)
            imagemFundoVeiculoTopView.sprite = inventarioAtual.spriteTopViewPadrao;

        int cols = inventarioAtual.ColunasAtuais;
        int lins = inventarioAtual.LinhasAtuais;

        Vector2 tamanhoTotalGrid = new Vector2(cols * tamanhoCelulaPx, lins * tamanhoCelulaPx);
        containerGrid.sizeDelta = tamanhoTotalGrid;

        for (int y = 0; y < lins; y++)
        {
            for (int x = 0; x < cols; x++)
            {
                GameObject slot = Instantiate(prefabSlotQuad, containerGrid);
                RectTransform rt = slot.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0, 1);
                rt.anchorMax = new Vector2(0, 1);
                rt.pivot = new Vector2(0, 1);
                rt.sizeDelta = new Vector2(tamanhoCelulaPx, tamanhoCelulaPx);
                rt.anchoredPosition = new Vector2(x * tamanhoCelulaPx, -y * tamanhoCelulaPx);
                slotsGerados.Add(slot);
            }
        }
    }

    public void RedesenharTodosOsItens()
    {
        foreach (var i in itensUIGerados)
        {
            if (i != null) Destroy(i.gameObject);
        }
        itensUIGerados.Clear();

        if (inventarioAtual == null) return;

        // 1. Itens dentro do veículo
        foreach (var item in inventarioAtual.ItensGuardados)
        {
            ItemUI2D ui = Instantiate(prefabItemUI, containerItens);
            ui.Configurar(item, inventarioAtual, this, tamanhoCelulaPx, false);
            itensUIGerados.Add(ui);
        }

        // 2. Itens na Área de Espera
        foreach (var itemEspera in itensEmEspera)
        {
            ItemUI2D ui = Instantiate(prefabItemUI, containerItens);
            ui.Configurar(itemEspera, inventarioAtual, this, tamanhoCelulaPx, true);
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