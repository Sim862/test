using UnityEngine;

/// <summary>
/// 배별 시나리오 참조를 관리하는 컴포넌트
/// 각 배 GameObject에 이 컴포넌트를 추가하여 사용
/// </summary>
public class ShipConfiguration : MonoBehaviour
{
    /// <summary>
    /// 카메라 뷰 설정 (Follow Settings 전체)
    /// </summary>
    [System.Serializable]
    public class CameraViewSetting
    {
        [Tooltip("적용할 카메라 뷰 인덱스 (0=쿼터뷰, 1=탑뷰, 2=사이드뷰 등)")]
        public int viewIndex;

        [Tooltip("카메라 타겟 Transform")]
        public Transform target;

        [Tooltip("카메라 오프셋 (타겟으로부터의 상대 위치)")]
        public Vector3 offset;

        [Tooltip("위치 추적 속도 (0~1, 높을수록 빠름, 권장: 0.05~0.2)")]
        [Range(0.01f, 1f)]
        public float positionSpeed = 0.1f;

        [Tooltip("회전 속도 (0~1, 높을수록 빠름, 권장: 0.05~0.2)")]
        [Range(0.01f, 1f)]
        public float rotationSpeed = 0.1f;
    }

    [Header("Ship Info")]
    [Tooltip("배 타입 ID (SimulationSettings.shipType과 매칭)")]
    public int shipTypeId;

    [Tooltip("배 이름 (디버깅용)")]
    public string shipName;

    [Header("Step 2: 리프트백 설치")]
    [Tooltip("Step 2에서 활성화할 부모 오브젝트 (4개 자식 포함)")]
    public GameObject step2ParentObject;

    [Tooltip("Step 2에서 비활성화할 더미 오브젝트")]
    public GameObject step2DummyDeactivate;

    [Tooltip("Step 2에서 활성화할 더미 오브젝트")]
    public GameObject step2DummyActivate;

    [Tooltip("Step 2 카메라 뷰 설정")]
    public CameraViewSetting step2CameraView;

    [Header("Step 3: 이동형 레이저 절단기 설치")]
    [Tooltip("Step 3에서 활성화할 오브젝트")]
    public GameObject step3ObjectToActivate;

    [Tooltip("Step 3에서 비활성화할 오브젝트")]
    public GameObject step3ObjectToDeactivate;

    [Tooltip("Step 3에서 비활성화할 더미 오브젝트")]
    public GameObject step3DummyDeactivate;

    [Tooltip("Step 3에서 활성화할 더미 오브젝트")]
    public GameObject step3DummyActivate;

    [Tooltip("Step 3 카메라 뷰 설정")]
    public CameraViewSetting step3CameraView;

    [Tooltip("Tripod Rope Connection (Waypoint 0)")]
    public HardcodedStepManager.RopeConnectionRef step3TripodRopeConnectionRef;

    [Tooltip("Equipment Rope Connection (Waypoint 3)")]
    public HardcodedStepManager.RopeConnectionRef step3EquipmentRopeConnectionRef;

    [Header("Step 4: 레이저 모듈 위치 고정")]
    [Tooltip("로컬 Y축으로 이동시킬 Transform")]
    public Transform step4TargetTransform;

    [Tooltip("이동 거리 (로컬 Y축)")]
    public float step4MoveDistance = -0.23f;

    [Tooltip("Step 4 카메라 뷰 설정")]
    public CameraViewSetting step4CameraView;

    [Header("Step 5: 레이저 모듈 가동")]
    [Tooltip("로컬 Y축으로 회전시킬 Transform")]
    public Transform step5TargetTransform;

    [Tooltip("회전 속도 (도/초)")]
    public float step5RotationSpeed = 30f;

    [Tooltip("회전 중 재생할 AudioSource (선택사항)")]
    public AudioSource step5AudioSource;

    [Header("Step 6: 가동 완료")]
    [Tooltip("활성화할 오브젝트 1")]
    public GameObject step6ActivateObject1;

    [Tooltip("활성화할 오브젝트 2")]
    public GameObject step6ActivateObject2;

    [Tooltip("비활성화할 오브젝트")]
    public GameObject step6DeactivateObject;

    [Tooltip("Step 6에서 비활성화할 더미 오브젝트 1")]
    public GameObject step6DummyDeactivate1;

    [Tooltip("Step 6에서 비활성화할 더미 오브젝트 2")]
    public GameObject step6DummyDeactivate2;

    [Tooltip("Step 6에서 활성화할 더미 오브젝트 1")]
    public GameObject step6DummyActivate1;

    [Tooltip("Step 6에서 활성화할 더미 오브젝트 2")]
    public GameObject step6DummyActivate2;

    [Tooltip("Step 6 카메라 뷰 설정")]
    public CameraViewSetting step6CameraView;

    [Tooltip("Step 6 Rope Connection 1")]
    public HardcodedStepManager.RopeConnectionRef step6RopeConnectionRef;

    [Header("Step 7: 인명 구조")]
    [Tooltip("Step 7에서 비활성화할 더미 오브젝트 1")]
    public GameObject step7DummyDeactivate1;

    [Tooltip("Step 7에서 비활성화할 더미 오브젝트 2")]
    public GameObject step7DummyDeactivate2;

    [Tooltip("Step 7에서 비활성화할 더미 오브젝트 3")]
    public GameObject step7DummyDeactivate3;

    [Tooltip("Step 7에서 활성화할 더미 오브젝트 1")]
    public GameObject step7DummyActivate1;

    [Tooltip("Step 7에서 활성화할 더미 오브젝트 2")]
    public GameObject step7DummyActivate2;

    [Tooltip("Step 7에서 활성화할 더미 오브젝트 3")]
    public GameObject step7DummyActivate3;

    [Tooltip("Step 7 카메라 뷰 설정")]
    public CameraViewSetting step7CameraView;

    [Header("Step 8: 구조 완료")]
    [Tooltip("Step 8 카메라 뷰 설정")]
    public CameraViewSetting step8CameraView;

    [Header("Step 9: 구조 완료")]
    [Tooltip("Step 9 카메라 뷰 설정")]
    public CameraViewSetting step9CameraView;
}
