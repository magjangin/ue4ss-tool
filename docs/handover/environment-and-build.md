# 환경 및 빌드 가이드 (Environment & Build)

## 1. 게임 버전 및 고정 여부

- 게임 모드가 아니므로 해당 없음.

## 2. 런타임 백엔드 및 프로젝트 구성

- 게임 모드가 아님. 런타임/언어: .NET (`net10.0-windows`)
- 모드/앱 프로젝트 `ue4ss tool\ue4ss tool.csproj` 타깃 프레임워크: `net10.0-windows` (SDK 스타일)
- 모드/앱 프로젝트 `Ue4ssTool.Tests\Ue4ssTool.Tests.csproj` 타깃 프레임워크: `net10.0-windows` (SDK 스타일)

## 3. 빌드 명령 및 배포 경로

- 솔루션: `ue4ss tool.slnx`
- `ue4ss tool\ue4ss tool.csproj`:
  ```powershell
  dotnet build "ue4ss tool\ue4ss tool.csproj" -c Release
  ```
- `Ue4ssTool.Tests\Ue4ssTool.Tests.csproj`:
  ```powershell
  dotnet build "Ue4ssTool.Tests\Ue4ssTool.Tests.csproj" -c Release
  ```

## 4. 다음 작업자에게

- 작업 전 기존 문서([architecture-and-rationale.md](architecture-and-rationale.md)의 기존 문서 목록 및 `docs/` 내 문서)부터 읽는다.
- 인게임 동작을 확인하면 [architecture-and-rationale.md](architecture-and-rationale.md)와 [dead-ends.md](dead-ends.md), [verification-history.md](verification-history.md)의 **미확인** 항목을 실제 내용으로 바꾼다.
