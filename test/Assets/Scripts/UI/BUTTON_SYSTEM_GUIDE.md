# 버튼 시스템 사용 가이드

## 개요

확장 가능하고 관리하기 쉬운 범용 버튼 시스템입니다. UGUI 버튼에 Sprite 기반 상태 표시를 제공하며, 다양한 사용 사례를 지원합니다.

### 주요 기능
- **텍스트 / 아이콘 / 텍스트+아이콘** 모두 지원
- 상태별 Sprite 및 Color 변경 (Normal, Hover, Selected, Disabled)
- 자동 컴포넌트 검색 (Icon 이름의 자식 GameObject 자동 인식)
- 유연한 확장성

---

## 시스템 구조

### 클래스 계층

```
[BaseButton] (추상 클래스)
├─ [SimpleButton] - 단순 클릭 이벤트
├─ [ToggleButton] - 토글 On/Off 기능
└─ [SelectableButton] - 그룹 내 선택 (라디오 버튼)

[ButtonManager<T>] (제네릭 추상 클래스)
├─ [SimpleButtonManager] - SimpleButton 그룹 관리
├─ [ToggleButtonManager] - 토글 그룹 관리
└─ [SelectableButtonManager] - 선택 가능 그룹 관리
```

---

## 1. SimpleButton

### 용도
- UI 오픈/클로즈
- 씬 전환
- 단순 이벤트 실행
- **Normal**과 **Hover** 두 상태만 사용

### 설정 방법

1. GameObject에 Button 컴포넌트 추가
2. SimpleButton 컴포넌트 추가
3. Inspector에서 설정:
   - Normal Sprite / Hover Sprite
   - Normal Text Color / Hover Text Color
   - OnClick UnityEvent에 메서드 연결

### 사용 예시

```csharp
// 예시 1: Inspector에서 직접 연결
// OnClick → UIPanel.SetActive(true)

// 예시 2: 코드로 이벤트 추가
SimpleButton startButton = GetComponent<SimpleButton>();
startButton.AddClickListener(() => {
    Debug.Log("게임 시작!");
    SceneManager.LoadScene("GameScene");
});
```

### SimpleButtonManager

여러 SimpleButton을 그룹으로 관리할 때 사용 (일괄 활성화/비활성화 등)

```csharp
SimpleButtonManager menuButtons = GetComponent<SimpleButtonManager>();

// 모든 버튼 비활성화
menuButtons.SetAllButtonsInteractable(false);

// 특정 버튼만 활성화
menuButtons.SetButtonInteractable(0, true);

// 모든 버튼 Normal 상태로 리셋
menuButtons.ResetAllButtons();
```

---

## 2. ToggleButton

### 용도
- 설정 옵션 (음악 On/Off, 자막 On/Off 등)
- 체크박스
- 필터 선택 (다중 선택 가능)
- **On**(Selected)과 **Off**(Normal) 상태 전환

### 설정 방법

1. GameObject에 Button 컴포넌트 추가
2. ToggleButton 컴포넌트 추가
3. ToggleButtonManager 생성하고 버튼들 등록
4. Inspector에서 설정:
   - Selection Mode: Multiple / Single / AtLeastOne
   - Initial Selected Indices (시작 시 선택할 인덱스들)

### 선택 모드

- **Multiple**: 여러 개 자유롭게 선택/해제 가능 (체크박스)
- **Single**: 하나만 선택 가능, 재클릭 시 해제 가능 (라디오 버튼)
- **AtLeastOne**: 하나만 선택 가능, 재클릭 시 해제 불가 (필수 선택)

### 사용 예시

