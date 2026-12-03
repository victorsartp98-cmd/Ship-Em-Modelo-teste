using System.Collections.Generic;
using UnityEngine;

// Define um preset de itens (Ex: Preset 1: Piano, Geladeira...)
[CreateAssetMenu(fileName = "NovoPresetEntregas", menuName = "SistemaEntregas/Preset")]
public class PresetEntregasSO : ScriptableObject
{
    public int numeroPreset;
    public List<string> itensDoPreset;
}

// Representa um ponto fixo no mapa (pode ser um Transform no mundo ou RectTransform no mapa UI)
[System.Serializable]
public class PontoFixoMapa
{
    public string idPonto;
    public string nomeRua;
    public string nomeCliente;
    public RectTransform posicaoNoMapaUI; // Onde o ponto amarelo vai aparecer no mapa
}

// Representa uma entrega ativa na run atual
[System.Serializable]
public class EntregaAtiva
{
    public PontoFixoMapa ponto;
    public string item;
    public bool entregue;
    public GameObject marcadorInstanciado;
}