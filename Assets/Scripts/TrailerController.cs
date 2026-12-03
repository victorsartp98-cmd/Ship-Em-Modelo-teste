using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class TrailerController : MonoBehaviour
{
    [Header("Rodas (Ordem: FL, FR, RL, RR)")]
    public WheelCollider[] wheelColliders;
    public Transform[] wheelMeshes;

    [Header("Portas")]
    public Transform doorLeft;
    public Transform doorRight;
    public float openAngle = 110f;
    private bool isOpen = false;

    [Header("Engate Suave e Pés de Apoio")]
    public Transform kingpinPoint;
    public Collider landingGearCollider; // Arraste o LandingGearCollider aqui
    public float hitchRadius = 1.2f;
    public float smoothAttachDuration = 0.35f;
    public KeyCode hitchKey = KeyCode.T;

    private ConfigurableJoint joint;
    private Rigidbody rb;
    private bool isAttaching = false;

    // 1. Deixe público para o CameraBauVeiculo/Organizador saberem se as portas estão abertas
    public bool PortasAbertas => isOpen;
    [HideInInspector] public bool bloqueadoPorOrganizacao = false;

    private float massaBaseCarreta;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        rb.centerOfMass += new Vector3(0f, -0.5f, 0f);
        massaBaseCarreta = rb.mass;
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.O))
            isOpen = !isOpen;

        if (Input.GetKeyDown(hitchKey) && !isAttaching && !bloqueadoPorOrganizacao)
        {
            if (joint == null)
                TentarEngatar();
            else
                Desengatar();
        }

        if (doorLeft != null && doorRight != null)
        {
            Quaternion rotL = Quaternion.Euler(0f, isOpen ? -openAngle : 0f, 0f);
            Quaternion rotR = Quaternion.Euler(0f, isOpen ? openAngle : 0f, 0f);
            doorLeft.localRotation = Quaternion.Slerp(doorLeft.localRotation, rotL, Time.deltaTime * 3f);
            doorRight.localRotation = Quaternion.Slerp(doorRight.localRotation, rotR, Time.deltaTime * 3f);
        }
    }

    void FixedUpdate()
    {
        for (int i = 0; i < wheelColliders.Length; i++)
        {
            wheelColliders[i].GetWorldPose(out Vector3 pos, out Quaternion rot);
            wheelMeshes[i].position = pos;
            wheelMeshes[i].rotation = rot;
        }
    }

    public void AtualizarPesoCarga(float pesoTotalCaixas)
    {
        if (rb != null)
            rb.mass = massaBaseCarreta + pesoTotalCaixas;
    }

    void TentarEngatar()
    {
        Collider[] hits = Physics.OverlapSphere(kingpinPoint.position, hitchRadius);
        foreach (var hit in hits)
        {
            if (hit.CompareTag("HitchPoint"))
            {
                Rigidbody truckRb = hit.GetComponentInParent<Rigidbody>();
                if (truckRb != null)
                {
                    StartCoroutine(EngatarSuavemente(truckRb, hit.transform));
                    return;
                }
            }
        }
        Debug.Log("Aproxime mais a traseira do caminhão no baú.");
    }

    IEnumerator EngatarSuavemente(Rigidbody truckRb, Transform hitchTransform)
    {
        isAttaching = true;

        // Desliga o colisor dos pés de apoio para não raspar no chão ou bater no caminhão
        if (landingGearCollider != null)
            landingGearCollider.enabled = false;

        AlternarColisaoComCaminhao(truckRb.gameObject, true);

        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.isKinematic = true;
  

        Quaternion startRot = transform.rotation;
        float elapsed = 0f;

        while (elapsed < smoothAttachDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / smoothAttachDuration);

            Vector3 offset = hitchTransform.position - kingpinPoint.position;
            transform.position = Vector3.Lerp(transform.position, transform.position + offset, t);

            Quaternion targetRot = Quaternion.Euler(
                truckRb.transform.eulerAngles.x,
                transform.eulerAngles.y,
                truckRb.transform.eulerAngles.z
            );
            transform.rotation = Quaternion.Slerp(startRot, targetRot, t);

            yield return null;
        }

        transform.position += (hitchTransform.position - kingpinPoint.position);
        rb.isKinematic = false;

        joint = gameObject.AddComponent<ConfigurableJoint>();
        joint.connectedBody = truckRb;
        joint.autoConfigureConnectedAnchor = false;
        joint.anchor = transform.InverseTransformPoint(kingpinPoint.position);
        joint.connectedAnchor = truckRb.transform.InverseTransformPoint(hitchTransform.position);

        joint.xMotion = ConfigurableJointMotion.Locked;
        joint.yMotion = ConfigurableJointMotion.Locked;
        joint.zMotion = ConfigurableJointMotion.Locked;

        joint.angularXMotion = ConfigurableJointMotion.Limited;
        joint.angularYMotion = ConfigurableJointMotion.Limited;
        joint.angularZMotion = ConfigurableJointMotion.Limited;

        joint.lowAngularXLimit = new SoftJointLimit { limit = -25f };
        joint.highAngularXLimit = new SoftJointLimit { limit = 25f };
        joint.angularYLimit = new SoftJointLimit { limit = 85f };
        joint.angularZLimit = new SoftJointLimit { limit = 15f };

        isAttaching = false;
        Debug.Log("Engatado!");
    }

    void Desengatar()
    {
        if (joint != null)
        {
            GameObject truckObj = joint.connectedBody.gameObject;
            Destroy(joint);
            joint = null;

            // Religa os pés de apoio imediatamente para o baú ficar em pé sozinho no chão
            if (landingGearCollider != null)
                landingGearCollider.enabled = true;

            // Aguarda 1.5s para religar a colisão com o caminhão, dando tempo de sair com o cavalo mecânico
            StartCoroutine(ReligarColisaoComAtraso(truckObj, 1.5f));
        }
        Debug.Log("Desengatado!");
    }

    IEnumerator ReligarColisaoComAtraso(GameObject truck, float delay)
    {
        yield return new WaitForSeconds(delay);
        if (joint == null && truck != null)
        {
            AlternarColisaoComCaminhao(truck, false);
        }
    }

    void AlternarColisaoComCaminhao(GameObject truck, bool ignorar)
    {
        Collider[] trailerCols = GetComponentsInChildren<Collider>();
        Collider[] truckCols = truck.GetComponentsInChildren<Collider>();

        foreach (var tCol in trailerCols)
        {
            if (tCol.isTrigger) continue;
            foreach (var trCol in truckCols)
            {
                if (trCol.isTrigger) continue;
                Physics.IgnoreCollision(tCol, trCol, ignorar);
            }
        }
    }

    void OnDrawGizmos()
    {
        if (kingpinPoint != null)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(kingpinPoint.position, hitchRadius);
        }
    }
}   