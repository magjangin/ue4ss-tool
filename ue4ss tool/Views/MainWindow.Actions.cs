using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;

namespace ue4ss_tool;

public partial class MainWindow
{
    // ── 설치 ────────────────────────────────────────────────────

    private async void OnInstallClick(object? sender, RoutedEventArgs e)
    {
        if (_busy || _closed) return;
        try
        {
            if (SelectedGame is not { } game || SelectedPackage is not { } package) return;
            await InstallAsync(game, package.Label, package,
                async (progress, ct) => await Ue4ssReleases.DownloadAsync(package, progress, ct));
        }
        catch (Exception ex)
        {
            if (!_closed) ActionLog.Text = "설치 시작 실패: " + ex.Message;
        }
    }

    private async void OnInstallLocalClick(object? sender, RoutedEventArgs e)
    {
        if (_busy || _closed || _isPickerOpen || SelectedGame is not { } game) return;
        _isPickerOpen = true;
        string? path;
        try
        {
            var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "UE4SS zip 선택",
                AllowMultiple = false,
                FileTypeFilter = new[] { new FilePickerFileType("zip 파일") { Patterns = new[] { "*.zip" } } },
            });
            path = files.FirstOrDefault()?.TryGetLocalPath();
        }
        catch (Exception ex)
        {
            if (!_closed) ActionLog.Text = "파일 선택 실패: " + ex.Message;
            return;
        }
        finally
        {
            _isPickerOpen = false;
        }

        if (string.IsNullOrEmpty(path) || _closed || _busy) return;
        try
        {
            await InstallAsync(game, "로컬 파일 " + Path.GetFileName(path), null, (_, _) => Task.FromResult(path));
        }
        catch (Exception ex)
        {
            if (!_closed) ActionLog.Text = "설치 시작 실패: " + ex.Message;
        }
    }

    /// <summary>받기 → 구조·충돌 확인 → 사용자 확인 → 풀기 → 상태 다시 읽기.</summary>
    private async Task InstallAsync(
        UnrealGame game, string packageLabel, Ue4ssPackage? package,
        Func<IProgress<double>, CancellationToken, Task<string>> getZip)
    {
        if (_busy || game.ExeDir is not { } exeDir || _closed) return;

        var ct = _windowCts.Token;
        SetBusy(true);
        try
        {
            if (await IsGameRunningAsync(game) || _closed) return;

            DownloadBar.IsVisible = true;
            DownloadBar.Value = 0;
            ActionLog.Text = $"{packageLabel} 준비 중…";
            int lastPct = -1;
            var progress = new Progress<double>(v =>
            {
                if (_closed) return;
                int pct = (int)(v * 100);
                if (pct == lastPct) return;
                lastPct = pct;
                DownloadBar.Value = v;
            });
            var zip = await getZip(progress, ct);

            var info = await Task.Run(() => Ue4ssInstaller.Preflight(zip, exeDir));
            if (_closed || ct.IsCancellationRequested) return;
            DownloadBar.IsVisible = false;

            var keep = KeepUserFilesCheck.IsChecked == true;
            var isUpdate = game.Ue4ss.Layout != Ue4ssLayout.None;
            var message = new StringBuilder()
                .AppendLine($"「{game.DisplayName}」에 UE4SS 를 {(isUpdate ? "업데이트" : "설치")}합니다.")
                .AppendLine()
                .AppendLine($"• 패키지: {packageLabel}")
                .AppendLine($"• 설치 위치: {exeDir}")
                .AppendLine($"• 배치: {Ue4ssState.LayoutName(info.Layout)} (프록시 {info.ProxyName})");
            if (isUpdate)
                message.AppendLine($"• 기존 설정·mods.txt: {(keep ? "유지" : "패키지 기본값으로 덮어씀")}");
            message.AppendLine("• 콘솔·GUI 창: 켬으로 고정 (UE4SS-settings.ini [Debug] 의 세 값을 1로)");

            var warnings = Warnings(game, package);
            if (warnings.Count > 0)
            {
                message.AppendLine();
                foreach (var w in warnings) message.AppendLine("⚠ " + w);
            }
            message.AppendLine()
                .Append("게임 파일은 바꾸지 않고 위 폴더에 UE4SS 파일만 추가합니다. 나중에 「제거」로 휴지통에 보낼 수 있습니다.");

            if (!await ConfirmDialog.AskAsync(this, "UE4SS 설치", message.ToString(), isUpdate ? "업데이트" : "설치"))
            {
                if (!_closed) ActionLog.Text = "취소했습니다.";
                return;
            }
            if (_closed || ct.IsCancellationRequested) return;

            var report = await Task.Run(() => Ue4ssInstaller.Install(zip, exeDir, keep));
            if (_closed) return;
            await RefreshAsync(game);
            if (_closed) return;

            var log = new StringBuilder($"{(report.WasUpdate ? "업데이트" : "설치")} 완료 — 파일 {report.Written}개");
            if (report.Preserved.Count > 0)
                log.Append($", 유지 {report.Preserved.Count}개 ({string.Join(", ", report.Preserved)})");
            log.AppendLine(".");
            foreach (var note in report.Notes) log.AppendLine(note);
            log.Append("게임을 실행하면 UE4SS 콘솔 창과 GUI 창이 함께 뜹니다(GUI 는 기본 Ctrl+O 로 숨기기/보이기). " +
                       "안 뜨면 「로그 열기」로 UE4SS.log 를 확인하세요.");
            ActionLog.Text = log.ToString();
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            if (!_closed) ActionLog.Text = "작업이 취소되었습니다.";
        }
        catch (InstallBlockedException ex)
        {
            if (!_closed)
            {
                ActionLog.Text = "설치하지 않았습니다.";
                await ConfirmDialog.ShowAsync(this, "설치할 수 없음", ex.Message);
            }
        }
        catch (Exception ex)
        {
            if (!_closed)
                ActionLog.Text = "설치 실패: " + (ex is OperationCanceledException ? "요청 시간 초과" : ex.Message);
        }
        finally
        {
            if (!_closed)
            {
                DownloadBar.IsVisible = false;
                SetBusy(false);
            }
        }
    }

    // ── 제거·켜기/끄기 ──────────────────────────────────────────

    private async void OnUninstallClick(object? sender, RoutedEventArgs e)
    {
        if (_busy || SelectedGame is not { ExeDir: { } exeDir } game || _closed) return;
        SetBusy(true);
        try
        {
            if (await IsGameRunningAsync(game) || _closed) return;

            var items = await Task.Run(() => Ue4ssInstaller.PlanUninstall(exeDir));
            if (_closed) return;
            if (items.Count == 0)
            {
                ActionLog.Text = "제거할 UE4SS 파일이 없습니다.";
                return;
            }

            var message = new StringBuilder()
                .AppendLine($"「{game.DisplayName}」에서 아래 항목을 휴지통으로 보냅니다.")
                .AppendLine();
            foreach (var item in items)
                message.AppendLine("• " + Path.GetRelativePath(exeDir, item) + (Directory.Exists(item) ? "\\" : ""));
            if (game.Ue4ss.ModFolderCount > 0)
                message.AppendLine().AppendLine($"Mods 폴더의 모드 {game.Ue4ss.ModFolderCount}개도 함께 휴지통으로 갑니다. 필요하면 휴지통에서 되살릴 수 있습니다.");

            if (!await ConfirmDialog.AskAsync(this, "UE4SS 제거", message.ToString(), "휴지통으로 보내기") || _closed)
                return;

            var removed = await Task.Run(() => Ue4ssInstaller.Uninstall(exeDir));
            if (_closed) return;
            await RefreshAsync(game);
            if (_closed) return;
            ActionLog.Text = $"제거 완료 — {removed.Count}개 항목을 휴지통으로 보냈습니다.";
        }
        catch (OperationCanceledException)
        {
            if (!_closed) ActionLog.Text = "작업이 취소되었습니다.";
        }
        catch (InstallBlockedException ex)
        {
            if (!_closed)
            {
                await RefreshAsync(game);
                if (!_closed) await ConfirmDialog.ShowAsync(this, "제거하지 못함", ex.Message);
            }
        }
        catch (Exception ex)
        {
            if (!_closed)
            {
                await RefreshAsync(game);
                if (!_closed) ActionLog.Text = "제거 실패: " + ex.Message;
            }
        }
        finally
        {
            if (!_closed) SetBusy(false);
        }
    }

    private async void OnToggleClick(object? sender, RoutedEventArgs e)
    {
        if (_busy || SelectedGame is not { ExeDir: { } exeDir } game || _closed) return;
        SetBusy(true);
        try
        {
            if (await IsGameRunningAsync(game) || _closed) return;
            var enable = game.Ue4ss.IsDisabled;
            await Task.Run(() => Ue4ssInstaller.SetEnabled(exeDir, enable));
            if (_closed) return;
            await RefreshAsync(game);
            if (_closed) return;
            ActionLog.Text = enable
                ? "UE4SS 를 켰습니다. 다음 실행부터 불러옵니다."
                : "UE4SS 를 껐습니다(프록시 DLL 이름에 .disabled 를 붙임). 모드와 설정은 그대로 남아 있습니다.";
        }
        catch (OperationCanceledException)
        {
            if (!_closed) ActionLog.Text = "작업이 취소되었습니다.";
        }
        catch (InstallBlockedException ex)
        {
            if (!_closed)
            {
                await RefreshAsync(game);
                if (!_closed) await ConfirmDialog.ShowAsync(this, "바꾸지 못함", ex.Message);
            }
        }
        catch (Exception ex)
        {
            if (!_closed)
            {
                await RefreshAsync(game);
                if (!_closed) ActionLog.Text = "실패: " + ex.Message;
            }
        }
        finally
        {
            if (!_closed) SetBusy(false);
        }
    }

    // ── 열기 및 설정 ────────────────────────────────────────────

    private async void OnEnableConsoleClick(object? sender, RoutedEventArgs e)
    {
        if (_busy || _closed || SelectedGame is not { ExeDir: { } } game) return;
        var settingsPath = game.Ue4ss.SettingsPath;
        if (string.IsNullOrEmpty(settingsPath) || !File.Exists(settingsPath))
        {
            ActionLog.Text = "설정 파일(UE4SS-settings.ini)을 찾을 수 없습니다.";
            return;
        }

        SetBusy(true);
        try
        {
            if (game.Ue4ss.IsConsoleEnabled)
            {
                var changed = await Task.Run(() => Ue4ssSettings.ForceConsoleOff(settingsPath));
                if (_closed) return;
                await RefreshAsync(game);
                if (_closed) return;
                ActionLog.Text = changed
                    ? "UE4SS-settings.ini 에서 디버그 콘솔 및 GUI 창을 껐습니다(ConsoleEnabled·GuiConsoleEnabled·GuiConsoleVisible = 0)."
                    : "이미 콘솔 및 GUI 창이 꺼져 있습니다.";
            }
            else
            {
                var changed = await Task.Run(() => Ue4ssSettings.ForceConsoleOn(settingsPath));
                if (_closed) return;
                await RefreshAsync(game);
                if (_closed) return;
                ActionLog.Text = changed
                    ? "UE4SS-settings.ini 에서 디버그 콘솔 및 GUI 창을 켰습니다(ConsoleEnabled·GuiConsoleEnabled·GuiConsoleVisible = 1)."
                    : "이미 모든 콘솔 및 GUI 창 설정이 켜져 있습니다.";
            }
        }
        catch (Exception ex)
        {
            if (!_closed) ActionLog.Text = $"콘솔 설정 변경 실패: {ex.Message}";
        }
        finally
        {
            if (!_closed) SetBusy(false);
        }
    }

    private void OnOpenInstallDirClick(object? sender, RoutedEventArgs e) => Open(SelectedGame?.InstallDir);
    private void OnOpenExeDirClick(object? sender, RoutedEventArgs e) => Open(SelectedGame?.ExeDir);
    private void OnOpenSettingsClick(object? sender, RoutedEventArgs e) => OpenText(SelectedGame?.Ue4ss.SettingsPath);
    private void OnOpenModsClick(object? sender, RoutedEventArgs e) => Open(SelectedGame?.Ue4ss.ModsDir);
    private void OnOpenLogClick(object? sender, RoutedEventArgs e) => OpenText(SelectedGame?.Ue4ss.LogPath);

    private void Open(string? path) => Launch(path, notepadFallback: false);

    /// <summary>.ini/.log 는 연결 프로그램이 없을 수 있어 메모장으로 한 번 더 시도한다.</summary>
    private void OpenText(string? path) => Launch(path, notepadFallback: true);

    private void Launch(string? path, bool notepadFallback)
    {
        if (string.IsNullOrEmpty(path)) return;
        try
        {
            using var _ = Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            if (notepadFallback)
            {
                try
                {
                    var psi = new ProcessStartInfo("notepad.exe") { UseShellExecute = false };
                    psi.ArgumentList.Add(path);
                    using var _ = Process.Start(psi);
                    return;
                }
                catch (Exception inner) { ex = inner; }
            }
            ActionLog.Text = "열지 못했습니다: " + ex.Message;
        }
    }
}
