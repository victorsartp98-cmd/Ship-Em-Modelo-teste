using UnityEngine;

public class CarCamera : MonoBehaviour
{
    [Header("Alvo a Seguir")]
    public Transform target;            // O objeto 'Muscle' do seu carro

    [Header("Distância e Órbita")]
    public float distance = 6.0f;       // Distância padrão do carro
    public float minDistance = 3.0f;    // Zoom máximo (mais perto)
    public float maxDistance = 12.0f;   // Zoom mínimo (mais longe)
    public float heightOffset = 1.2f;   // Altura para olhar um pouco acima do teto do carro

    [Header("Sensibilidade do Mouse")]
    public float xSpeed = 120.0f;       // Rotação Horizontal
    public float ySpeed = 80.0f;        // Rotação Vertical
    public float yMinLimit = -5f;       // Limite para não entrar debaixo do chão
    public float yMaxLimit = 60f;       // Limite para não inverter a câmera no topo
    public float zoomSensitivity = 5.0f; // Velocidade do Zoom no Scroll

    [Header("Suavização e Auto-Alinhamento")]
    public float rotationSmoothness = 5.0f; // Suavidade ao voltar para as costas do carro
    public bool autoCenter = true;
    public float autoCenterDelay = 1.5f; // Tempo em segundos sem mexer o mouse para centralizar

    private float x = 0.0f;
    private float y = 0.0f;
    private float currentDistance;
    private float targetDistance;
    private float lastMouseInputTime;

    void Start()
    {
        Vector3 angles = transform.eulerAngles;
        x = angles.y;
        y = angles.x;

        currentDistance = distance;
        targetDistance = distance;

        // Oculta o cursor do mouse na tela
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void LateUpdate()
    {
        if (target == null) return;

        // 1. Leitura do Mouse
        float mouseX = Input.GetAxis("Mouse X");
        float mouseY = Input.GetAxis("Mouse Y");

        // 2. Controle manual segurando o Botão Direito (GetMouseButton(1))
        if (Input.GetMouseButton(1))
        {
            x += mouseX * xSpeed * 0.02f;
            y -= mouseY * ySpeed * 0.02f;

            y = ClampAngle(y, yMinLimit, yMaxLimit);
            lastMouseInputTime = Time.time; // Reseta o cronômetro
        }

        // 3. Zoom com a "rodinha" (Scroll) do Mouse
        float scroll = Input.GetAxis("Mouse ScrollWheel");
        if (scroll != 0)
        {
            targetDistance -= scroll * zoomSensitivity;
            targetDistance = Mathf.Clamp(targetDistance, minDistance, maxDistance);
        }

        // Suaviza a transição do zoom
        currentDistance = Mathf.Lerp(currentDistance, targetDistance, Time.deltaTime * 5f);

        // 4. Auto-Alinhamento atrás do carro (se soltar o botão direito e passar o tempo do delay)
        if (autoCenter && !Input.GetMouseButton(1) && (Time.time - lastMouseInputTime > autoCenterDelay))
        {
            float targetAngle = target.eulerAngles.y;
            x = Mathf.LerpAngle(x, targetAngle, Time.deltaTime * rotationSmoothness);
            y = Mathf.Lerp(y, 10f, Time.deltaTime * rotationSmoothness); // 10 graus de inclinação padrão para o carro
        }

        // 5. Cálculo final de Posição e Rotação da Câmera
        Quaternion rotation = Quaternion.Euler(y, x, 0);
        Vector3 targetPosition = target.position + (Vector3.up * heightOffset);
        Vector3 position = targetPosition - (rotation * Vector3.forward * currentDistance);

        transform.rotation = rotation;
        transform.position = position;
    }

    // Função auxiliar para travar o ângulo vertical
    public static float ClampAngle(float angle, float min, float max)
    {
        if (angle < -360F) angle += 360F;
        if (angle > 360F) angle -= 360F;
        return Mathf.Clamp(angle, min, max);
    }
}