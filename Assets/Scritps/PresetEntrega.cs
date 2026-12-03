
using System;
using System.Collections.Generic;

public enum ItemEntrega
{
    Caixa,
    Motor,
    Tanque,
    Piano,
    PacoteMisterioso
}

[Serializable]
public class PresetEntrega
{
    public string nomePreset;

    public List<ItemEntrega> ordemEntregas =
        new List<ItemEntrega>();
}
