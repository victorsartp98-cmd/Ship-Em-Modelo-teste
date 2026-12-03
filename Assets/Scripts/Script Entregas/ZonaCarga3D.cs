using System;
using System.Collections.Generic;
using UnityEngine;

public class ZonaCarga3D : MonoBehaviour
{
    [Header("Dimenções Físicas da Zona")]
    public Vector3 tamanhoZona = new Vector3(3.0f, 2.5f, 3.0f);
    public float folgaEntreCaixas = 0.4f;
    public float passoBusca = 0.05f;
    public Color corGizmo = new Color(0f, 0.8f, 1f, 0.4f);

    public struct CaixaAlocada
    {
        public BoxItem item;
        public Vector3 minLocal;
        public Vector3 maxLocal;
        public Quaternion rotacaoExtra;
    }

    private readonly List<CaixaAlocada> caixasAlocadas = new List<CaixaAlocada>();
    public IReadOnlyList<CaixaAlocada> CaixasAlocadas => caixasAlocadas;
    public int QuantidadeCaixas => caixasAlocadas.Count;


    /// <summary>
    /// Tentar alocar automaticamente uma caixa no primeiro espaço livre da zona.
    /// </summary>
    public bool TentarAlocarAutomatico(
        BoxItem caixa,
        bool permitirTombar,
        out Vector3 posicaoCentroBaseLocal,
        out Quaternion rotacaoExtra)
    {
        posicaoCentroBaseLocal = Vector3.zero;
        rotacaoExtra = Quaternion.identity;

        if (caixa == null) return false;

        Vector3 dim = caixa.CalcularDimensoesReais();

        if (!BuscarEspacoLivre(dim, permitirTombar, out posicaoCentroBaseLocal, out rotacaoExtra, out Vector3 minBox, out Vector3 maxBox))
            return false;

        caixasAlocadas.Add(new CaixaAlocada
        {
            item = caixa,
            minLocal = minBox,
            maxLocal = maxBox,
            rotacaoExtra = rotacaoExtra
        });

        return true;
    }

    /// <summary>
    /// Valida e registra uma caixa em uma posição local específica (usado ao arrastar com o mouse).
    /// </summary>

    public bool TentarAlocarManual(BoxItem caixa, Vector3 posicaoCentroBaseLocal, Quaternion rotacaoExtra)
    {
        if (caixa == null) return false;
        if (!PosicaoEhValida(caixa, posicaoCentroBaseLocal, rotacaoExtra, out Vector3 minBox, out Vector3 maxBox))
            return false;

        RemoverCaixa(caixa);

        caixasAlocadas.Add(new CaixaAlocada
        {
            item = caixa,
            minLocal = minBox,
            maxLocal = maxBox,
            rotacaoExtra = rotacaoExtra
        });

        return true;
    }

    /// <summary>
    /// Verifica se uma posição/rotação cabe nos limites da zona e não bate em outras caixas.
    /// </summary>

    public bool PosicaoEhValida(
        BoxItem caixa,
        Vector3 posicaoCentroBaseLocal,
        Quaternion rotacaoExtra,
        out Vector3 minBox,
        out Vector3 maxBox)
    {
        Vector3 dimBase = caixa.CalcularDimensoesReais();
        // Calcula as dimensões rotacionadas no espaço local da zona
        Vector3 d = RotacionarDimensoes(dimBase, rotacaoExtra);

        minBox = new Vector3(
            posicaoCentroBaseLocal.x - dimBase.x / 2f,
            posicaoCentroBaseLocal.y,
            posicaoCentroBaseLocal.z - dimBase.z / 2f);
        maxBox = new Vector3(
            posicaoCentroBaseLocal.x + dimBase.x / 2f,
            posicaoCentroBaseLocal.y + d.y,
            posicaoCentroBaseLocal.z + d.z / 2f);

        float meiaX = tamanhoZona.x / 2f;
        float meiaZ = tamanhoZona.z / 2f;
        float tol = 0.01f;

        if (minBox.x < -meiaX - tol || maxBox.x > meiaX + tol ||
            minBox.z < -meiaZ - tol || maxBox.z > meiaZ + tol ||
            minBox.y < -tol || maxBox.y > tamanhoZona.y + tol)
        {
            return false;
        }

        return !ColideComOutraCaixa(minBox, maxBox, caixa);
    }

