using System.Collections;
using UnityEngine;

public class ControladorCelular : MonoBehaviour
{
    [Header("Arraste os objetos aqui no Inspector")]
    public Animator animator;
    public GameObject modeloCelular3D; // Arraste o GPS_Final aqui
    public GameObject telaCelularUI;   // Arraste o CelularUI aqui

    private bool estaAberto = false;

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.M))
        {
            if (!estaAberto && animator != null && animator.GetCurrentAnimatorStateInfo(0).IsName("Idle"))
            {
                StartCoroutine(AbrirCelular());
            }
            else if (estaAberto)
            {
                FecharCelular();
            }
        }
    }

    IEnumerator AbrirCelular()
    {
        estaAberto = true;
        animator.SetBool("CelularAberto", true);

        if (modeloCelular3D != null)
        {
            modeloCelular3D.SetActive(true);
        }

        // Espera 0.5 segundos (tempo da mao levantar) antes de mostrar a tela
        yield return new WaitForSeconds(0.5f);

        if (estaAberto && telaCelularUI != null)
        {
            telaCelularUI.SetActive(true);
        }
    }

    public void FecharCelular()
    {
        estaAberto = false;

        if (animator != null)
        {
            animator.SetBool("CelularAberto", false);
        }

        if (modeloCelular3D != null)
        {
            modeloCelular3D.SetActive(false);
        }

        if (telaCelularUI != null)
        {
            telaCelularUI.SetActive(false);
        }
    }
}