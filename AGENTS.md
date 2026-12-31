# ue4ss tool (AGENTS.md)

스팀 라이브러리의 Unreal Engine 4/5 게임을 탐지해 UE4SS(`dwmapi.dll` 프록시) 릴리스를 안전하게 설치·업데이트·상태 관리하는 데스크톱 앱/도구다(게임 모드 아님).
기술 스택은 Avalonia UI + .NET(`net10.0-windows`, 솔루션 `ue4ss tool.slnx`, git 원격 `H:\local-repos\ue4ss`)이다.
v0.1.7 기준 단위 테스트 122개 통과(실측)이며, GUI 실기 동작 확인은 아직 **미확인** 상태다.

## 핵심 불변 규칙 (Always-On Invariants)

1. **실제 게임 exe 폴더 설치:** UE4SS(`dwmapi.dll`)는 반드시 `Binaries\Win64` 등 실제 게임 exe가 있는 폴더에만 설치한다(런처·크래시 리포터·웹 프로세스 exe 제외, UE3 `*Game\Cooked*` 미지원).
2. **배치 호환 & 사용자 자산 보존:** 업데이트 시 이미 설치된 UE4SS와 같은 배치의 패키지만 선택하고, 기존 모드 폴더·`mods.txt`·`mods.json`·설정은 보존하며 설치 전 `Ue4ssInstaller.Preflight` 충돌 검사를 거친다.
3. **디버그/GUI 콘솔 강제 활성화:** 순정 RE-UE4SS 패키지는 `UE4SS-settings.ini`의 `[Debug]` 값(`ConsoleEnabled`, `GuiConsoleEnabled`, `GuiConsoleVisible`)이 `0`이므로 설치·업데이트 시 `1`로 고정한다.
4. **Steam 카탈로그 & 64바이트 오버랩 스캔:** `appmanifest_<appid>.acf`는 스토어 제목 표시용이므로 읽기 실패 시에도 스캔은 계속 진행하며, 바이너리 엔진 버전 스캔은 청크 경계 누락 방지를 위해 64바이트 오버랩을 유지한다.
5. **UI 스레드 & `async void` 안전성:** 진행 상태 갱신은 창 종료 가드와 함께 `Dispatcher.UIThread.Post(...)`로 전달하고, `MainWindow.axaml.cs`의 `async void` 핸들러는 예외가 새지 않도록 반드시 내부에서 처리한다.
6. **저할당 & 테스트 가시성 유지:** 스캔·파싱·다운로드 경로는 `ArrayPool`·`Span`·`[GeneratedRegex]` 기반 저할당을 유지하고, 내부 헬퍼는 `internal` + `InternalsVisibleTo("Ue4ssTool.Tests")`로 검증한다.
7. **오프라인 폴백 & 비파괴 작업:** GitHub 미연결 시 캐시된 패키지를 사용하며, `Program.cs`의 초기화·비주얼 디자이너 설정 순서를 임의로 변경하지 않는다.

## 빌드 · 테스트 · 실행

- **솔루션:** `ue4ss tool.slnx`
- **앱 프로젝트 (`net10.0-windows`):** `dotnet build "ue4ss tool\ue4ss tool.csproj" -c Release`
- **테스트 프로젝트 (`net10.0-windows`):** `dotnet build "Ue4ssTool.Tests\Ue4ssTool.Tests.csproj" -c Release`
- **배포/실행:** 게임 모드가 아니므로 별도 게임 `Mods/` 배포 경로는 없다.

## 상세 문서 라우팅 (docs/handover/)

| 문서 | 다루는 내용 |
| :--- | :--- |
| [architecture-and-rationale.md](docs/handover/architecture-and-rationale.md) | 프로젝트 개요, git 이력, 기존 문서 목록, 설계 의도(파일:줄), 주요 소스 파일 |
| [environment-and-build.md](docs/handover/environment-and-build.md) | .NET 런타임/프로젝트 구성, Release 빌드 명령, 다음 작업자 인수인계 규칙 |
| [dead-ends.md](docs/handover/dead-ends.md) | UE4SS 설치 충돌, 콘솔 기본값 `0`, `async void` 크래시 등 실패·주의 사항 모음 |
| [verification-history.md](docs/handover/verification-history.md) | 2026-11-23 및 v0.1.0~v0.1.7 감사·성능 개선·테스트 실측 이력 |

기존 설계 문서: [README.md](README.md) · [docs/README.md](docs/README.md) · [docs/architecture.md](docs/architecture.md) · [docs/development-guide.md](docs/development-guide.md) · [docs/engine-detection.md](docs/engine-detection.md) · [docs/overview.md](docs/overview.md) · [docs/ue4ss-lifecycle.md](docs/ue4ss-lifecycle.md)

## 화면 모양 (2026-12-23)

- "스캔 시작"을 강조 버튼으로, "제거"는 붉은 글자(`Classes="danger"`)로 두었다.
- `Styles/Hwa.axaml`은 도구 31곳이 함께 쓰는 공통 모양이다(버튼·탭 크기, 카드, 순서 번호, 빈 목록 안내). **이 저장소에서만 고치지 말 것.** 이 도구에만 필요한 모양은 `App.axaml`이나 화면 파일에 둔다. 강조색과 바탕색은 `App.axaml`의 `FluentTheme.Palettes`에 있다.
- 빈 목록에는 다음에 할 일을 적는다(`StackPanel Classes="empty"`). 목록 항목 수 바인딩은 `IsVisible="{Binding !#목록이름.ItemCount}"`.
- 화면 확인은 Avalonia.Headless로 실제 앱을 창 없이 띄워 그림으로 뽑아서 했다(어두운 테마). 마우스로 직접 눌러 보는 실기는 하지 않았다.

## 성능 (2026-12-30)

- 스캔 병렬 수는 최대 6이다. 하드디스크에서 처음 읽는 폴더로 재 보니 동시 1·6·12개의 속도가 거의 같아(초당 170~280폴더) 12로 늘려도 얻는 것이 없었다.
- 스캔 상태 문구는 마지막 것만 모아서 화면에 보낸다.
- 확인한 것은 빌드와 단위 테스트까지다. 실제 창에서 눌러 보지는 않았다.
- **2026-12-31:** `ApplyFilter`를 단건 `.Add()` 대신 `ObservableCollection<UnrealGame>` 일괄 할당으로 바꿨고, `OnAutoClick`의 드라이브 탐색을 `Task.Run`으로 분리했으며, 다운로드 진행률 보고를 정수 % 단위로 중복 제거하고 폴더·파일 선택 콜백에 `_closed` 가드를 보강했다(Release 빌드 경고 0, 테스트 122/122 통과).
