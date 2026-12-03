using UnityEngine;

public class BoxItem : MonoBehaviour
{
    [Header("Orientacao no Carrinho de Mao")]
    [Tooltip("Se marcado, o item sera tombado 90 graus para viajar em pe encostado na grade do carrinho (ideal para pianos, geladeiras, etc).")]
    public bool transportarEmPeNoCarrinho = false;
    public bool itemUnicoOcupaPlataforma = false;
    public Vector3 rotacaoExtraNoCarrinho = new Vector3(90f, 0f, 0f);
    [Tooltip("Ajuste fino de posicao (X, Y, Z) quando estiver em pe na plataforma do carrinho.")]
    public Vector3 offsetPosicaoNoCarrinho = Vector3.zero;

    [Header("Configuração Inventário 2D (Novo)")]
    public DadosItemCarga dadosCarga;
    public int quantidadeNaCaixa = 1;

    [Header("Configuração Física 3D (Legado / Carrinho)")]
    public string nomeCaixa = "Caixa";
    public float peso = 1f;

    public bool EstaColetada = false;
    public bool Entregue = false;

    public Vector3 DimensoesReais { get; private set; }
    public Vector3 OffsetCentroLocal { get; private set; }

    private Quaternion rotacaoOriginal;
    private bool medidasCalculadas = false;
    private Rigidbody rb;
    private Collider[] colisores;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        colisores = GetComponentsInChildren<Collider>();
        GarantirMedidasCalculadas();

