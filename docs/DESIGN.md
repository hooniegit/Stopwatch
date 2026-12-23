# 설계

요구사항 ID(C1, R3 등)는 [REQUIREMENTS.md](REQUIREMENTS.md)를 가리킨다.

## 1. 결정 사항

| ID | 결정 | 근거 |
|---|---|---|
| D1 | `net10.0-windows` | .NET 8은 2026-11-10에 지원이 끝났고 .NET 10은 2028년 11월까지 지원되는 LTS이다. 개발 PC에도 SDK 10만 설치되어 있다. |
| D2 | WPF | 벡터 기반이라 크기 조정이 자연스럽고(C6), 폰트 내장과 테마 교체를 기본 기능으로 처리한다. |
| D3 | 사용자 지정 창 틀 + `Window.Opacity` | 아래 실험 결과 참조 |
| D4 | 트레이와 알림에 WinForms `NotifyIcon` 사용 | 외부 패키지 없이 C4와 알림을 모두 처리한다. 버튼이나 이미지가 있는 알림은 요구사항에 없다. |
| D5 | 단일 프로세스, UI 스레드 하나 | 계산량이 매우 적다. 공유 상태가 없어 잠금도 필요 없다. |
| D6 | Pretendard 정적 OTF 4종 내장 | C1을 설치 여부와 관계없이 만족한다. 굵기는 Regular, Medium, SemiBold, Bold만 쓴다. |
| D7 | `TieredCompilation` 끔 | 런타임이 실행 직후 코드를 다시 컴파일하느라 창을 숨겨도 몇 초간 코어 1개의 40~60%를 썼다. 계산량이 적은 앱이라 재컴파일의 이득이 없다. |
| D8 | 런타임을 포함한 단일 실행 파일(`win-x64`, 압축 안 함) | 받는 PC에 .NET을 설치하지 않아도 된다. 압축하면 파일은 절반 이하가 되지만 상주 앱인데 메모리를 약 80MB 더 쓰고 시작도 느리다. |

**D3 실험 결과** (2026-12-23, Windows 11, .NET 10, 반투명 흰 창을 빨간 창 위에 겹쳐 화면 픽셀 측정)

| 방식 | 결과 |
|---|---|
| 표준 창 + `WS_EX_LAYERED` + `SetLayeredWindowAttributes` | 실패. API 호출이 실패하고 창이 불투명하게 남았다. |
| 위 방식 + `WM_STYLECHANGING` 훅 | 실패. API는 성공했지만 1초 뒤 스타일이 제거되어 불투명했다. |
| `WindowStyle=None` + `AllowsTransparency=True` + `WindowChrome` + `Opacity` | 성공. 50%와 80%가 정확히 합성되었고, 제목 영역 끌기와 테두리 크기 조정의 히트 테스트도 정상이었다. |

그래서 제목 표시줄과 최소화 / 닫기 버튼을 직접 그린다.

**D7 측정** (2026-12-23, Debug 빌드, 18스레드 PC, 실행 후 약 6초 동안 스톱워치 표시, 각 1회)

| 설정 | 프로세스 CPU 합계 | 그중 재컴파일 스레드 |
|---|---|---|
| 기본값 | 3.9초 | 2.4초 |
| `TieredPGO`만 끔 | 2.5초 | 1.1초 |
| `TieredCompilation` 끔 | 1.7초 | 없음 |

**D8 측정** (2026-12-23, Release, 창이 뜰 때까지의 시간 3회, 창이 뜨고 0.7초 뒤의 전용 메모리)

| 설정 | 파일 크기 | 시작 | 메모리 |
|---|---|---|---|
| 압축 안 함 (선택) | 171MB | 1.0~1.3초 | 133MB |
| 압축 | 76MB | 1.5~1.9초 | 207~211MB |
| 압축 안 함 + ReadyToRun | 188MB | 1.0~1.2초 | 133~137MB |
| 압축 + ReadyToRun | 81MB | 1.5~1.7초 | 218~219MB |

WPF의 네이티브 DLL 5개(약 8MB)는 처음 실행할 때 `%TEMP%\.net\StopwatchApp`에 풀린다.

**D4 실험 결과** (2026-12-23, Windows 11, 화면 캡처로 확인)

