using UnityEngine;
using UnityEngine.InputSystem;

public class BoxCollector : MonoBehaviour
{
    [Header("Referências")]
    public Camera cameraJogador;
    [Tooltip("Ponto vazio filho da câmera onde a caixa fica visível enquanto o jogador segura.")]
    public Transform pontoSegurarNaMao;

    [Header("Limites de Força do Jogador")]
    public float pesoMaximoNaMao = 15f;
    public float distanciaInteracao = 5f;

    [Header("Controles")]
    public Key teclaInteragir = Key.E;
    public Key teclaSoltarChao = Key.G;
    public Key teclaAbrirInventario = Key.Tab;

    private BoxItem caixaNaMao;
    public bool SegurandoCaixa => caixaNaMao != null;

    private void Update()
    {
        if (Keyboard.current == null) return;

        // Se o menu 2D já estiver aberto, Tab ou Escape fecha o menu
        if (InventarioUIController.Instancia != null &&
            InventarioUIController.Instancia.painelPopUp != null &&
            InventarioUIController.Instancia.painelPopUp.activeSelf)
        {
            if (Keyboard.current[teclaAbrirInventario].wasPressedThisFrame || Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                InventarioUIController.Instancia.FecharInventario();
            }
            return;
        }

        if (Keyboard.current[teclaInteragir].wasPressedThisFrame)
            ProcessarInteracao();

        if (Keyboard.current[teclaSoltarChao].wasPressedThisFrame && caixaNaMao != null)
            SoltarCaixaNoChao();

        if (Keyboard.current[teclaAbrirInventario].wasPressedThisFrame)
            TentarAbrirInventarioProximo();
    }

    private void ProcessarInteracao()
    {
        if (cameraJogador == null) cameraJogador = Camera.main;
        Ray raio = cameraJogador.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

        if (!Physics.Raycast(raio, out RaycastHit hit, distanciaInteracao))
            return;

        // 1. Se está segurando uma caixa na mão -> guarda no veículo
        if (caixaNaMao != null)
        {
            ZonaDescargaVeiculo zona = hit.collider.GetComponentInParent<ZonaDescargaVeiculo>();
            InventarioVeiculo2D invVeiculo = zona != null ? zona.inventarioAlvo : hit.collider.GetComponentInParent<InventarioVeiculo2D>();

            if (invVeiculo != null)
            {
                BoxItem caixaParaGuardar = caixaNaMao;
                if (invVeiculo.TentarAdicionarCaixa3D(caixaParaGuardar))
                {
                    caixaNaMao = null;
                    Debug.Log($"Guardado no baú 2D: {caixaParaGuardar.nomeCaixa}");
                }
                else
                {
                    Debug.Log("Sem espaço livre no inventário 2D deste veículo!");
                }
            }
        }
        // 2. Se está com a mão vazia -> pega caixa leve no chão
        else
        {
            BoxItem caixa = hit.collider.GetComponentInParent<BoxItem>();
            if (caixa != null && !caixa.EstaColetada && !caixa.Entregue)
            {
                float pesoItem = caixa.ObterPesoTotal();
                if (pesoItem > pesoMaximoNaMao)
                {
                    Debug.Log($"Muito pesado ({pesoItem} kg)! Máximo na mão: {pesoMaximoNaMao} kg.");
                    return;
                }

                PegarCaixaNaMao(caixa);
            }
        }
    }

    private void PegarCaixaNaMao(BoxItem caixa)
    {
        caixaNaMao = caixa;
        caixaNaMao.EstaColetada = true;

        Rigidbody rb = caixaNaMao.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.isKinematic = true;
            rb.useGravity = false;
        }

        foreach (var col in caixaNaMao.GetComponentsInChildren<Collider>())
            col.enabled = false;

        Transform ancora = pontoSegurarNaMao != null ? pontoSegurarNaMao : cameraJogador.transform;
        caixaNaMao.transform.SetParent(ancora);
        caixaNaMao.transform.localPosition = pontoSegurarNaMao != null ? Vector3.zero : new Vector3(0f, -0.35f, 1.1f);
        caixaNaMao.transform.localRotation = Quaternion.identity;
    }

    private void SoltarCaixaNoChao()
    {
        if (caixaNaMao == null) return;
        Vector3 posSaida = cameraJogador.transform.position + cameraJogador.transform.forward * 1.2f;
        caixaNaMao.RetirarParaMundo3D(posSaida, Quaternion.identity);
        caixaNaMao = null;
    }

    private void TentarAbrirInventarioProximo()
    {
        if (InventarioUIController.Instancia == null)
        {
            Debug.LogWarning("InventarioUIController não encontrado ativo na cena!");
            return;
        }

        // Procura qualquer InventarioVeiculo2D ou ZonaDescargaVeiculo em um raio de 5 metros do jogador
        Collider[] proximos = Physics.OverlapSphere(transform.position, 5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);

        foreach (var col in proximos)
        {
            ZonaDescargaVeiculo zona = col.GetComponentInParent<ZonaDescargaVeiculo>();
            if (zona != null)
            {
                zona.AbrirPopUpInventario();
                Debug.Log("Menu 2D aberto via Zona de Descarga.");
                return;
            }

            InventarioVeiculo2D inv = col.GetComponentInParent<InventarioVeiculo2D>();
            if (inv != null)
            {
                InventarioUIController.Instancia.AbrirInventario(inv, inv.transform);
                Debug.Log("Menu 2D aberto via Inventário do Veículo.");
                return;
            }
        }

        Debug.Log("Nenhum veículo com inventário 2D encontrado num raio de 5m.");
    }
}