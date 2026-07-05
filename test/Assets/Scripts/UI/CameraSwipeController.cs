using UnityEngine;
using System.Collections;

/// <summary>
/// 버튼 클릭 시 카메라를 좌우로 부드럽게 이동시키는 컨트롤러
/// SwipeController의 UI 전환과 연동하여 사용
/// </summary>
public class CameraSwipeController : MonoBehaviour
{
    // === 인스펙터에 노출할 설정 변수 ===

    [Header("카메라 설정")]
    [Tooltip("이동시킬 카메라 (비어있으면 Main Camera 자동 탐색)")]
    public Camera targetCamera;

    [Header("이동 설정")]
    [Tooltip("카메라가 좌우로 이동할 X 거리")]
    public float moveDistance = 10f;

    [Tooltip("카메라 이동에 걸리는 시간 (초)")]
    public float duration = 0.5f;

    [Tooltip("이징 함수 선택")]
    public EasingType easingType = EasingType.EaseInOutQuint;

    // 이징 타입 열거형
    public enum EasingType
    {
        SmoothStep,        // 기본 유니티 SmoothStep
        EaseInOutCubic,    // 3차 함수 (부드러운 가속/감속)
        EaseInOutQuint,    // 5차 함수 (매우 부드러운 가속/감속)
        EaseInOutBack      // 약간 튕기는 효과
    }

    // 현재 애니메이션이 진행 중인지 확인 (중복 클릭 방지용)
    private bool isMoving = false;


    void Start()
    {
        // 카메라가 할당되지 않았다면 메인 카메라를 자동으로 찾습니다
        if (targetCamera == null)
        {
            targetCamera = Camera.main;

            if (targetCamera == null)
            {
                Debug.LogError("카메라를 찾을 수 없습니다! Camera 컴포넌트를 할당하거나 Main Camera 태그를 설정하세요.");
            }
        }
    }

    /// <summary>
    /// 카메라를 왼쪽으로 이동시킵니다 (X 좌표 감소)
    /// 버튼의 OnClick() 이벤트에 연결
    /// </summary>
    public void MoveCameraLeft()
    {
        if (isMoving || targetCamera == null)
        {
            return;
        }

        StartCoroutine(AnimateCameraMove(-moveDistance));
    }

    /// <summary>
    /// 카메라를 오른쪽으로 이동시킵니다 (X 좌표 증가)
    /// 버튼의 OnClick() 이벤트에 연결
    /// </summary>
    public void MoveCameraRight()
    {
        if (isMoving || targetCamera == null)
        {
            return;
        }

        StartCoroutine(AnimateCameraMove(moveDistance));
    }

    /// <summary>
    /// 카메라를 특정 거리만큼 이동시키는 코루틴
    /// </summary>
    /// <param name="distance">이동할 X 거리 (양수: 오른쪽, 음수: 왼쪽)</param>
    private IEnumerator AnimateCameraMove(float distance)
    {
        isMoving = true;

        // 시작 위치 저장
        Vector3 startPos = targetCamera.transform.position;
        // 목표 위치 계산
        Vector3 targetPos = startPos + new Vector3(distance, 0f, 0f);

        float elapsedTime = 0f;

        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;
            // 진행률 (0.0에서 1.0)
            float t = elapsedTime / duration;

            // 선택된 이징 함수를 적용한 보간값
            float easedT = ApplyEasing(t);

            // Lerp 함수를 사용하여 위치 보간 및 적용
            targetCamera.transform.position = Vector3.Lerp(startPos, targetPos, easedT);

            yield return null; // 다음 프레임까지 대기
        }

        // 애니메이션 종료 후 위치를 목표 위치로 정확히 설정
        targetCamera.transform.position = targetPos;

        isMoving = false;
    }

    /// <summary>
    /// 선택된 이징 타입에 따라 보간값을 계산하는 함수
    /// </summary>
    /// <param name="t">0에서 1 사이의 진행률</param>
    /// <returns>이징이 적용된 보간값</returns>
    private float ApplyEasing(float t)
    {
        switch (easingType)
        {
            case EasingType.SmoothStep:
                return Mathf.SmoothStep(0f, 1f, t);

            case EasingType.EaseInOutCubic:
                // 3차 함수: 부드러운 가속/감속
                return t < 0.5f
                    ? 4f * t * t * t
                    : 1f - Mathf.Pow(-2f * t + 2f, 3f) / 2f;

            case EasingType.EaseInOutQuint:
                // 5차 함수: 매우 부드러운 가속/감속 (더 길게 늘어나는 느낌)
                return t < 0.5f
                    ? 16f * t * t * t * t * t
                    : 1f - Mathf.Pow(-2f * t + 2f, 5f) / 2f;

            case EasingType.EaseInOutBack:
                // 백 이징: 약간 튕기는 효과 (살짝 뒤로 갔다가 앞으로)
                float c1 = 1.70158f;
                float c2 = c1 * 1.525f;
                return t < 0.5f
                    ? (Mathf.Pow(2f * t, 2f) * ((c2 + 1f) * 2f * t - c2)) / 2f
                    : (Mathf.Pow(2f * t - 2f, 2f) * ((c2 + 1f) * (t * 2f - 2f) + c2) + 2f) / 2f;

            default:
                return t;
        }
    }
}
