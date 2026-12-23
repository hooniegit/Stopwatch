# Stopwatch

백그라운드에서도 동작하는 Windows용 시계 / 스톱워치 / 타이머 앱.

> **상태: 1.0.0.** 모든 요구사항을 구현했다. 실제 환경에서 확인이 남은 항목은 [docs/PLAN.md](docs/PLAN.md)에 있다.

## 주요 기능

- **Realtime**: 선택한 시간대의 현재 시각 표시, 기준 시각부터 일정 주기로 알림
- **Stopwatch**: 경과 시간 측정과 랩 기록, 주기 또는 지정 시간마다 알림
- **Timer**: 카운트다운, 주기 또는 지정 시간마다 경과/잔여 시간 알림
- 창을 닫아도 트레이에서 계속 동작
- Dark / White / System 테마, 창 크기에 따라 함께 커지는 화면, 투명도 조절, 항상 맨 앞에 표시

## 요구 환경

- 실행: 64비트 Windows 10 / 11. 배포 파일에는 .NET이 포함되어 있어 따로 설치할 것이 없다.
- 빌드: .NET SDK 10

## 빌드와 실행

```powershell
dotnet build
```

```powershell
dotnet test
```

```powershell
dotnet run --project src/StopwatchApp
```

## 배포 파일 만들기

```powershell
dotnet publish src/StopwatchApp -c Release -r win-x64 -o publish
```

`publish` 폴더에 `StopwatchApp.exe`(약 171MB)와 `Licenses` 폴더가 생긴다. exe 하나만 있으면 실행되며, 다른 사람에게 줄 때는 글꼴 라이선스가 든 `Licenses` 폴더도 함께 전달한다. 새로 만들 때는 실행 중인 앱을 먼저 종료한다.

## 알림 설정

각 탭의 `알림` 버튼에서 켠다. 시간은 `분:초` 또는 `시:분:초`로 입력한다.

| 탭 | 설정 | 예 |
|---|---|---|
| Realtime | 기준 시각과 주기 | 기준 09:00:00, 주기 `25:00` → 09:00, 09:25, 09:50… |
| Stopwatch | 주기 또는 지정 시간 | 지정 시간 `5:00, 1:30:00` → 경과 5분과 1시간 30분에 한 번씩 |
| Timer | 주기 또는 지정 시간(잔여/경과) | 10분 타이머, 잔여 `5:00, 1:00` → 시작 후 5분과 9분에 |

주기는 10초~24시간, 지정 시간은 최대 20개이다. 타이머 완료 알림은 이 설정과 관계없이 항상 온다.

## 설정

설정은 앱 화면에서 바꾸며 `%LOCALAPPDATA%\StopwatchApp\settings.json`에 저장된다. 항목은 [docs/DESIGN.md](docs/DESIGN.md) 6절에 있다.

## 의존성

앱은 외부 NuGet 패키지를 사용하지 않는다. xUnit과 Test SDK는 테스트 프로젝트에서만 쓴다.

| 항목 | 버전 | 용도 |
|---|---|---|
| .NET (WPF, WinForms) | 10.0 | 런타임, UI, 트레이 아이콘과 알림 |
| [Pretendard](https://github.com/orioncactus/pretendard) | 1.3.9 | 앱 내장 폰트 (SIL OFL 1.1) |
| xunit | 2.9.3 | 테스트 프레임워크 |
| xunit.runner.visualstudio | 3.1.4 | `dotnet test` 실행기 |
| Microsoft.NET.Test.Sdk | 17.14.1 | 테스트 빌드와 실행 |

## 알려진 제약

- Windows 알림의 글꼴은 Windows가 정하므로 Pretendard를 적용할 수 없다.
- 방해 금지 모드이거나 Windows 설정에서 앱 알림을 끄면 알림이 화면에 뜨지 않는다.
- 트레이 아이콘을 숨겨진 영역에 둘지 작업 표시줄에 꺼내 둘지는 Windows와 사용자가 정한다.
- 앱을 종료하면 진행 중이던 스톱워치와 타이머는 복원되지 않는다.
- 코드 서명을 하지 않아, 다른 PC에서 내려받아 처음 실행하면 Windows SmartScreen 경고가 뜰 수 있다.
- Windows 11에서만 확인했다.
- 장시간 연속 실행은 측정하지 않았다.

## 문서

- [AGENTS.md](AGENTS.md): 개발 에이전트 작업 규칙
- [docs/REQUIREMENTS.md](docs/REQUIREMENTS.md): 요구사항
- [docs/DESIGN.md](docs/DESIGN.md): 설계
- [docs/PLAN.md](docs/PLAN.md): 작업 계획