    public void RemoverCaixa(BoxItem caixa)
    {
        caixasAlocadas.RemoveAll(c => c.item == caixa);
    }

    public void Limpar()
    {
        caixasAlocadas.Clear();
    }

    private bool BuscarEspacoLivre(
        Vector3 dim,
        bool permitirTombar,
        out Vector3 posicaoCentroBaseLocal,
        out Quaternion rotacaoExtra,
        out Vector3 minFinal,
        out Vector3 maxFinal)
    {
        posicaoCentroBaseLocal = Vector3.zero;
        rotacaoExtra = Quaternion.identity;
        minFinal = Vector3.zero;
        maxFinal = Vector3.zero;

        List<Quaternion> orientacoes = new List<Quaternion>
        {
            Quaternion.identity,
            Quaternion.Euler(0f, 90f, 0f)
        };

        if (permitirTombar)
        {
            orientacoes.Add(Quaternion.Euler(0f, 0f, 90f));
            orientacoes.Add(Quaternion.Euler(90f, 0f, 0f));
        }

        List<float> alturasCandidatas = new List<float> { 0f };
        foreach (var alocada in caixasAlocadas)
        {
            float topo = alocada.maxLocal.y + folgaEntreCaixas;
            if (!alturasCandidatas.Contains(topo))
                alturasCandidatas.Add(topo);
        }
        alturasCandidatas.Sort();

        float meiaX = tamanhoZona.x / 2f;
        float meiaZ = tamanhoZona.z / 2f;

        foreach (float y in alturasCandidatas)
        {
            foreach (Quaternion rot in orientacoes)
            {
                Vector3 d = RotacionarDimensoes(dim, rot);

                if (d.x > tamanhoZona.x + 0.01f ||
                    d.z > tamanhoZona.z + 0.01f ||
                    y + d.y > tamanhoZona.y + 0.01f)
                {
                    continue;
                }

                for (float z = -meiaZ; z + d.z <= meiaZ + 0.001f; z += passoBusca)
                {
                    for (float x = -meiaX; x + d.x <= meiaX + 0.0001f; x += passoBusca)
                    {
                        Vector3 minCand = new Vector3(x, y, z);
                        Vector3 maxCand = new Vector3(x + d.x, +d.y, z + d.z);

                        if (!ColideComOutraCaixa(minCand, maxCand, null))
                        {
                            posicaoCentroBaseLocal = new Vector3(
                                minCand.x + d.x / 2f,
                                minCand.y,
                                minCand.z + d.z / 2f);
                            rotacaoExtra = rot;
                            minFinal = minCand;
                            maxFinal = maxCand;
                            return true;
                        }
                    }
                }
            }
        }

        return false;
    }

    private bool ColideComOutraCaixa(Vector3 minA, Vector3 maxA, BoxItem ignorar)
    {
        float eps = 0.0005f;
        foreach (var alocada in caixasAlocadas)
        {
            if (alocada.item == ignorar) continue;

            bool sobrepoeX = minA.x + eps < alocada.maxLocal.x && maxA.x - eps > alocada.minLocal.x;
            bool sobrepoeY = minA.y + eps < alocada.maxLocal.y && maxA.y - eps > alocada.minLocal.y;
            bool sobrepoeZ = minA.z + eps < alocada.maxLocal.z && maxA.z - eps > alocada.minLocal.z;

            if (sobrepoeX && sobrepoeY && sobrepoeZ)
                return true;
        }
        return false;
    }

    public static Vector3 RotacionarDimensoes(Vector3 dim, Quaternion rot)
    {
        Vector3 r = rot * dim;
        return new Vector3(Mathf.Abs(r.x), Mathf.Abs(r.y), Mathf.Abs(r.z));
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = corGizmo;
        Matrix4x4 antiga = Gizmos.matrix;
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube(new Vector3(0f, tamanhoZona.y / 2f, 0f), tamanhoZona);
        Gizmos.matrix = antiga;
    }
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {

    }

    // Update is called once per frame
    void Update()
    {

    }
}
