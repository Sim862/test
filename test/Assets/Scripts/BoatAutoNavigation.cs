using UnityEngine;

/// <summary>
/// 보트 자동 항해 컨트롤러
/// 가속 → 이동 → 감속 → 정밀 도킹
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class BoatAutoNavigation : MonoBehaviour
{
    [Header("Target Settings")]
    [Tooltip("이동할 목표 지점")]
    public Transform targetPosition;

    [Tooltip("최종 정지 위치 (이 거리부터 물리 제어 종료, 직접 이동)")]
    public float finalApproachDistance = 3f;

    [Header("Movement Settings")]
    [Tooltip("전진 힘")]
    public float forwardForce = 100f;

    [Tooltip("최대 속도")]
    public float maxSpeed = 5f;

    [Header("Deceleration Settings")]
    [Tooltip("감속 시작 거리")]
    public float decelerationStartDistance = 20f;

    [Tooltip("감속 힘 (브레이크)")]
    public float brakingForce = 50f;

    [Header("Final Approach Settings")]
    [Tooltip("최종 접근 속도")]
    public float finalApproachSpeed = 0.5f;

    [Header("Status (Read Only)")]
    [SerializeField] private float currentSpeed;
    [SerializeField] private float distanceToTarget;
    [SerializeField] private bool hasArrived = false;
    [SerializeField] private bool isFinalApproach = false;
    [SerializeField] private bool isNavigating = false; // 수동 제어를 위한 플래그

    private Rigidbody rb;
    private RigidbodyConstraints originalConstraints;

    // 도착 시 호출될 콜백
    public System.Action onArrived;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        originalConstraints = rb.constraints;
    }

    private void FixedUpdate()
    {
        // 수동 제어: isNavigating이 true일 때만 동작
        if (!isNavigating || targetPosition == null || hasArrived)
            return;

        // 거리 계산
        Vector3 toTarget = targetPosition.position - transform.position;
        toTarget.y = 0;
        distanceToTarget = toTarget.magnitude;
        Vector3 directionToTarget = toTarget.normalized;

        // 현재 속도
        Vector3 velocity = rb.linearVelocity;
        velocity.y = 0;
        currentSpeed = velocity.magnitude;

        // 최종 접근 구간
        if (distanceToTarget <= finalApproachDistance)
        {
            FinalApproach();
            return;
        }

        // 일반 이동
        if (distanceToTarget > decelerationStartDistance)
        {
            // 가속 구간
            Accelerate(directionToTarget);
        }
        else
        {
            // 감속 구간
            Decelerate();
        }

        // 자연스러운 회전 (이동 방향으로)
        AlignToMovement();
    }

    /// <summary>
    /// 가속
    /// </summary>
    private void Accelerate(Vector3 direction)
    {
        if (currentSpeed < maxSpeed)
        {
            rb.AddForce(direction * forwardForce, ForceMode.Force);
        }
    }

    /// <summary>
    /// 감속 (브레이크)
    /// </summary>
    private void Decelerate()
    {
        // 목표 속도: 거리에 비례하게 감속
        float targetSpeed = (distanceToTarget / decelerationStartDistance) * maxSpeed;
        targetSpeed = Mathf.Max(targetSpeed, 1f); // 최소 1m/s 유지

        // 현재 속도가 목표 속도보다 빠르면 브레이크
        if (currentSpeed > targetSpeed)
        {
            Vector3 brakeDirection = -rb.linearVelocity.normalized;
            brakeDirection.y = 0;

            // 속도 차이에 비례한 브레이크
            float speedDiff = currentSpeed - targetSpeed;
            float brakeStrength = speedDiff * brakingForce;

            rb.AddForce(brakeDirection * brakeStrength, ForceMode.Force);
        }
    }

    /// <summary>
    /// 이동 방향으로 자연스럽게 정렬
    /// </summary>
    private void AlignToMovement()
    {
        Vector3 velocity = rb.linearVelocity;
        velocity.y = 0;

        // 속도가 너무 느리면 회전 안함
        if (velocity.magnitude < 0.5f)
            return;

        // 이동 방향
        Vector3 moveDirection = velocity.normalized;

        // 목표 회전 (Y축만)
        Quaternion targetRotation = Quaternion.LookRotation(moveDirection);

        // 현재 회전에서 Y축 회전만 부드럽게 적용
        Vector3 currentEuler = transform.eulerAngles;
        float targetY = targetRotation.eulerAngles.y;

        // -Z가 앞이므로 180도 보정
        targetY += 180f;

        // 부드럽게 회전
        currentEuler.y = Mathf.LerpAngle(currentEuler.y, targetY, 2f * Time.fixedDeltaTime);
        transform.rotation = Quaternion.Euler(currentEuler);
    }

    /// <summary>
    /// 최종 접근 (물리는 유지, Transform으로 정밀 제어)
    /// </summary>
    private void FinalApproach()
    {
        if (!isFinalApproach)
        {
            isFinalApproach = true;
            Debug.Log("[BoatAutoNavigation] Final approach started");
        }

        // Transform으로 직접 이동 (물리는 계속 작동 - 파도 영향 유지)
        Vector3 targetPos = targetPosition.position;
        Vector3 currentPos = transform.position;

        // 수평 거리만 계산
        Vector3 targetFlat = new Vector3(targetPos.x, 0, targetPos.z);
        Vector3 currentFlat = new Vector3(currentPos.x, 0, currentPos.z);
        float remainingDistance = Vector3.Distance(currentFlat, targetFlat);

        if (remainingDistance < 0.1f)
        {
            // 도착 - X, Z만 목표 위치로
            Vector3 finalPos = transform.position;
            finalPos.x = targetPos.x;
            finalPos.z = targetPos.z;
            transform.position = finalPos;

            ArriveAtTarget();
        }
        else
        {
            // X, Z만 천천히 이동 (Y는 파도에 맡김)
            Vector3 newPos = transform.position;
            Vector3 targetXZ = new Vector3(targetPos.x, newPos.y, targetPos.z);
            newPos = Vector3.MoveTowards(newPos, targetXZ, finalApproachSpeed * Time.fixedDeltaTime);
            transform.position = newPos;
        }
    }

    /// <summary>
    /// 목표 도착
    /// </summary>
    private void ArriveAtTarget()
    {
        hasArrived = true;
        isNavigating = false; // 항해 종료

        // X, Z 위치만 고정 (Y는 파도, Rotation도 파도에 맡김)
        rb.constraints = originalConstraints |
                         RigidbodyConstraints.FreezePositionX |
                         RigidbodyConstraints.FreezePositionZ;

        // 콜백 호출
        onArrived?.Invoke();
    }

    /// <summary>
    /// 항해 시작 (수동 제어용)
    /// </summary>
    public void StartNavigation()
    {
        if (targetPosition == null)
        {
            Debug.LogError("[BoatAutoNavigation] Target position is null!");
            return;
        }

        isNavigating = true;
        hasArrived = false;
        isFinalApproach = false;

        // Constraints 복원
        rb.constraints = originalConstraints;

        Debug.Log("[BoatAutoNavigation] Navigation started!");
    }

    /// <summary>
    /// 항해 중지
    /// </summary>
    public void StopNavigation()
    {
        isNavigating = false;
        Debug.Log("[BoatAutoNavigation] Navigation stopped!");
    }

    /// <summary>
    /// 항해 중인지 확인
    /// </summary>
    public bool IsNavigating()
    {
        return isNavigating && !hasArrived;
    }

    /// <summary>
    /// 목표 재설정
    /// </summary>
    public void SetTarget(Transform newTarget)
    {
        targetPosition = newTarget;
        hasArrived = false;
        isFinalApproach = false;

        // Constraints 복원
        rb.constraints = originalConstraints;
    }

    /// <summary>
    /// 목표 위치 직접 설정
    /// </summary>
    public void SetTargetPosition(Vector3 position)
    {
        if (targetPosition == null)
        {
            GameObject temp = new GameObject("TempTarget");
            targetPosition = temp.transform;
        }
        targetPosition.position = position;
        hasArrived = false;
        isFinalApproach = false;

        // Constraints 복원
        rb.constraints = originalConstraints;
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        if (targetPosition == null)
            return;

        // 최종 접근 거리
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(targetPosition.position, finalApproachDistance);

        // 감속 시작 거리
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(targetPosition.position, decelerationStartDistance);

        // 현재 → 목표
        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(transform.position, targetPosition.position);
    }
#endif
}
