using UnityEngine;
using UnityEngine.UI;
using System.Collections; // Coroutine 사용을 위해 System.Collections 네임스페이스 추가

/// <summary>
/// 버튼 클릭 시 두 UI 화면을 화면 크기만큼 부드럽게 좌우로 이동시키는 스와이프 컨트롤러
/// </summary>
public class SwipeController : MonoBehaviour
{
    // === 인스펙터에 노출할 설정 변수 ===

    [Header("UI RectTransform")]
    [Tooltip("현재 활성화된 메인 화면 (좌측으로 이동하여 숨겨질 화면)")]
    public RectTransform mainScreen;

    [Tooltip("새로 중앙에 나타날 화면 (우측에서 중앙으로 이동할 화면)")]
    public RectTransform simSetScreen;

    [Header("애니메이션 설정")]
    [Tooltip("화면 전환에 걸리는 시간 (초)")]
    public float duration = 0.5f;

    [Tooltip("이징 함수 선택: SmoothStep(기본), EaseInOutCubic(부드러움), EaseInOutQuint(매우 부드러움), EaseInOutBack(튕김 효과)")]
    public EasingType easingType = EasingType.EaseInOutCubic;

    // 이징 타입 열거형
    public enum EasingType
    {
        SmoothStep,        // 기본 유니티 SmoothStep
        EaseInOutCubic,    // 3차 함수 (부드러운 가속/감속)
        EaseInOutQuint,    // 5차 함수 (매우 부드러운 가속/감속)
        EaseInOutBack      // 약간 튕기는 효과
    }

    // 현재 애니메이션이 진행 중인지 확인 (중복 클릭 방지용)
    private bool isSwiping = false;

    // 화면 너비 (캔버스 기준)
    private float screenWidth;

    // 이전 프레임의 화면 너비 (변경 감지용)
    private float previousScreenWidth;

    // 현재 화면 상태 (어느 화면이 중앙에 있는지)
    private enum ScreenState { Main, SimSet }
    private ScreenState currentState = ScreenState.Main;


    void Start()
    {
        // 1. 화면 너비 계산 및 초기화
        if (mainScreen == null)
        {
            Debug.LogError("Main Screen이 할당되지 않았습니다! 스와이프 컨트롤러를 사용할 수 없습니다.");
            return;
        }

        UpdateScreenWidth();
        previousScreenWidth = screenWidth;

        // 2. SimSetScreen 초기 위치 설정:
        //    SimSetScreen은 시작 시 화면 오른쪽 바깥(screenWidth)에 숨겨져 있어야 합니다.
        if (simSetScreen != null)
        {
            // X 위치를 화면 너비만큼 오른쪽으로 이동시킵니다.
            simSetScreen.anchoredPosition = new Vector2(screenWidth, simSetScreen.anchoredPosition.y);
        }
    }

    void Update()
    {
        // 화면 크기 변경 감지
        UpdateScreenWidth();

        if (Mathf.Abs(screenWidth - previousScreenWidth) > 0.1f)
        {
            // 화면 크기가 변경되었음 - UI 위치 재조정
            AdjustScreenPositions();
            previousScreenWidth = screenWidth;
        }
    }

    /// <summary>
    /// 현재 화면 너비를 업데이트
    /// </summary>
    private void UpdateScreenWidth()
    {
        if (mainScreen != null)
        {
            screenWidth = mainScreen.rect.width;
        }
    }

