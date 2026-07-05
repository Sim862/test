# 시뮬레이션 설정 시스템 가이드

## 개요
로비에서 환경 설정(파고, 풍속, 안개, 풍향, 시간, 날씨, 선박)을 조정하고 인게임 씬으로 전달하는 시스템.

---

## 핵심 구조

### 1. SimulationSettings (싱글톤)
**위치:** `Assets/Scripts/SimulationSettings.cs`

**역할:** 모든 시뮬레이션 설정을 런타임에 중앙 관리 (PlayerPrefs 대신 사용)

**주요 필드:**
```csharp
public float windSpeed = 0.5f;      // 풍속 (0~1)
public float waveHeight = 2.5f;     // 파고 (0~5)
public float fogDensity = 0.5f;     // 안개 (0~1)
public int windDirection = 0;       // 풍향 인덱스 (0~7)
public int timeIndex = 0;           // 시간 인덱스 (0:주간, 1:야간)
public int weatherIndex = 0;        // 날씨 인덱스 (0:맑음, 1:흐림, 2:비, 3:눈)
public int shipType = 0;            // 선박 타입 (0:소형, 1:중형)
```

**특징:**
- `DontDestroyOnLoad`로 씬 전환 시 유지
- 싱글톤 패턴으로 전역 접근 가능

---

## 컨트롤러 목록

### 1. EnvironmentController
**위치:** `Assets/Scripts/EnvironmentController.cs`

**제어 대상:**
- **KWS Ocean:** `WindSpeed`, `WindTurbulence`, `OceanFoamStrength`
- **Enviro Fog:** `fogDensity`, `fogDensity2`, `scattering`

**주요 메서드:**
- `ApplyOceanDirect(windSpeed, waveHeight)` - Ocean 파라미터 직접 적용
- `ApplyFogDirect(fogValue)` - Fog 파라미터 직접 적용
- `HasSliders()` - UI 모드 vs 인게임 모드 감지

**계산 공식:**
```csharp
// Ocean WindSpeed = 풍속 20% + 파고 80%
normalizedWindSpeed = windSpeed / 1f
normalizedWaveHeight = waveHeight / 5f
combinedWindSpeed = minWindSpeed(1.0) + (normalized * weight) * (maxWindSpeed(6.0) - minWindSpeed)

// Fog Scattering
scattering = Lerp(scatteringRange.x, scatteringRange.y, fogDensity)  // 기본 0~0.5
```

**UI 모드 (로비):**
- 슬라이더 할당됨 → `InitializeSliders()` 호출
- 슬라이더 변경 시 `SimulationSettings` 업데이트 + Ocean/Fog 적용

**인게임 모드:**
- 슬라이더 null → `ApplySavedValues()` 호출
- `SimulationSettings` 값 읽어서 Ocean/Fog 적용

---

### 2. WindDirectionController
**위치:** `Assets/Scripts/WindDirectionController.cs`

**제어 대상:** `KWS_Ocean.WindRotation`

**풍향 매핑 (8방향):**
```csharp
windRotations[8] = { 45, 90, 135, 180, 225, 270, 315, 0 }
// 인덱스 0~7: 북동, 동, 남동, 남, 남서, 서, 북서, 북
```

**주요 메서드:**
- `ApplyWindRotation(index)` - 풍향 적용

---

### 3. TimeController
**위치:** `Assets/Scripts/TimeController.cs`

**제어 대상:** `EnviroManager.instance.Time.SetTimeOfDay(hour)`

**시간 설정:**
```csharp
hours[2] = { 13f, 0f }  // 0:주간(13시), 1:야간(0시)
```

**주요 메서드:**
- `ApplyTimeWithTransition(fromIndex, toIndex)` - 1초 보간으로 시간 전환

**특징:**
- Directional Light는 Enviro3가 자동 제어 (별도 조작 안 함)
- Coroutine으로 부드러운 시간 전환

---

### 4. WeatherController
**위치:** `Assets/Scripts/WeatherController.cs`

**제어 대상:** `EnviroManager.instance.Weather.ChangeWeather(presetName)`

**날씨 프리셋:**
```csharp
weatherPresetNames[4] = { "Clear Sky", "Cloudy 2", "Rain", "Snow" }
```

**주요 메서드:**
- `SaveAllWeatherFogBackups()` - 모든 날씨 프리셋의 원본 Fog 값 저장
- `RestorePreviousWeatherFog(index)` - 이전 날씨 Fog 원본 복원
- `ApplyCurrentFogToNewWeather()` - 새 날씨에 현재 Fog 슬라이더 값 적용

