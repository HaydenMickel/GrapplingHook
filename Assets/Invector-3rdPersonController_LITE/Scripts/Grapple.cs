using UnityEngine;
using Invector.vCharacterController;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(LineRenderer))]
public class GrapplingHook : MonoBehaviour
{
    [Header("References")]
    public Camera cam; 
    public LayerMask grappleLayer = ~0;

    [Header("Grapple Settings")]
    public float maxDistance = 30f;
    public KeyCode grappleKey = KeyCode.E;

    [Header("Spring settings")]
    public float spring = 6f;
    public float damper = 8f;
    public float massScale = 4f;
    [Range(0.05f, 0.9f)] public float minDistancePercent = 0.25f;
    [Range(0.1f, 1f)] public float maxDistancePercent = 0.9f;

    [Header("Optional pull assist")]
    public bool usePullAssist = true;
    public float pullForce = 20f;

    Rigidbody rb;
    LineRenderer lr;
    SpringJoint joint;
    Vector3 grapplePoint;
    bool isGrappling;
    vThirdPersonController cc;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        lr = GetComponent<LineRenderer>();
        if (cam == null) cam = Camera.main;
        lr.positionCount = 0;

        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

        cc = GetComponent<vThirdPersonController>();
    }

    void Update()
    {
        if (Input.GetKeyDown(grappleKey))
            TryStartGrapple();

        if (Input.GetKeyUp(grappleKey))
            StopGrapple();

        if (isGrappling)
            DrawRope();
    }

    void FixedUpdate()
    {
        if (!isGrappling) return;

        if (usePullAssist)
        {
            Vector3 dir = (grapplePoint - rb.position);
            rb.AddForce(dir.normalized * pullForce, ForceMode.Acceleration);
        }
    }

    void TryStartGrapple()
    {
        if (cam == null) return;

        Ray ray = cam.ScreenPointToRay(new Vector3(Screen.width / 2f, Screen.height / 2f, 0f));
        if (Physics.Raycast(ray, out RaycastHit hit, maxDistance, grappleLayer))
        {
            StartGrapple(hit.point, hit.distance);
        }
    }

    void StartGrapple(Vector3 point, float hitDistance)
    {
        if (joint != null) Destroy(joint);

        grapplePoint = point;
        
        if (cc != null)
        {
            cc.externalLockMovement = true;
            cc.externalLockRotation = true;
        }
        
        rb.isKinematic = false;

        joint = gameObject.AddComponent<SpringJoint>();
        joint.autoConfigureConnectedAnchor = false;
        joint.connectedAnchor = grapplePoint;
        joint.connectedBody = null;

        float distance = Mathf.Clamp(hitDistance, 0.1f, maxDistance);
        joint.maxDistance = distance * maxDistancePercent;
        joint.minDistance = distance * minDistancePercent;

        joint.spring = spring;
        joint.damper = damper;
        joint.massScale = massScale;

        isGrappling = true;
        lr.positionCount = 2;
    }

    void StopGrapple()
    {
        if (!isGrappling) return;

        if (joint != null) Destroy(joint);
        isGrappling = false;
        lr.positionCount = 0;
        
        if (cc != null)
        {
           
            cc.transform.position = rb.position;
            cc.transform.rotation = rb.rotation;

            cc.externalLockMovement = false;
            cc.externalLockRotation = false;
        }
    }

    void DrawRope()
    {
        if (lr.positionCount < 2) return;
        lr.SetPosition(0, transform.position);
        lr.SetPosition(1, grapplePoint);
    }

    void OnDisable()
    {
        StopGrapple();
    }
}