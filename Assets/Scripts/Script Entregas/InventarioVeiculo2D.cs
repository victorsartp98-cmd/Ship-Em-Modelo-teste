using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class ItemArmazenado2D
{
    public DadosItemCarga dados;
    public int gridX;
    public int gridY;
    public int estadoOrientacao; // 0 = Deitado H | 1 = Deitado V (90°) | 2 = Em Pé
    public int quantidadeAtual;
    public List<BoxItem> caixas3DOrigem = new List<BoxItem>();
    public CarrinhoItemVeiculo carrinhoOrigem; // Novo: guarda a referência se for o carrinho!
    public float pesoMaximoVeiculo = 1000f;
}

[System.Serializable]
public struct NivelExpansaoGrid
{
    public int colunas;
    public int linhas;
    public Sprite spriteFundoVeiculo;
}

public class InventarioVeiculo2D : MonoBehaviour
{
    [Header("Identidade do Veículo")]
    public TipoVeiculo tipoVeiculo = TipoVeiculo.Caminhao;
    public Sprite spriteTopViewPadrao;

    [Header("Níveis de Espaço (Nível 1, 2, 3...)")]
    [Range(1, 3)] public int nivelAtual = 1;
    public List<NivelExpansaoGrid> niveis = new List<NivelExpansaoGrid>()
    {
        new NivelExpansaoGrid { colunas = 4, linhas = 9 },
        new NivelExpansaoGrid { colunas = 5, linhas = 10 },
        new NivelExpansaoGrid { colunas = 6, linhas = 11 }
    };

    [Header("Integração Física")]
    public TrailerController trailerController;

    private ItemArmazenado2D[,] gradeLogica;
    public List<ItemArmazenado2D> ItensGuardados { get; private set; } = new List<ItemArmazenado2D>();

    public int ColunasAtuais => niveis[Mathf.Clamp(nivelAtual - 1, 0, niveis.Count - 1)].colunas;
    public int LinhasAtuais => niveis[Mathf.Clamp(nivelAtual - 1, 0, niveis.Count - 1)].linhas;

    private void Awake()
    {
        InicializarGrade();
    }



    public void InicializarGrade()
    {
        gradeLogica = new ItemArmazenado2D[ColunasAtuais, LinhasAtuais];
        foreach (var item in ItensGuardados)
        {
            PreencherCelulas(item, item.gridX, item.gridY, item.estadoOrientacao, true);
        }
    }

    public void EvoluirNivel(int novoNivel)
    {
        nivelAtual = Mathf.Clamp(novoNivel, 1, niveis.Count);
        InicializarGrade();
    }

    public bool TentarAdicionarCaixa3D(BoxItem caixa3D)
    {
        if (caixa3D == null || caixa3D.dadosCarga == null) return false;

        DadosItemCarga dados = caixa3D.dadosCarga;
        EscalaNoVeiculo escala = dados.ObterEscala(tipoVeiculo);

        // 1. Tenta empilhar em algum item deitado já existente (estado 0 ou 1)
        if (escala.maxEmpilhamento > 1)
        {
            foreach (var existente in ItensGuardados)
            {
                if (existente.dados == dados &&
                    existente.estadoOrientacao != 2 &&
                    existente.quantidadeAtual < escala.maxEmpilhamento)
                {
                    existente.quantidadeAtual++;
                    existente.caixas3DOrigem.Add(caixa3D);
                    caixa3D.GuardarNoInventario2D();
                    AtualizarPesoNoVeiculo();
                    return true;
                }
            }
        }

        // 2. Procura espaço livre testando os estados (0 = Deitado H, 1 = Deitado V, 2 = Em Pé)
        int totalEstados = dados.ObterTotalEstados();
        for (int est = 0; est < totalEstados; est++)
        {
            for (int y = 0; y < LinhasAtuais; y++)
            {
                for (int x = 0; x < ColunasAtuais; x++)
                {
                    if (PodePosicionar(dados, x, y, est, null))
                    {
                        ItemArmazenado2D novoItem = new ItemArmazenado2D
                        {
                            dados = dados,
                            gridX = x,
                            gridY = y,
                            estadoOrientacao = est,
                            quantidadeAtual = 1
                        };
                        novoItem.caixas3DOrigem.Add(caixa3D);

                        ItensGuardados.Add(novoItem);
                        PreencherCelulas(novoItem, x, y, est, true);
                        caixa3D.GuardarNoInventario2D();
                        AtualizarPesoNoVeiculo();
                        return true;
                    }
                }
            }
        }

        return false;
    }