```csharp
// 예시 1: 설정 옵션
ToggleButtonManager settingsManager = GetComponent<ToggleButtonManager>();
settingsManager.AddToggleChangedListener((index, isOn) => {
    switch(index) {
        case 0: AudioManager.SetMusicEnabled(isOn); break;
        case 1: AudioManager.SetSFXEnabled(isOn); break;
        case 2: SubtitleManager.SetEnabled(isOn); break;
    }
});

// 예시 2: 개별 버튼 제어
ToggleButton musicToggle = settingsManager.GetButton(0);
musicToggle.AddToggleListener((isOn) => {
    Debug.Log($"Music: {(isOn ? "On" : "Off")}");
});

// 예시 3: 프로그래밍 방식 제어
settingsManager.SetButtonOn(0); // 음악 켜기
settingsManager.SetButtonOff(1); // 효과음 끄기
settingsManager.ToggleButton(2); // 자막 토글

// 예시 4: 현재 상태 확인
bool isMusicOn = settingsManager.IsButtonOn(0);
List<int> selectedIndices = settingsManager.SelectedIndices;
```

---

## 3. SelectableButton

### 용도
- 탭 메뉴
- 카테고리 선택
- 라디오 버튼 (하나만 선택)
- **한 번에 하나만 선택 가능**

### 설정 방법

1. GameObject에 Button 컴포넌트 추가
2. SelectableButton 컴포넌트 추가
3. SelectableButtonManager 생성하고 버튼들 등록
4. Inspector에서 설정:
   - Initial Selected Index (시작 시 선택할 인덱스, -1이면 선택 없음)
   - Allow Deselect (재클릭 시 선택 해제 가능 여부)

### 사용 예시

```csharp
// 예시 1: 탭 메뉴
SelectableButtonManager tabManager = GetComponent<SelectableButtonManager>();
tabManager.AddSelectionChangedListener((newIndex, prevIndex) => {
    // 이전 탭 숨기기
    if(prevIndex >= 0) {
        tabPanels[prevIndex].SetActive(false);
    }

    // 새 탭 표시
    if(newIndex >= 0) {
        tabPanels[newIndex].SetActive(true);
    }
});

// 예시 2: 프로그래밍 방식 제어
tabManager.SetSelection(0); // 첫 번째 탭 선택
tabManager.SelectNext(); // 다음 탭
tabManager.SelectPrevious(); // 이전 탭
tabManager.SelectFirst(); // 첫 탭
tabManager.SelectLast(); // 마지막 탭

// 예시 3: 현재 상태 확인
int currentTab = tabManager.SelectedIndex;
bool hasSelection = tabManager.HasSelection();
SelectableButton selectedBtn = tabManager.SelectedButton;
```

---

## 4. 특수 케이스: ViewButton (기존 코드)

ViewButton은 CameraViewController와 강하게 결합된 특수한 경우입니다. 현재는 독립적으로 유지하되, 원한다면 SelectableButton을 상속받아 리팩토링할 수 있습니다.

### 옵션 1: 기존 유지 (권장)
ViewButton/ViewButtonUI를 그대로 사용. 이미 잘 작동하고 있으므로 건드리지 않음.

### 옵션 2: 리팩토링
```csharp
// ViewButton을 SelectableButton 상속으로 변경
public class ViewButton : SelectableButton
{
    // CameraViewController 특수 로직만 추가
}

// ViewButtonUI를 SelectableButtonManager 상속으로 변경
public class ViewButtonUI : SelectableButtonManager
{
    // CameraViewController 연동 로직만 추가
}
```

---

## 공통 기능

### BaseButton의 공통 메서드

모든 버튼 타입에서 사용 가능:

```csharp
// 배경 제어
button.SetInteractable(false); // 비활성화
button.SetSprite(newSprite); // 배경 스프라이트 변경
button.SetState(BaseButton.ButtonState.Disabled); // 상태 강제 설정

// 텍스트 제어
button.SetText("새 텍스트"); // 텍스트 내용 변경
button.SetTextColor(Color.red); // 텍스트 색상 변경
button.SetTextActive(false); // 텍스트 숨기기

// 아이콘 제어
button.SetIconSprite(newIconSprite); // 아이콘 스프라이트 변경
button.SetIconColor(Color.blue); // 아이콘 색상 변경
button.SetIconActive(false); // 아이콘 숨기기
```

