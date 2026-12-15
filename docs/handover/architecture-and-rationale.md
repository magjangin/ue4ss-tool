# 아키텍처 및 설계 의도 (Architecture & Rationale)

> 작성일 2026-11-15. 폴더의 코드·프로젝트 파일·기존 문서와 실제 게임 설치 폴더(Steam `.acf`, `UnityPlayer.dll`, `MelonLoader.dll`)를 읽어 정리했다.
> 이 문서 작성 시점에 인게임 재검증은 하지 않았다. **"실측"** 표시는 디스크에서 직접 읽은 값, **"미확인"**은 다음 세션에서 확인할 항목이다.

## 프로젝트 개요 및 메타 정보

- **무엇인가:** UE4SS 설치·관리 도구(Avalonia, `net10-windows`). 스팀 라이브러리의 Unreal 게임 탐지, UE4SS 릴리스 설치·상태 확인. 테스트 `Ue4ssTool.Tests`, 문서 `docs/`.
- **종류:** 게임 모드가 아닌 앱/도구
- **최근 수정일(파일 기준):** 2026-11-05
- **git 원격:** `H:\local-repos\ue4ss`
- **최근 커밋:**
  - `842494f Add GitHub Sponsors funding configuration`
  - `d094c2c feat: UE4SS 디버그 콘솔 원클릭 켜기/끄기 토글 기능 및 상태 감지 추가`
  - `65df8e6 feat: add generated 3D app icon and configure application icon`
  - `9ac5fb4 chore: remove license and license badge`
  - `0225d4e feat: initial commit of ue4ss-tool with full documentation`

### 먼저 읽을 기존 문서

- [README.md](../../README.md)
- [docs/README.md](../README.md)
- [docs/architecture.md](../architecture.md)
- [docs/development-guide.md](../development-guide.md)
- [docs/engine-detection.md](../engine-detection.md)
- [docs/overview.md](../overview.md)
- [docs/ue4ss-lifecycle.md](../ue4ss-lifecycle.md)

## 설계 의도와 우회 사유 (Rationale)

코드 주석과 기존 문서에서 작성자가 남긴 의도·주의 문장을 그대로 옮겼다(파일:줄).

- `README.md:26` — UE4SS는 프록시 DLL(`dwmapi.dll`) 방식으로 동작하므로 반드시 **실제 게임 exe가 있는 폴더**에 설치해야만 정상 로드됩니다. **`ue4ss tool`은 수많은 Steam 라이브러리에서 실제 게임 바이너리 위치를 정확히 찾아내고 안전하게 모드 로더를 구성해 줍니다.**
- `README.md:37` — 🔄 **스마트 업데이트 & 모드 자산 보존**: 핵심 모드 로더 파일만 최신화하고, 사용자가 작성한 모드 폴더 및 `mods.txt`, `mods.json`, 설정 파일은 안전하게 유지.
- `docs\architecture.md:3` — `ue4ss tool`은 Avalonia UI 기반의 프레젠테이션 계층과 도메인 로직(스팀 감지, 언리얼 분석, UE4SS 수명주기)이 명확히 분리된 구조로 설계되어 있습니다.
- `docs\architecture.md:112` — 핵심 모듈별 책임 및 인터페이스
- `docs\architecture.md:130` — `steamapps\appmanifest_<appid>.acf`의 `installdir`과 `name`을 맵핑하여 폴더명 대신 공식 스토어 게임 제목을 표시.
- `docs\development-guide.md:59` — 진행 상태 업데이트는 반드시 `Dispatcher.UIThread.Post(...)`를 통해 메인 스레드로 디스패치합니다.
- `docs\development-guide.md:61` — 핵심 로직(`UnrealInspector`, `Ue4ssInstaller` 등)의 많은 내부 헬퍼는 `internal`로 선언되어 있으며, `[assembly: InternalsVisibleTo("Ue4ssTool.Tests")]`를 통해 테스트 프로젝트에서 직접 접근하여 검증할 수 있습니다.
- `docs\engine-detection.md:50` — 엔진 버전은 UE4SS의 호환성을 결정짓는 가장 중요한 기준입니다. 2단계 판별 전략을 사용합니다.
- `ue4ss tool\MainWindow.axaml.cs:187` — 이미 설치된 UE4SS 와 같은 배치의 패키지를 고른다. 배치가 다르면 업데이트가 막히기 때문이다.
- `ue4ss tool\SteamCatalog.cs:21` — 목록에 폴더명 대신 스토어 이름을 보여 주기 위해서만 쓴다. 읽지 못해도 스캔은 동작한다.
- `ue4ss tool\Ue4ssReleases.cs:140` — 전에 받아 둔 패키지. GitHub 에 닿지 못할 때 목록 대신 쓴다.
- `ue4ss tool\UnrealInspector.cs:159` — UE3 도 Binaries 를 쓰지만 Content 대신 *Game\Cooked* 구조다. 여기서는 UE4/5 만 본다.

## 주요 소스 파일 (크기 순)

- `ue4ss tool\MainWindow.axaml.cs`
- `ue4ss tool\Ue4ssInstaller.cs`
- `ue4ss tool\UnrealInspector.cs`
- `Ue4ssTool.Tests\InstallerTests.cs`
- `ue4ss tool\Ue4ssState.cs`
- `ue4ss tool\Ue4ssReleases.cs`
- `Ue4ssTool.Tests\DetectionTests.cs`
- `ue4ss tool\SteamLibraries.cs`
- `ue4ss tool\UnrealGame.cs`
- `ue4ss tool\Ue4ssSettings.cs`
- `ue4ss tool\UnrealScanner.cs`
- `Ue4ssTool.Tests\Ue4ssSettingsTests.cs`