**Fog 동기화 로직:**
```
날씨 변경 시:
1. 이전 날씨의 fogDensity, fogDensity2, scattering 원본 복원
2. 새 날씨로 전환 (ChangeWeather)
3. SimulationSettings.fogDensity 값을 새 날씨에 적용
4. EnvironmentController의 scatteringRange 참조하여 동적 계산
```

**중요:** `environmentController` 참조 필요 (Inspector 할당 또는 자동 탐색)

---

### 5. ShipController
**위치:** `Assets/Scripts/ShipController.cs`

**제어 대상:** 없음 (SimulationSettings에 저장만)

**선박 타입:**
```csharp
shipTypeNames[2] = { "Small", "Medium" }
```

**주요 메서드:**
- `GetShipType()` - 현재 선박 타입 인덱스 반환
- `GetShipTypeName()` - 현재 선박 타입 이름 반환

---

## 에셋 통합

### KWS Water System 2
**경로:** `Assets/KriptoFX/WaterSystem2/`

**제어 파라미터:**
- `KWS_Ocean.WindSpeed` - 바람 속도 (파도 높이 영향)
- `KWS_Ocean.WindRotation` - 바람 방향
- `KWS_Ocean.WindTurbulence` - 난류 강도
- `KWS_Ocean.OceanFoamStrength` - 거품 생성량

**강제 업데이트:**
```csharp
WaterSystem.ForceUpdateWaterSettings(WaterSystem.WaterSettingsCategory.Ocean);
```

---

### Enviro 3
**경로:** `Assets/Enviro 3 - Sky and Weather/`

#### 시간 제어
**대상:** `EnviroManager.instance.Time`

**메서드:**
- `SetTimeOfDay(float hour)` - 시간 설정 (0~24)

#### 날씨 제어
**대상:** `EnviroManager.instance.Weather`

**메서드:**
- `ChangeWeather(string presetName)` - 날씨 프리셋 변경
- `targetWeatherType` - 현재 활성 날씨 프리셋

**날씨 프리셋 구조:**
```csharp
EnviroWeatherType
└─ fogOverride
    ├─ fogDensity
    ├─ fogDensity2
    ├─ scattering
    ├─ extinction
    └─ anistropy
```

#### Fog 제어
**대상:** `EnviroManager.instance.Fog.Settings`

**파라미터:**
- `fogDensity` - Layer 1 안개 밀도
- `fogDensity2` - Layer 2 안개 밀도 (보조 레이어)
- `scattering` - 빛 산란 강도 (안개 속 빛 퍼짐)
- `extinction` - 빛 감쇠 (현재 미사용)
- `anistropy` - 빛 방향성 (현재 미사용)

**Fog 모드:**
- Simple: Layer 1만 사용
- Normal: Layer 1 + Layer 2 (더 디테일한 안개)

---

## 씬 구성

### 로비 씬
```
GameObject: SimulationSettings (DontDestroyOnLoad)
└─ SimulationSettings.cs

GameObject: EnvironmentManager
├─ EnvironmentController (슬라이더 할당)
├─ WindDirectionController
├─ TimeController
├─ WeatherController (environmentController 참조 필수!)
└─ ShipController
```

### 인게임 씬
```
GameObject: GameManager
└─ EnvironmentController (슬라이더 null)
    - Start()에서 SimulationSettings 값 자동 적용

GameObject: ShipSpawner (예시)
└─ Start()
    int shipType = SimulationSettings.Instance.shipType;
    if (shipType == 0) SpawnSmallShip();
    else SpawnMediumShip();
```

---

## 데이터 흐름

```
[로비 씬]
1. 슬라이더 조작
   └─ Controller.OnValueChanged()
       └─ SimulationSettings.Instance.값 = 새값
       └─ Ocean/Fog/Time/Weather 적용

2. 버튼 클릭 (풍향, 시간, 날씨, 선박)
   └─ SelectableButtonManager.onSelectionChanged
       └─ Controller.OnChanged()
           └─ SimulationSettings.Instance.인덱스 = 새값
           └─ 해당 시스템 적용

[씬 전환]
↓ LoadScene("InGame")

[인게임 씬]
1. EnvironmentController.Start()
   └─ HasSliders() == false
   └─ ApplySavedValues()
       └─ SimulationSettings.Instance 값 읽기
       └─ Ocean/Fog 적용

2. 선박 생성 로직
   └─ SimulationSettings.Instance.shipType 읽기
   └─ 선박 프리팹 생성
```

---

## 주의사항

### 1. Fog 프리셋 오염 방지
**문제:** Fog Slider 조작 시 `targetWeatherType.fogOverride`를 직접 수정하면 원본 손실

