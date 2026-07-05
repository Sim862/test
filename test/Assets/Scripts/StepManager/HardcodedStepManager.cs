using UnityEngine;
using UnityEngine.UI;
using TMPro;
using RopeToolkit;

/// <summary>
/// 하드코딩 방식의 간단한 스텝 매니저
/// Forward 버튼만 사용, 인스펙터에서 참조만 연결
/// </summary>
public class HardcodedStepManager : MonoBehaviour
{
    /// <summary>
    /// Rope Connection과 Waypoint 인덱스를 함께 관리하는 래퍼 클래스
    /// </summary>
    [System.Serializable]
    public class RopeConnectionRef
    {
        [Tooltip("RopeConnection들을 가진 GameObject")]
        public GameObject ropeObject;

        [Tooltip("해당 GameObject의 몇 번째 RopeConnection인지 (0부터 시작)")]
        public int componentIndex;

        [Tooltip("적용할 Transform")]
        public Transform targetTransform;
    }
    [Header("Ship Configurations")]
    [Tooltip("사용 가능한 모든 배의 설정 리스트")]
    public ShipConfiguration[] shipConfigurations;

    [Tooltip("SimulationSettings가 없을 때 사용할 기본 배 타입 (단일 씬 테스트용)")]
    public int defaultShipType = 0;

    [Header("UI References")]
    [Tooltip("Forward 버튼")]
    public Button forwardButton;

    [Tooltip("타이틀 텍스트")]
    public TextMeshProUGUI titleText;

    [Tooltip("나레이션 텍스트")]
    public TextMeshProUGUI narrationText;

    [Header("Boat Navigation")]
    [Tooltip("보트 자동 항해 컴포넌트")]
    public BoatAutoNavigation boatNavigation;

    [Header("Camera Controller")]
    [Tooltip("카메라 뷰 컨트롤러")]
    public CameraViewController cameraViewController;

    [Header("Simulation Record")]
    [Tooltip("시뮬레이션 기록 매니저")]
    public SimulationRecordManager simulationRecordManager;

    [Tooltip("시뮬레이션 기록 GUI Canvas")]
    public GameObject recordCanvas;

    [Tooltip("인게임 GUI Parent (시뮬레이션 종료 시 비활성화)")]
    public GameObject inGameGUIParent;

    [Header("Settings UI")]
    [Tooltip("시작 시 초기화 후 비활성화할 설정 UI Parent")]
    public GameObject settingsUIParent;

    [Header("Debug")]
    [SerializeField] private int currentStep = 0;

    // 현재 사용 중인 배 설정
    private ShipConfiguration currentShipConfig;

    // 시뮬레이션 시작 시간
    private float simulationStartTime;

    // 마지막 스텝 번호
    private int lastStepIndex;

    // 레코드 생성 완료 여부
    private bool recordCreated = false;

    private bool step5Rotating = false;
    private float step5CurrentRotation = 0f;

    // 설정 UI 초기화 완료 여부
    private bool settingsUIInitialized = false;

    // Step별 타이틀 및 나레이션
    private readonly string[] stepTitles = new string[]
    {
        "0. 구조 지점 도달", // Step 0
        "1. 구조 지점 도달", // Step 1
        "2. 리프트백 설치", // Step 2
        "3. 이동형 레이저 절단기 설치", // Step 3
        "4. 레이저 모듈 위치 고정",
        "5. 레이저 모듈 가동",
        "6. 가동 완료",
        "7. 인명 구조",
        "8. 구조 완료",
        "9. 구조 완료",
    };

