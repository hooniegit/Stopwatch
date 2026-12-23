# AGENTS.md — Stopwatch 프로젝트 지침

Windows 트레이에 상주하는 시계 / 스톱워치 / 타이머 데스크톱 앱이다.
공통 개발 지침(사용자 전역 `AGENTS.md`)을 전제로 하며, 이 문서에는 이 프로젝트에만 해당하는 규칙을 적는다. 충돌하면 이 문서를 따른다.

## 문서 안내

| 문서 | 내용 | 갱신 시점 |
|---|---|---|
| [docs/REQUIREMENTS.md](docs/REQUIREMENTS.md) | 무엇을 만드는가: 요구사항 ID, 완료 조건, 해석한 가정 | 요구사항이 바뀔 때 |
| [docs/DESIGN.md](docs/DESIGN.md) | 어떻게 만드는가: 구조, 시간 계산, 알림, UI, 결정 근거 | 구조나 결정이 바뀔 때 |
| [docs/PLAN.md](docs/PLAN.md) | 어떤 순서로 만드는가: 단계별 작업과 진행 상태 | 작업을 시작하거나 끝낼 때 |

작업을 시작할 때 `PLAN.md`에서 현재 단계를 확인하고, 그 단계가 가리키는 요구사항과 설계 절을 읽는다.

## 기술 환경

- C# / WPF, `net10.0-windows`, 단일 프로세스
- 트레이 아이콘과 알림: WinForms `NotifyIcon` (`UseWindowsForms=true`)
- 앱 프로젝트에는 외부 NuGet 패키지를 추가하지 않는다. 테스트 프로젝트만 xUnit을 사용한다.
- 전역 기본값인 .NET 8 대신 .NET 10을 쓴다. .NET 8은 2026-11-10에 지원이 종료되었다(DESIGN D1).

## 명령어

```powershell
dotnet build
dotnet test
dotnet run --project src/StopwatchApp
dotnet publish src/StopwatchApp -c Release -r win-x64 -o publish   # 배포 파일
```

## 반드시 지킬 규칙

**이름**
- 루트 네임스페이스는 `StopwatchApp`이다. `Stopwatch`로 하면 `System.Diagnostics.Stopwatch`와 충돌한다.
- WPF와 WinForms의 타입 이름이 겹치므로 csproj에서 `System.Windows.Forms`와 `System.Drawing`의 암시적 using을 제거하고, 쓰는 곳에서 전체 이름이나 별칭으로 참조한다.

**시간 계산**
- 경과 시간은 타이머 틱을 누적하지 않는다. 항상 기준 시점과 현재 시점의 차이로 구한다.
- Stopwatch / Timer는 단조 시계(`TimeProvider.GetTimestamp`), Realtime은 UTC 시각(`TimeProvider.GetUtcNow`)을 쓴다.
- `Core/`는 WPF와 WinForms를 참조하지 않고 시각을 `TimeProvider`로 주입받는다. `DateTime.Now`를 직접 호출하지 않는다.

**백그라운드 동작**
- 창 닫기는 트레이로 숨기기이다. 종료는 트레이 메뉴의 "종료"로만 한다.
- 알림은 화면 갱신 타이머에 의존하지 않는다. 창이 숨겨져 화면 갱신이 멈춰도 알림은 발생해야 한다.
- 종료할 때 `NotifyIcon`을 `Dispose`한다. 하지 않으면 트레이에 아이콘이 남는다.

**UI**
- 앱이 그리는 모든 텍스트는 내장한 Pretendard를 쓴다. 시스템에 설치되어 있다고 가정하지 않는다.
- 폰트는 `App.xaml`의 `Font.Default` 리소스로만 참조한다. `FontFamily`에 `pack://application:,,,` 형식을 쓰면 쉼표가 글꼴 구분자로 해석되어, 오류 없이 시스템 글꼴로 대체된다.
- 색은 테마 리소스를 `DynamicResource`로 참조한다. XAML이나 코드에 색상값을 직접 쓰지 않는다.
- Neon, Glow, 그라데이션, 장식용 애니메이션을 넣지 않는다.
- 투명도는 `AllowsTransparency` + `WindowChrome` + `Window.Opacity`로 구현한다. 표준 창에 `WS_EX_LAYERED`를 적용하는 방식은 동작하지 않음을 확인했다(DESIGN D3).

## 범위

요구사항에 없는 기능(자동 시작, 알림음 선택, 전역 단축키, 기록 내보내기, 다국어, 설치 프로그램 등)은 임의로 추가하지 않는다. 제외 목록은 REQUIREMENTS 5절에 있다.

## 완료 기준

1. `dotnet build` 경고 0개, `dotnet test` 통과
2. 해당 요구사항의 완료 조건 확인. UI, 트레이, 알림은 앱을 직접 실행해서 확인한다.
3. 관련 문서와 `PLAN.md` 체크 상태 갱신
4. 직접 확인하지 못한 항목은 미검증으로 보고