**해결:**
- `EnvironmentController`: Start 시 모든 날씨의 Fog 원본 백업 (`SaveOriginalFogValues()`)
- `WeatherController`: 날씨 변경 시 이전 날씨 복원 + 새 날씨에 현재 값 적용
- `OnDestroy`: 모든 날씨 원본 복원 (`RestoreOriginalFogValues()`)

### 2. Scattering 동기화
**문제:** `EnvironmentController.scatteringRange`를 변경해도 WeatherController가 하드코딩된 값 사용

**해결:**
- `WeatherController.environmentController` 참조 추가 (Inspector 할당 필수)
- `ApplyCurrentFogToNewWeather()`에서 `environmentController.scatteringRange` 동적 참조

### 3. 시간 전환 부드럽게
- `TimeController.ApplyTimeWithTransition()` - 1초 Coroutine 보간
- Directional Light는 Enviro3가 자동 제어하므로 별도 조작 불필요

### 4. 인게임 초기화
- `SimulationSettings`는 로비에서 생성되고 `DontDestroyOnLoad`로 유지
- 인게임 씬에서는 별도로 생성할 필요 없음 (이미 존재)
- 인게임 바로 시작 시 대비: 각 씬에 SimulationSettings Prefab 배치 (Awake에서 중복 체크)

---

## 확장 가이드

### 새로운 환경 파라미터 추가

1. **SimulationSettings에 필드 추가**
   ```csharp
   public float newParameter = 0.5f;
   ```

2. **새 Controller 작성**
   ```csharp
   public class NewController : MonoBehaviour
   {
       void Start()
       {
           float value = SimulationSettings.Instance.newParameter;
           ApplyParameter(value);
       }

       private void OnParameterChanged(float value)
       {
           SimulationSettings.Instance.newParameter = value;
           ApplyParameter(value);
       }
   }
   ```

3. **로비 씬에 배치**

---

## 코딩 스타일 가이드

### 주석 작성 원칙
- **금지:** 컨텍스트 설명 (왜 이렇게 했는지, 배경 등)
- **권장:** 코드 내용 및 핵심 동작만 간결하게

**예시:**
```csharp
// ❌ 나쁜 예: 파고와 풍속을 조합하여 실제 바다 환경을 시뮬레이션하기 위해...
// ✅ 좋은 예: 파고 + 풍속 합산으로 WindSpeed 계산
float combinedWindSpeed = minWindSpeed + (normalized * weight) * range;
```

### 메서드명
- 동사 + 명사 (ApplyWindRotation, SaveOriginalFogValues)
- 간결하고 명확하게

### 디버그 로그
- 에러: `Debug.LogError`
- 경고: `Debug.LogWarning`
- 정보: 필요시에만 최소화

---

## Claude 작업 시 참고사항

- **언어:** 대화는 한국어, 주석은 간결한 한국어/영어
- **주석:** 컨텍스트 제외, 코드 내용 전달에 집중
- **파일 탐색:** 이 문서의 "위치" 참고하여 직접 접근
- **메서드 호출:** 문서의 "주요 메서드" 섹션 참고

**토큰 절약 팁:**
- 구조 파악 시 이 문서 먼저 참조
- 특정 기능 수정 시 해당 컨트롤러만 Read
- 에셋 통합 부분은 메서드명만 확인

---

## 파일 목록

### 커스텀 스크립트
```
Assets/Scripts/
├─ SimulationSettings.cs           - 중앙 설정 관리
├─ EnvironmentController.cs        - 파고/풍속/안개
├─ WindDirectionController.cs      - 풍향
├─ TimeController.cs                - 시간
├─ WeatherController.cs             - 날씨
└─ ShipController.cs                - 선박
```

### 에셋 주요 파일
```
Assets/KriptoFX/WaterSystem2/
└─ WaterResources/Scripts/Core/
    └─ WaterSystem.cs               - ForceUpdateWaterSettings()

Assets/Enviro 3 - Sky and Weather/Scripts/Runtime/
├─ Base/EnviroManager.cs            - instance, Time, Weather, Fog
├─ Modules/Time/EnviroTimeModule.cs - SetTimeOfDay()
├─ Modules/Weather/EnviroWeatherModule.cs - ChangeWeather(), targetWeatherType
└─ Modules/Fog/EnviroFogModule.cs   - Settings (fogDensity, scattering 등)
```

---

## 버전 정보
- **작성일:** 2025-11-27
- **Unity 버전:** 2022.3+ (호환 예상)
- **KWS Water System:** 2.x
- **Enviro 3:** 3.2.2+
