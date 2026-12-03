using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class OrganizadorMouse3D : MonoBehaviour
{
    [Header("Referências")]
    public Camera cameraPrincipal;
    public MonoBehaviour[] scriptsParaPausar;
    [Tooltip("Opcional: arraste aqui a CameraBauVeiculo para ativar a visão interna do caminhão.")]
    public CameraBauVeiculo cameraBau;
    [Tooltip("Opcional: painel de UI com as instruções de teclas que aparece no modo organização.")]
    public GameObject hudInstrucoesOrganizacao;

    [Header("Configurações de Movimento")]
    public float distanciaMaximaInteracao = 15f;
    public float tamanhoGridSnap = 0.05f;
    public float suavizacaoMovimento = 22f;
    public Key teclaAlternarModo = Key.Tab;

    [Header("Feedback Visual")]
    public Color corHover = new Color(1f, 0.92f, 0.4f, 1f);
    public Color corPosicaoValida = new Color(0.45f, 1f, 0.55f, 1f);
    public Color corPosicaoBloqueada = new Color(1f, 0.4f, 0.4f, 1f);

    private bool modoOrganizacao = false;
    private BoxItem caixaHover;
    private BoxItem caixaSelecionada;
    private ZonaCarga3D zonaAtual;

    private Quaternion rotacaoAtualExtra = Quaternion.identity;
    private Vector3 alvoLocalPosition;
    private Quaternion alvoLocalRotation;
    private Vector3 ultimaBaseValidaLocal;
    private Quaternion ultimaRotacaoValidaExtra;

    // Cache para restaurar as cores originais dos materiais sem sujar o projeto
    private readonly Dictionary<Renderer, Color[]> coresOriginaisCache = new Dictionary<Renderer, Color[]>();

    private void Start()
    {
        if (hudInstrucoesOrganizacao != null)
            hudInstrucoesOrganizacao.SetActive(false);
    }

    private void Update()
    {
        if (Keyboard.current == null || Mouse.current == null)
            return;

        if (Keyboard.current[teclaAlternarModo].wasPressedThisFrame)
        {
            AlternarModoOrganizacao(!modoOrganizacao);
        }

        if (!modoOrganizacao) return;

        // Se não estiver segurando nenhuma caixa, destaca a caixa sob o mouse (Hover)
        if (caixaSelecionada == null)
        {
            AtualizarHoverCaixa();

            if (Mouse.current.leftButton.wasPressedThisFrame)
            {
                TentarSelecionarCaixa();
            }
        }
        else
        {
            // R: Gira na horizontal (Y)
            if (Keyboard.current.rKey.wasPressedThisFrame)
                rotacaoAtualExtra = Quaternion.Euler(0f, 90f, 0f) * rotacaoAtualExtra;

            // G: Deita / levanta para frente (X) — livre de conflito com o engate (T) do caminhão
            if (Keyboard.current.gKey.wasPressedThisFrame)
                rotacaoAtualExtra = Quaternion.Euler(90f, 0f, 0f) * rotacaoAtualExtra;

            // Botão Direito ou Y: Tomba / levanta para o lado (Z)
            if (Mouse.current.rightButton.wasPressedThisFrame || Keyboard.current.yKey.wasPressedThisFrame)
                rotacaoAtualExtra = Quaternion.Euler(0f, 0f, 90f) * rotacaoAtualExtra;

            CalcularDestinoSuave();

            caixaSelecionada.transform.localPosition = Vector3.Lerp(
                caixaSelecionada.transform.localPosition,
                alvoLocalPosition,
                suavizacaoMovimento * Time.deltaTime
            );

            caixaSelecionada.transform.localRotation = Quaternion.Slerp(
                caixaSelecionada.transform.localRotation,
                alvoLocalRotation,
                suavizacaoMovimento * Time.deltaTime
            );

            if (Mouse.current.leftButton.wasReleasedThisFrame)
            {
                SoltarCaixa();
            }
        }
    }

    private void LateUpdate()
    {
        if (modoOrganizacao)
        {
            if (Cursor.lockState != CursorLockMode.None)
                Cursor.lockState = CursorLockMode.None;
            if (!Cursor.visible)
                Cursor.visible = true;
        }
    }

    public void AlternarModoOrganizacao(bool ativar)
    {
        if (!ativar)
        {
            if (caixaSelecionada != null)
                SoltarCaixa();
            LimparHover();
        }

        modoOrganizacao = ativar;
        Cursor.lockState = modoOrganizacao ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = modoOrganizacao;

        if (hudInstrucoesOrganizacao != null)
            hudInstrucoesOrganizacao.SetActive(modoOrganizacao);

        if (cameraBau != null)
            cameraBau.DefinirModoInspecao(modoOrganizacao);

        if (scriptsParaPausar != null)
        {
            foreach (var script in scriptsParaPausar)
            {
                if (script != null)
                    script.enabled = !modoOrganizacao;
            }
        }
    }

    private void AtualizarHoverCaixa()
    {
        if (cameraPrincipal == null) cameraPrincipal = Camera.main;

        Ray raio = cameraPrincipal.ScreenPointToRay(Mouse.current.position.ReadValue());
        RaycastHit[] hits = Physics.RaycastAll(raio, distanciaMaximaInteracao);

        float menorDist = float.MaxValue;
        BoxItem caixaSobCursor = null;

        foreach (var hit in hits)
        {
            if (hit.collider.isTrigger) continue;

            BoxItem caixa = hit.collider.GetComponentInParent<BoxItem>();
            if (caixa != null && caixa.transform.parent != null)
            {
                ZonaCarga3D zona = caixa.transform.parent.GetComponent<ZonaCarga3D>();
                if (zona != null && hit.distance < menorDist)
                {
                    menorDist = hit.distance;
                    caixaSobCursor = caixa;
                }
            }
        }

        if (caixaSobCursor != caixaHover)
        {
            LimparHover();
            caixaHover = caixaSobCursor;
            if (caixaHover != null)
                AplicarTintVisual(caixaHover, corHover);
        }
    }

    private void LimparHover()
    {
        if (caixaHover != null)
        {
            RestaurarVisual(caixaHover);
            caixaHover = null;
        }
    }

    private void TentarSelecionarCaixa()
    {
        if (caixaHover == null) return;

        ZonaCarga3D zona = caixaHover.transform.parent?.GetComponent<ZonaCarga3D>();
        if (zona == null) return;

        caixaSelecionada = caixaHover;
        caixaHover = null;
        zonaAtual = zona;
        rotacaoAtualExtra = Quaternion.identity;

        foreach (var alocada in zonaAtual.CaixasAlocadas)
        {
            if (alocada.item == caixaSelecionada)
            {
                rotacaoAtualExtra = alocada.rotacaoExtra;
                ultimaBaseValidaLocal = new Vector3(
                    (alocada.minLocal.x + alocada.maxLocal.x) / 2f,
                    alocada.minLocal.y,
                    (alocada.minLocal.z + alocada.maxLocal.z) / 2f
                );
                break;
            }
        }

        ultimaRotacaoValidaExtra = rotacaoAtualExtra;
        alvoLocalPosition = caixaSelecionada.transform.localPosition;
        alvoLocalRotation = caixaSelecionada.transform.localRotation;

        AplicarTintVisual(caixaSelecionada, corPosicaoValida);

        foreach (var col in caixaSelecionada.GetComponentsInChildren<Collider>())
            col.enabled = false;
    }

    private void CalcularDestinoSuave()
    {
        if (zonaAtual == null) return;

        Ray raio = cameraPrincipal.ScreenPointToRay(Mouse.current.position.ReadValue());
        RaycastHit[] hits = Physics.RaycastAll(raio, distanciaMaximaInteracao);

        bool encontrouSuperficie = false;
        float menorDistancia = float.MaxValue;
        Vector3 pontoImpactoMundo = Vector3.zero;
        float alturaBaseLocal = 0f;

        foreach (var hit in hits)
        {
            if (hit.collider.isTrigger) continue;

            BoxItem caixaAtingida = hit.collider.GetComponentInParent<BoxItem>();
            if (caixaAtingida == caixaSelecionada) continue;

            if (hit.distance < menorDistancia)
            {
                if (caixaAtingida != null && caixaAtingida.transform.parent == zonaAtual.transform)
                {
                    if (Vector3.Dot(hit.normal, zonaAtual.transform.up) > 0.7f)
                    {
                        menorDistancia = hit.distance;
                        pontoImpactoMundo = hit.point;
                        encontrouSuperficie = true;

                        foreach (var alocada in zonaAtual.CaixasAlocadas)
                        {
                            if (alocada.item == caixaAtingida)
                            {
                                alturaBaseLocal = alocada.maxLocal.y;
                                break;
                            }
                        }
                    }
                }
                else if (caixaAtingida == null && Vector3.Dot(hit.normal, zonaAtual.transform.up) > 0.7f)
                {
                    menorDistancia = hit.distance;
                    pontoImpactoMundo = hit.point;
                    alturaBaseLocal = 0f;
                    encontrouSuperficie = true;
                }
            }
        }

        if (!encontrouSuperficie)
        {
            Plane planoBase = new Plane(zonaAtual.transform.up, zonaAtual.transform.position);
            if (!planoBase.Raycast(raio, out float distPlano)) return;
            pontoImpactoMundo = raio.GetPoint(distPlano);
            alturaBaseLocal = 0f;
        }

        Vector3 pontoLocal = zonaAtual.transform.InverseTransformPoint(pontoImpactoMundo);

        Vector3 dimRotacionada = ZonaCarga3D.RotacionarDimensoes(caixaSelecionada.DimensoesReais, rotacaoAtualExtra);
        float limiteX = Mathf.Max(0f, (zonaAtual.tamanhoZona.x - dimRotacionada.x) / 2f);
        float limiteZ = Mathf.Max(0f, (zonaAtual.tamanhoZona.z - dimRotacionada.z) / 2f);

        float clampedX = Mathf.Clamp(pontoLocal.x, -limiteX, limiteX);
        float clampedZ = Mathf.Clamp(pontoLocal.z, -limiteZ, limiteZ);

        float targetX = tamanhoGridSnap > 0f ? Mathf.Round(clampedX / tamanhoGridSnap) * tamanhoGridSnap : clampedX;
        float targetZ = tamanhoGridSnap > 0f ? Mathf.Round(clampedZ / tamanhoGridSnap) * tamanhoGridSnap : clampedZ;

        bool encaixeLivre = false;

        Vector3 candidatoCompleto = new Vector3(targetX, alturaBaseLocal, targetZ);
        if (zonaAtual.PosicaoEhValida(caixaSelecionada, candidatoCompleto, rotacaoAtualExtra, out _, out _))
        {
            ultimaBaseValidaLocal = candidatoCompleto;
            ultimaRotacaoValidaExtra = rotacaoAtualExtra;
            encaixeLivre = true;
        }
        else
        {
            Vector3 candidatoX = new Vector3(targetX, alturaBaseLocal, ultimaBaseValidaLocal.z);
            if (zonaAtual.PosicaoEhValida(caixaSelecionada, candidatoX, rotacaoAtualExtra, out _, out _))
            {
                ultimaBaseValidaLocal = candidatoX;
                ultimaRotacaoValidaExtra = rotacaoAtualExtra;
                encaixeLivre = true;
            }

            Vector3 candidatoZ = new Vector3(ultimaBaseValidaLocal.x, alturaBaseLocal, targetZ);
            if (zonaAtual.PosicaoEhValida(caixaSelecionada, candidatoZ, rotacaoAtualExtra, out _, out _))
            {
                ultimaBaseValidaLocal = candidatoZ;
                ultimaRotacaoValidaExtra = rotacaoAtualExtra;
                encaixeLivre = true;
            }
            else if (rotacaoAtualExtra != ultimaRotacaoValidaExtra)
            {
                Vector3 candidatoRot = new Vector3(ultimaBaseValidaLocal.x, alturaBaseLocal, ultimaBaseValidaLocal.z);
                if (zonaAtual.PosicaoEhValida(caixaSelecionada, candidatoRot, rotacaoAtualExtra, out _, out _))
                {
                    ultimaBaseValidaLocal = candidatoRot;
                    ultimaRotacaoValidaExtra = rotacaoAtualExtra;
                    encaixeLivre = true;
                }
            }
        }

        // Atualiza a cor da caixa em tempo real (Verde = encaixe livre | Vermelho = bloqueado/sem espaço para girar)
        AplicarTintVisual(caixaSelecionada, encaixeLivre ? corPosicaoValida : corPosicaoBloqueada);

        alvoLocalPosition = caixaSelecionada.CalcularPosicaoPivoParaBase(ultimaBaseValidaLocal, ultimaRotacaoValidaExtra);
        alvoLocalRotation = ultimaRotacaoValidaExtra * caixaSelecionada.ObterRotacaoBase();
    }

    private void SoltarCaixa()
    {
        if (caixaSelecionada != null && zonaAtual != null)
        {
            zonaAtual.TentarAlocarManual(caixaSelecionada, ultimaBaseValidaLocal, ultimaRotacaoValidaExtra);
            caixaSelecionada.ReposicionarNaZona(zonaAtual.transform, ultimaBaseValidaLocal, ultimaRotacaoValidaExtra, true);
            RestaurarVisual(caixaSelecionada);
        }

        caixaSelecionada = null;
        zonaAtual = null;
    }

    private void AplicarTintVisual(BoxItem caixa, Color corDesejada)
    {
        if (caixa == null) return;

        foreach (Renderer rend in caixa.GetComponentsInChildren<Renderer>())
        {
            Material[] mats = rend.materials;
            if (!coresOriginaisCache.ContainsKey(rend))
            {
                Color[] originais = new Color[mats.Length];
                for (int i = 0; i < mats.Length; i++)
                {
                    originais[i] = mats[i].HasProperty("_BaseColor")
                        ? mats[i].GetColor("_BaseColor")
                        : mats[i].color;
                }
                coresOriginaisCache[rend] = originais;
            }

            Color[] baseColors = coresOriginaisCache[rend];
            for (int i = 0; i < mats.Length; i++)
            {
                Color misturada = baseColors[i] * corDesejada;
                if (mats[i].HasProperty("_BaseColor"))
                    mats[i].SetColor("_BaseColor", misturada);
                else
                    mats[i].color = misturada;
            }
        }
    }

    private void RestaurarVisual(BoxItem caixa)
    {
        if (caixa == null) return;

        foreach (Renderer rend in caixa.GetComponentsInChildren<Renderer>())
        {
            if (coresOriginaisCache.TryGetValue(rend, out Color[] originais))
            {
                Material[] mats = rend.materials;
                for (int i = 0; i < mats.Length && i < originais.Length; i++)
                {
                    if (mats[i].HasProperty("_BaseColor"))
                        mats[i].SetColor("_BaseColor", originais[i]);
                    else
                        mats[i].color = originais[i];
                }
            }
        }
    }
}