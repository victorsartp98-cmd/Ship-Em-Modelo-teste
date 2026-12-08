using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class CarrinhoDeMaoController : MonoBehaviour
{
    [Header("Referencias")]
    public Transform jogador;
    public CharacterController controladorJogador;
    public PlayerMovement movimentoJogador;
    public Camera cameraJogador;
    public Transform pontoCarga;

    [Header("Dimensoes da Plataforma (Limites Fisicos)")]
    [Tooltip("Largura (X), Altura maxima (Y) e Profundidade (Z) da area util de carga.")]
    public Vector3 tamanhoPlataforma = new Vector3(1.1f, 2.0f, 1.1f);
    public float folgaEntreCaixas = 0.03f;

    [Header("Entrega")]
    public Transform pontoEntrega;
    public ZonaCarga3D zonaEntrega;

    [Tooltip("Arraste aqui o Trailer 1 (ou veículo) para descarregar do carrinho direto no inventário 2D.")]
    public InventarioVeiculo2D inventarioVeiculoAlvo;
    public ContadorEntregas contadorEntregas;
    public float distanciaEntrega = 2.5f;
    public float espacoEntreCaixas = 0.6f;

    [Header("Configuracoes")]
    public int capacidadeMaxima = 5;

    [Header("Sistema de Peso")]
    public float pesoMaximo = 100f;

    [SerializeField]
    private float pesoAtual = 0f;

    public float PesoAtual => pesoAtual;
    public float PesoDisponivel => pesoMaximo - pesoAtual;
    public float distanciaInteracao = 2.5f;
    public float raioCarga = 2.5f;
    public float distanciaFrente = 1.2f;
    public float velocidadeCarrinho = 5f;
    public float velocidadeAcompanhamento = 10f;

    private bool controlandoCarrinho = false;
    private float velocidadeVertical = 0f;

    // Estrutura interna para rastrear onde cada caixa foi encaixada
    private struct CaixaAlocada
    {
        public BoxItem item;
        public Vector3 minLocal; // Canto inferior esquerdo traseiro
        public Vector3 maxLocal; // Canto superior direito frontal
    }

    private readonly List<CaixaAlocada> caixasAlocadas = new List<CaixaAlocada>();

    private void Start()
    {
        // Garante que ao dar Play o carrinho comece com a física estabilizada e sem pular
        ForcarSaidaDoControle();
    }

    private void Update()
    {
        if (Keyboard.current == null)
            return;

        if (Keyboard.current.eKey.wasPressedThisFrame)
        {
            if (!controlandoCarrinho)
                TentarEntrarNoCarrinho();
            else
                TentarCarregarCaixa();
        }

        if (controlandoCarrinho)
        {
            if (Keyboard.current.fKey.wasPressedThisFrame)
                TentarDescarregar();

            if (Keyboard.current.qKey.wasPressedThisFrame)
            {
                ForcarSaidaDoControle();
                Debug.Log("Você saiu do controle do carrinho.");
            }

            MoverCarrinho();
        }
    }

    /// <summary>
    /// Libera o jogador do controle do carrinho (chamado automaticamente ao guardar o carrinho no caminhão).
    /// </summary>
    public void ForcarSaidaDoControle()
    {
        controlandoCarrinho = false;
        velocidadeVertical = 0f;
        DefinirFisicaControle(false); // Devolve a física limpa ao soltar
        if (movimentoJogador != null)
            movimentoJogador.enabled = true;
    }

    private void TentarEntrarNoCarrinho()
    {
        if (jogador == null) return;

        float distancia = Vector3.Distance(jogador.position, transform.position);
        if (distancia > distanciaInteracao)
        {
            Debug.Log("Aproxime-se do carrinho para controlá-lo.");
            return;
        }

        controlandoCarrinho = true;
        DefinirFisicaControle(true); // Trava a física para o Lerp mover suavemente sem tremer!
        if (movimentoJogador != null)
            movimentoJogador.enabled = false;

        Debug.Log("Você está controlando o carrinho!");
    }

    private void DefinirFisicaControle(bool emControlePeloJogador)
    {
        foreach (var rb in GetComponentsInChildren<Rigidbody>(true))
        {
            if (!rb.isKinematic)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
            rb.isKinematic = emControlePeloJogador;
        }
    }

    private BoxItem EncontrarCaixaProxima()
    {
        if (pontoCarga == null) return null;

        Collider[] colisores = Physics.OverlapSphere(pontoCarga.position, raioCarga);
        BoxItem caixaMaisProxima = null;
        float menorDistancia = float.MaxValue;

        foreach (Collider colisor in colisores)
        {
            BoxItem caixa = colisor.GetComponentInParent<BoxItem>();
            if (caixa == null || caixa.EstaColetada || caixa.Entregue)
                continue;

            float distancia = Vector3.Distance(pontoCarga.position, caixa.transform.position);
            if (distancia < menorDistancia)
            {
                menorDistancia = distancia;
                caixaMaisProxima = caixa;
            }
        }

        return caixaMaisProxima;
    }

    private void TentarCarregarCaixa()
    {
        if (caixasAlocadas.Count >= capacidadeMaxima)
        {
            Debug.Log("Carrinho cheio! Limite máximo de caixas atingido.");
            return;
        }

        // OPÇÃO A (Parte 1): Se já existe um item exclusivo no carrinho (ex: Piano ou Caixa Grande), bloqueia qualquer outra caixa
        foreach (var alocada in caixasAlocadas)
        {
            if (alocada.item != null && alocada.item.itemUnicoOcupaPlataforma)
            {
                Debug.Log($"O carrinho já está ocupado pelo item grande '{alocada.item.nomeCaixa}'!");
                return;
            }
        }

        BoxItem caixa = EncontrarCaixaProxima();
        if (caixa == null)
        {
            Debug.Log("Nenhuma caixa próxima.");
            return;
        }

        // OPÇÃO A (Parte 2): Se o novo item exige a plataforma inteira, só entra se o carrinho estiver vazio
        if (caixa.itemUnicoOcupaPlataforma && caixasAlocadas.Count > 0)
        {
            Debug.Log($"Esvazie o carrinho antes de carregar '{caixa.nomeCaixa}'!");
            return;
        }

        if (pesoAtual + caixa.peso > pesoMaximo)
        {
            Debug.Log($"Peso excedido! Atual: {pesoAtual} kg | Caixa: {caixa.peso} kg | Máx: {pesoMaximo} kg.");
            return;
        }

        Vector3 dimensoes = caixa.CalcularDimensoesReais();
        Quaternion rotacaoBase = caixa.transportarEmPeNoCarrinho
            ? Quaternion.Euler(caixa.rotacaoExtraNoCarrinho)
            : Quaternion.identity;

        // Se o item viaja em pé, gira a caixa delimitadora para que o algoritmo de encaixe saiba a nova altura/largura
        if (caixa.transportarEmPeNoCarrinho)
        {
            dimensoes = ZonaCarga3D.RotacionarDimensoes(dimensoes, rotacaoBase);
        }

        Vector3 posicaoPivoLocal;
        Quaternion rotacaoExtra;
        Vector3 minBox;
        Vector3 maxBox;

        if (caixa.itemUnicoOcupaPlataforma)
        {
            posicaoPivoLocal = caixa.offsetPosicaoNoCarrinho;
            rotacaoExtra = rotacaoBase;

            float meiaLarg = tamanhoPlataforma.x * 0.5f;
            float meiaProf = tamanhoPlataforma.z * 0.5f;
            minBox = new Vector3(-meiaLarg, 0f, -meiaProf);
            maxBox = new Vector3(meiaLarg, dimensoes.y, meiaProf);
        }
        else
        {
            if (!EncontrarEspacoNaPlataforma(dimensoes, out posicaoPivoLocal, out Quaternion rotacaoEncaixe, out minBox, out maxBox))
            {
                Debug.Log($"Sem espaço físico na plataforma para '{caixa.nomeCaixa}' ({dimensoes.x:F2}x{dimensoes.y:F2}x{dimensoes.z:F2}m)!");
                return;
            }

            rotacaoExtra = rotacaoEncaixe * rotacaoBase;
            posicaoPivoLocal += caixa.offsetPosicaoNoCarrinho;

            // Se o pivô da caixa estava na base antiga e foi tombada 90 graus, centraliza na nova base Y
            if (caixa.transportarEmPeNoCarrinho)
                posicaoPivoLocal.y += dimensoes.y * 0.5f;
        }

        if (!caixa.Carregar(pontoCarga, posicaoPivoLocal, rotacaoExtra))
            return;

        caixasAlocadas.Add(new CaixaAlocada
        {
            item = caixa,
            minLocal = minBox,
            maxLocal = maxBox
        });

        pesoAtual += caixa.peso;

        Debug.Log(
            $"Caixa carregada: {caixa.nomeCaixa} | " +
            $"Qtd: {caixasAlocadas.Count}/{capacidadeMaxima} | " +
            $"Peso: {pesoAtual}/{pesoMaximo} kg"
        );
    }

    /// <summary>
    /// Procura um espaço livre dentro de tamanhoPlataforma.
    /// Considera o PontoDeCarga como o centro da base inferior da plataforma.
    /// </summary>
    private bool EncontrarEspacoNaPlataforma(
        Vector3 dim,
        out Vector3 posicaoPivoLocal,
        out Quaternion rotacaoExtra,
        out Vector3 minFinal,
        out Vector3 maxFinal)
    {
        posicaoPivoLocal = Vector3.zero;
        rotacaoExtra = Quaternion.identity;
        minFinal = Vector3.zero;
        maxFinal = Vector3.zero;

        // Duas orientações possíveis na plataforma: 0 graus e girada 90 graus em Y
        Vector3[] opcoesDimensoes = new Vector3[]
        {
            new Vector3(dim.x, dim.y, dim.z),
            new Vector3(dim.z, dim.y, dim.x)
        };

        Quaternion[] opcoesRotacao = new Quaternion[]
        {
            Quaternion.identity,
            Quaternion.Euler(0f, 90f, 0f)
        };

        // Gera alturas candidatas (chão Y=0 + topo de cada caixa já colocada)
        List<float> alturasCandidatas = new List<float> { 0f };
        foreach (var alocada in caixasAlocadas)
        {
            float topo = alocada.maxLocal.y + folgaEntreCaixas;
            if (!alturasCandidatas.Contains(topo))
                alturasCandidatas.Add(topo);

        }
        alturasCandidatas.Sort();

        float meiaLarguraPlat = tamanhoPlataforma.x / 2f;
        float meiaProfPlat = tamanhoPlataforma.z / 2f;
        float passoBusca = 0.05f; // Precisão de 5cm na busca de encaixe


        // Testa de baixo para cima (camadas)
        foreach (float y in alturasCandidatas)
        {
            for (int r = 0; r < opcoesDimensoes.Length; r++)
            {
                Vector3 d = opcoesDimensoes[r];

                // Verifica se a caixa cabe dentro dos limites totais da plataforma nessa orientação
                if (d.x > tamanhoPlataforma.x + 0.01f ||
                    d.z > tamanhoPlataforma.z + 0.01f)
                {
                    continue;
                }

                // Varre de trás para frente (Z) e da esquerda para a direita (X)
                for (float z = -meiaProfPlat; z + d.z <= meiaProfPlat + 0.001f; z += passoBusca)
                {
                    for (float x = -meiaLarguraPlat; x + d.x <= meiaLarguraPlat + 0.001f; x += passoBusca)
                    {
                        Vector3 minCandidato = new Vector3(x, y, z);
                        Vector3 maxCandidato = new Vector3(x + d.x, y + d.y, z + d.z);

                        if (!ColideComOutraCaixa(minCandidato, maxCandidato))
                        {
                            // Como o pivô das caixas fica no centro da base inferior (X=0, Y=0, Z=0):
                            posicaoPivoLocal = new Vector3(
                                minCandidato.x + d.x / 2f,
                                minCandidato.y,
                                minCandidato.z + d.z / 2f
                            );

                            rotacaoExtra = opcoesRotacao[r];
                            minFinal = minCandidato;
                            maxFinal = maxCandidato;
                            return true;
                        }
                    }
                }
            }
        }

        return false;
    }

    private bool ColideComOutraCaixa(Vector3 minA, Vector3 maxA)
    {
        // Aplica uma pequena tolerância negativa para evitar falsos positivos nas bordas encostadas
        float eps = 0.005f;

        foreach (var alocada in caixasAlocadas)
        {
            bool sobrepoeX = minA.x + eps < alocada.maxLocal.x && maxA.x - eps > alocada.minLocal.x;
            bool sobrepoeY = minA.y + eps < alocada.maxLocal.y && maxA.y - eps > alocada.minLocal.y;
            bool sobrepoeZ = minA.z + eps < alocada.maxLocal.z && maxA.z - eps > alocada.minLocal.z;

            if (sobrepoeX && sobrepoeY && sobrepoeZ)
                return true;
        }

        return false;
    }

    private void MoverCarrinho()
    {
        if (jogador == null || controladorJogador == null || cameraJogador == null)
            return;

        Keyboard teclado = Keyboard.current;
        Vector2 entrada = Vector2.zero;

        if (teclado.wKey.isPressed) entrada.y += 1f;
        if (teclado.sKey.isPressed) entrada.y -= 1f;
        if (teclado.dKey.isPressed) entrada.x += 1f;
        if (teclado.aKey.isPressed) entrada.x -= 1f;

        entrada = Vector2.ClampMagnitude(entrada, 1f);

        Vector3 frente = transform.forward;
        frente.y = 0f;
        frente.Normalize();

        Vector3 direita = Vector3.Cross(Vector3.up, frente).normalized;
        Vector3 direcao = Vector3.ClampMagnitude(frente * entrada.y + direita * entrada.x, 1f);

        if (direcao.sqrMagnitude > 0.001f)
        {
            Quaternion rotacaoDesejada = Quaternion.LookRotation(direcao, Vector3.up);
            jogador.rotation = Quaternion.RotateTowards(jogador.rotation, rotacaoDesejada, 180f * Time.deltaTime);
        }

        if (controladorJogador.isGrounded && velocidadeVertical < 0f)
            velocidadeVertical = -2f;

        velocidadeVertical += -9.81f * Time.deltaTime;

        Vector3 deslocamento = direcao * velocidadeCarrinho * Time.deltaTime;
        deslocamento.y = velocidadeVertical * Time.deltaTime;
        controladorJogador.Move(deslocamento);

        Vector3 frenteJogador = jogador.forward;
        frenteJogador.y = 0f;

        if (frenteJogador.sqrMagnitude > 0.001f)
        {
            frenteJogador.Normalize();
            Vector3 posicaoDesejada = jogador.position + frenteJogador * distanciaFrente;

            // Calcula a distância exata do pivô do carrinho até a base do BoxCollider
            float alturaPivoAteBase = 0.35f;
            if (TryGetComponent<BoxCollider>(out BoxCollider boxCol))
            {
                alturaPivoAteBase = Mathf.Max(0.05f, (boxCol.size.y * 0.5f) - boxCol.center.y);
            }

            // Detecta APENAS o chão, ignorando o próprio carrinho, suas caixas e o jogador
            float alturaChao = transform.position.y - alturaPivoAteBase;
            RaycastHit[] hits = Physics.RaycastAll(posicaoDesejada + Vector3.up * 2.5f, Vector3.down, 6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float maiorYChao = float.MinValue;
            bool achouChao = false;

            foreach (var h in hits)
            {
                if (h.transform.IsChildOf(transform) || h.transform.IsChildOf(jogador))
                    continue;

                if (h.point.y > maiorYChao)
                {
                    maiorYChao = h.point.y;
                    achouChao = true;
                }
            }

            if (achouChao)
                alturaChao = maiorYChao;

            // Mantém o carrinho sempre apoiado exatamente no piso (+ 2cm de folga)
            posicaoDesejada.y = alturaChao + alturaPivoAteBase + 0.02f;

            transform.position = Vector3.Lerp(transform.position, posicaoDesejada, velocidadeAcompanhamento * Time.deltaTime);
            Quaternion rotacaoDesejada = Quaternion.LookRotation(frenteJogador, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, rotacaoDesejada, velocidadeAcompanhamento * Time.deltaTime);
        }
    }

    private InventarioVeiculo2D EncontrarVeiculoProximo(float raioBusca = 4.0f)
    {
        InventarioVeiculo2D maisProximo = null;
        float menorDist = float.MaxValue;

        Collider[] colisoresProximos = Physics.OverlapSphere(transform.position, raioBusca, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
        foreach (var col in colisoresProximos)
        {
            InventarioVeiculo2D inv = col.GetComponentInParent<InventarioVeiculo2D>();
            if (inv == null) continue;

            // Usa o ponto mais próximo do colisor (funciona tanto no trigger da traseira quanto no corpo do carro/caminhão)
            Vector3 pontoMaisPerto = col.ClosestPoint(transform.position);
            float dist = Vector3.Distance(transform.position, pontoMaisPerto);
            if (dist < menorDist)
            {
                menorDist = dist;
                maisProximo = inv;
            }
        }

        return maisProximo;
    }

    private bool TentarDescarregar()
    {
        if (!controlandoCarrinho) return false;

        InventarioVeiculo2D veiculoProximo = EncontrarVeiculoProximo(4.0f);

        if (caixasAlocadas.Count == 0)
        {
            // Se o carrinho está vazio e encostado em algum veículo, aperta F guarda o próprio carrinho!
            CarrinhoItemVeiculo itemCarrinho = GetComponent<CarrinhoItemVeiculo>();
            if (itemCarrinho != null && itemCarrinho.EstaPertoDeVeiculo(veiculoProximo))
            {
                if (itemCarrinho.TentarGuardarNoVeiculo(veiculoProximo))
                    return true;
            }

            Debug.Log("O carrinho está vazio.");
            return false;
        }

        // 1. Se houver qualquer veículo próximo (Caminhão ou Carro), transfere as caixas para ele
        if (veiculoProximo != null)
        {
            int guardadas = 0;
            List<CaixaAlocada> sobraram = new List<CaixaAlocada>();

            foreach (var alocada in caixasAlocadas)
            {
                if (veiculoProximo.TentarAdicionarCaixa3D(alocada.item))
                    guardadas++;
                else
                    sobraram.Add(alocada);
            }

            caixasAlocadas.Clear();
            caixasAlocadas.AddRange(sobraram);
            RecalcularPesoAtual();
            Debug.Log($"Transferidas do carrinho para '{veiculoProximo.name}': {guardadas}");
            return guardadas > 0;
        }

        // 2. Se não estiver perto de nenhum veículo, verifica ponto de entrega final ou solta no chão
        bool pertoDaEntrega = pontoEntrega != null &&
                              Vector3.Distance(transform.position, pontoEntrega.position) <= distanciaEntrega;

        if (pertoDaEntrega)
            return DescarregarNoPontoDeEntrega();
        else
            return DescarregarProximoAoCarrinho();
    }

    private bool DescarregarNoPontoDeEntrega()
    {
        int entreguesAgora = 0;
        List<CaixaAlocada> naoEntregues = new List<CaixaAlocada>();

        float alturaChao = pontoEntrega != null ? pontoEntrega.position.y : transform.position.y;
        if (Physics.Raycast(transform.position + Vector3.up * 1f, Vector3.down, out RaycastHit hitChao, 4f))
            alturaChao = hitChao.point.y;

        foreach (var alocada in caixasAlocadas)
        {
            BoxItem caixa = alocada.item;
            if (caixa == null || caixa.Entregue)
                continue;

            // Se houver organizador 3D (ZonaCarga3D), encaixa nele
            if (zonaEntrega != null &&
                zonaEntrega.TentarAlocarAutomatico(caixa, false, out Vector3 posLocal, out Quaternion rotExtra))
            {
                caixa.EstaColetada = false;
                caixa.Entregue = true;
                caixa.ReposicionarNaZona(zonaEntrega.transform, posLocal, rotExtra, true);
                entreguesAgora++;
            }
            // Caso contrário, solta a caixa no chão dentro da doca para o ZonaEntregaDestino contabilizar!
            else
            {
                Vector3 dim = caixa.CalcularDimensoesReais();
                if (EncontrarLocalLivreProximoAoCarrinho(dim, alturaChao, out Vector3 posChaoLivre))
                {
                    caixa.Descarregar(posChaoLivre, Quaternion.identity);
                    entreguesAgora++;
                }
                else
                {
                    caixa.Descarregar(transform.position + transform.forward * 1.2f, Quaternion.identity);
                    entreguesAgora++;
                }
            }
        }

        caixasAlocadas.Clear();
        caixasAlocadas.AddRange(naoEntregues);
        RecalcularPesoAtual();

        Debug.Log($"Caixas descarregadas no ponto oficial: {entreguesAgora}");
        return entreguesAgora > 0;
    }

    private bool DescarregarProximoAoCarrinho()
    {
        int descarregadas = 0;
        List<CaixaAlocada> restantes = new List<CaixaAlocada>();

        // Pega a altura do chão na base do carrinho
        float alturaChao = transform.position.y;
        if (Physics.Raycast(transform.position + Vector3.up * 0.5f, Vector3.down, out RaycastHit hitChao, 3f))
            alturaChao = hitChao.point.y;

        foreach (var alocada in caixasAlocadas)
        {
            BoxItem caixa = alocada.item;
            if (caixa == null) continue;

            Vector3 dim = caixa.CalcularDimensoesReais();
            if (EncontrarLocalLivreProximoAoCarrinho(dim, alturaChao, out Vector3 posChaoLivre))
            {
                caixa.Descarregar(posChaoLivre, Quaternion.identity);
                descarregadas++;
            }
            else
            {
                Debug.Log($"Sem espaço livre no chão ao redor do carrinho para '{caixa.nomeCaixa}'!");
                restantes.Add(alocada);
            }
        }

        caixasAlocadas.Clear();
        caixasAlocadas.AddRange(restantes);
        RecalcularPesoAtual();

        Debug.Log($"Caixas descarregadas próximo ao carrinho: {descarregadas}");
        return descarregadas > 0;
    }

    private bool EncontrarLocalLivreProximoAoCarrinho(Vector3 dimensoesCaixa, float alturaChao, out Vector3 posicaoChaoLivre)
    {
        posicaoChaoLivre = Vector3.zero;
        Vector3 halfExtents = (dimensoesCaixa * 0.5f) - new Vector3(0.02f, 0.02f, 0.02f);
        halfExtents = Vector3.Max(halfExtents, new Vector3(0.1f, 0.1f, 0.1f));

        // Testa em anéis ao redor do carrinho (direita, esquerda, frente e diagonais)
        float[] raios = new float[] { 1.3f, 2.0f, 2.7f, 3.4f };
        int angulosPorAnel = 12;

        foreach (float raio in raios)
        {
            for (int i = 0; i < angulosPorAnel; i++)
            {
                // Começa pelas laterais do carrinho (90° e 270°) para não bloquear a frente/jogador
                float anguloGraus = 90f + (i * (360f / angulosPorAnel));
                Vector3 direcao = Quaternion.Euler(0f, anguloGraus, 0f) * transform.forward;

                Vector3 candidatoChao = transform.position + direcao * raio;
                candidatoChao.y = alturaChao;

                Vector3 centroTeste = candidatoChao + Vector3.up * (dimensoesCaixa.y * 0.5f + 0.03f);

                // Verifica se há qualquer collider (outra caixa, carrinho, jogador, parede) nesse espaço
                Collider[] colisoes = Physics.OverlapBox(centroTeste, halfExtents, Quaternion.identity);
                bool bloqueado = false;

                foreach (var col in colisoes)
                {
                    if (col.isTrigger) continue;
                    // Ignora o próprio chão
                    if (col.gameObject.name.ToLower().Contains("floor")) continue;

                    bloqueado = true;
                    break;
                }

                if (!bloqueado)
                {
                    posicaoChaoLivre = candidatoChao;
                    return true;
                }
            }
        }

        return false;
    }

    private void RecalcularPesoAtual()
    {
        pesoAtual = 0f;
        foreach (var item in caixasAlocadas)
        {
            if (item.item != null)
                pesoAtual += item.item.peso;
        }
    }

    // Desenha a caixa verde na Scene View mostrando o limite exato da plataforma
    private void OnDrawGizmosSelected()
    {
        if (pontoCarga == null) return;

        Gizmos.color = new Color(0f, 1f, 0f, 0.35f);
        Matrix4x4 matrizAntiga = Gizmos.matrix;
        Gizmos.matrix = pontoCarga.localToWorldMatrix;

        // O centro do cubo verde fica metade da altura acima do PontoDeCarga
        Vector3 centroLocal = new Vector3(0f, tamanhoPlataforma.y / 2f, 0f);
        Gizmos.DrawWireCube(centroLocal, tamanhoPlataforma);

        Gizmos.matrix = matrizAntiga;
    }
}