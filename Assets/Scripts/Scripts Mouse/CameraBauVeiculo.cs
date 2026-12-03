using UnityEngine;
using UnityEngine.InputSystem;

public class CameraBauVeiculo : MonoBehaviour
{
    [Header("Distância de Ativação")]
    public Transform playerTransform;
    public float distanciaMaximaParaInspecionar = 8f;

    [Header("Referências")]
    public Camera cameraPrincipal;
    [Tooltip("Ponto na entrada traseira do baú (onde a câmera começa).")]
    public Transform pontoInicioBau;
    [Tooltip("Ponto próximo ao fundo do baú (limite máximo de avanço do zoom).")]
    public Transform pontoFundoBau;

    [Header("Controles de Navegação no Baú")]
    public float velocidadeScrollProfundidade = 0.08f;
    public float velocidadePanLateralVertical = 2.5f;
    public Vector2 limitesDeslocamentoLateral = new Vector2(-0.8f, 0.8f);
    public Vector2 limitesDeslocamentoVertical = new Vector2(-0.4f, 0.8f);
    public float suavizacaoCamera = 12f;

    [Header("Ângulo de Visão")]
    [Tooltip("Inclinação leve para baixo (em graus) para facilitar ver o piso e o topo das pilhas.")]
    public float inclinacaoVerticalGraus = 18f;

    private bool inspecionando = false;
    private float fatorProfundidade = 0f; // 0 = Início (porta), 1 = Fundo (cabine)
    private Vector2 offsetPanAtual = Vector2.zero;

    private Transform parentOriginalCamera;
    private Vector3 posLocalOriginalCamera;
    private Quaternion rotLocalOriginalCamera;

    [Header("Integração com Veículo da Equipe")]
    public TrailerController trailerController;
    public ZonaCarga3D zonaCargaBau;

    private void Update()
    {
        if (!inspecionando || cameraPrincipal == null || pontoInicioBau == null || pontoFundoBau == null)
            return;

        // 1. Scroll do mouse controla a profundidade (Início <-> Meio <-> Fundo do baú)
        if (Mouse.current != null)
        {
            float scrollY = Mouse.current.scroll.ReadValue().y;
            if (Mathf.Abs(scrollY) > 0.01f)
            {
                // Normaliza o scroll (geralmente vem em múltiplos de 120 no Windows)
                float delta = Mathf.Sign(scrollY) * velocidadeScrollProfundidade;
                fatorProfundidade = Mathf.Clamp01(fatorProfundidade + delta);
            }
        }

        // 2. WASD / Setas permitem olhar por cima das pilhas ou pelos corredores laterais
        if (Keyboard.current != null)
        {
            Vector2 panInput = Vector2.zero;
            if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) panInput.x += 1f;
            if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) panInput.x -= 1f;
            if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) panInput.y += 1f;
            if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) panInput.y -= 1f;

            offsetPanAtual.x = Mathf.Clamp(
                offsetPanAtual.x + panInput.x * velocidadePanLateralVertical * Time.deltaTime,
                limitesDeslocamentoLateral.x,
                limitesDeslocamentoLateral.y
            );

            offsetPanAtual.y = Mathf.Clamp(
                offsetPanAtual.y + panInput.y * velocidadePanLateralVertical * Time.deltaTime,
                limitesDeslocamentoVertical.x,
                limitesDeslocamentoVertical.y
            );
        }

        // Calcula a posição alvo ao longo do trilho Início -> Fundo + deslocamento lateral/vertical
        Vector3 posicaoBaseTrilho = Vector3.Lerp(pontoInicioBau.position, pontoFundoBau.position, fatorProfundidade);
        Vector3 deslocamentoMundo =
            pontoInicioBau.right * offsetPanAtual.x +
            pontoInicioBau.up * offsetPanAtual.y;

        Vector3 destinoCamera = posicaoBaseTrilho + deslocamentoMundo;
        Quaternion rotacaoAlvo = pontoInicioBau.rotation * Quaternion.Euler(inclinacaoVerticalGraus, 0f, 0f);

        cameraPrincipal.transform.position = Vector3.Lerp(
            cameraPrincipal.transform.position,
            destinoCamera,
            suavizacaoCamera * Time.deltaTime
        );

        cameraPrincipal.transform.rotation = Quaternion.Slerp(
            cameraPrincipal.transform.rotation,
            rotacaoAlvo,
            suavizacaoCamera * Time.deltaTime
        );
    }

    public void DefinirModoInspecao(bool ativar)
    {
        if (cameraPrincipal == null) cameraPrincipal = Camera.main;
        if (cameraPrincipal == null || pontoInicioBau == null || pontoFundoBau == null) return;

        if (ativar && !inspecionando)
        {
            // Se o jogador estiver ativo na cena (a pé) e longe do baú, ignora e deixa a câmera no jogador
            if (playerTransform != null && playerTransform.gameObject.activeInHierarchy)
            {
                float dist = Vector3.Distance(playerTransform.position, pontoInicioBau.position);
                if (dist > distanciaMaximaParaInspecionar)
                    return;
            }

            parentOriginalCamera = cameraPrincipal.transform.parent;
            posLocalOriginalCamera = cameraPrincipal.transform.localPosition;
            rotLocalOriginalCamera = cameraPrincipal.transform.localRotation;

            cameraPrincipal.transform.SetParent(null);
            fatorProfundidade = 0f;
            offsetPanAtual = Vector2.zero;
            inspecionando = true;

            if (trailerController != null)
                trailerController.bloqueadoPorOrganizacao = true;
        }
        else if (!ativar && inspecionando)
        {
            inspecionando = false;

            cameraPrincipal.transform.SetParent(parentOriginalCamera);
            cameraPrincipal.transform.localPosition = posLocalOriginalCamera;
            cameraPrincipal.transform.localRotation = rotLocalOriginalCamera;

            if (trailerController != null)
            {
                trailerController.bloqueadoPorOrganizacao = false;

                if (zonaCargaBau != null)
                {
                    float pesoTotal = 0f;
                    foreach (var alocada in zonaCargaBau.CaixasAlocadas)
                    {
                        if (alocada.item != null)
                            pesoTotal += alocada.item.peso;
                    }
                    trailerController.AtualizarPesoCarga(pesoTotal);
                }
            }
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (pontoInicioBau == null || pontoFundoBau == null) return;

        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(pontoInicioBau.position, pontoFundoBau.position);
        Gizmos.DrawWireSphere(pontoInicioBau.position, 0.15f);
        Gizmos.DrawWireSphere(pontoFundoBau.position, 0.15f);
    }
}