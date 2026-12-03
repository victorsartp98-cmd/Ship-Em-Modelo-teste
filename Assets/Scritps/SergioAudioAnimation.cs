
using UnityEngine;

public class SergioAudioAnimation : MonoBehaviour
{
    [Header("Fonte de Áudio")]
    public AudioSource effectsSource;

    [Header("Sons dos Passos")]
    public AudioClip walkingStep;
    public AudioClip runningStep;

    [Header("Som do Pulo")]
    public AudioClip jumpSound;

    [Header("Controle da Animação")]
    public Animator animator;

    private void Awake()
    {
        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }
    }

    public void PlayWalkingStep()
    {
        if (animator == null || effectsSource == null || walkingStep == null)
            return;

        if (animator.GetFloat("Speed") > 0.1f)
        {
            effectsSource.PlayOneShot(walkingStep);
        }
    }

    public void PlayRunningStep()
    {
        if (animator == null || effectsSource == null || runningStep == null)
            return;

        if (animator.GetFloat("Speed") > 0.1f)
        {
            effectsSource.PlayOneShot(runningStep);
        }
    }

    public void PlayJumpSound()
    {
        Debug.Log("EVENTO DE PULO EXECUTADO!");

        if (effectsSource == null || jumpSound == null)
        {
            Debug.LogWarning("AudioSource ou Jump Sound não atribuído!");
            return;
        }

        effectsSource.PlayOneShot(jumpSound);

        Debug.Log("SOM DO PULO ENVIADO PARA REPRODUÇÃO!");
    }
}