        // Sincroniza nome e peso caso o ScriptableObject esteja preenchido
        if (dadosCarga != null)
        {
            nomeCaixa = dadosCarga.nomeExibicao;
            peso = dadosCarga.pesoUnitario * quantidadeNaCaixa;
        }
    }

    // =========================================================
    // MÉTODOS DO NOVO INVENTÁRIO 2D (TOP VIEW)
    // =========================================================

    public float ObterPesoTotal()
    {
        if (dadosCarga != null)
            return dadosCarga.pesoUnitario * quantidadeNaCaixa;
        return peso;
    }

    public void GuardarNoInventario2D()
    {
        EstaColetada = true;
        gameObject.SetActive(false);
    }

    public void RetirarParaMundo3D(Vector3 posicaoMundo, Quaternion rotacaoMundo)
    {
        EstaColetada = false;
        transform.SetParent(null);
        transform.position = posicaoMundo;
        transform.rotation = rotacaoMundo;
        gameObject.SetActive(true);

        if (colisores != null)
        {
            foreach (var col in colisores)
                if (col != null) col.enabled = true;
        }

        if (rb != null)
        {
            rb.isKinematic = false;
            rb.useGravity = true;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }
    }

    // =========================================================
    // MÉTODOS LEGADOS (CARRINHO DE MÃO, BOX COLLECTOR E ENTREGA)
    // =========================================================

    public Vector3 CalcularDimensoesReais()
    {
        GarantirMedidasCalculadas();
        return DimensoesReais;
    }

    private void GarantirMedidasCalculadas()
    {
        if (medidasCalculadas) return;

        rotacaoOriginal = transform.rotation;
        Quaternion rotacaoAlinhada = Quaternion.Euler(rotacaoOriginal.eulerAngles.x, 0f, rotacaoOriginal.eulerAngles.z);
        Quaternion rotacaoAntes = transform.rotation;
        transform.rotation = rotacaoAlinhada;
        Physics.SyncTransforms();

        Collider[] cols = GetComponentsInChildren<Collider>();
        Bounds boundsCombinados = new Bounds(transform.position, Vector3.zero);
        bool encontrouCollider = false;

        foreach (Collider col in cols)
        {
            if (!encontrouCollider)
            {
                boundsCombinados = col.bounds;
                encontrouCollider = true;
            }
            else
            {
                boundsCombinados.Encapsulate(col.bounds);
            }
        }

        if (encontrouCollider)
        {
            DimensoesReais = boundsCombinados.size;
            OffsetCentroLocal = transform.position - boundsCombinados.center;
        }
        else
        {
            DimensoesReais = new Vector3(0.5f, 0.5f, 0.5f);
            OffsetCentroLocal = Vector3.zero;
        }

        transform.rotation = rotacaoAntes;
        Physics.SyncTransforms();
        medidasCalculadas = true;
    }

    public Quaternion ObterRotacaoBase()
    {
        GarantirMedidasCalculadas();
        return Quaternion.Euler(rotacaoOriginal.eulerAngles.x, 0f, rotacaoOriginal.eulerAngles.z);
    }

    public Vector3 CalcularPosicaoPivoParaBase(Vector3 posicaoCentroBaseLocal, Quaternion rotacaoExtraLocal)
    {
        GarantirMedidasCalculadas();
        Vector3 dimRotacionada = ZonaCarga3D.RotacionarDimensoes(DimensoesReais, rotacaoExtraLocal);
        Vector3 centroDesejado = posicaoCentroBaseLocal + new Vector3(0f, dimRotacionada.y / 2f, 0f);
        return centroDesejado + (rotacaoExtraLocal * OffsetCentroLocal);
    }

    public bool Carregar(Transform novoPai, Vector3 posicaoLocal, Quaternion rotacaoLocal)
    {
        if (EstaColetada || Entregue)
            return false;

        EstaColetada = true;

        if (TryGetComponent<Rigidbody>(out Rigidbody rb))
        {
            rb.isKinematic = true;
            rb.useGravity = false;
        }

        if (TryGetComponent<Collider>(out Collider col))
        {
            col.enabled = false;
        }

        transform.SetParent(novoPai);
        transform.localPosition = posicaoLocal;
        transform.localRotation = rotacaoLocal;

        return true;
    }

    public void ReposicionarNaZona(Transform zonaTransform, Vector3 posicaoCentroBaseLocal, Quaternion rotacaoExtraLocal, bool manterColisorAtivo)
    {
        GarantirMedidasCalculadas();

        transform.SetParent(zonaTransform, false);
        transform.localRotation = rotacaoExtraLocal * ObterRotacaoBase();
        transform.localPosition = CalcularPosicaoPivoParaBase(posicaoCentroBaseLocal, rotacaoExtraLocal);

        foreach (Collider col in GetComponentsInChildren<Collider>())
            col.enabled = manterColisorAtivo;

        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.isKinematic = true;
            rb.useGravity = false;
        }
    }

    public void ObterTransformNoCarrinho(
        Vector3 posicaoPivoPlataforma,
        Quaternion rotacaoPlataforma,
        out Vector3 posicaoFinalLocal,
        out Quaternion rotacaoFinalLocal)
    {
        if (transportarEmPeNoCarrinho)
        {
            rotacaoFinalLocal = Quaternion.Euler(rotacaoExtraNoCarrinho);
            posicaoFinalLocal = offsetPosicaoNoCarrinho;
        }
        else
        {
            rotacaoFinalLocal = rotacaoPlataforma;
            posicaoFinalLocal = posicaoPivoPlataforma + offsetPosicaoNoCarrinho;
        }
    }

    public void Descarregar(Vector3 posicaoChaoMundo, Quaternion rotacaoExtraMundo)
    {
        GarantirMedidasCalculadas();

        transform.SetParent(null);
        transform.rotation = rotacaoExtraMundo * ObterRotacaoBase();
        transform.position = CalcularPosicaoPivoParaBase(posicaoChaoMundo, rotacaoExtraMundo);

        EstaColetada = false;
        Entregue = false;

        foreach (Collider col in GetComponentsInChildren<Collider>())
            col.enabled = true;

        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.isKinematic = true;
            rb.useGravity = false;
        }
    }

    public void Coletar()
    {
        EstaColetada = true;
        gameObject.SetActive(false);
    }
}