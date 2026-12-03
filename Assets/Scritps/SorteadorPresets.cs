using UnityEngine;

public class SorteadorPresets : MonoBehaviour
{
    [Header("CONEXAO")]
    public GerenciadorMapaRun gerenciadorEntregas;

    [Header("CONFIGURACAO DO SORTEIO")]
    public int totalDePresets = 3;

    private void Start()
    {
        SortearPreset();
    }

    public void SortearPreset()
    {
        if (gerenciadorEntregas == null)
        {
            gerenciadorEntregas = GerenciadorMapaRun.Instance;
        }

        if (gerenciadorEntregas != null)
        {
            // Sorteia um número entre 1 e 3 (1, 2 ou 3)
            int presetSorteado = Random.Range(1, totalDePresets + 1);
            Debug.Log("Preset sorteado: " + presetSorteado);

            // Chama o GerenciadorEntregas1 usando os seus arquivos Preset_1, Preset_2 e Preset_3
            gerenciadorEntregas.IniciarRun(presetSorteado);
        }
        else
        {
            Debug.LogWarning("GerenciadorEntregas1 não encontrado na cena!");
        }
    }
}