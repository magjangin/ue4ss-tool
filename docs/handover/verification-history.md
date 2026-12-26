# 검증 및 감사 이력 (Verification & Audit History)

> **"실측"** 표시는 디스크에서 직접 읽거나 테스트 실행으로 확인한 값, **"미확인"**은 다음 세션에서 확인할 항목이다.

## 감사 및 릴리스 요약

- **2026-11-23**: 중복 제거(`Ue4ssSettings.Rewrite`, `MainWindow.IsGameRunningAsync/Launch`)와 릴리스 목록 동시 요청(`Task.WhenAll`) 적용. 상세는 [docs/architecture.md](../architecture.md) 마지막 절.
- **v0.1.0**: `MainWindow` `OnOpenedAsync` 예외 방어 및 창 종료 `CancellationTokenSource` 도입, `Process.Start` 핸들 `Dispose`, `GameProcess.IsRunning` 백그라운드 오프로드, `Converters.TagBrush` 불변 브러시 캐싱, `<Version>0.1.0</Version>` 추가. 테스트 98개 통과(실측). GUI 실기 확인은 **미확인**.
- **v0.1.1**: `Ue4ssSettings.IsConsoleEnabled` 중복/덮어쓰기 키 오판 버그 수정, `Span`/`EnumerateLines` 및 `IndexOfConsoleKey`로 LINQ·문자열 분할 할당 제거. 테스트 99개 통과(실측).
- **v0.1.2**: `UnrealInspector.ScanBranchString` 4MB LOH 할당을 `ArrayPool<byte>.Shared`로 대체, `UnrealInspector`·`Ue4ssDetector`·`GameNames`·`SteamLibraries` 정규식을 `[GeneratedRegex]`로 전환, `FindCommonFolders` 중복 검사를 `HashSet`으로 개선. 테스트 101개 통과(실측).
- **v0.1.3**: `Ue4ssReleases.DownloadAsync` `ArrayPool<byte>.Shared` 버퍼 재사용 및 실패/취소 시 `.part` 임시 파일 정리, `FromCache` 대소문자 무시 태그 비교, `Ue4ssDetector.FirstNonEmpty` LINQ 할당 제거. 테스트 103개 통과(실측).
- **v0.1.4**: `Ue4ssInstaller.PlanUninstall`·`MentionsUe4ss` `ArrayPool<char>`/`Span` 기반 할당 제거, `MainWindow.OnScanClick` 창 종료 후 `Dispatcher.UIThread.Post` 가드, `README.md` 테스트 수·버전 표기 최종 동기화. 테스트 105개 통과(실측).
- **v0.1.5**: 창 종료 시 `CancellationTokenSource` 경합 및 요청 시간 초과 오처리 수정(`Ue4ssReleases`, `MainWindow.*`).
- **v0.1.6**: 정규식·정수 파싱 `CultureInvariant` 보강 및 `LibraryRootOf`·`exeRoot` 경로 끝 구분자 정규화.
- **v0.1.7**: `MainWindow` `_closed` 가드(종료 후 `_windowCts.Token`/`ConfirmDialog`/UI 접근 차단 및 `LoadPackagesAsync` 동시 새로고침 중복 방지), 메모장 폴백 `ProcessStartInfo.ArgumentList`(`UseShellExecute = false`), `Ue4ssInstaller.IsSafePathSegment`(Windows 예약 장치명·끝 점/공백 차단) 및 `Ue4ssReleases.CachePathFor` 트래버설 방어, `UnrealScanner.Scan` 끝 구분자 정규화, `SteamCatalog` `uint.TryParse` `InvariantCulture` 및 `[GeneratedRegex]` 6개 1초 타임아웃 추가, `.gitignore` 보안·빌드·임시 패턴 보강, README 배지/테스트 수 동기화. 테스트 122개 통과(실측). GUI 실기 확인은 **미확인**.
