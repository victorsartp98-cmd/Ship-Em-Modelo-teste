
using UnityEngine;

public class PolicialAudio : MonoBehaviour
{
    [Header("Fonte de Áudio")]
    public AudioSource effectsSource;

    [Header("Som do Disparo")]
    public AudioClip tiroPolicial;

    public void PlayPoliceShot()
    {
        if (effectsSource == null || tiroPolicial == null)
            return;

        effectsSource.PlayOneShot(tiroPolicial);
    }
}
