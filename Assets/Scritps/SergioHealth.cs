
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.Events;

public class SergioHealth : MonoBehaviour
{
    [Header("Configuração da Vida")]
    [SerializeField] private float vidaMaxima = 100f;
    [SerializeField] private float vidaAtual = 100f;

    [Header("HUD - Barra de Vida")]
    [SerializeField] private Slider barraDeVida;
    [SerializeField] private TMP_Text textoVida;

    [Header("Estado do Sérgio")]
    [SerializeField] private bool estaVivo = true;

    [Header("Eventos")]
    public UnityEvent aoMorrer;

    // Propriedades públicas
    public float VidaAtual => vidaAtual;
    public float VidaMaxima => vidaMaxima;
    public bool EstaVivo => estaVivo;

    void Start()
    {
        vidaAtual = Mathf.Clamp(vidaAtual, 0f, vidaMaxima);

        estaVivo = vidaAtual > 0f;

        AtualizarHUD();
    }

    // RECEBER DANO
    public void ReceberDano(float quantidade)
    {
        if (!estaVivo || quantidade <= 0f)
            return;

        vidaAtual -= quantidade;

        vidaAtual = Mathf.Clamp(vidaAtual, 0f, vidaMaxima);

        AtualizarHUD();

        Debug.Log("Sérgio recebeu dano: " + quantidade);

        if (vidaAtual <= 0f)
        {
            Morrer();
        }
    }

    // RECUPERAR VIDA
    public void RecuperarVida(float quantidade)
    {
        if (!estaVivo || quantidade <= 0f)
            return;

        vidaAtual += quantidade;

        vidaAtual = Mathf.Clamp(vidaAtual, 0f, vidaMaxima);

        AtualizarHUD();

        Debug.Log("Sérgio recuperou vida: " + quantidade);
    }

    // ATUALIZAR BARRA E TEXTO
    private void AtualizarHUD()
    {
        if (barraDeVida != null)
        {
            barraDeVida.maxValue = vidaMaxima;
            barraDeVida.value = vidaAtual;
        }

        if (textoVida != null)
        {
            textoVida.text =
                Mathf.CeilToInt(vidaAtual) + " / " +
                Mathf.CeilToInt(vidaMaxima);
        }
    }

    // MORTE DO SÉRGIO
    private void Morrer()
    {
        if (!estaVivo)
            return;

        estaVivo = false;

        vidaAtual = 0f;

        AtualizarHUD();

        Debug.Log("SÉRGIO MORREU!");

        aoMorrer?.Invoke();
    }

    // REINICIAR VIDA
    public void ReiniciarVida()
    {
        vidaAtual = vidaMaxima;
        estaVivo = true;

        AtualizarHUD();

        Debug.Log("Vida do Sérgio reiniciada.");
    }
}
