[한국어](architecture.md) · [English](../docs-en/architecture.md) · [日本語](../docs-ja/architecture.md) · [简体中文](../docs-zh-CN/architecture.md)

# 시스템 아키텍처 (Architecture)

`ue4ss tool`은 Avalonia UI 기반의 프레젠테이션 계층과 도메인 로직(스팀 감지, 언리얼 분석, UE4SS 수명주기)이 명확히 분리된 구조로 설계되어 있습니다.

---

## 1. 아키텍처 계층 구조

```mermaid
graph TD
    subgraph UI_Layer [프레젠테이션 계층]
        MW[MainWindow.axaml / .cs]
        CD[ConfirmDialog.cs]
        CV[Converters.cs]
    end

    subgraph Service_Layer [오케스트레이션 계층]
        US[UnrealScanner]
        UG[UnrealGame]
    end

    subgraph Domain_Layer [엔진 및 스팀 감지 계층]
        UI[UnrealInspector]
        SL[SteamLibraries]
        SC[SteamCatalog]
    end

    subgraph Lifecycle_Layer [UE4SS 생명주기 계층]
        UR[Ue4ssReleases]
        UIn[Ue4ssInstaller]
        USt[Ue4ssState]
        USet[Ue4ssSettings]
    end

    MW --> US
    MW --> UR
    MW --> UIn
    MW --> CD
    US --> SL
    US --> SC
    US --> UI
    US --> USt
    UIn --> USt
    UIn --> USet
```

---

## 2. 주요 데이터 파이프라인

### ① 스캔 파이프라인 (Scan Pipeline)

사용자가 **「스캔 시작」**을 누르면 백그라운드 태스크(`Task.Run`)에서 스캔이 진행됩니다:

```mermaid
sequenceDiagram
    autonumber
    actor User as 사용자
    participant UI as MainWindow
    participant Scanner as UnrealScanner
    participant Steam as SteamLibraries / SteamCatalog
    participant Inspector as UnrealInspector
    participant State as Ue4ssState

    User->>UI: 「스캔 시작」 클릭
    UI->>Scanner: Scan(customRoots, onProgress)
    Scanner->>Steam: FindCommonFolders()
    Note over Steam: 레지스트리, libraryfolders.vdf,<br/>루트 보존본 탐색
    Scanner->>Steam: LoadAllNames() (.acf 파싱)
    
    loop 각 게임 폴더 병렬 탐색
        Scanner->>Inspector: Inspect(gameDir)
        Note over Inspector: Binaries/Content 검사<br/>Shipping exe 선정<br/>엔진 버전/안티치트 판별
        Scanner->>State: Inspect(exeDir)
        Note over State: dwmapi.dll 및 레이아웃 검사
    end
    
    Scanner-->>UI: ScanResult 반환
    UI->>UI: ApplyFilter() 및 게임 목록 갱신
```

### ② 설치 및 업데이트 파이프라인 (Install & Update Pipeline)

```mermaid
sequenceDiagram
    autonumber
    actor User as 사용자
    participant UI as MainWindow
    participant Releases as Ue4ssReleases
    participant Installer as Ue4ssInstaller
    participant Dialog as ConfirmDialog
    participant Settings as Ue4ssSettings

    User->>UI: 패키지 선택 후 「설치/업데이트」 클릭
    UI->>Releases: EnsureDownloadedAsync(pkg)
    Note over Releases: GitHub에서 다운로드 또는<br/>%LOCALAPPDATA% 캐시 반환
    UI->>Installer: Preflight(zipPath, exeDir)
    Note over Installer: 파일 충돌, 실행 여부 사전 검증
    UI->>Dialog: ConfirmInstallAsync(report)
    Dialog-->>User: 쓸 파일 / 보존할 파일 확인 창 표시
    User->>Dialog: 「설치 진행」 확인
    Dialog-->>UI: 승인 (true)
    UI->>Installer: Install(zipPath, exeDir, preserveUserFiles)
    Note over Installer: zip 풀기 + 기존 모드 파일 보존
    Installer->>Settings: ForceConsoleOn(iniPath)
    Note over Settings: ConsoleEnabled, GuiConsoleEnabled,<br/>GuiConsoleVisible = 1 주입
    UI->>UI: 상태 갱신 및 완료 알림
```

---

## 3. 핵심 모듈별 책임 및 인터페이스

### 1) 프레젠테이션 계층
* **`MainWindow.axaml / .cs`**:
  * 비동기 스캔 트리거 및 상태 표시줄(진행률, 총 게임 수, 엔진별 통계) 렌더링.
  * `FilterCombo` (UE5, UE4, UE3, 설치됨, 미설치, 안티치트 등)를 통한 클라이언트 사이드 필터링.
  * 액션 버튼: 설치/업데이트, 비활성화 토글, 안전 제거, 바로가기(모드 폴더 열기, ini 열기, 로그 열기).