- 창을 숨긴 상태에서도 알림이 표시된다.
- 0.3초 간격으로 보낸 2건은 사라지지 않고 약 6초씩 차례로 표시된다. 겹치는 알림을 합치지 않으면 뒤의 알림이 늦게 보이므로 4.2의 합치기가 필요하다.
- 알림의 앱 이름은 실행 파일의 설명(`AssemblyTitle`)에서 온다.
- `BalloonTipShown`은 화면에 뜬 시점이 아니라 요청 직후 발생한다. 표시 여부 판단에 쓰지 않는다.

## 2. 구조

```text
Stopwatch/
├─ AGENTS.md, README.md, docs/
├─ StopwatchApp.slnx
├─ src/StopwatchApp/
│  ├─ App.xaml(.cs)           시작, 종료, 단일 인스턴스, 객체 조립
│  ├─ MainWindow.xaml(.cs)    창 틀, 탭, 숨기기
│  ├─ Core/                   UI 비의존 로직
│  ├─ Views/                  탭별 화면과 설정 화면
│  ├─ Services/               트레이, 알림 예약, 설정 저장, 테마
│  ├─ Themes/                 Dark.xaml, White.xaml, Controls.xaml
│  └─ Assets/                 Fonts/, 아이콘
└─ tests/StopwatchApp.Tests/  Core, 설정 저장, 내장 폰트 테스트
```

| 클래스 | 책임 |
|---|---|
| `Core/ElapsedClock` | 시작, 일시정지, 재개, 초기화와 경과 시간. Stopwatch와 Timer가 함께 쓴다. |
| `Core/CountdownTimer` | `ElapsedClock`에 목표 길이를 더해 잔여 시간과 완료를 판단한다. |
| `Core/AlertSchedule` | 주기 또는 지정 시간 목록에서 "최근에 도달한 시점"과 "다음 시점"을 계산하는 불변 객체 |
| `Core/TimeZones` | 시간대 조회, 검색, 실제 오프셋을 붙인 이름 |
| `Core/TimeText` | 시간 길이를 표시 문자열로 변환 |
| `Views/DisplayRefresher` | 화면이 보일 때만 갱신을 반복한다. 세 탭이 함께 쓴다. |
| `Core/AlertMonitor` | 세 탭의 알림 시점에 도달했는지 판단한다. |
| `Core/AlertText` | 알림의 제목과 본문. 동시에 도달한 알림을 한 건으로 합친다. |
| `Core/TimeInput` | 사용자가 입력한 `분:초`, `시:분:초`와 그 목록을 읽는다. |
| `Services/AlertService` | 다음 알림 시점에 맞춰 깨어나 `TrayService`에 넘긴다. |
| `Services/TrayService` | `NotifyIcon`의 수명, 트레이 메뉴, 알림 표시 |
| `Services/SettingsStore` | 설정 읽기, 검증, 저장 |
| `Services/ThemeService` | 테마 사전 교체, Windows 테마 변경 감지 |

구현이 하나뿐인 서비스에는 인터페이스를 만들지 않는다. DI 컨테이너와 MVVM 프레임워크도 쓰지 않고 `App`에서 직접 조립한다. 바인딩이 필요한 곳은 `INotifyPropertyChanged`로 충분하다.

## 3. 시간 계산

**Stopwatch / Timer**

```text
경과 = 누적 + (실행 중이면 GetElapsedTime(시작 타임스탬프), 아니면 0)
잔여 = max(0, 목표 - 경과)
```

- 일시정지할 때만 누적값을 갱신한다. 화면 갱신이 늦거나 멈춰도 오차가 쌓이지 않는다.
- 단조 시계를 쓰므로 시스템 시각을 바꿔도 영향이 없다. Windows의 QPC는 절전 시간도 포함하므로, 절전 중에도 시간이 흐른 것으로 계산된다.

**Realtime**

- 표시: `GetUtcNow()`를 선택한 `TimeZoneInfo`로 변환한다. 서머타임은 `TimeZoneInfo`가 처리한다.
- 시간대는 `TimeZoneInfo.Id`로 저장한다. 저장된 ID를 찾지 못하면 시스템 시간대를 쓴다. `null`은 시스템 시간대를 계속 따라간다는 뜻이며 기본값이다.
- Windows가 주는 시간대 이름에는 표준시 오프셋이 고정되어 있다. 서머타임 기간에도 맞도록 현재 오프셋으로 바꿔 붙인다.
- 한글 Windows의 시간대 이름에는 영문 도시명이 없으므로 검색할 때 IANA ID(`Asia/Seoul`)도 함께 찾는다.
- .NET은 시스템 시간대를 캐시한다. `SystemEvents.TimeChanged`가 오면 캐시를 비운다.
- 알림 기준 시각은 UTC 순간으로 저장한다. 주기는 실제 경과 시간이므로 24시간 주기는 서머타임 전환일에 현지 시각이 1시간 달라진다.
- 서머타임 전환으로 존재하지 않는 시각은 입력 오류로 처리한다. 두 번 나타나는 시각은 표준시로 해석한다.