    public bool PodePosicionar(DadosItemCarga dados, int startX, int startY, int estado, ItemArmazenado2D ignorarItem)
    {
        Vector2Int dim = dados.ObterDimensoesNoGrid(tipoVeiculo, estado);
        int larg = dim.x;
        int alt = dim.y;

        if (startX < 0 || startY < 0 || startX + larg > ColunasAtuais || startY + alt > LinhasAtuais)
            return false;

        for (int y = startY; y < startY + alt; y++)
        {
            for (int x = startX; x < startX + larg; x++)
            {
                ItemArmazenado2D ocupante = gradeLogica[x, y];
                if (ocupante != null && ocupante != ignorarItem)
                    return false;
            }
        }
        return true;
    }

    // Permite soltar uma caixa em cima de outra igual (ambas deitadas) para empilhar manualmente
    public bool TentarEmpilharManualmente(ItemArmazenado2D itemArrastado, int destinoX, int destinoY, int estadoDestino)
    {
        if (estadoDestino == 2) return false; // Em pé não empilha
        if (destinoX < 0 || destinoY < 0 || destinoX >= ColunasAtuais || destinoY >= LinhasAtuais) return false;

        ItemArmazenado2D alvo = gradeLogica[destinoX, destinoY];
        if (alvo == null || alvo == itemArrastado) return false;

        EscalaNoVeiculo escala = itemArrastado.dados.ObterEscala(tipoVeiculo);

        if (alvo.dados == itemArrastado.dados &&
            alvo.gridX == destinoX &&
            alvo.gridY == destinoY &&
            alvo.estadoOrientacao == estadoDestino &&
            alvo.quantidadeAtual + itemArrastado.quantidadeAtual <= escala.maxEmpilhamento)
        {
            alvo.quantidadeAtual += itemArrastado.quantidadeAtual;
            alvo.caixas3DOrigem.AddRange(itemArrastado.caixas3DOrigem);

            PreencherCelulas(itemArrastado, itemArrastado.gridX, itemArrastado.gridY, itemArrastado.estadoOrientacao, false);
            ItensGuardados.Remove(itemArrastado);
            return true;
        }

        return false;
    }

    public bool SepararUnidadeParaPosicao(ItemArmazenado2D stackOrigem, int destinoX, int destinoY, int estadoDestino)
    {
        if (stackOrigem == null || stackOrigem.quantidadeAtual <= 1) return false;
        if (!PodePosicionar(stackOrigem.dados, destinoX, destinoY, estadoDestino, null)) return false;

        int ultimoIndice = stackOrigem.caixas3DOrigem.Count - 1;
        BoxItem caixaSeparada = stackOrigem.caixas3DOrigem[ultimoIndice];
        stackOrigem.caixas3DOrigem.RemoveAt(ultimoIndice);
        stackOrigem.quantidadeAtual--;

        ItemArmazenado2D novoItem = new ItemArmazenado2D
        {
            dados = stackOrigem.dados,
            gridX = destinoX,
            gridY = destinoY,
            estadoOrientacao = estadoDestino,
            quantidadeAtual = 1
        };
        novoItem.caixas3DOrigem.Add(caixaSeparada);

        ItensGuardados.Add(novoItem);
        PreencherCelulas(novoItem, destinoX, destinoY, estadoDestino, true);
        return true;
    }