### ButtonState 열거형

```csharp
public enum ButtonState
{
    Normal,    // 일반 상태
    Hover,     // 마우스 올라감
    Selected,  // 선택됨
    Disabled   // 비활성화
}
```

---

## Inspector 설정 팁

### 1. Sprite 설정
- Normal Sprite: 기본 상태
- Hover Sprite: 마우스 오버 시
- Selected Sprite: 선택/토글 On 상태
- Disabled Sprite: 비활성화 상태

### 2. 아이콘 / 텍스트 설정
모든 버튼 타입에서 **아이콘**, **텍스트**, **아이콘+텍스트** 모두 사용 가능합니다.

#### 계층 구조 예시:

**텍스트만 있는 버튼:**
```
MyButton (GameObject)
├─ Button (Component)
├─ SimpleButton (Component)
├─ Image (Component) - 배경
└─ Text (TMP) (GameObject)
   └─ TextMeshProUGUI (Component)
```

**아이콘만 있는 버튼:**
```
MyButton (GameObject)
├─ Button (Component)
├─ SimpleButton (Component)
├─ Image (Component) - 배경
└─ Icon (GameObject) ← 이름이 "Icon"이면 자동 인식
   └─ Image (Component) - 아이콘
```

**아이콘 + 텍스트 버튼:**
```
MyButton (GameObject)
├─ Button (Component)
├─ SimpleButton (Component)
├─ Image (Component) - 배경
├─ Icon (GameObject)
│  └─ Image (Component) - 아이콘
└─ Text (TMP) (GameObject)
   └─ TextMeshProUGUI (Component)
```

#### Inspector 설정:

- **배경 Sprite States**: Normal/Hover/Selected/Disabled Sprite
- **아이콘 Sprite States**: Normal/Hover/Selected/Disabled Icon Sprite
- **텍스트 Color States**: Normal/Hover/Selected/Disabled Text Color
- **아이콘 Color States**: Normal/Hover/Selected/Disabled Icon Color

> **팁**: 아이콘 Sprite를 설정하지 않으면 Color만 변경됩니다. Sprite를 설정하면 상태별로 다른 아이콘을 표시할 수 있습니다.

### 3. 자동 컴포넌트 찾기
- **Button Image**: 같은 GameObject에서 자동 검색 (배경)
- **Icon Image**: "Icon" 이름의 자식에서 자동 검색, 없으면 배경이 아닌 첫 번째 Image
- **TextMeshProUGUI**: 자식 GameObject까지 자동 검색
- 수동으로 할당도 가능 (Inspector에서 드래그 앤 드롭)

### 4. Manager 설정
- Auto Initialize: 체크 시 Awake()에서 자동 초기화
- Buttons 리스트에 버튼들 드래그 앤 드롭
- OnValidate()가 인덱스를 자동으로 할당

---

## 실전 사용 예시

### 예시 1: 메인 메뉴 버튼들

```
MenuButtons (GameObject)
├─ SimpleButtonManager (Component)
│
├─ StartButton (GameObject)
│  ├─ Button (Component)
│  └─ SimpleButton (Component)
│     └─ OnClick → GameManager.StartGame()
│
├─ SettingsButton (GameObject)
│  ├─ Button (Component)
│  └─ SimpleButton (Component)
│     └─ OnClick → SettingsPanel.SetActive(true)
│
└─ QuitButton (GameObject)
   ├─ Button (Component)
   └─ SimpleButton (Component)
      └─ OnClick → Application.Quit()
```

### 예시 2: 설정 패널

```
SettingsPanel (GameObject)
├─ ToggleButtonManager (Component)
│  └─ Selection Mode: Multiple
│
├─ MusicToggle (GameObject)
│  ├─ Button (Component)
│  └─ ToggleButton (Component)
│     └─ OnToggleChanged → AudioManager.SetMusicEnabled(bool)
│
└─ SFXToggle (GameObject)
   ├─ Button (Component)
   └─ ToggleButton (Component)
      └─ OnToggleChanged → AudioManager.SetSFXEnabled(bool)
```

