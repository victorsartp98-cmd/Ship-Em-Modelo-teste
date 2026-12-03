using UnityEngine;

public class SmoothCameraFollow : MonoBehaviour
{
    [Header("Alvo a Seguir")]
    public Transform target;            // Objeto 'Truck'

    [Header("Distância e Órbita")]
    public float distance = 8.0f;       // Distância padrão do caminhão
    public float minDistance = 4.0f;    // Zoom máximo
    public float maxDistance = 18.0f;   // Zoom mínimo (útil com carreta)
    public float heightOffset = 1.5f;   // Altura do ponto focal no caminhão

    [Header("Sensibilidade do Mouse")]
    public float xSpeed = 120.0f;       // Rotação Horizontal
    public float ySpeed = 80.0f;        // Rotação Vertical
    public float yMinLimit = -10f;      // Limite para não entrar debaixo do chão
    public float yMaxLimit = 80f;       // Limite para não inverter a câmera no topo
    public float zoomSensitivity = 5.0f;

    [Header("Suavização e Auto-Alinhamento")]
    public float rotationSmoothness = 5.0f;
    public bool autoCenter = true;      // Centraliza atrás do caminhão se ficar sem mexer no mouse
    public float autoCenterDelay = 3.0f; // Tempo em segundos para voltar a seguir as costas

    private float x = 0.0f;
    private float y = 0.0f;
    private float currentDistance;
    private float targetDistance;
    private float lastMouseInputTime;
    private bool isTrailerAttached = false;

    void Start()
    {
        Vector3 angles = transform.eulerAngles;
        x = angles.y;
        y = angles.x;

        currentDistance = distance;
        targetDistance = distance;
    }

    void LateUpdate()
    {
        if (target == null) return;

        // 1. Leitura do Mouse (Segurando o Botão Direito ou movendo o mouse)
        float mouseX = Input.GetAxis("Mouse X");
        float mouseY = Input.GetAxis("Mouse Y");

        if (Mathf.Abs(mouseX) > 0.01f || Mathf.Abs(mouseY) > 0.01f)
        {
            // Ativa o controle manual da câmera
            if (Input.GetMouseButton(1) || Input.GetMouseButton(0))
            {
                x += mouseX * xSpeed * 0.02f;
                y -= mouseY * ySpeed * 0.02f;
                y = ClampAngle(y, yMinLimit, yMaxLimit);
                lastMouseInputTime = Time.time;
            }
        }

        // 2. Zoom com o Scroll do Mouse
        float scroll = Input.GetAxis("Mouse ScrollWheel");
        if (scroll != 0)
        {
            targetDistance -= scroll * zoomSensitivity;
            targetDistance = Mathf.Clamp(targetDistance, minDistance, maxDistance);
        }

        currentDistance = Mathf.Lerp(currentDistance, targetDistance, Time.deltaTime * 5f);

        // 3. Auto-Alinhamento atrás do caminhão quando o jogador não mexe no mouse
        if (autoCenter && (Time.time - lastMouseInputTime > autoCenterDelay) && !Input.GetMouseButton(0) && !Input.GetMouseButton(1))
        {
            float targetAngle = target.eulerAngles.y;
            x = Mathf.LerpAngle(x, targetAngle, Time.deltaTime * rotationSmoothness);
            y = Mathf.Lerp(y, 15f, Time.deltaTime * rotationSmoothness); // 15 graus de elevação padrão
        }

        // 4. Cálculo final de Posição e Rotação da Câmera
        Quaternion rotation = Quaternion.Euler(y, x, 0);
        Vector3 targetPosition = target.position + Vector3.up * heightOffset;
        Vector3 position = targetPosition - (rotation * Vector3.forward * currentDistance);

        transform.rotation = rotation;
        transform.position = position;
    }

    // Método mantido para integrar com a acoplagem da carreta no TrailerController
    public void SetTrailerAttached(bool isAttached)
    {
        isTrailerAttached = isAttached;
        if (isAttached)
        {
            targetDistance = distance * 1.5f; // Afasta o Zoom quando engata a carreta
        }
        else
        {
            targetDistance = distance; // Retorna à distância normal
        }
    }

    public static float ClampAngle(float angle, float min, float max)
    {
        if (angle < -360F) angle += 360F;
        if (angle > 360F) angle -= 360F;
        return Mathf.Clamp(angle, min, max);
    }
}