## 4. 알림

### 4.1 다음 시점 계산

원점은 Realtime이면 기준 시각, Stopwatch와 Timer이면 경과 0이다. 원점부터 흐른 시간을 `e`, 주기를 `P`라 하면 다음과 같다.

```text
주기:      다음 = (floor(e / P) + 1) × P
지정 시간: 다음 = 목록에서 e보다 큰 최솟값
Timer 잔여 기준: 목표 - 잔여값으로 바꾼 뒤 경과 기준과 똑같이 처리
```

- Realtime은 `e < 0`(기준 시각이 미래)이면 다음 시점이 기준 시각 자신이다. 기준 시각에도 알린다.
- Stopwatch와 Timer는 경과 0에서 알리지 않는다.
- Timer의 주기 또는 지정 시점이 완료 시점과 같으면 완료 알림만 보낸다. `AlertSchedule`에 타이머 길이를 `end`로 넘기면 완료 시점부터는 제외된다.
- 도달 여부는 `LatestBetween(마지막 확인, 현재)`로 판단한다. 시작은 제외하고 끝은 포함하므로, 현재 값을 다음 확인의 시작으로 넘기면 빠지거나 겹치지 않는다.
- `TimeSpan`끼리의 나눗셈은 `double`이라 배수 경계에서 틀릴 수 있다. 정수 틱으로 계산한다.
- 주기 범위(N2)와 지정 시간 개수(N3)의 한도는 `AlertSchedule`의 상수로 두고, 입력 화면도 같은 상수를 쓴다.

### 4.2 판단과 예약

판단과 예약을 나눈다. `AlertMonitor`는 "마지막 확인 이후 도달한 알림"을 찾고, `AlertService`는 다음 시점에 맞춰 깨어나 이를 호출한다. 언제 확인하든 결과가 맞으므로 깨어나는 시점이 늦거나 불규칙해도 된다.

`AlertService.Check()`는 다음 순서로 동작한다.

1. 탭마다 마지막 확인 이후 도달한 시점을 찾는다. 여러 개를 지났으면 최신 1건만 고른다(N5). Timer가 완료되었으면 완료 알림만 남긴다.
2. 둘 이상의 탭이 걸리면 한 건으로 합쳐 보낸다.
3. `DispatcherTimer` 하나를 가장 가까운 다음 시점에 맞춘다. 대기는 최대 30초로 제한해 오차가 쌓이지 않게 한다.

시작, 일시정지, 재개, 초기화, 설정 변경, 절전 복귀(`SystemEvents.PowerModeChanged`), 시각 변경(`SystemEvents.TimeChanged`) 때도 호출한다. 설정을 바꿀 때는 이미 도달한 알림을 먼저 보낸 뒤, 마지막 확인 지점을 현재로 옮긴다(N7).

**시계 변경과 절전의 구분**: 두 경우 모두 시스템 시각이 건너뛴 것처럼 보이고, 복귀할 때 시각 변경 이벤트가 함께 올 수 있어 이벤트로는 구분하지 않는다. 대신 시스템 시각과 단조 시계가 흐른 양을 비교한다.

- 차이가 5초를 넘으면 사용자가 시계를 바꾼 것으로 보고 지난 Realtime 알림을 건너뛴다.
- 절전 중에는 두 시계가 함께 흐르므로 놓친 알림의 최신 1건을 보낸다.
- 시각 동기화로 시계가 조금 뒤로 가도 확인 지점을 되돌리지 않아, 같은 알림이 반복되지 않는다.

`SystemEvents`는 정적 이벤트이므로 종료할 때 구독을 해제하고, 처리는 `Dispatcher`로 넘긴다.

### 4.3 내용

| 종류 | 제목 | 본문 예 |
|---|---|---|
| Realtime | Realtime | `14:30:00 (UTC+09:00) 서울` |
| Stopwatch | Stopwatch | `경과 00:10:00` |
| Timer | Timer | `경과 00:05:00 · 잔여 00:05:00` |
| Timer 완료 | Timer 완료 | `00:10:00 타이머가 끝났습니다` |
| 동시 발생 | Stopwatch · Timer 완료 | 줄마다 `탭 이름: 본문` |