    private readonly string[] stepNarrations = new string[]
    {
        "전복 선박의 수색이 완료되었습니다.\n이송선 및 구조선을 통해 현장에 접근합니다.", // Step 0
        "풍랑 등 환경에 따라 전복 선박 접근 시 감속하여 전복 등의\n위험에 주의하며, 이송선 발판을 전복 선박 상부에 거치합니다.", // Step 1
        "침몰 방지를 위한 리프트백을 설치합니다.\n이송선 탑승 인원은 구조 중 이동선이\n전복선박과 이격되지 않도록 지속적으로 조향합니다.", // Step 2
        "인명 구조를 위해 전복 선박 상부에\n이동형 레이저 절단기를 설치합니다.", // Step 3
        "레이저 모듈 가동 시 안정을 위하여\n하단 돌출부를 목표 위치에 고정하고 타정기로 설치합니다.",
        "구조선의 배터리 및 파워 케이블을 확인하고\n레이저 모듈을 가동합니다.",
        "레이저 모듈의 가동 및 절단이 완료되면,\n케이블를 통해 절단 부분과 레이저 모듈을 분리하고\n인명 구조를 준비합니다.",
        "삼각대와 케이블을 통해 보조하여 인명을 구조합니다.\n구조자의 상태를 확인 후 지상 이동을 위해 신속히 인계합니다.",
        "구조자 인계 후, 삼각대 하부의 토글 장치를 통해\n장비를 회수한 후 철수합니다.",
        "이상으로 레이저 선체 절단 시뮬레이션을 마칩니다."
    };


    void Start()
    {
        // 시뮬레이션 시작 시간 기록
        simulationStartTime = Time.time;

        // 마지막 스텝 인덱스 계산
        lastStepIndex = stepTitles.Length - 1;

        // Record Canvas는 시작 시 비활성화 (시뮬레이션 종료 후 활성화)
        if (recordCanvas != null)
        {
            recordCanvas.SetActive(false);
        }

        // 배 설정 로드
        LoadShipConfiguration();

        // Step 0 실행
        ExecuteStep0();

        // 보트 도착 콜백 등록
        if (boatNavigation != null)
        {
            boatNavigation.onArrived += OnBoatArrived;
        }
        else
        {
            Debug.LogError("[HardcodedStepManager] BoatNavigation이 할당되지 않았습니다!");
        }
    }

    /// <summary>
    /// SimulationSettings의 shipType에 맞는 ShipConfiguration 로드
    /// </summary>
    private void LoadShipConfiguration()
    {
        int targetShipType;

        // SimulationSettings가 없으면 기본값 사용 (단일 씬 테스트)
        if (SimulationSettings.Instance == null)
        {
            targetShipType = defaultShipType;
            Debug.LogWarning($"[HardcodedStepManager] SimulationSettings.Instance가 null입니다. 기본 배 타입 사용: {defaultShipType}");
        }
        else
        {
            targetShipType = SimulationSettings.Instance.shipType;
        }

        // 먼저 인스펙터에 할당된 배열에서 찾기
        if (shipConfigurations != null && shipConfigurations.Length > 0)
        {
            foreach (var config in shipConfigurations)
            {
                if (config != null && config.shipTypeId == targetShipType)
                {
                    currentShipConfig = config;
                    Debug.Log($"[HardcodedStepManager] Ship Configuration 로드됨: {config.shipName} (Type: {targetShipType}) (default: {defaultShipType})");

                    // 해당 배 활성화, 나머지는 비활성화
                    ActivateSelectedShip(config);
                    return;
                }
            }
        }

        // 배열에 없으면 씬에서 찾기
        ShipConfiguration[] allConfigs = FindObjectsByType<ShipConfiguration>(FindObjectsSortMode.None);
        foreach (var config in allConfigs)
        {
            if (config.shipTypeId == targetShipType)
            {
                currentShipConfig = config;
                Debug.Log($"[HardcodedStepManager] Ship Configuration 로드됨 (씬에서): {config.shipName} (Type: {targetShipType})");

                // 해당 배 활성화, 나머지는 비활성화
                ActivateSelectedShip(config);
                return;
            }
        }

        Debug.LogError($"[HardcodedStepManager] shipType {targetShipType}에 해당하는 ShipConfiguration을 찾을 수 없습니다!");
    }

    /// <summary>
    /// 선택된 배만 활성화하고 나머지는 비활성화
    /// </summary>
    private void ActivateSelectedShip(ShipConfiguration selectedConfig)
    {
        if (shipConfigurations == null) return;

        foreach (var config in shipConfigurations)
        {
            if (config != null)
            {
                // 선택된 배만 활성화
                config.gameObject.SetActive(config == selectedConfig);
            }
        }
    }

    void OnDestroy()
    {
        // 콜백 해제
        if (boatNavigation != null)
        {
            boatNavigation.onArrived -= OnBoatArrived;
        }
    }

