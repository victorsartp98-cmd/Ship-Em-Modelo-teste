using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

public class ItemUI2D : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
{
    public Image imagemItem;
    public TextMeshProUGUI textoQuantidade;

    private ItemArmazenado2D dadosArmazenados;
    private InventarioVeiculo2D inventario;
    private InventarioUIController uiController;
    private RectTransform rectTransform;
    private CanvasGroup canvasGroup;

    private float tamanhoCelula;
    private bool arrastando = false;
    private bool separandoUmaUnidade = false;
    private bool estaNaAreaEspera = false;
    private int estadoTemporario;
    private Vector2 posicaoOriginal;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        canvasGroup = gameObject.AddComponent<CanvasGroup>();
    }

    public void Configurar(ItemArmazenado2D item, InventarioVeiculo2D inv, InventarioUIController controller, float celulaPx, bool naEspera = false)
    {
        dadosArmazenados = item;
        inventario = inv;
        uiController = controller;
        tamanhoCelula = celulaPx;
        estadoTemporario = item.estadoOrientacao;
        estaNaAreaEspera = naEspera;

        AtualizarTextoQuantidade(item.quantidadeAtual);
        AtualizarDimensaoVisual(estadoTemporario);

        if (estaNaAreaEspera)
            rectTransform.anchoredPosition = new Vector2(item.gridX, item.gridY);
        else
            PosicionarNaCelula(item.gridX, item.gridY);
    }

    private void AtualizarTextoQuantidade(int qtd)
    {
        if (textoQuantidade != null)
        {
            textoQuantidade.gameObject.SetActive(qtd > 1);
            textoQuantidade.text = $"x{qtd}";
        }
    }

    private void Update()
    {
        if (arrastando && Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
        {
            int totalEstados = dadosArmazenados.dados.ObterTotalEstados();
            estadoTemporario = (estadoTemporario + 1) % totalEstados;
            AtualizarDimensaoVisual(estadoTemporario);
        }
    }

    // Duplo clique com o BOTÃO ESQUERDO em um stack (x2, x3...) separa 1 unidade automaticamente
    public void OnPointerClick(PointerEventData eventData)
    {
        if (arrastando || estaNaAreaEspera) return;

        if (eventData.button == PointerEventData.InputButton.Left &&
            eventData.clickCount == 2 &&
            dadosArmazenados.quantidadeAtual > 1)
        {
            if (inventario.SepararUnidadeAutomatico(dadosArmazenados))
            {
                uiController.RedesenharTodosOsItens();
            }
        }
    }

    private void AtualizarDimensaoVisual(int estado)
    {
        Vector2Int dim = dadosArmazenados.dados.ObterDimensoesNoGrid(inventario.tipoVeiculo, estado);
        float larguraPx = dim.x * tamanhoCelula;
        float alturaPx = dim.y * tamanhoCelula;

        rectTransform.anchorMin = new Vector2(0, 1);
        rectTransform.anchorMax = new Vector2(0, 1);
        rectTransform.pivot = new Vector2(0, 1);
        rectTransform.localRotation = Quaternion.identity;
        rectTransform.sizeDelta = new Vector2(larguraPx, alturaPx);

        if (imagemItem != null)
        {
            RectTransform imgRect = imagemItem.rectTransform;
            imgRect.anchorMin = new Vector2(0.5f, 0.5f);
            imgRect.anchorMax = new Vector2(0.5f, 0.5f);
            imgRect.pivot = new Vector2(0.5f, 0.5f);
            imgRect.anchoredPosition = Vector2.zero;
            imagemItem.preserveAspect = true;

            if (estado == 2 && dadosArmazenados.dados.spriteEmPe != null)
            {
                imagemItem.sprite = dadosArmazenados.dados.spriteEmPe;
                imgRect.localRotation = Quaternion.identity;
                imgRect.sizeDelta = new Vector2(larguraPx, alturaPx);
            }
            else if (estado == 1)
            {
                imagemItem.sprite = dadosArmazenados.dados.spriteTopView;
                imgRect.localRotation = Quaternion.Euler(0, 0, -90f);
                imgRect.sizeDelta = new Vector2(alturaPx, larguraPx);
            }
            else
            {
                imagemItem.sprite = dadosArmazenados.dados.spriteTopView;
                imgRect.localRotation = Quaternion.identity;
                imgRect.sizeDelta = new Vector2(larguraPx, alturaPx);
            }
        }
    }

    private void PosicionarNaCelula(int gridX, int gridY)
    {
        rectTransform.anchoredPosition = new Vector2(gridX * tamanhoCelula, -gridY * tamanhoCelula);
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        // Só permite arrastar com o botão esquerdo do mouse
        if (eventData.button != PointerEventData.InputButton.Left) return;

        arrastando = true;
        posicaoOriginal = rectTransform.anchoredPosition;
        estadoTemporario = dadosArmazenados.estadoOrientacao;

        bool shiftOuCtrl = Keyboard.current != null &&
                           (Keyboard.current.leftShiftKey.isPressed || Keyboard.current.leftCtrlKey.isPressed);

        separandoUmaUnidade = shiftOuCtrl && dadosArmazenados.quantidadeAtual > 1;

        if (separandoUmaUnidade)
            AtualizarTextoQuantidade(1);

        canvasGroup.alpha = 0.75f;
        canvasGroup.blocksRaycasts = false;
        transform.SetAsLastSibling();
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!arrastando) return;
        rectTransform.position = eventData.position;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (!arrastando) return;

        arrastando = false;
        canvasGroup.alpha = 1f;
        canvasGroup.blocksRaycasts = true;

        bool soltouNoGrid = RectTransformUtility.RectangleContainsScreenPoint(uiController.containerGrid, eventData.position, eventData.pressEventCamera);
        bool soltouNaEspera = uiController.areaEsperaRect != null &&
                              RectTransformUtility.RectangleContainsScreenPoint(uiController.areaEsperaRect, eventData.position, eventData.pressEventCamera);
        bool dentroDoPopUp = uiController.rectPanelPopUp != null &&
                             RectTransformUtility.RectangleContainsScreenPoint(uiController.rectPanelPopUp, eventData.position, eventData.pressEventCamera);

        // CASO A: Soltou FORA do menu PopUp -> Volta para o mundo 3D imediatamente
        if (!dentroDoPopUp)
        {
            Vector3 posSaida = uiController.pontoDescarregarNoChao != null ? uiController.pontoDescarregarNoChao.position : inventario.transform.position;
            Quaternion rotSaida = uiController.pontoDescarregarNoChao != null ? uiController.pontoDescarregarNoChao.rotation : Quaternion.identity;

            if (separandoUmaUnidade && dadosArmazenados.quantidadeAtual > 1)
            {
                inventario.RemoverUmaUnidadeParaMundo(dadosArmazenados, posSaida, rotSaida);
            }
            else
            {
                uiController.itensEmEspera.Remove(dadosArmazenados);
                inventario.DevolverItemCompletoParaMundo(dadosArmazenados, posSaida, rotSaida);
            }

            separandoUmaUnidade = false;
            uiController.RedesenharTodosOsItens();
            return;
        }

        // CASO B: Soltou na ÁREA DE ESPERA -> Tira do caminhão mas mantém em 2D no menu
        if (soltouNaEspera)
        {
            if (separandoUmaUnidade && dadosArmazenados.quantidadeAtual > 1)
            {
                int ultimo = dadosArmazenados.caixas3DOrigem.Count - 1;
                BoxItem caixa3D = dadosArmazenados.caixas3DOrigem[ultimo];
                dadosArmazenados.caixas3DOrigem.RemoveAt(ultimo);
                dadosArmazenados.quantidadeAtual--;

                ItemArmazenado2D itemSeparado = new ItemArmazenado2D
                {
                    dados = dadosArmazenados.dados,
                    gridX = Mathf.RoundToInt(rectTransform.anchoredPosition.x),
                    gridY = Mathf.RoundToInt(rectTransform.anchoredPosition.y),
                    estadoOrientacao = estadoTemporario,
                    quantidadeAtual = 1
                };
                itemSeparado.caixas3DOrigem.Add(caixa3D);
                uiController.itensEmEspera.Add(itemSeparado);
            }
            else
            {
                if (!estaNaAreaEspera)
                {
                    inventario.RemoverParaAreaEspera(dadosArmazenados);
                    uiController.itensEmEspera.Add(dadosArmazenados);
                }
                dadosArmazenados.estadoOrientacao = estadoTemporario;
                dadosArmazenados.gridX = Mathf.RoundToInt(rectTransform.anchoredPosition.x);
                dadosArmazenados.gridY = Mathf.RoundToInt(rectTransform.anchoredPosition.y);
            }

            separandoUmaUnidade = false;
            uiController.RedesenharTodosOsItens();
            return;
        }

        // CASO C: Soltou DENTRO DO GRID DO CAMINHÃO
        if (soltouNoGrid)
        {
            int destinoX = Mathf.RoundToInt(rectTransform.anchoredPosition.x / tamanhoCelula);
            int destinoY = Mathf.RoundToInt(-rectTransform.anchoredPosition.y / tamanhoCelula);

            if (estaNaAreaEspera)
            {
                if (inventario.InserirDeAreaEspera(dadosArmazenados, destinoX, destinoY, estadoTemporario))
                {
                    uiController.itensEmEspera.Remove(dadosArmazenados);
                    uiController.RedesenharTodosOsItens();
                    return;
                }
            }
            else
            {
                if (separandoUmaUnidade)
                {
                    separandoUmaUnidade = false;
                    if (inventario.SepararUnidadeParaPosicao(dadosArmazenados, destinoX, destinoY, estadoTemporario))
                    {
                        uiController.RedesenharTodosOsItens();
                        return;
                    }
                }
                else if (inventario.TentarEmpilharManualmente(dadosArmazenados, destinoX, destinoY, estadoTemporario))
                {
                    uiController.RedesenharTodosOsItens();
                    return;
                }
                else if (inventario.PodePosicionar(dadosArmazenados.dados, destinoX, destinoY, estadoTemporario, dadosArmazenados))
                {
                    inventario.MoverItemNaGrade(dadosArmazenados, destinoX, destinoY, estadoTemporario);
                    PosicionarNaCelula(destinoX, destinoY);
                    return;
                }
            }
        }

        // CASO D: Soltou em área inválida -> Volta para onde estava
        separandoUmaUnidade = false;
        AtualizarTextoQuantidade(dadosArmazenados.quantidadeAtual);
        estadoTemporario = dadosArmazenados.estadoOrientacao;
        AtualizarDimensaoVisual(estadoTemporario);
        rectTransform.anchoredPosition = posicaoOriginal;
    }
}