시간은 실제 발생 시점이 아니라 도달한 시점의 값으로 표시한다(`00:10:00.03`이 아니라 `00:10:00`). `NotifyIcon`의 제한은 제목 63자, 본문 255자이다. 알림을 클릭하면 창을 연다.

## 5. 화면

### 5.1 배치

```text
┌──────────────────────────────────────┐
│ Stopwatch                  ⚙  ─  ✕  │  앱 설정, 최소화, 트레이로 숨기기
├──────────────────────────────────────┤
│   Realtime    Stopwatch    Timer     │
│                                      │
│             00:12:34.56              │  창 크기에 맞춰 커짐
│                                      │
│          [ 시작 ]  [ 랩 ]            │
│               [ 알림 ]               │  탭별 알림 설정. 켜져 있으면 강조색
└──────────────────────────────────────┘
```

- 앱 설정: 테마, 투명도, 항상 맨 앞에 표시(`Window.Topmost`). 바꾸면 바로 적용된다.
- 탭별 Settings: 알림 켜기, 방식(주기 / 지정 시간), 값. Realtime은 기준 시각과 주기만 있다. Timer는 지정 시간의 경과 / 잔여 기준을 고른다.
- 설정 화면은 같은 창 안에서 전환한다. 별도 창을 띄우지 않는다. 알림 설정은 저장을 눌러야 적용되며, 저장과 취소 버튼은 창이 작아도 항상 보인다.
- Realtime의 시간대 버튼을 누르면 같은 자리가 검색란과 목록으로 바뀐다. Enter나 클릭으로 고르고 Esc로 취소한다.
- Timer는 시작 전에는 시:분:초 입력란을, 시작한 뒤에는 잔여 시간을 표시한다. 완료되면 초기화해야 다시 시작할 수 있다.
- 랩 목록은 최신 항목이 위에 오고, 높이가 부족하면 목록 안에서만 스크롤한다.

### 5.2 크기와 투명도

- 기본 420×320, 최소 320×240(DIP)
- 시간 숫자만 `Viewbox`로 확대한다. 버튼과 설정 글자는 읽기 좋은 고정 크기를 유지하고 배치만 늘어난다.
- 숫자 폭이 바뀌어 화면이 흔들리지 않도록 `Typography.NumeralAlignment="Tabular"`를 쓴다. Pretendard에서 0~9의 폭이 같아지는 것을 테스트로 확인한다.
- `app.manifest`에 `PerMonitorV2`를 선언해 배율이 다른 모니터에서도 선명하게 보이도록 한다.
- 최대화 버튼은 두지 않는다. 제목 영역 더블클릭이나 화면 가장자리 스냅으로 최대화되어도 작업 표시줄을 가리지 않아야 한다.
- 저장된 창 위치가 현재 모니터 밖이면 주 모니터 가운데로 옮긴다.

### 5.3 테마

색상 키는 두 테마가 똑같이 갖는다. 아래는 초기값이며, 본문 텍스트는 배경과 명암비 4.5:1 이상을 유지한다.

| 키 | White | Dark | 용도 |
|---|---|---|---|
| `Brush.Background` | `#FFFFFF` | `#1E1E1E` | 창 배경 |
| `Brush.Surface` | `#F5F5F5` | `#2A2A2A` | 입력란, 버튼 |
| `Brush.Border` | `#D9D9D9` | `#3D3D3D` | 구분선 |
| `Brush.Text` | `#1A1A1A` | `#F0F0F0` | 본문, 시간 |
| `Brush.TextMuted` | `#666666` | `#A6A6A6` | 보조 텍스트 |
| `Brush.Accent` | `#2B5FB3` | `#7AA7E8` | 선택된 탭, 포커스 |
| `Brush.Error` | `#B3261E` | `#F2938C` | 입력 오류 |

System은 `HKCU\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize`의 `AppsUseLightTheme`를 읽고, `SystemEvents.UserPreferenceChanged`가 오면 다시 읽는다. 값이 없으면 White로 처리한다.

### 5.4 트레이

- 왼쪽 클릭: 창 열기
- 오른쪽 클릭: `열기`, `종료`. 폰트와 테마를 맞추기 위해 WinForms 메뉴 대신 WPF `ContextMenu`를 띄운다. 보이지 않는 전용 창을 전경으로 만든 뒤 메뉴를 연다. 그래야 바깥을 클릭했을 때 닫힌다. 메뉴를 연 뒤에 전경 창을 바꾸면 메뉴가 곧바로 닫히므로 순서를 바꾸지 않는다.
- 툴팁: 앱 이름