    void Update()
    {
        // 설정 UI 초기화 완료 후 비활성화 (Start 이후 첫 Update에서 실행)
        if (!settingsUIInitialized && settingsUIParent != null)
        {
            settingsUIParent.SetActive(false);
            settingsUIInitialized = true;
            Debug.Log("[HardcodedStepManager] 설정 UI 초기화 완료 후 비활성화");
        }

        // Step 5에서 회전 처리
        if (step5Rotating && currentShipConfig != null && currentShipConfig.step5TargetTransform != null)
        {
            float rotationDelta = currentShipConfig.step5RotationSpeed * Time.deltaTime;
            currentShipConfig.step5TargetTransform.Rotate(0f, rotationDelta, 0f, Space.Self);
            step5CurrentRotation += rotationDelta;

            // 360도 완료 체크
            if (step5CurrentRotation >= 360f)
            {
                step5Rotating = false;
                step5CurrentRotation = 0f;

                // 사운드 중지
                if (currentShipConfig.step5AudioSource != null)
                {
                    currentShipConfig.step5AudioSource.Stop();
                }

                // Forward 버튼 활성화 (360도 회전 완료)
                SetForwardButton(true);
            }
        }
    }

    /// <summary>
    /// Forward 버튼 클릭 시 호출 (인스펙터에서 연결)
    /// </summary>
    public void Forward()
    {
        // 마지막 스텝에서 Forward 클릭 시 시뮬레이션 기록 생성 및 GUI 표시 (한 번만)
        if (currentStep == lastStepIndex)
        {
            if (!recordCreated)
            {
                CreateSimulationRecord();
                ShowRecordGUI();
                recordCreated = true;
            }
            return;
        }

        currentStep++;

        switch (currentStep)
        {
            case 1:
                ExecuteStep1();
                break;
            case 2:
                ExecuteStep2();
                break;
            case 3:
                ExecuteStep3();
                break;
            case 4:
                ExecuteStep4();
                break;
            case 5:
                ExecuteStep5();
                break;
            case 6:
                ExecuteStep6();
                break;
            case 7:
                ExecuteStep7();
                break;
            case 8:
                ExecuteStep8();
                break;
            case 9:
                ExecuteStep9();
                break;
            default:
                Debug.LogWarning($"[HardcodedStepManager] 정의되지 않은 스텝: {currentStep}");
                break;
        }
    }

    /// <summary>
    /// Step 0: 초기화
    /// </summary>
    private void ExecuteStep0()
    {
        // 타이틀 및 나레이션 설정
        SetText(stepTitles[0], stepNarrations[0]);

        // Forward 버튼 활성화
        SetForwardButton(true);
    }

    /// <summary>
    /// Step 1: 보트 출발
    /// </summary>
    private void ExecuteStep1()
    {
        // 타이틀 및 나레이션 설정
        SetText(stepTitles[1], stepNarrations[1]);

        // Forward 버튼 비활성화 (보트 도착까지 대기)
        SetForwardButton(false);

        // 보트 항해 시작
        if (boatNavigation != null)
        {
            boatNavigation.StartNavigation();
        }
        else
        {
            Debug.LogError("[HardcodedStepManager] BoatNavigation이 null입니다!");
        }
    }

    /// <summary>
    /// Step 2: 항해 중 (부모 오브젝트 1개 활성화)
    /// </summary>
    private void ExecuteStep2()
    {
        // 타이틀 및 나레이션 설정
        SetText(stepTitles[2], stepNarrations[2]);

        // 배 설정 유효성 검사
        if (currentShipConfig == null)
        {
            Debug.LogError("[HardcodedStepManager] currentShipConfig가 null입니다!");
            return;
        }

        // 부모 오브젝트 활성화 (4개 자식 포함)
        if (currentShipConfig.step2ParentObject != null)
        {
            currentShipConfig.step2ParentObject.SetActive(true);
        }
        else
        {
            Debug.LogWarning("[HardcodedStepManager] Step2ParentObject가 할당되지 않았습니다!");
        }

        // 더미 오브젝트 비활성화
        if (currentShipConfig.step2DummyDeactivate != null)
        {
            currentShipConfig.step2DummyDeactivate.SetActive(false);
        }

        // 더미 오브젝트 활성화
        if (currentShipConfig.step2DummyActivate != null)
        {
            currentShipConfig.step2DummyActivate.SetActive(true);
        }

        // 카메라 뷰 설정 적용
        ApplyCameraViewSetting(currentShipConfig.step2CameraView, "Step2");

        // Forward 버튼 활성화
        SetForwardButton(true);
    }