### 예시 3: 탭 UI

```
TabMenu (GameObject)
├─ SelectableButtonManager (Component)
│  ├─ Initial Selected Index: 0
│  └─ Allow Deselect: false
│
├─ InventoryTab (GameObject)
│  ├─ Button (Component)
│  └─ SelectableButton (Component)
│
├─ SkillsTab (GameObject)
│  ├─ Button (Component)
│  └─ SelectableButton (Component)
│
└─ QuestsTab (GameObject)
   ├─ Button (Component)
   └─ SelectableButton (Component)
```

### 예시 4: 아이콘 버튼 (소리 On/Off 토글)

```
SoundButton (GameObject)
├─ Button (Component)
├─ ToggleButton (Component)
│  └─ OnToggleChanged → AudioManager.ToggleMute(bool)
├─ Image (Component) - 배경
└─ Icon (GameObject)
   └─ Image (Component) - 아이콘
      ├─ Normal Icon Sprite: SpeakerOn
      ├─ Selected Icon Sprite: SpeakerOff
      └─ Normal Icon Color: White
      └─ Selected Icon Color: Red
```

### 예시 5: 아이콘 + 텍스트 버튼

```
PlayButton (GameObject)
├─ Button (Component)
├─ SimpleButton (Component)
│  └─ OnClick → GameManager.StartGame()
├─ Image (Component) - 배경
├─ Icon (GameObject)
│  └─ Image (Component) - 플레이 아이콘
└─ Text (GameObject)
   └─ TextMeshProUGUI - "게임 시작"
```

---

## 확장 방법

새로운 버튼 타입이 필요하면:

1. BaseButton을 상속
2. OnButtonClick() 추상 메서드 구현
3. 필요한 추가 기능 구현

```csharp
public class MyCustomButton : BaseButton
{
    protected override void OnButtonClick()
    {
        // 커스텀 클릭 로직
    }

    // 추가 기능들...
}
```

새로운 매니저가 필요하면:

```csharp
public class MyCustomButtonManager : ButtonManager<MyCustomButton>
{
    protected override void InitializeButtons()
    {
        // 커스텀 초기화 로직
    }

    // 추가 기능들...
}
```

---

## 주요 특징 정리

### 장점
1. **책임 분리**: 버튼 / 매니저 / 비즈니스 로직이 명확히 분리
2. **확장성**: BaseButton 상속으로 새로운 타입 쉽게 추가
3. **재사용성**: SimpleButton은 어디서나 사용 가능
4. **Inspector 친화적**: UnityEvent로 노코드 연결
5. **자동화**: 컴포넌트 자동 찾기, 인덱스 자동 할당
6. **유연성**: 텍스트/아이콘/텍스트+아이콘 모두 지원
7. **상태별 커스터마이징**: Sprite와 Color를 상태별로 세밀하게 제어

### 사용 가이드라인

#### 버튼 타입 선택
- 단순 이벤트 → SimpleButton
- 체크박스, 설정 옵션 → ToggleButton (Multiple 모드)
- 라디오 버튼, 탭 메뉴 → SelectableButton
- 특수한 복잡한 로직 → BaseButton 상속하여 커스텀

#### 콘텐츠 타입 선택
- **텍스트만**: 일반적인 메뉴 버튼 (시작, 설정, 종료 등)
- **아이콘만**: 작은 UI 버튼 (소리 On/Off, 닫기, 최소화 등)
- **텍스트+아이콘**: 강조가 필요한 중요 버튼 (게임 시작, 상점 등)

---

## 다음 단계

1. 기존 ViewButton/ViewButtonUI를 유지하거나 SelectableButton 기반으로 리팩토링
2. 실제 게임 UI에 적용하며 테스트
3. 필요시 추가 버튼 타입 구현 (예: LongPressButton, DragButton 등)
4. 애니메이션 지원 추가 (DOTween 등)

---

**작성일:** 2025-10-28
**버전:** 1.0
