using UnityEngine;

public class CarChassisAnimator : MonoBehaviour
{
    [Header("O que vai balançar?")]
    public Transform chassisVisual;

    [Header("Configurações do Balanço")]
    public float pitchMultiplier = 1.5f;
    public float rollMultiplier = 1.5f;
    public float maxTilt = 6f; // Reduzido de 15 para evitar exageros em curvas fechadas
    public float smoothSpeed = 8f;

    private Rigidbody rb;
    private Vector3 smoothedLocalVelocity;
    private float currentPitch;
    private float currentRoll;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        if (rb != null)
            smoothedLocalVelocity = transform.InverseTransformDirection(rb.linearVelocity);
    }

    void FixedUpdate()
    {
        if (chassisVisual == null || rb == null) return;

        Vector3 currentLocalVel = transform.InverseTransformDirection(rb.linearVelocity);

        // Calcula a variação suavizada da velocidade local, ignorando micro-impactos verticais
        Vector3 localAccel = (currentLocalVel - smoothedLocalVelocity) / Time.fixedDeltaTime;
        smoothedLocalVelocity = Vector3.Lerp(smoothedLocalVelocity, currentLocalVel, Time.fixedDeltaTime * 10f);

        // Limita picos extremos causados por batidas em meio-fio
        localAccel.x = Mathf.Clamp(localAccel.x, -12f, 12f);
        localAccel.z = Mathf.Clamp(localAccel.z, -12f, 12f);

        float targetPitch = Mathf.Clamp(-localAccel.z * pitchMultiplier * 0.35f, -maxTilt, maxTilt);
        float targetRoll = Mathf.Clamp(localAccel.x * rollMultiplier * 0.35f, -maxTilt, maxTilt);

        currentPitch = Mathf.Lerp(currentPitch, targetPitch, Time.fixedDeltaTime * smoothSpeed);
        currentRoll = Mathf.Lerp(currentRoll, targetRoll, Time.fixedDeltaTime * smoothSpeed);

        chassisVisual.localRotation = Quaternion.Euler(currentPitch, 0f, currentRoll);
    }
}