* **`ConfirmDialog.cs`**:
  * 런타임에 코드로 생성되는 Avalonia 모달 창. 설치/업데이트/제거 시 영향받는 파일 목록을 미리 보여주고 사용자 확인을 받습니다.
* **`Converters.cs`**:
  * `Ue4ssSupportConverter`: 지원 여부에 따라 UI 배지 스타일(녹색/노란색/빨간색) 매핑.

### 2) 도메인 및 스팀 계층
* **`SteamLibraries.cs`**:
  * 레지스트리(`HKCU\Software\Valve\Steam`, `HKLM\SOFTWARE\WOW6432Node\Valve\Steam`)에서 기본 경로 획득.
  * 모든 라이브러리의 `libraryfolders.vdf`를 파싱하여 추가 드라이브 라이브러리 및 `steamapps\common` 폴더 수집.
  * `FindPreservedGameFolders()`: 드라이브 루트(예: `D:\GameName`)에 별도 백업된 비-Steam 언리얼 보존본 폴더 자동 감지.
* **`SteamCatalog.cs`**:
  * `steamapps\appmanifest_<appid>.acf`의 `installdir`과 `name`을 맵핑하여 폴더명 대신 공식 스토어 게임 제목을 표시.
* **`UnrealInspector.cs`**:
  * 폴더를 읽기 전용으로 검사하여 언리얼 프로젝트 구조, 실제 Shipping exe, 엔진 세대/버전, 안티치트를 판정.

### 3) UE4SS 관리 계층
* **`Ue4ssState.cs`**:
  * 게임 exe 폴더에 UE4SS가 설치되어 있는지 감지(`dwmapi.dll` 버전 리소스 제품명이 `UE4SS Injection Proxy`인지 확인).
  * 레이아웃 판별 (`Subfolder`, `Flat`, `LegacyXinput`).
  * `.disabled` 확장자 존재 여부로 활성화/비활성화 상태 반환.
* **`Ue4ssReleases.cs`**:
  * RE-UE4SS GitHub API(`api.github.com/repos/UE4SS-RE/RE-UE4SS/releases`) 호출.
  * 안정판(v3.0.1) 및 실험판(`experimental-latest`) 목록 취득 및 다운로드 캐시 관리.
* **`Ue4ssInstaller.cs`**:
  * zip 배치를 분석하고 대상 폴더에 안전하게 전개.
  * 게임 프로세스 실행 여부 검사(`Process.GetProcessesByName`).
  * 제거 시 `Microsoft.VisualBasic.FileIO.FileSystem.DeleteFile/DeleteDirectory`를 이용해 **윈도우 휴지통**으로 안전 이동.
* **`Ue4ssSettings.cs`**:
  * `UE4SS-settings.ini`의 `[Debug]` 섹션을 분석하여 디버그 및 GUI 콘솔 창 설정을 강제로 `1`로 활성화.

## 코드 감사 기록 (2026-11-23)

전 소스(약 2,000줄)와 테스트 94개를 점검한 결과와 조치:

* **리팩토링 적용**
  * `Ue4ssSettings`: `ForceConsoleOn/Off(path)`가 BOM 처리·읽기·쓰기를 중복 구현하던 것을 `Rewrite` 헬퍼로 통합(동작 동일).
  * `MainWindow`: 설치/제거/토글에 3벌 복붙돼 있던 "게임 실행 중" 가드를 `IsGameRunningAsync`로, `Open`/`OpenText`를 `Launch`로 통합.
* **병목 개선**
  * `Ue4ssReleases.FetchAsync`: 실험판·안정판 GitHub 릴리스 요청을 순차 → `Task.WhenAll` 동시 요청으로 변경(순서 유지). 목록 로딩 대기시간이 약 절반.
* **점검했으나 유지한 것**
  * `UnrealInspector.ScanBranchString`: 4 MiB 청크 + 64바이트 오버랩 구조는 올바르고, 버전 리소스로 해결되지 않을 때만 호출되므로 그대로 둔다.
  * `UnrealScanner`: 폴더별 `Parallel.ForEach`로 이미 병렬화돼 있다.
  * `Ue4ssSettings`의 On/Off 텍스트 패치 루프는 키 누락 시 삽입 여부가 달라(On 은 삽입, Off 는 안 함) 억지로 합치지 않았다.
* **검증**: `dotnet test` 94개 통과, Release 빌드 경고 0. 인게임(GUI 실기) 재검증은 하지 않았다.
