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

    private float tamanhoCelulaVeiculo;
    private float tamanhoCelulaEspera;
    private bool arrastando = false;
    private bool separandoUmaUnidade = false;
    private bool estaNaAreaEspera = false;
    private int estadoTemporario;
    private Vector2 posicaoOriginal;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null)
            canvasGroup = gameObject.AddComponent<CanvasGroup>();
    }

    public void Configurar(ItemArmazenado2D item, InventarioVeiculo2D inv, InventarioUIController controller, float celulaVeiculoPx, float celulaEsperaPx, bool naEspera = false)
    {
        dadosArmazenados = item;
        inventario = inv;
        uiController = controller;
        tamanhoCelulaVeiculo = celulaVeiculoPx;
        tamanhoCelulaEspera = celulaEsperaPx;
        estadoTemporario = item.estadoOrientacao;
        estaNaAreaEspera = naEspera;

        AtualizarTextoQuantidade(item.quantidadeAtual);
        AtualizarDimensaoVisual(estadoTemporario, estaNaAreaEspera);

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
            AtualizarDimensaoVisual(estadoTemporario, estaNaAreaEspera);
        }
    }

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

    private void AtualizarDimensaoVisual(int estado, bool modoEspera)
    {
        float celula = modoEspera ? tamanhoCelulaEspera : tamanhoCelulaVeiculo;
        Vector2Int dim = modoEspera
            ? dadosArmazenados.dados.ObterDimensoesNoGrid(TipoVeiculo.Caminhao, estado)
            : dadosArmazenados.dados.ObterDimensoesNoGrid(inventario.tipoVeiculo, estado);

        float larguraPx = dim.x * celula;
        float alturaPx = dim.y * celula;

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
        rectTransform.anchoredPosition = new Vector2(gridX * tamanhoCelulaVeiculo, -gridY * tamanhoCelulaVeiculo);
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;

        arrastando = true;
        posicaoOriginal = rectTransform.anchoredPosition;
        estadoTemporario = dadosArmazenados.estadoOrientacao;

        // Sobe para o PanelPopUp durante o arrasto para não ficar cortado por máscaras/containers
        if (uiController.rectPanelPopUp != null)
            transform.SetParent(uiController.rectPanelPopUp, true);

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

        // CASO A: Soltou FORA do menu PopUp -> Volta para o mundo 3D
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

        // CASO B: Soltou na ÁREA DE ESPERA
        if (soltouNaEspera)
        {
            Vector2 posLocalEspera = Vector2.zero;
            if (uiController.areaEsperaRect != null &&
                RectTransformUtility.ScreenPointToLocalPointInRectangle(uiController.areaEsperaRect, eventData.position, eventData.pressEventCamera, out Vector2 pontoLocal))
            {
                posLocalEspera = new Vector2(
                    pontoLocal.x + (uiController.areaEsperaRect.rect.width * uiController.areaEsperaRect.pivot.x) - (tamanhoCelulaEspera * 0.5f),
                    pontoLocal.y - (uiController.areaEsperaRect.rect.height * (1f - uiController.areaEsperaRect.pivot.y)) + (tamanhoCelulaEspera * 0.5f)
                );
            }

            if (separandoUmaUnidade && dadosArmazenados.quantidadeAtual > 1)
            {
                int ultimo = dadosArmazenados.caixas3DOrigem.Count - 1;
                BoxItem caixa3D = dadosArmazenados.caixas3DOrigem[ultimo];
                dadosArmazenados.caixas3DOrigem.RemoveAt(ultimo);
                dadosArmazenados.quantidadeAtual--;

                ItemArmazenado2D itemSeparado = new ItemArmazenado2D
                {
                    dados = dadosArmazenados.dados,
                    gridX = Mathf.RoundToInt(posLocalEspera.x),
                    gridY = Mathf.RoundToInt(posLocalEspera.y),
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
                dadosArmazenados.gridX = Mathf.RoundToInt(posLocalEspera.x);
                dadosArmazenados.gridY = Mathf.RoundToInt(posLocalEspera.y);
            }

            separandoUmaUnidade = false;
            uiController.RedesenharTodosOsItens();
            return;
        }

        // CASO C: Soltou DENTRO DO GRID DO VEÍCULO
        if (soltouNoGrid)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(uiController.containerGrid, eventData.position, eventData.pressEventCamera, out Vector2 pontoNoGrid);
            int destinoX = Mathf.RoundToInt(pontoNoGrid.x / tamanhoCelulaVeiculo);
            int destinoY = Mathf.RoundToInt(-pontoNoGrid.y / tamanhoCelulaVeiculo);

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
                    uiController.RedesenharTodosOsItens();
                    return;
                }
            }
        }

        // CASO D: Soltou em área inválida -> Redesenha na posição original
        separandoUmaUnidade = false;
        uiController.RedesenharTodosOsItens();
    }
}