### 5.5 화면 갱신

| 상태 | 주기 |
|---|---|
| Realtime 탭 | 다음 초 경계에 맞춰 1초 |
| Stopwatch 실행 중 | 약 33ms |
| Timer 실행 중 | 약 100ms. 잔여 초는 올림으로 표시해 0이 될 때 완료된다. |
| 정지, 다른 탭, 최소화, 숨김 | 갱신하지 않음 |

## 6. 설정 저장

위치는 `%LOCALAPPDATA%\StopwatchApp\settings.json`이다. `realtime.alert.anchorUtc`는 한 번도 저장하지 않았으면 `null`이고, 이때는 알림이 켜져 있어도 울리지 않는다. 시간 길이는 초 단위 정수로 저장한다.

```json
{
  "theme": "System",
  "opacity": 1.0,
  "topmost": false,
  "window": { "left": 100, "top": 100, "width": 420, "height": 320 },
  "realtime": {
    "timeZoneId": null,
    "alert": { "enabled": false, "anchorUtc": "2026-12-23T00:00:00Z", "intervalSeconds": 3600 }
  },
  "stopwatch": {
    "alert": { "enabled": false, "mode": "Interval", "intervalSeconds": 600, "pointsSeconds": [] }
  },
  "timer": {
    "durationSeconds": 600,
    "alert": { "enabled": false, "mode": "Interval", "intervalSeconds": 600, "pointsSeconds": [], "pointBasis": "Remaining" }
  }
}
```

- `System.Text.Json`을 쓴다. 임시 파일에 쓴 뒤 교체해 저장 중 종료로 파일이 깨지지 않게 한다.
- 설정값은 마지막 변경 0.5초 뒤에, 창 위치와 크기는 숨기거나 종료할 때 저장한다.
- 파일이 없으면 기본값으로 시작한다. JSON 형식이 깨졌거나 자료형이 맞지 않으면 `settings.json.bak`으로 옮기고 기본값으로 시작한다. 범위를 벗어난 값은 해당 항목만 기본값으로 바꾼다.
- 저장에 실패해도 앱은 계속 동작하고, 창 안에 오류를 표시한다.

## 7. 수명 주기

1. **시작**: 이름 있는 `EventWaitHandle`을 먼저 만든 쪽만 계속 실행한다. 두 번째 실행은 그 이벤트로 기존 창을 열게 하고 끝난다. 트레이 아이콘과 설정 파일이 중복되는 것을 막기 위해서다.
2. **닫기**: `Closing`을 취소하고 숨긴다. `ShutdownMode`는 `OnExplicitShutdown`이다. 처음 숨길 때 한 번만 "트레이에서 계속 실행 중"이라고 알린다. 이 여부는 저장하지 않고 실행마다 한 번으로 한다.
3. **종료**: 설정 저장, 예약 중지, `SystemEvents` 구독 해제, `NotifyIcon` 해제 순서로 정리한다.
4. **Windows 로그오프 / 종료**: `SessionEnding`에서는 숨기지 않고 정상 종료한다.

## 8. 테스트

| 대상 | 방법 |
|---|---|
| `ElapsedClock`, `CountdownTimer` | 시각을 직접 조작하는 테스트용 `TimeProvider`로 일시정지, 재개, 완료 경계 확인 |
| `AlertSchedule` | 배수 직전 / 정각 / 직후, 과거와 미래 기준 시각, 여러 시점 건너뛰기, 중복과 범위 밖 지정 시간 |
| 내장 폰트 | 굵기 4종이 앱 리소스에서 로드되는지, 고정 폭 숫자가 적용되는지 확인 |
| 테마 | 두 테마의 색상 키 일치, Windows 설정 해석, 화면 읽기 프로그램이 탭 내용을 찾는지 |
| `AlertMonitor`, `AlertText` | 일시정지, 초기화, 설정 변경, 절전 복귀, 시계 변경, 동시 발생, 길이 제한 |
| 알림 입력 | 형식 오류, 범위 밖 값, 중복, 최대 개수 |
| 시간대 | 서머타임 전환 전후, 없는 시각과 두 번 나타나는 시각, 잘못된 ID |
| `SettingsStore` | 파일 없음, 깨진 JSON, 범위 밖 값, 저장 후 다시 읽기 |
| 창, 트레이, 알림, 테마, 절전 복귀 | 직접 실행해 확인. 항목은 PLAN의 각 단계에 있다. |
