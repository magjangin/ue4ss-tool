# 시도했다가 실패한 것들 및 함정 (Dead Ends)

코드 주석과 기존 문서에서 실패·크래시·금지 관련 문장을 그대로 옮겼다(파일:줄). 같은 방법을 다시 시도하기 전에 해당 위치를 읽을 것.

- `README.md:35` — 🛠️ **디버그 & GUI 콘솔 관리**: 순정 패키지에서 기본값 `0`(꺼짐)으로 되어 있는 `UE4SS-settings.ini`의 `ConsoleEnabled`, `GuiConsoleEnabled`, `GuiConsoleVisible` 값을 설치/업데이트 시 자동으로 `1`로 고정하며, 관리 패널에서 원클릭으로 **「콘솔 끄기/켜기」**를 언제든 토글 가능.
- `docs\architecture.md:147` — `UE4SS-settings.ini`의 `[Debug]` 섹션을 분석하여 디버그 및 GUI 콘솔 창 설정을 강제로 `1`로 활성화.
- `docs\engine-detection.md:29` — `Binaries\Win64` 폴더 안에는 크래시 리포터나 설치 헬퍼, 웹 프로세스 등 다양한 exe가 공존합니다. 도구는 정교한 우선순위 규칙에 따라 실제 게임 exe를 선정합니다.
- `docs\engine-detection.md:77` — 청크 경계에 문자열이 잘려서 검색되지 않는 문제를 방지하기 위해 **64바이트 오버랩(Overlap)**을 적용하여 이전 청크의 끝부분을 다음 청크 앞단에 복사합니다.
- `docs\overview.md:9` — 언리얼 엔진 기반 게임에 UE4SS 모드 로더를 수동으로 설치할 때 모더들이 직면하는 대표적인 문제점들을 해결합니다.
- `docs\overview.md:25` — 이 둘이 한 폴더에 섞이면 심각한 크래시가 발생하거나 어떤 모드가 로드되는지 추적하기 어렵습니다.
- `docs\overview.md:28` — GitHub에서 제공되는 기본 RE-UE4SS 릴리스는 `UE4SS-settings.ini`의 디버그/GUI 콘솔 설정이 기본적으로 `0`으로 꺼져 있습니다:
- `docs\ue4ss-lifecycle.md:58` — 설치를 진행하기 전, 기존 게임 파일이나 설정이 망가지지 않도록 [Ue4ssInstaller.Preflight](file:///h:/source/repos/ue4ss%20tool/ue4ss%20tool/Ue4ssInstaller.cs)에서 충돌을 검사합니다. 충돌이 감지되면 `InstallBlockedException`을 던져 작업을 중단합니다:
- `ue4ss tool\MainWindow.axaml.cs:125` — async void 이므로 예외가 새어 나가면 프로세스가 죽는다. 반드시 여기서 잡는다.
- `ue4ss tool\Program.cs:8` — Initialization code. Don't use any Avalonia, third-party APIs or any
- `ue4ss tool\Program.cs:15` — Avalonia configuration, don't remove; also used by visual designer.
- `ue4ss tool\Ue4ssInstaller.cs:97` — 파일을 쓰지 않고 zip 구조와 기존 설치와의 충돌만 확인한다. 막히면 <see cref="InstallBlockedException"/>.
- `ue4ss tool\Ue4ssSettings.cs:12` — 기본 패키지(zDEV 가 아닌 것)는 <c>[Debug]</c> 의 세 값이 모두 0 이라, 게임을 켜도 UE4SS 창이 하나도 뜨지 않는다.
