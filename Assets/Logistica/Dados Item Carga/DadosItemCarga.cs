using UnityEngine;

public enum TipoVeiculo { Moto, Carro, Caminhao }

[System.Serializable]
public struct EscalaNoVeiculo
{
    public int largura;
    public int altura;
    public int maxEmpilhamento;
}

[CreateAssetMenu(fileName = "NovoItemCarga", menuName = "Logistica/Dados Item Carga")]
public class DadosItemCarga : ScriptableObject
{
    public string idItem = "caixa_grande";
    public string nomeExibicao = "Caixa Grande";

    [Header("Sprite e Modo Em Pé (Vertical)")]
    [Tooltip("Sprite padrão (deitado / horizontal).")]
    public Sprite spriteTopView;
    [Tooltip("Opcional: Sprite alternativo quando o item for levantado em pé.")]
    public Sprite spriteEmPe;
    public bool podeFicarEmPe = false;
    public int larguraEmPe = 1;
    public int alturaEmPe = 1;

    public float pesoUnitario = 4.5f;

    [Header("Ocupação na Moto")]
    public EscalaNoVeiculo escalaMoto = new EscalaNoVeiculo { largura = 4, altura = 2, maxEmpilhamento = 1 };

    [Header("Ocupação no Carro")]
    public EscalaNoVeiculo escalaCarro = new EscalaNoVeiculo { largura = 2, altura = 1, maxEmpilhamento = 1 };

    [Header("Ocupação no Caminhão")]
    public EscalaNoVeiculo escalaCaminhao = new EscalaNoVeiculo { largura = 2, altura = 1, maxEmpilhamento = 2 };

    public EscalaNoVeiculo ObterEscala(TipoVeiculo tipo)
    {
        switch (tipo)
        {
            case TipoVeiculo.Moto: return escalaMoto;
            case TipoVeiculo.Carro: return escalaCarro;
            case TipoVeiculo.Caminhao: return escalaCaminhao;
            default: return escalaCarro;
        }
    }

    // estado: 0 = Deitado Horizontal | 1 = Deitado Vertical (90°) | 2 = Em Pé (1x1)
    public Vector2Int ObterDimensoesNoGrid(TipoVeiculo veiculo, int estado)
    {
        EscalaNoVeiculo escala = ObterEscala(veiculo);

        if (estado == 2 && podeFicarEmPe)
            return new Vector2Int(larguraEmPe, alturaEmPe);

        if (estado == 1)
            return new Vector2Int(escala.altura, escala.largura);

        return new Vector2Int(escala.largura, escala.altura);
    }

    public int ObterTotalEstados() => podeFicarEmPe ? 3 : 2;
}