    /// <summary>
    /// 화면 크기 변경 시 UI 위치 재조정
    /// </summary>
    private void AdjustScreenPositions()
    {
        if (mainScreen == null || simSetScreen == null)
            return;

        // 현재 상태에 따라 위치 재조정
        if (currentState == ScreenState.Main)
        {
            // Main이 중앙에 있는 상태
            mainScreen.anchoredPosition = new Vector2(0, mainScreen.anchoredPosition.y);
            simSetScreen.anchoredPosition = new Vector2(screenWidth, simSetScreen.anchoredPosition.y);
        }
        else // currentState == ScreenState.SimSet
        {
            // SimSet이 중앙에 있는 상태
            mainScreen.anchoredPosition = new Vector2(-screenWidth, mainScreen.anchoredPosition.y);
            simSetScreen.anchoredPosition = new Vector2(0, simSetScreen.anchoredPosition.y);
        }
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

    /// <summary>
    /// 버튼의 OnClick() 이벤트에 연결할 공개 함수. 화면을 왼쪽으로 전환합니다.
    /// mainScreen이 왼쪽으로 사라지고, simSetScreen이 중앙에 나타납니다.
    /// </summary>
    public void MoveScreensLeft()
    {
        if (isSwiping)
        {
            // 이미 스와이프 중이라면 중복 실행 방지
            return;
        }

        // 스와이프 애니메이션 코루틴 시작 (왼쪽으로)
        StartCoroutine(AnimateSwipeLeft());
    }

    /// <summary>
    /// 버튼의 OnClick() 이벤트에 연결할 공개 함수. 화면을 오른쪽으로 전환합니다.
    /// simSetScreen이 오른쪽으로 사라지고, mainScreen이 중앙으로 돌아옵니다.
    /// </summary>
    public void MoveScreensRight()
    {
        if (isSwiping)
        {
            // 이미 스와이프 중이라면 중복 실행 방지
            return;
        }

        // 스와이프 애니메이션 코루틴 시작 (오른쪽으로)
        StartCoroutine(AnimateSwipeRight());
    }

    /// <summary>
    /// 두 화면을 왼쪽으로 이동시키는 코루틴
    /// mainScreen이 왼쪽으로 사라지고, simSetScreen이 중앙에 나타남
    /// </summary>
    private IEnumerator AnimateSwipeLeft()
    {
        isSwiping = true;

        // 시작 위치 저장
        Vector2 mainStartPos = mainScreen.anchoredPosition;
        Vector2 simSetStartPos = simSetScreen.anchoredPosition;

        // 목표 위치 계산
        // Main Screen: 현재 위치(0) -> 화면 왼쪽 끝 (-screenWidth)
        Vector2 mainTargetPos = new Vector2(-screenWidth, mainStartPos.y);
        // SimSet Screen: 화면 오른쪽 끝(screenWidth) -> 중앙 (0)
        Vector2 simSetTargetPos = new Vector2(0, simSetStartPos.y);

        float elapsedTime = 0f;

        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;
            // 진행률 (0.0에서 1.0)
            float t = elapsedTime / duration;

            // 선택된 이징 함수를 적용한 보간값
            float easedT = ApplyEasing(t);

            // 애니메이션 중 화면 크기가 변경될 수 있으므로 매 프레임 목표 위치 재계산
            UpdateScreenWidth();
            mainTargetPos = new Vector2(-screenWidth, mainStartPos.y);
            simSetTargetPos = new Vector2(0, simSetStartPos.y);

            // Lerp 함수를 사용하여 위치 보간 및 적용
            mainScreen.anchoredPosition = Vector2.Lerp(mainStartPos, mainTargetPos, easedT);
            simSetScreen.anchoredPosition = Vector2.Lerp(simSetStartPos, simSetTargetPos, easedT);

            yield return null; // 다음 프레임까지 대기
        }

        // 애니메이션 종료 후 위치를 목표 위치로 정확히 설정
        mainScreen.anchoredPosition = mainTargetPos;
        simSetScreen.anchoredPosition = simSetTargetPos;

        // 상태 변경
        currentState = ScreenState.SimSet;
        previousScreenWidth = screenWidth;

        isSwiping = false;
    }

    /// <summary>
    /// 두 화면을 오른쪽으로 이동시키는 코루틴
    /// simSetScreen이 오른쪽으로 사라지고, mainScreen이 중앙으로 돌아옴
    /// </summary>
    private IEnumerator AnimateSwipeRight()
    {
        isSwiping = true;

        // 시작 위치 저장
        Vector2 mainStartPos = mainScreen.anchoredPosition;
        Vector2 simSetStartPos = simSetScreen.anchoredPosition;

        // 목표 위치 계산
        // Main Screen: 화면 왼쪽 끝(-screenWidth) -> 중앙 (0)
        Vector2 mainTargetPos = new Vector2(0, mainStartPos.y);
        // SimSet Screen: 중앙 (0) -> 화면 오른쪽 끝 (screenWidth)
        Vector2 simSetTargetPos = new Vector2(screenWidth, simSetStartPos.y);

        float elapsedTime = 0f;

        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;
            // 진행률 (0.0에서 1.0)
            float t = elapsedTime / duration;

            // 선택된 이징 함수를 적용한 보간값
            float easedT = ApplyEasing(t);

            // 애니메이션 중 화면 크기가 변경될 수 있으므로 매 프레임 목표 위치 재계산
            UpdateScreenWidth();
            mainTargetPos = new Vector2(0, mainStartPos.y);
            simSetTargetPos = new Vector2(screenWidth, simSetStartPos.y);

            // Lerp 함수를 사용하여 위치 보간 및 적용
            mainScreen.anchoredPosition = Vector2.Lerp(mainStartPos, mainTargetPos, easedT);
            simSetScreen.anchoredPosition = Vector2.Lerp(simSetStartPos, simSetTargetPos, easedT);

            yield return null; // 다음 프레임까지 대기
        }

        // 애니메이션 종료 후 위치를 목표 위치로 정확히 설정
        mainScreen.anchoredPosition = mainTargetPos;
        simSetScreen.anchoredPosition = simSetTargetPos;

        // 상태 변경
        currentState = ScreenState.Main;
        previousScreenWidth = screenWidth;

        isSwiping = false;
    }
}