    /// <summary>
    /// Step 3: 도착 완료 (오브젝트 활성화/비활성화, Rope Connection 설정)
    /// </summary>
    private void ExecuteStep3()
    {
        // 타이틀 및 나레이션 설정
        SetText(stepTitles[3], stepNarrations[3]);

        // 배 설정 유효성 검사
        if (currentShipConfig == null)
        {
            Debug.LogError("[HardcodedStepManager] currentShipConfig가 null입니다!");
            return;
        }

        // 오브젝트 활성화
        if (currentShipConfig.step3ObjectToActivate != null)
        {
            currentShipConfig.step3ObjectToActivate.SetActive(true);
        }
        else
        {
            Debug.LogWarning("[HardcodedStepManager] Step3ObjectToActivate가 할당되지 않았습니다!");
        }

        // 오브젝트 비활성화
        if (currentShipConfig.step3ObjectToDeactivate != null)
        {
            currentShipConfig.step3ObjectToDeactivate.SetActive(false);
        }
        else
        {
            Debug.LogWarning("[HardcodedStepManager] Step3ObjectToDeactivate가 할당되지 않았습니다!");
        }

        // 더미 오브젝트 비활성화
        if (currentShipConfig.step3DummyDeactivate != null)
        {
            currentShipConfig.step3DummyDeactivate.SetActive(false);
        }

        // 더미 오브젝트 활성화
        if (currentShipConfig.step3DummyActivate != null)
        {
            currentShipConfig.step3DummyActivate.SetActive(true);
        }

        // Tripod Rope Connection 설정
        ApplyRopeConnection(currentShipConfig.step3TripodRopeConnectionRef, "Tripod");

        // Equipment Rope Connection 설정
        ApplyRopeConnection(currentShipConfig.step3EquipmentRopeConnectionRef, "Equipment");

        // 카메라 뷰 설정 적용
        ApplyCameraViewSetting(currentShipConfig.step3CameraView, "Step3");
    }

    /// <summary>
    /// Step 4: 레이저 모듈 위치 고정 (로컬 Y축 이동)
    /// </summary>
    private void ExecuteStep4()
    {
        // 타이틀 및 나레이션 설정
        SetText(stepTitles[4], stepNarrations[4]);

        // 배 설정 유효성 검사
        if (currentShipConfig == null)
        {
            Debug.LogError("[HardcodedStepManager] currentShipConfig가 null입니다!");
            return;
        }

        // Transform 이동
        if (currentShipConfig.step4TargetTransform != null)
        {
            currentShipConfig.step4TargetTransform.localPosition += new Vector3(0f, currentShipConfig.step4MoveDistance, 0f);
        }
        else
        {
            Debug.LogWarning("[HardcodedStepManager] Step4TargetTransform이 할당되지 않았습니다!");
        }

        // Forward 버튼 활성화
        SetForwardButton(true);
    }

    /// <summary>
    /// Step 5: 레이저 모듈 가동 (로컬 Y축 360도 회전)
    /// </summary>
    private void ExecuteStep5()
    {
        // 타이틀 및 나레이션 설정
        SetText(stepTitles[5], stepNarrations[5]);

        // 배 설정 유효성 검사
        if (currentShipConfig == null)
        {
            Debug.LogError("[HardcodedStepManager] currentShipConfig가 null입니다!");
            return;
        }

        // 회전 시작
        if (currentShipConfig.step5TargetTransform != null)
        {
            step5Rotating = true;
            step5CurrentRotation = 0f;

            // 사운드 재생 시작
            if (currentShipConfig.step5AudioSource != null)
            {
                currentShipConfig.step5AudioSource.Play();
            }

            // Forward 버튼 비활성화 (360도 회전 완료까지 대기)
            SetForwardButton(false);
        }
        else
        {
            Debug.LogWarning("[HardcodedStepManager] Step5TargetTransform이 할당되지 않았습니다!");
            // Transform이 없으면 바로 진행 가능
            SetForwardButton(true);
        }
    }

