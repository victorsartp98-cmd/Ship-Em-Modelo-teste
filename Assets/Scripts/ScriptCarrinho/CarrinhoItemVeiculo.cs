using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class CarrinhoItemVeiculo : MonoBehaviour
{
    [Header("Dados no Inventário 2D")]
    public DadosItemCarga dadosCarrinho;

    [Header("Interação com o Caminhão")]
    public InventarioVeiculo2D inventarioCaminhao;
    public Transform pontoDescargaCaminhao;
    public float distanciaMaximaGuardar = 4.5f;

    [Header("Estado")]
    public bool guardadoNoVeiculo = false;

    private CarrinhoDeMaoController carrinhoController;
    private Rigidbody[] todosRigidbodies;
    private Collider[] todosColisores;
    private bool dentroDaZonaCaminhao = false;

    private Dictionary<Transform, Vector3> posicoesLocaisIniciais = new Dictionary<Transform, Vector3>();
    private Dictionary<Transform, Quaternion> rotacoesLocaisIniciais = new Dictionary<Transform, Quaternion>();

    private void Awake()
    {
        carrinhoController = GetComponent<CarrinhoDeMaoController>();
        todosRigidbodies = GetComponentsInChildren<Rigidbody>(true);

        // Coleta apenas colliders normais (ignora WheelColliders para nunca reativá-los!)
        List<Collider> listaColisores = new List<Collider>();
        foreach (var col in GetComponentsInChildren<Collider>(true))
        {
            if (!(col is WheelCollider))
                listaColisores.Add(col);
        }
        todosColisores = listaColisores.ToArray();

        foreach (var rb in todosRigidbodies)
        {
            if (rb.transform != transform)
            {
                posicoesLocaisIniciais[rb.transform] = rb.transform.localPosition;
                rotacoesLocaisIniciais[rb.transform] = rb.transform.localRotation;
            }
        }
    }

    private InventarioVeiculo2D veiculoAtualTrigger;

    private void OnTriggerEnter(Collider other)
    {
        InventarioVeiculo2D inv = other.GetComponentInParent<InventarioVeiculo2D>();
        if (inv != null && (other.name.Contains("ZonaCarga") || other.GetComponent<ZonaDescargaVeiculo>() != null))
        {
            dentroDaZonaCaminhao = true;
            veiculoAtualTrigger = inv;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.name.Contains("ZonaCarga") || other.GetComponent<ZonaDescargaVeiculo>() != null)
        {
            dentroDaZonaCaminhao = false;
            veiculoAtualTrigger = null;
        }
    }

    public bool EstaPertoDeVeiculo(InventarioVeiculo2D veiculoAlvo = null)
    {
        if (veiculoAlvo != null) return true;
        if (dentroDaZonaCaminhao && veiculoAtualTrigger != null) return true;
        return EstaPertoDoCaminhao();
    }

    public bool TentarGuardarNoVeiculo(InventarioVeiculo2D veiculoDestino = null)
    {
        InventarioVeiculo2D alvo = veiculoDestino != null ? veiculoDestino : (veiculoAtualTrigger != null ? veiculoAtualTrigger : inventarioCaminhao);
        if (alvo == null) return false;

        BoxItem[] caixasNoCarrinho = GetComponentsInChildren<BoxItem>();
        if (caixasNoCarrinho.Length > 0)
        {
            Debug.Log("Descarregue as caixas do carrinho antes de guardá-lo!");
            return false;
        }

        if (alvo.TentarAdicionarObjetoEspecial(dadosCarrinho, this))
        {
            if (carrinhoController != null)
                carrinhoController.ForcarSaidaDoControle();

            guardadoNoVeiculo = true;
            dentroDaZonaCaminhao = false;
            veiculoAtualTrigger = null;
            transform.SetParent(null);

            foreach (var rb in todosRigidbodies)
            {
                if (!rb.isKinematic)
                {
                    rb.linearVelocity = Vector3.zero;
                    rb.angularVelocity = Vector3.zero;
                }
                rb.isKinematic = true;
            }

            foreach (var c in todosColisores)
                c.enabled = false;

            gameObject.SetActive(false);
            Debug.Log($"Carrinho de mão guardado em '{alvo.name}'!");
            return true;
        }

        Debug.Log($"Sem espaço em '{alvo.name}' para o carrinho de mão!");
        return false;
    }

    public bool EstaPertoDoCaminhao()
    {
        if (inventarioCaminhao == null) return false;
        if (dentroDaZonaCaminhao) return true;

        Transform pontoRef = pontoDescargaCaminhao != null ? pontoDescargaCaminhao : inventarioCaminhao.transform;
        return Vector3.Distance(transform.position, pontoRef.position) <= distanciaMaximaGuardar;
    }

    private void Update()
    {
        if (guardadoNoVeiculo) return;

        // Se o jogador estiver fora do controle do carrinho (soltou com Q), pode apertar G perto de qualquer veículo
        if (Keyboard.current != null && Keyboard.current.gKey.wasPressedThisFrame)
        {
            if (EstaPertoDeVeiculo())
                TentarGuardarNoVeiculo();
        }
    }

    public bool TentarGuardarNoCaminhao()
    {
        BoxItem[] caixasNoCarrinho = GetComponentsInChildren<BoxItem>();
        if (caixasNoCarrinho.Length > 0)
        {
            Debug.Log("Descarregue as caixas do carrinho antes de guardá-lo!");
            return false;
        }

        if (inventarioCaminhao.TentarAdicionarObjetoEspecial(dadosCarrinho, this))
        {
            // Libera o movimento do jogador imediatamente!
            if (carrinhoController != null)
                carrinhoController.ForcarSaidaDoControle();

            guardadoNoVeiculo = true;
            dentroDaZonaCaminhao = false;
            transform.SetParent(null);

            foreach (var rb in todosRigidbodies)
            {
                if (!rb.isKinematic)
                {
                    rb.linearVelocity = Vector3.zero;
                    rb.angularVelocity = Vector3.zero;
                }
                rb.isKinematic = true;
            }

            foreach (var c in todosColisores)
                c.enabled = false;

            gameObject.SetActive(false);
            Debug.Log("Carrinho de mão guardado no caminhão!");
            return true;
        }

        Debug.Log("Sem espaço no caminhão para o carrinho de mão!");
        return false;
    }

    public void RetirarParaMundo3D(Vector3 posSaida, Quaternion rotSaida)
    {
        guardadoNoVeiculo = false;
        dentroDaZonaCaminhao = false;

        // Garante que o carrinho volte solto no mundo, sem puxar para o jogador
        if (carrinhoController != null)
            carrinhoController.ForcarSaidaDoControle();

        foreach (var rb in todosRigidbodies) rb.isKinematic = true;
        foreach (var c in todosColisores) c.enabled = false;

        foreach (var kvp in posicoesLocaisIniciais)
        {
            if (kvp.Key != null)
            {
                kvp.Key.localPosition = kvp.Value;
                kvp.Key.localRotation = rotacoesLocaisIniciais[kvp.Key];
            }
        }

        Quaternion rotacaoEmPe = Quaternion.Euler(0f, rotSaida.eulerAngles.y, 0f);
        Vector3 posLivreChao = EncontrarPosicaoLivreCarrinho(posSaida, rotacaoEmPe);

        transform.rotation = rotacaoEmPe;
        transform.position = posLivreChao + Vector3.up * 0.75f;

        gameObject.SetActive(true);
        StartCoroutine(AtivarFisicaSuavemente());
    }

    private IEnumerator AtivarFisicaSuavemente()
    {
        yield return new WaitForFixedUpdate();

        foreach (var c in todosColisores)
            c.enabled = true;

        yield return new WaitForFixedUpdate();

        foreach (var rb in todosRigidbodies)
        {
            rb.isKinematic = false;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.WakeUp();
        }
    }

    private Vector3 EncontrarPosicaoLivreCarrinho(Vector3 centroBase, Quaternion rotacaoTeste)
    {
        float alturaChao = centroBase.y;
        if (Physics.Raycast(centroBase + Vector3.up * 2f, Vector3.down, out RaycastHit hit, 5f))
            alturaChao = hit.point.y;

        Vector3 halfExtents = new Vector3(0.65f, 0.7f, 0.65f);
        float[] raios = { 0f, 1.4f, 2.2f, 3.0f, 3.8f };
        int divisoes = 12;

        foreach (float raio in raios)
        {
            int passos = raio == 0f ? 1 : divisoes;
            for (int i = 0; i < passos; i++)
            {
                float angulo = i * (360f / passos);
                Vector3 offset = Quaternion.Euler(0f, angulo, 0f) * Vector3.forward * raio;

                Vector3 candidatoChao = new Vector3(centroBase.x + offset.x, alturaChao, centroBase.z + offset.z);
                Vector3 centroBox = candidatoChao + Vector3.up * 0.8f;

                Collider[] colisoresProximos = Physics.OverlapBox(centroBox, halfExtents, rotacaoTeste, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                bool ocupado = false;

                foreach (var col in colisoresProximos)
                {
                    if (col.transform.IsChildOf(transform)) continue;
                    if (col.gameObject.name.ToLower().Contains("floor")) continue;
                    ocupado = true;
                    break;
                }

                if (!ocupado)
                    return candidatoChao;
            }
        }

        return new Vector3(centroBase.x, alturaChao, centroBase.z);
    }


}