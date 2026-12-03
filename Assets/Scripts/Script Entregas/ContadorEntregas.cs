using TMPro;
using UnityEngine;

public class ContadorEntregas : MonoBehaviour
{
    public TMP_Text textoContador;
    private int caixasEntregues = 0;

    private void Start()
    {
        AtualizarTexto();
    }

    public void RegistrarEntrega(int quantidade)
    {
        if (quantidade <= 0)
            return;

        caixasEntregues += quantidade;
        AtualizarTexto();

        Debug.Log(
            "Total acumulado de caixas entregues: " +
            caixasEntregues
        );
    }

    private void AtualizarTexto()
    {
        if (textoContador != null)
        {
            textoContador.text =
                "Caixas entregues: " + caixasEntregues;
        }
    }
}
