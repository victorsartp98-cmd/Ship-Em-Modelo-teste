
using System;
using UnityEngine;

public enum CategoriaEntrega
{
    Normal,
    Secundaria
}

public enum LegalidadeEntrega
{
    Legal,
    Ilegal
}

[Serializable]
public class DadosEntrega
{
    [Header("Informacoes do Cliente")]
    public string nomeCliente;
    public string endereco;

    [Header("Classificacao da Entrega")]
    public CategoriaEntrega categoria;
    public LegalidadeEntrega legalidade;

    [Header("Observacoes")]
    [TextArea(2, 4)]
    public string observacoes;
}
