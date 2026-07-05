using UnityEngine;


public class boatrun : MonoBehaviour
{
    public Rigidbody RigidBody;

    
    public bool UseAutoPilot = true;
    public float MaxForwardSpeed = 10f;
    public float MaxBackwardSpeed = 5f;
    public float Acceleration = 2f;
    public float TurnTorque = 200f;
    public float MaxTurnSpeed = 1f;

    
    public float ForwardDrag = 0.1f;
    public float SidewaysDrag = 2f;
    public float VerticalDrag = 2f;

    
    public GameObject Steering;
    public float SteeringVisualSpeed = 0.2f;
    public float SteeringVisualAngle = 500f;

    
    public Vector3 ForceOffset = new Vector3(0, -1, -2);    

    // 👇 추가된 필드: 자동 정지 관련
    public float AutoStopDelay = 10f; // 자동 정지가 시작되기까지의 시간(초)
    public bool DisableOnStop = true; // 정지 후 스크립트를 비활성화할지 여부
    
    float currentTurnInput;
    float wheelRotationVisual;
    
    private float autoStopTimer; // 자동 정지 카운트다운 타이머
    private bool isStopping = false; // 자동 정지 프로세스 시작 여부


    void Start()
    {
        // Start 시점에 타이머 초기화
        autoStopTimer = AutoStopDelay;
    }


    void Update()
    {
        // ----------------------------------------------------
        // 👇 자동 정지 로직
        if (UseAutoPilot && !isStopping)
        {
            if (autoStopTimer > 0)
            {
                autoStopTimer -= Time.deltaTime;
            }
            else
            {
                // 타이머가 끝나면 정지 프로세스 시작
                isStopping = true;
            }
        }
        // ----------------------------------------------------


        //if (Input.GetKeyUp(KeyCode.A) || Input.GetKeyUp(KeyCode.D))
            // currentTurnInput = 0;
        
        Vector3 localVelocity = transform.InverseTransformDirection(RigidBody.linearVelocity);
        float targetSpeed = 0;

        // ----------------------------------------------------
        // 👇 AutoPilot 및 정지 상태에 따라 targetSpeed 결정
        if (UseAutoPilot && !isStopping)
        {
            targetSpeed = MaxForwardSpeed; // 자동 항해 중일 때 전진
        }
        else if (isStopping)
        {
            targetSpeed = 0f; // 정지 프로세스 중일 때 속도를 0으로 설정하여 감속 유도
        }
        // else if (Input.GetKey(KeyCode.W) || UseAutoPilot)     targetSpeed = MaxForwardSpeed;
        // else if (Input.GetKey(KeyCode.S))                     targetSpeed = -MaxBackwardSpeed;

        // localVelocity.z는 전진/후진 속도
        localVelocity.z = Mathf.MoveTowards(localVelocity.z, targetSpeed, Acceleration * Time.fixedDeltaTime);
        // ----------------------------------------------------
    
        // 드래그 적용
        localVelocity.x *= 1 - SidewaysDrag * Time.fixedDeltaTime;
        localVelocity.y *= 1 - VerticalDrag * Time.fixedDeltaTime;
        localVelocity.z *= 1 - ForwardDrag * Time.fixedDeltaTime;

        RigidBody.linearVelocity = transform.TransformDirection(localVelocity);

        // ----------------------------------------------------
        // 👇 **정지 완료 및 비활성화 로직 수정**
        if (isStopping && DisableOnStop)
        {
            // 전진 속도(localVelocity.z)가 거의 0이고, 전체 속도도 거의 0일 때 비활성화
            // localVelocity.z는 Mathf.MoveTowards에 의해 targetSpeed(0)으로 감속되므로,
            // 전진 속도가 0에 가까워졌는지 확인하는 것이 "전진 속도가 멈추었을 때"를 명확하게 반영합니다.
            if (Mathf.Abs(localVelocity.z) < 0.01f && RigidBody.linearVelocity.sqrMagnitude < 0.01f)
            {
                RigidBody.linearVelocity = Vector3.zero; // 완벽하게 정지
                enabled = false; // 스크립트 비활성화
            }
        }
        // ----------------------------------------------------

    
        float input = 0;
        // if (Input.GetKey(KeyCode.A)) input = -1;
        // else if (Input.GetKey(KeyCode.D)) input = 1;

        // 정지 중에는 선회 입력을 받지 않음
        if (!isStopping)
        {
            currentTurnInput = Mathf.Lerp(currentTurnInput, input, Time.fixedDeltaTime * 3f);
            if (Mathf.Abs(currentTurnInput) > 0.01f)
            {
                Vector3 forcePos = transform.TransformPoint(ForceOffset);
                RigidBody.AddTorque(Vector3.up * currentTurnInput * TurnTorque, ForceMode.Force);
            }
        }


        
        if (Steering != null)
        {
            wheelRotationVisual = Mathf.MoveTowards(wheelRotationVisual, input, SteeringVisualSpeed * Time.deltaTime);
            float zRot = Mathf.SmoothStep(-SteeringVisualAngle, SteeringVisualAngle, (wheelRotationVisual + 1) * 0.5f);
            Steering.transform.localRotation = Quaternion.Euler(0, 0, zRot);
        }
        
        float roll              = transform.eulerAngles.z;
        if (roll > 180) roll -= 360;
        float rollCorrection = -roll             * 0.9f;
        RigidBody.AddTorque(transform.forward * rollCorrection, ForceMode.Force);

    
        Vector3 av = RigidBody.angularVelocity;
        av.x                      *= 0.95f; 
        av.z                      *= 0.95f; 
        RigidBody.angularVelocity =  av;
    }

    void OnDrawGizmosSelected()
    {
        if (RigidBody == null) return;

        Vector3 forcePoint = transform.TransformPoint(ForceOffset);
        Gizmos.color = Color.red;
        Gizmos.DrawSphere(forcePoint, 2.0f);
        Gizmos.DrawLine(forcePoint, forcePoint + transform.forward * 2);
    }
}