    /// <summary>
    /// Step 6: 가동 완료 (회전 중지, 오브젝트 활성화/비활성화, Rope Connection 설정)
    /// </summary>
    private void ExecuteStep6()
    {
        // 타이틀 및 나레이션 설정
        SetText(stepTitles[6], stepNarrations[6]);

        // 회전 중지
        step5Rotating = false;

        // 배 설정 유효성 검사
        if (currentShipConfig == null)
        {
            Debug.LogError("[HardcodedStepManager] currentShipConfig가 null입니다!");
            return;
        }

        // 오브젝트 활성화 1
        if (currentShipConfig.step6ActivateObject1 != null)
        {
            currentShipConfig.step6ActivateObject1.SetActive(true);
        }
        else
        {
            Debug.LogWarning("[HardcodedStepManager] Step6ActivateObject1이 할당되지 않았습니다!");
        }

        // 오브젝트 활성화 2
        if (currentShipConfig.step6ActivateObject2 != null)
        {
            currentShipConfig.step6ActivateObject2.SetActive(true);
        }
        else
        {
            Debug.LogWarning("[HardcodedStepManager] Step6ActivateObject2가 할당되지 않았습니다!");
        }

        // 오브젝트 비활성화
        if (currentShipConfig.step6DeactivateObject != null)
        {
            currentShipConfig.step6DeactivateObject.SetActive(false);
        }
        else
        {
            Debug.LogWarning("[HardcodedStepManager] Step6DeactivateObject가 할당되지 않았습니다!");
        }

        // 더미 오브젝트 비활성화 1
        if (currentShipConfig.step6DummyDeactivate1 != null)
        {
            currentShipConfig.step6DummyDeactivate1.SetActive(false);
        }

        // 더미 오브젝트 비활성화 2
        if (currentShipConfig.step6DummyDeactivate2 != null)
        {
            currentShipConfig.step6DummyDeactivate2.SetActive(false);
        }

        // 더미 오브젝트 활성화 1
        if (currentShipConfig.step6DummyActivate1 != null)
        {
            currentShipConfig.step6DummyActivate1.SetActive(true);
        }

        // 더미 오브젝트 활성화 2
        if (currentShipConfig.step6DummyActivate2 != null)
        {
            currentShipConfig.step6DummyActivate2.SetActive(true);
        }

        // Rope Connection 1 설정
        ApplyRopeConnection(currentShipConfig.step6RopeConnectionRef, "Step6 Rope1");

        // 카메라 뷰 설정 적용
        ApplyCameraViewSetting(currentShipConfig.step6CameraView, "Step6");

        // Forward 버튼 활성화
        SetForwardButton(true);
    }

    /// <summary>
    /// Step 7: 인명 구조
    /// </summary>
    private void ExecuteStep7()
    {
        // 타이틀 및 나레이션 설정
        SetText(stepTitles[7], stepNarrations[7]);

        // 배 설정 유효성 검사
        if (currentShipConfig == null)
        {
            Debug.LogError("[HardcodedStepManager] currentShipConfig가 null입니다!");
            return;
        }

        // 더미 오브젝트 비활성화 1
        if (currentShipConfig.step7DummyDeactivate1 != null)
        {
            currentShipConfig.step7DummyDeactivate1.SetActive(false);
        }

        // 더미 오브젝트 비활성화 2
        if (currentShipConfig.step7DummyDeactivate2 != null)
        {
            currentShipConfig.step7DummyDeactivate2.SetActive(false);
        }

        // 더미 오브젝트 비활성화 3
        if (currentShipConfig.step7DummyDeactivate3 != null)
        {
            currentShipConfig.step7DummyDeactivate3.SetActive(false);
        }

        // 더미 오브젝트 활성화 1
        if (currentShipConfig.step7DummyActivate1 != null)
        {
            currentShipConfig.step7DummyActivate1.SetActive(true);
        }

        // 더미 오브젝트 활성화 2
        if (currentShipConfig.step7DummyActivate2 != null)
        {
            currentShipConfig.step7DummyActivate2.SetActive(true);
        }

        // 더미 오브젝트 활성화 3
        if (currentShipConfig.step7DummyActivate3 != null)
        {
            currentShipConfig.step7DummyActivate3.SetActive(true);
        }

        // 카메라 뷰 설정 적용
        ApplyCameraViewSetting(currentShipConfig.step7CameraView, "Step7");

        // Forward 버튼 활성화
        SetForwardButton(true);
    }