    public bool SepararUnidadeAutomatico(ItemArmazenado2D stackOrigem)
    {
        if (stackOrigem == null || stackOrigem.quantidadeAtual <= 1) return false;

        int totalEstados = stackOrigem.dados.ObterTotalEstados();
        for (int est = 0; est < totalEstados; est++)
        {
            for (int y = 0; y < LinhasAtuais; y++)
            {
                for (int x = 0; x < ColunasAtuais; x++)
                {
                    if (PodePosicionar(stackOrigem.dados, x, y, est, null))
                    {
                        return SepararUnidadeParaPosicao(stackOrigem, x, y, est);
                    }
                }
            }
        }

        Debug.Log("Sem espaço livre no baú para separar o item!");
        return false;
    }

    public void MoverItemNaGrade(ItemArmazenado2D item, int novoX, int novoY, int novoEstado)
    {
        PreencherCelulas(item, item.gridX, item.gridY, item.estadoOrientacao, false);
        item.gridX = novoX;
        item.gridY = novoY;
        item.estadoOrientacao = novoEstado;
        PreencherCelulas(item, novoX, novoY, novoEstado, true);
    }

    /// <summary>
    /// Remove o item da grade lógica e do peso do caminhão, mas mantém os dados 2D vivos (usado na Área de Espera).
    /// </summary>
    public void RemoverParaAreaEspera(ItemArmazenado2D item)
    {
        if (item == null) return;
        PreencherCelulas(item, item.gridX, item.gridY, item.estadoOrientacao, false);
        ItensGuardados.Remove(item);
        AtualizarPesoNoVeiculo();
    }

    /// <summary>
    /// Coloca de volta na grade um item que estava na Área de Espera.
    /// </summary>
    public bool InserirDeAreaEspera(ItemArmazenado2D item, int destinoX, int destinoY, int estado)
    {
        if (item == null) return false;
        if (!PodePosicionar(item.dados, destinoX, destinoY, estado, null)) return false;

        item.gridX = destinoX;
        item.gridY = destinoY;
        item.estadoOrientacao = estado;
        ItensGuardados.Add(item);
        PreencherCelulas(item, destinoX, destinoY, estado, true);
        AtualizarPesoNoVeiculo();
        return true;
    }

    public BoxItem RemoverUmaUnidadeParaMundo(ItemArmazenado2D item, Vector3 posSaida, Quaternion rotSaida)
    {
        if (item == null || item.caixas3DOrigem.Count == 0) return null;

        int ultimoIndice = item.caixas3DOrigem.Count - 1;
        BoxItem caixa3D = item.caixas3DOrigem[ultimoIndice];
        item.caixas3DOrigem.RemoveAt(ultimoIndice);
        item.quantidadeAtual--;

        if (item.quantidadeAtual <= 0)
        {
            PreencherCelulas(item, item.gridX, item.gridY, item.estadoOrientacao, false);
            ItensGuardados.Remove(item);
        }

        Vector3 posLivre = EncontrarPosicaoLivreNoChao(caixa3D, posSaida);
        caixa3D.RetirarParaMundo3D(posLivre, rotSaida);
        AtualizarPesoNoVeiculo();
        return caixa3D;
    }

    public void DevolverItemCompletoParaMundo(ItemArmazenado2D item, Vector3 posSaida, Quaternion rotSaida)
    {
        if (item == null) return;

        if (ItensGuardados.Contains(item))
        {
            PreencherCelulas(item, item.gridX, item.gridY, item.estadoOrientacao, false);
            ItensGuardados.Remove(item);
        }

        // Se o item retirado for o Carrinho de Mão:
        if (item.carrinhoOrigem != null)
        {
            item.carrinhoOrigem.RetirarParaMundo3D(posSaida, rotSaida);
            item.carrinhoOrigem = null;
            item.quantidadeAtual = 0;
            AtualizarPesoNoVeiculo();
            return;
        }

        for (int i = 0; i < item.caixas3DOrigem.Count; i++)
        {
            BoxItem caixa = item.caixas3DOrigem[i];
            if (caixa != null)
            {
                Vector3 posLivre = EncontrarPosicaoLivreNoChao(caixa, posSaida);
                caixa.RetirarParaMundo3D(posLivre, rotSaida);
            }
        }

        item.caixas3DOrigem.Clear();
        item.quantidadeAtual = 0;
        AtualizarPesoNoVeiculo();
    }

