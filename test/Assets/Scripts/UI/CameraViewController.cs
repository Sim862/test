using UnityEngine;
using UnityEngine.Events;
using System.Collections.Generic;

/// <summary>
/// 카메라 뷰 전환 및 부드러운 추적을 통합 관리하는 컨트롤러
/// SimpleCameraFollow + CameraViewController의 기능을 통합
/// </summary>
public class CameraViewController : MonoBehaviour
{
    [System.Serializable]
    public class CameraView
    {
        [Header("Camera Reference")]
        public Camera camera;
        public Transform target;

        [Header("Follow Settings")]
        [Tooltip("카메라와 타겟 사이의 초기 오프셋")]
        public Vector3 offset;

        [Tooltip("위치 추적 속도 (0~1, 높을수록 빠름, 권장: 0.05~0.2)")]
        [Range(0.01f, 1f)]
        public float positionSpeed = 0.1f;

        [Header("Rotation Settings")]
        [Tooltip("타겟을 LookAt으로 바라볼지 여부 (false면 초기 회전 유지)")]
        public bool useLookAt = true;

        [Tooltip("회전 속도 (0~1, 높을수록 빠름, 권장: 0.05~0.2)")]
        [Range(0.01f, 1f)]
        public float rotationSpeed = 0.1f;

        [Header("Optional Components")]
        [Tooltip("이 카메라의 AudioListener (자동으로 찾음)")]
        public AudioListener audioListener;

        // 내부 상태 (Inspector에서 숨김)
        [HideInInspector] public Vector3 initialRotation;
        [HideInInspector] public bool isInitialized = false;
    }

    [Header("Camera Views")]
    [SerializeField] private List<CameraView> cameraViews = new List<CameraView>();

    [Header("Initial Settings")]
    [SerializeField] private int defaultViewIndex = 0;

    [Header("Enviro Integration")]
    [SerializeField] private Enviro.EnviroManager enviroManager;

    [Header("Events")]
    [SerializeField] private UnityEvent<int> onViewChanged = new UnityEvent<int>();
    [SerializeField] private UnityEvent<int> onBeforeViewChange = new UnityEvent<int>();

    private int currentViewIndex = -1;
    private static CameraViewController instance;

    public static CameraViewController Instance
    {
        get
        {
            if (instance == null)
                instance = FindObjectOfType<CameraViewController>();
            return instance;
        }
    }

    public int CurrentViewIndex => currentViewIndex;
    public UnityEvent<int> OnViewChanged => onViewChanged;
    public UnityEvent<int> OnBeforeViewChange => onBeforeViewChange;

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;