    /// <summary>
    /// Step 8: 구조 완료
    /// </summary>
    private void ExecuteStep8()
    {
        // 타이틀 및 나레이션 설정
        SetText(stepTitles[8], stepNarrations[8]);

        // 배 설정 유효성 검사
        if (currentShipConfig != null)
        {
            // 카메라 뷰 설정 적용
            ApplyCameraViewSetting(currentShipConfig.step8CameraView, "Step8");
        }

        // Forward 버튼 활성화
        SetForwardButton(true);
    }

    /// <summary>
    /// Step 9: 구조 완료
    /// </summary>
    private void ExecuteStep9()
    {
        // 타이틀 및 나레이션 설정
        SetText(stepTitles[9], stepNarrations[9]);

        // 배 설정 유효성 검사
        if (currentShipConfig != null)
        {
            // 카메라 뷰 설정 적용
            ApplyCameraViewSetting(currentShipConfig.step9CameraView, "Step9");
        }

        // Forward 버튼 활성화
        SetForwardButton(true);
    }

    /// <summary>
    /// 보트 도착 시 호출되는 콜백
    /// </summary>
    private void OnBoatArrived()
    {
        // Forward 버튼 활성화
        SetForwardButton(true);
    }

    /// <summary>
    /// Rope Connection을 적용하는 헬퍼 메서드
    /// </summary>
    private void ApplyRopeConnection(RopeConnectionRef ropeRef, string debugName)
    {
        if (ropeRef == null || ropeRef.ropeObject == null || ropeRef.targetTransform == null)
        {
            Debug.LogWarning($"[HardcodedStepManager] {debugName} RopeConnectionRef가 올바르게 할당되지 않았습니다!");
            return;
        }

        // GameObject에서 모든 RopeConnection 컴포넌트 가져오기
        RopeConnection[] ropeConnections = ropeRef.ropeObject.GetComponents<RopeConnection>();

        if (ropeConnections == null || ropeConnections.Length == 0)
        {
            Debug.LogWarning($"[HardcodedStepManager] {debugName}: {ropeRef.ropeObject.name}에 RopeConnection 컴포넌트가 없습니다!");
            return;
        }

        // 인덱스 유효성 검사
        if (ropeRef.componentIndex < 0 || ropeRef.componentIndex >= ropeConnections.Length)
        {
            Debug.LogWarning($"[HardcodedStepManager] {debugName}: 컴포넌트 인덱스 {ropeRef.componentIndex}가 유효하지 않습니다! (총 {ropeConnections.Length}개)");
            return;
        }

        // 지정된 인덱스의 RopeConnection에 Transform 설정 적용
        RopeConnection targetRopeConnection = ropeConnections[ropeRef.componentIndex];
        targetRopeConnection.transformSettings.transform = ropeRef.targetTransform;
    }

    /// <summary>
    /// 타이틀 및 나레이션 텍스트 설정
    /// </summary>
    private void SetText(string title, string narration)
    {
        if (titleText != null)
        {
            titleText.text = title;
        }

        if (narrationText != null)
        {
            narrationText.text = narration;
        }
    }

    /// <summary>
    /// Forward 버튼 활성화/비활성화
    /// </summary>
    private void SetForwardButton(bool enabled)
    {
        if (forwardButton != null)
        {
            forwardButton.interactable = enabled;
        }
    }

    /// <summary>
    /// 카메라 뷰 설정 적용 (Follow Settings 전체)
    /// </summary>
    private void ApplyCameraViewSetting(ShipConfiguration.CameraViewSetting cameraSetting, string debugName)
    {
        if (cameraSetting == null || cameraSetting.target == null)
        {
            return;
        }

        // CameraViewController 찾기
        if (cameraViewController == null)
        {
            cameraViewController = CameraViewController.Instance;
        }

        if (cameraViewController == null)
        {
            Debug.LogWarning($"[HardcodedStepManager] {debugName}: CameraViewController를 찾을 수 없습니다!");
            return;
        }

        // 카메라 Follow Settings 전체 설정 (타겟, 오프셋, positionSpeed, rotationSpeed)
        cameraViewController.SetViewFollowSettings(
            cameraSetting.viewIndex,
            cameraSetting.target,
            cameraSetting.offset,
            cameraSetting.positionSpeed,
            cameraSetting.rotationSpeed
        );

        Debug.Log($"[HardcodedStepManager] {debugName}: 카메라 뷰 {cameraSetting.viewIndex} 설정 적용 (positionSpeed: {cameraSetting.positionSpeed:F2}, rotationSpeed: {cameraSetting.rotationSpeed:F2})");
    }

