# 개발 세션 요약

## 1. 카메라 시스템 통합 및 리팩토링

### 파일 위치
- `Assets/Scripts/UI/CameraViewController.cs` (수정됨)
- `Assets/Scripts/UI/ViewButtonUI.cs` (수정됨)
- `Assets/Scripts/UI/ViewButton.cs` (신규)
- `Assets/Scripts/SimpleCameraFollow.cs` (제거 예정)

### 주요 변경사항

#### CameraViewController
**목적:** SimpleCameraFollow와 기존 CameraViewController를 하나로 통합

**핵심 구조:**
- `CameraView` 클래스: 각 카메라의 설정 (camera, target, offset, smoothTime, maxDistance)
- `LateUpdate()`: 모든 카메라를 매 프레임 업데이트 (렌더링은 enabled된 카메라만)
- `UpdateCameraView()`: SmoothDamp로 부드러운 위치 추적 + LookAt으로 타겟 바라봄
- `SwitchToView()`: camera.enabled만 제어 (GameObject는 항상 활성)

**주요 개선:**
- 카메라 전환 시 GameObject.SetActive 대신 camera.enabled 사용 → smooth 추적 유지
- 모든 카메라가 항상 타겟 추적 중 → 전환 시 이미 올바른 위치
- AudioListener 자동 관리
- Enviro Manager 연동 (SerializeField로 유저 할당)

#### ViewButton (신규)
**목적:** 개별 버튼 컴포넌트로 분리

**핵심 구조:**
- `IPointerEnterHandler`, `IPointerExitHandler` 구현
- 버튼별 인덱스 및 매니저 참조 보유
- TextMeshProUGUI 자동 탐색 (`GetComponentInChildren`)
- EventTrigger 동적 추가 제거 → 인터페이스 직접 구현

**주요 개선:**
- EventTrigger 충돌 방지
- 더 직관적인 구조
- Inspector 설정 실수 방지

#### ViewButtonUI
**목적:** 버튼 매니저 역할로 단순화

**핵심 구조:**
- `ViewButton` 리스트 관리
- `OnButtonClicked()`, `OnButtonHoverEnter()`, `OnButtonHoverExit()` 메서드로 ViewButton에서 콜백 받음
- `UpdateButtonStates()`: 선택/비선택 상태에 따라 스프라이트/색상 제어

**주요 개선:**
- Normal → Disabled 명칭 변경 (의미 명확화)
- 복잡한 EventTrigger 로직 제거
- ViewButton 컴포넌트와 역할 분리

---

## 2. 보트 자동 항해 시스템

### 파일 위치
- `Assets/Scripts/BoatAutoNavigation.cs` (신규)
- `Assets/Scripts/BoatRun.cs` (참고만 함, 사용 안함)

### 핵심 설계 원칙
1. **속도 제어 제거**: 정확한 속도 맞추기 시도가 떨림의 원인 → 자연스러운 가속/감속만
2. **3단계 구조**: 가속 → 감속 → 최종 접근
3. **물리 유지**: isKinematic 사용 안함 → 파도 영향 계속 유지

### 주요 메서드

#### `FixedUpdate()`
- 거리 계산 및 현재 속도 측정
- 구간별 로직 분기 (가속/감속/최종접근)
- `AlignToMovement()` 호출

#### `Accelerate(Vector3 direction)`
- 목표 방향으로 힘 적용
- 최대 속도 이하일 때만 작동

#### `Decelerate()`
- 거리 비례 목표 속도 설정 (최소 1m/s 유지)
- 현재 속도 > 목표 속도면 브레이크 적용
- 속도 차이에 비례한 브레이크 강도

#### `AlignToMovement()`
- 이동 방향으로 Y축 회전만 적용
- Torque 대신 transform.rotation 직접 제어 (떨림 방지)
- -Z 방향이 앞인 것 고려하여 180도 보정

#### `FinalApproach()`
- 3m 이내 진입 시 작동
- Transform.position 직접 제어 (X, Z만)
- Y는 Rigidbody가 계속 처리 (파도 영향 유지)
- Vector3.MoveTowards로 정밀 이동

#### `ArriveAtTarget()`
- X, Z 위치만 Freeze
- Y 위치 및 Rotation은 자유 (파도 영향 유지)

### 주요 파라미터

**Target Settings:**
- `targetPosition`: 목표 Transform
- `finalApproachDistance`: 최종 접근 시작 거리 (기본 3m)

**Movement Settings:**
- `forwardForce`: 전진 힘 (기본 100)
- `maxSpeed`: 최대 속도 (기본 5m/s)

**Deceleration Settings:**
- `decelerationStartDistance`: 감속 시작 거리 (기본 20m)
- `brakingForce`: 브레이크 강도 (기본 50)

**Final Approach Settings:**
- `finalApproachSpeed`: 최종 접근 속도 (기본 0.5m/s)

### 해결된 문제들
1. ~~Y축 180도 회전 문제~~ → -Z 방향 고려 + 180도 보정
2. ~~속도 제어로 인한 떨림~~ → 속도 제어 제거, 자연스러운 가속/감속
3. ~~Torque로 인한 회전 떨림~~ → transform.rotation 직접 제어
4. ~~감속 시 목표 도달 못함~~ → 최소 속도 1m/s 유지
5. ~~도착 후 파도 영향 사라짐~~ → isKinematic 제거, Position만 Freeze

---

## 개발 과정 주요 교훈

### 카메라 시스템
- **SetActive vs Enabled**: GameObject를 끄면 Start()가 재호출되어 초기화 문제 발생
- **통합의 중요성**: 이원화된 시스템(SimpleCameraFollow + CameraViewController)은 유지보수 어려움
- **단순함**: EventTrigger 동적 추가보다 인터페이스 구현이 더 안정적

### 보트 항해 시스템
- **과도한 제어의 역효과**: 정확한 속도 맞추기 시도가 오히려 떨림 유발
- **물리 vs 직접 제어**: 대부분은 물리, 마지막 정밀 제어만 Transform 사용
- **단계별 접근**: 가속/감속/최종접근을 명확히 분리하면 각 단계 조정 용이
- **파도 고려**: isKinematic이나 과도한 Freeze는 자연스러운 움직임 제거

---

## 다음 단계 제안

### 카메라 시스템
- [ ] SimpleCameraFollow.cs 제거
- [ ] 기존 Scene의 카메라에서 SimpleCameraFollow 컴포넌트 제거
- [ ] CameraViewController Inspector 설정 (Camera Views 리스트)
- [ ] 각 버튼에 ViewButton 컴포넌트 추가

### 보트 항해 시스템
- [ ] 실제 보트에 BoatAutoNavigation 컴포넌트 추가
- [ ] 목표 지점 Transform 생성 및 할당
- [ ] Rigidbody 설정 확인 (Mass, Drag, Angular Drag)
- [ ] 파라미터 튜닝 (주로 brakingForce만 조정하면 됨)
- [ ] 여러 목표 지점 테스트

---

**작성일:** 2025-10-28
**세션 요약:** 카메라 시스템 통합 리팩토링 + 물리 기반 보트 자동 항해 시스템 구현