        InitializeCameraViews();
    }

    private void Start()
    {
        // 초기 뷰 설정
        if (cameraViews.Count > defaultViewIndex && defaultViewIndex >= 0)
        {
            SwitchToView(defaultViewIndex);
        }
        else if (cameraViews.Count > 0)
        {
            Debug.LogWarning($"[CameraViewController] defaultViewIndex ({defaultViewIndex}) is out of range. Using index 0.");
            SwitchToView(0);
        }
    }

    private void FixedUpdate()
    {
        // 모든 카메라를 업데이트 (렌더링은 enabled된 카메라만)
        // FixedUpdate 사용: 타겟(보트)이 FixedUpdate에서 물리 기반으로 움직이므로
        // 카메라도 동일한 타이밍에 업데이트해야 버벅임 없음
        foreach (var view in cameraViews)
        {
            UpdateCameraView(view);
        }
    }

    /// <summary>
    /// 모든 카메라 뷰 초기화
    /// </summary>
    private void InitializeCameraViews()
    {
        for (int i = 0; i < cameraViews.Count; i++)
        {
            var view = cameraViews[i];

            if (view.camera == null)
            {
                Debug.LogError($"[CameraViewController] Camera at index {i} is null!");
                continue;
            }

            // 초기 오프셋 및 회전 계산
            if (view.target != null)
            {
                // 오프셋이 지정되지 않았으면 현재 위치 기준으로 자동 계산
                if (view.offset == Vector3.zero)
                {
                    view.offset = view.camera.transform.position - view.target.position;
                }

                // 초기 회전 저장 (useLookAt이 false일 때 사용)
                view.initialRotation = view.camera.transform.eulerAngles;

                view.isInitialized = true;
            }
            else
            {
                Debug.LogWarning($"[CameraViewController] Target for camera {i} is null. Camera will not follow.");
            }

            // AudioListener 자동 찾기
            if (view.audioListener == null)
            {
                view.audioListener = view.camera.GetComponent<AudioListener>();
            }

            // 카메라 비활성화 (렌더링만)
            view.camera.enabled = false;

            // AudioListener도 비활성화
            if (view.audioListener != null)
            {
                view.audioListener.enabled = false;
            }
        }
    }

    /// <summary>
    /// 특정 카메라 뷰를 부드럽게 업데이트 (프레임 독립적 Lerp 방식)
    /// </summary>
    private void UpdateCameraView(CameraView view)
    {
        if (view.camera == null || view.target == null || !view.isInitialized)
            return;

        Transform cameraTransform = view.camera.transform;
        Vector3 desiredPosition = view.target.position + view.offset;

        // 위치: 프레임 독립적 Lerp
        // FixedUpdate에서 호출되므로 Time.fixedDeltaTime 사용
        float positionLerpT = 1f - Mathf.Exp(-view.positionSpeed * 10f * Time.fixedDeltaTime);
        cameraTransform.position = Vector3.Lerp(
            cameraTransform.position,
            desiredPosition,
            positionLerpT
        );

        // 회전 처리
        if (view.useLookAt)
        {
            // 목표 위치(desiredPosition)에서 타겟을 바라보는 회전 계산
            // 이렇게 하면 카메라가 최종 위치에 도착했을 때의 회전을 미리 계산
            Vector3 directionToTarget = view.target.position - desiredPosition;

            if (directionToTarget.sqrMagnitude > 0.001f)
            {
                Quaternion targetRotation = Quaternion.LookRotation(directionToTarget);

                // 프레임 독립적 Slerp
                float rotationLerpT = 1f - Mathf.Exp(-view.rotationSpeed * 10f * Time.fixedDeltaTime);
                cameraTransform.rotation = Quaternion.Slerp(
                    cameraTransform.rotation,
                    targetRotation,
                    rotationLerpT
                );
            }
        }
        else
        {
            // 초기 회전 유지 (Top View 등)
            cameraTransform.eulerAngles = view.initialRotation;
        }
    }

    /// <summary>
    /// 특정 뷰로 전환
    /// </summary>
    public void SwitchToView(int viewIndex)
    {
        if (viewIndex < 0 || viewIndex >= cameraViews.Count)
        {
            Debug.LogWarning($"[CameraViewController] Invalid view index: {viewIndex}");
            return;
        }

        if (currentViewIndex == viewIndex)
        {
            return;
        }

        if (cameraViews[viewIndex].camera == null)
        {
            Debug.LogError($"[CameraViewController] Camera at index {viewIndex} is null!");
            return;
        }

        // 뷰 변경 전 이벤트
        onBeforeViewChange?.Invoke(viewIndex);

        // 현재 카메라 비활성화 (렌더링만)
        if (currentViewIndex >= 0 && currentViewIndex < cameraViews.Count)
        {
            var currentView = cameraViews[currentViewIndex];
            if (currentView.camera != null)
            {
                currentView.camera.enabled = false;

                if (currentView.audioListener != null)
                {
                    currentView.audioListener.enabled = false;
                }
            }
        }

        // 새 카메라 활성화 (렌더링만)
        var newView = cameraViews[viewIndex];
        newView.camera.enabled = true;

        if (newView.audioListener != null)
        {
            newView.audioListener.enabled = true;
        }

        // Enviro Manager 카메라 업데이트
        UpdateEnviroCamera(newView.camera);

        currentViewIndex = viewIndex;

        // 뷰 변경 완료 이벤트
        onViewChanged?.Invoke(viewIndex);

        Debug.Log($"[CameraViewController] Switched to view {viewIndex}");
    }

    /// <summary>
    /// Enviro Manager의 카메라를 업데이트
    /// </summary>
    private void UpdateEnviroCamera(Camera newCamera)
    {
        if (enviroManager != null)
        {
            enviroManager.Camera = newCamera;
        }
        else
        {
            // Fallback: Singleton으로 찾기 시도
            if (Enviro.EnviroManager.instance != null)
            {
                Enviro.EnviroManager.instance.Camera = newCamera;
            }
        }
    }

    /// <summary>
    /// 버튼 1 클릭 (View 1)
    /// </summary>
    public void OnButton1Click()
    {
        SwitchToView(0);
    }

    /// <summary>
    /// 버튼 2 클릭 (View 2)
    /// </summary>
    public void OnButton2Click()
    {
        SwitchToView(1);
    }

    /// <summary>
    /// 버튼 3 클릭 (View 3)
    /// </summary>
    public void OnButton3Click()
    {
        SwitchToView(2);
    }

    /// <summary>
    /// 현재 활성화된 카메라 가져오기
    /// </summary>
    public Camera GetCurrentCamera()
    {
        if (currentViewIndex >= 0 && currentViewIndex < cameraViews.Count)
        {
            return cameraViews[currentViewIndex].camera;
        }
        return null;
    }

    /// <summary>
    /// 특정 인덱스의 카메라 가져오기
    /// </summary>
    public Camera GetCamera(int index)
    {
        if (index >= 0 && index < cameraViews.Count)
        {
            return cameraViews[index].camera;
        }
        return null;
    }

    /// <summary>
    /// 특정 인덱스의 카메라 뷰 설정 가져오기
    /// </summary>
    public CameraView GetCameraView(int index)
    {
        if (index >= 0 && index < cameraViews.Count)
        {
            return cameraViews[index];
        }
        return null;
    }

    /// <summary>
    /// 다음 뷰로 전환
    /// </summary>
    public void SwitchToNextView()
    {
        if (cameraViews.Count == 0) return;
        int nextIndex = (currentViewIndex + 1) % cameraViews.Count;
        SwitchToView(nextIndex);
    }

    /// <summary>
    /// 이전 뷰로 전환
    /// </summary>
    public void SwitchToPreviousView()
    {
        if (cameraViews.Count == 0) return;
        int prevIndex = currentViewIndex - 1;
        if (prevIndex < 0) prevIndex = cameraViews.Count - 1;
        SwitchToView(prevIndex);
    }

    /// <summary>
    /// 특정 뷰의 타겟 변경
    /// </summary>
    public void SetViewTarget(int viewIndex, Transform newTarget)
    {
        if (viewIndex >= 0 && viewIndex < cameraViews.Count)
        {
            var view = cameraViews[viewIndex];
            view.target = newTarget;

            // 오프셋 재계산
            if (newTarget != null && view.camera != null)
            {
                view.offset = view.camera.transform.position - newTarget.position;
                view.isInitialized = true;
            }
        }
    }

    /// <summary>
    /// 특정 뷰의 오프셋 변경 (즉시)
    /// </summary>
    public void SetViewOffset(int viewIndex, Vector3 newOffset)
    {
        if (viewIndex >= 0 && viewIndex < cameraViews.Count)
        {
            cameraViews[viewIndex].offset = newOffset;
        }
    }

    /// <summary>
    /// 특정 뷰의 타겟과 오프셋을 동시에 변경 (부드럽게 전환)
    /// </summary>
    public void SetViewTargetAndOffset(int viewIndex, Transform newTarget, Vector3 newOffset)
    {
        if (viewIndex >= 0 && viewIndex < cameraViews.Count)
        {
            var view = cameraViews[viewIndex];
            view.target = newTarget;
            view.offset = newOffset;
            // velocity는 유지되어 부드러운 전환
        }
    }

    /// <summary>
    /// 특정 뷰의 Follow Settings 전체 변경 (타겟, 오프셋, positionSpeed, rotationSpeed)
    /// </summary>
    public void SetViewFollowSettings(int viewIndex, Transform newTarget, Vector3 newOffset, float positionSpeed, float rotationSpeed)
    {
        if (viewIndex >= 0 && viewIndex < cameraViews.Count)
        {
            var view = cameraViews[viewIndex];
            view.target = newTarget;
            view.offset = newOffset;
            view.positionSpeed = Mathf.Clamp(positionSpeed, 0.01f, 1f);
            view.rotationSpeed = Mathf.Clamp(rotationSpeed, 0.01f, 1f);
        }
    }

    /// <summary>
    /// 특정 뷰의 오프셋만 변경 (현재 타겟 유지, 부드럽게 전환)
    /// </summary>
    public void SetViewOffsetOnly(int viewIndex, Vector3 newOffset)
    {
        if (viewIndex >= 0 && viewIndex < cameraViews.Count)
        {
            var view = cameraViews[viewIndex];
            view.offset = newOffset;
            // velocity는 유지되어 부드러운 전환
        }
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        // Inspector에서 값 변경 시 자동으로 AudioListener 찾기
        foreach (var view in cameraViews)
        {
            if (view.camera != null && view.audioListener == null)
            {
                view.audioListener = view.camera.GetComponent<AudioListener>();
            }
        }
    }
#endif
}