    /// <summary>
    /// 시뮬레이션 기록 생성
    /// </summary>
    private void CreateSimulationRecord()
    {
        if (simulationRecordManager == null)
        {
            Debug.LogError("[HardcodedStepManager] SimulationRecordManager가 할당되지 않았습니다!");
            return;
        }

        // SimulationSettings 확인
        if (SimulationSettings.Instance == null)
        {
            Debug.LogError("[HardcodedStepManager] SimulationSettings.Instance가 null입니다. 기록 생성 불가.");
            return;
        }

        // 경과 시간 계산
        float elapsedTime = Time.time - simulationStartTime;

        // SimulationSettings에서 데이터 가져오기
        var settings = SimulationSettings.Instance;

        // Ship 매핑 (0: small_fishing, 1: medium_fishing)
        string ship = settings.shipType == 0 ? "small_fishing" : "medium_fishing";

        // Time 매핑 (0: day, 1: night)
        string time = settings.timeIndex == 0 ? "day" : "night";

        // Weather 매핑 (0: clear, 1: cloudy, 2: rain, 3: snow)
        string[] weatherNames = { "clear", "cloudy", "rain", "snow" };
        string weather = settings.weatherIndex >= 0 && settings.weatherIndex < weatherNames.Length
            ? weatherNames[settings.weatherIndex]
            : "clear";

        // Wind Direction 매핑 (0:W, 1:SW, 2:S, 3:SE, 4:E, 5:NE, 6:N, 7:NW)
        string[] windDirectionNames = { "W", "SW", "S", "SE", "E", "NE", "N", "NW" };
        string windDirection = settings.windDirection >= 0 && settings.windDirection < windDirectionNames.Length
            ? windDirectionNames[settings.windDirection]
            : "W";

        // Wind Speed 표시값 계산 (0~1 → 0.1~14 m/s)
        float windSpeedDisplay = Mathf.Lerp(0.1f, 14f, settings.windSpeed);

        // Wave Height 표시값 계산 (0~5 → 0.1~3 m)
        float waveHeightDisplay = Mathf.Lerp(0.1f, 3f, settings.waveHeight / 5f);

        // Fog Weight (0~1 → 0~100%)
        float fogWeight = settings.fogDensity * 100f;

        // 빌더 패턴으로 레코드 생성
        simulationRecordManager.CreateNewRecord()
            .SetShip(ship)
            .SetTime(time)
            .SetWeather(weather)
            .SetWindDirection(windDirection)
            .SetWindSpeed(windSpeedDisplay)
            .SetWaveHeight(waveHeightDisplay)
            .SetFogWeight(fogWeight)
            .SetElapsedTime(elapsedTime)
            .SetResult("success")
            .Build();

        Debug.Log($"[HardcodedStepManager] 시뮬레이션 기록 생성 완료 - {ship}, {time}, {weather}, {windDirection}");
    }

    /// <summary>
    /// 시뮬레이션 기록 GUI 표시
    /// </summary>
    private void ShowRecordGUI()
    {
        if (recordCanvas == null)
        {
            Debug.LogWarning("[HardcodedStepManager] recordCanvas가 할당되지 않았습니다!");
            return;
        }

        // 인게임 GUI Parent 비활성화 (Forward 버튼 등 숨김)
        if (inGameGUIParent != null)
        {
            inGameGUIParent.SetActive(false);
        }

        // Canvas 활성화
        recordCanvas.SetActive(true);

        // 첫 페이지로 이동 (최신 기록이 0번 인덱스)
        if (simulationRecordManager != null)
        {
            simulationRecordManager.GoToPage(0);
        }

        Debug.Log("[HardcodedStepManager] 시뮬레이션 기록 GUI 표시 (최신 기록 - 첫 페이지)");
    }
}