    private void PreencherCelulas(ItemArmazenado2D item, int startX, int startY, int estado, bool ocupar)
    {
        Vector2Int dim = item.dados.ObterDimensoesNoGrid(tipoVeiculo, estado);
        int larg = dim.x;
        int alt = dim.y;

        for (int y = startY; y < startY + alt; y++)
        {
            for (int x = startX; x < startX + larg; x++)
            {
                if (x >= 0 && x < ColunasAtuais && y >= 0 && y < LinhasAtuais)
                    gradeLogica[x, y] = ocupar ? item : null;
            }
        }
    }

    private Vector3 EncontrarPosicaoLivreNoChao(BoxItem caixa, Vector3 centroBase)
    {
        Vector3 dim = caixa.CalcularDimensoesReais();
        Vector3 halfExtents = (dim * 0.5f) + new Vector3(0.05f, -0.02f, 0.05f);
        halfExtents = Vector3.Max(halfExtents, new Vector3(0.15f, 0.1f, 0.15f));

        float alturaChao = centroBase.y;
        if (Physics.Raycast(centroBase + Vector3.up * 1.5f, Vector3.down, out RaycastHit hit, 4f))
        {
            alturaChao = hit.point.y;
        }

        float[] raios = { 0f, 0.8f, 1.5f, 2.2f, 3.0f, 3.8f };
        int divisoesAngulo = 12;

        foreach (float raio in raios)
        {
            int passos = raio == 0f ? 1 : divisoesAngulo;
            for (int i = 0; i < passos; i++)
            {
                float angulo = i * (360f / passos);
                Vector3 offset = Quaternion.Euler(0f, angulo, 0f) * Vector3.forward * raio;

                Vector3 candidatoChao = new Vector3(centroBase.x + offset.x, alturaChao, centroBase.z + offset.z);
                Vector3 centroVerificacao = candidatoChao + Vector3.up * (dim.y * 0.5f + 0.04f);

                Collider[] colisores = Physics.OverlapBox(centroVerificacao, halfExtents, Quaternion.identity, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                bool ocupado = false;

                foreach (var col in colisores)
                {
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
    public bool TentarAdicionarObjetoEspecial(DadosItemCarga dados, CarrinhoItemVeiculo carrinho)
    {
        if (dados == null || carrinho == null) return false;

        int totalEstados = dados.ObterTotalEstados();
        for (int est = 0; est < totalEstados; est++)
        {
            for (int y = 0; y < LinhasAtuais; y++)
            {
                for (int x = 0; x < ColunasAtuais; x++)
                {
                    if (PodePosicionar(dados, x, y, est, null))
                    {
                        ItemArmazenado2D novoItem = new ItemArmazenado2D
                        {
                            dados = dados,
                            gridX = x,
                            gridY = y,
                            estadoOrientacao = est,
                            quantidadeAtual = 1,
                            carrinhoOrigem = carrinho
                        };

                        ItensGuardados.Add(novoItem);
                        PreencherCelulas(novoItem, x, y, est, true);
                        AtualizarPesoNoVeiculo();
                        return true;
                    }
                }
            }
        }
        return false;
    }

    public void AtualizarPesoNoVeiculo()
    {
        float pesoTotal = 0f;
        foreach (var item in ItensGuardados)
        {
            pesoTotal += item.dados.pesoUnitario * item.quantidadeAtual;
        }

        if (trailerController != null)
            trailerController.AtualizarPesoCarga(pesoTotal);
    }
}