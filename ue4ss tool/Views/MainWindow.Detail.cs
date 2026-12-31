using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace ue4ss_tool;

public partial class MainWindow
{
    // ── 상세 ────────────────────────────────────────────────────

    private void OnGameSelected(object? sender, SelectionChangedEventArgs e)
    {
        if (SelectedGame is { } game) SelectMatchingPackage(game);
        ShowDetail(SelectedGame);
    }

    /// <summary>
    /// 이미 설치된 UE4SS 와 같은 배치의 패키지를 고른다. 배치가 다르면 업데이트가 막히기 때문이다.
    /// 설치가 없으면 목록 첫 항목(실험판)으로 둔다.
    /// </summary>
    private void SelectMatchingPackage(UnrealGame game)
    {
        var items = PackageCombo.Items.OfType<ComboBoxItem>().ToList();
        if (items.Count == 0) return;

        var want = game.Ue4ss.CoreLayout;
        var match = want == Ue4ssLayout.None
            ? items[0]
            : items.FirstOrDefault(i => i.Tag is Ue4ssPackage p && !p.IsDev && p.ExpectedLayout == want);
        if (match is not null) PackageCombo.SelectedItem = match;
    }

    /// <summary>받기 전에 알 수 있는 배치 충돌. 실제 판정은 받은 뒤 Preflight 가 한다.</summary>
    private static bool LayoutConflicts(UnrealGame game, Ue4ssPackage? package) =>
        package is not null &&
        package.ExpectedLayout != Ue4ssLayout.None &&
        game.Ue4ss.CoreLayout != Ue4ssLayout.None &&
        game.Ue4ss.CoreLayout != package.ExpectedLayout;

    private void OnPackageChanged(object? sender, SelectionChangedEventArgs e) => ShowDetail(SelectedGame);

    private void ShowDetail(UnrealGame? game)
    {
        if (game is null)
        {
            DetailTitle.Text = "왼쪽 목록에서 게임을 고르세요.";
            DetailPanel.IsVisible = false;
            return;
        }

        DetailPanel.IsVisible = true;
        DetailTitle.Text = game.AppId is { } id ? $"{game.DisplayName}  (AppID {id})" : game.DisplayName;

        var engine = new StringBuilder(game.EngineText);
        if (game.Version is not null) engine.Append($"  ·  출처: {game.Version.Source}");
        if (game.UsesIoStore) engine.Append("  ·  IoStore(.utoc/.ucas)");
        EngineText.Text = engine.ToString();

        ExeText.Text = game.GameExe is null
            ? "(찾지 못함)"
            : Path.GetRelativePath(game.InstallDir, game.GameExe) +
              (game.IsShippingExe || game.Generation == UnrealGeneration.UE3 ? "" : "  (Shipping 이 아님 — Development/Test 빌드일 수 있음)");
        TargetText.Text = game.ExeDir ?? "(찾지 못함)";
        SupportText.Text = Ue4ssCompatibility.Describe(game.Support);
        Ue4ssText.Text = game.Ue4ss.Describe();

        var extra = new List<string>();
        if (game.Ue4ss.OtherLoaders.Count > 0)
            extra.Add("다른 DLL 로더: " + string.Join(", ", game.Ue4ss.OtherLoaders) + " (ReShade 등. 충돌하면 하나씩 꺼 보세요)");
        if (game.AntiCheat != AntiCheat.None)
            extra.Add("안티치트: " + game.AntiCheat.ToString().Replace(", ", " + "));
        ExtraText.Text = extra.Count > 0 ? string.Join("\n", extra) : "—";

        var warnings = Warnings(game, SelectedPackage);
        WarningBox.IsVisible = warnings.Count > 0;
        WarningText.Text = string.Join("\n\n", warnings);
        PackageInfoText.Text = SelectedPackage?.Details ?? "";

        UpdateButtons(game);
    }

    /// <summary>설치 전에 알려야 할 주의 사항. 확인 창에도 같은 내용을 쓴다.</summary>
    private static List<string> Warnings(UnrealGame game, Ue4ssPackage? package)
    {
        var list = new List<string>();
        if (game.Generation == UnrealGeneration.UE3)
            list.Add("UE3 게임입니다. UE4SS 는 UE4/UE5 전용이라 설치할 수 없습니다.");
        else if (game.ExeDir is null)
            list.Add("실제 게임 exe 를 찾지 못해 설치 위치를 정할 수 없습니다. 「로컬 ZIP」 대신 직접 설치하세요.");
        else if (game.Support == Ue4ssSupport.Unsupported)
            list.Add($"UE {game.Version} 은(는) UE4SS 가 지원하지 않는 버전입니다.");

        if (game.AntiCheat != AntiCheat.None)
            list.Add($"{game.AntiCheat.ToString().Replace(", ", "·")} 안티치트가 있습니다. 온라인 모드에서 DLL 주입은 계정 제재로 이어질 수 있고, " +
                     "안티치트가 켜진 상태로는 UE4SS 가 불러와지지 않을 수 있습니다. 오프라인 전용으로만 쓰세요.");

        if (package is not null && !package.IsExperimental && game.Support == Ue4ssSupport.ExperimentalOnly)
            list.Add(game.IsShippingExe || game.Version is null
                ? $"UE {game.Version} 게임은 실험판만 지원합니다. 안정판(v3.0.x)은 UE 5.3 까지만 지원합니다."
                : "Shipping 빌드가 아니어서 실험판만 지원합니다.");
        else if (game.Support == Ue4ssSupport.Unknown && game.Generation != UnrealGeneration.UE3 && game.ExeDir is not null)
            list.Add("엔진 버전을 확인하지 못했습니다. 지원 범위가 넓은 실험판을 권장합니다.");

        if (LayoutConflicts(game, package))
            list.Add($"지금 설치된 UE4SS 는 「{Ue4ssState.LayoutName(game.Ue4ss.CoreLayout)}」이고 고른 패키지는 " +
                     $"「{Ue4ssState.LayoutName(package!.ExpectedLayout)}」라서 그대로 덮을 수 없습니다. " +
                     "이 패키지로 바꾸려면 먼저 「제거」하세요. 제거한 파일은 휴지통으로 가므로 직접 넣은 모드는 되살려 옮길 수 있습니다.");

        switch (game.Ue4ss.Layout)
        {
            case Ue4ssLayout.ForeignProxy:
                list.Add("UE4SS 가 아닌 dwmapi.dll 이 이미 있습니다. 다른 모드의 파일일 수 있어 설치를 막습니다.");
                break;
            case Ue4ssLayout.LegacyXinput:
                list.Add("구버전(v2.x) UE4SS 입니다. 새 버전으로 바꾸려면 먼저 「제거」하세요.");
                break;
            case Ue4ssLayout.Partial:
                list.Add(game.Ue4ss.Describe() + ". 다시 설치하면 빠진 파일이 채워집니다.");
                break;
        }
        return list;
    }

    private void UpdateButtons(UnrealGame game)
    {
        bool canInstall = !_busy && game.ExeDir is not null && game.Support != Ue4ssSupport.Unsupported &&
                          game.Ue4ss.Layout != Ue4ssLayout.ForeignProxy;
        InstallButton.IsEnabled = canInstall && SelectedPackage is not null && !LayoutConflicts(game, SelectedPackage);
        InstallButton.Content = game.Ue4ss.Layout is Ue4ssLayout.None ? "설치" : "업데이트 (다시 설치)";
        InstallLocalButton.IsEnabled = canInstall;

        ToggleButton.IsEnabled = !_busy && game.Ue4ss.IsInstalled;
        ToggleButton.Content = game.Ue4ss.IsDisabled ? "켜기" : "끄기";
        UninstallButton.IsEnabled = !_busy && game.Ue4ss.Layout is not (Ue4ssLayout.None or Ue4ssLayout.ForeignProxy);

        bool hasSettings = game.Ue4ss.WorkingDir is not null && File.Exists(game.Ue4ss.SettingsPath);
        EnableConsoleButton.IsEnabled = !_busy && hasSettings;
        EnableConsoleButton.Content = game.Ue4ss.IsConsoleEnabled ? "콘솔 끄기" : "콘솔 켜기";

        OpenExeDirButton.IsEnabled = game.ExeDir is not null;
        OpenSettingsButton.IsEnabled = hasSettings;
        OpenModsButton.IsEnabled = game.Ue4ss.WorkingDir is not null && Directory.Exists(game.Ue4ss.ModsDir);
        OpenLogButton.IsEnabled = game.Ue4ss.WorkingDir is not null && File.Exists(game.Ue4ss.LogPath);
    }

    private async Task RefreshAsync(UnrealGame game)
    {
        var exeDir = game.ExeDir;
        if (exeDir is null) return;
        var detected = await Task.Run(() => Ue4ssDetector.Detect(exeDir));
        if (_closed) return;
        game.Ue4ss = detected;
        // 제거한 뒤에는 다시 기본(실험판)으로 돌려 둔다. 안정판→실험판으로 옮길 때 바로 설치할 수 있다.
        if (game.Ue4ss.CoreLayout == Ue4ssLayout.None && SelectedGame == game) SelectMatchingPackage(game);
        if (_last is not null) SummaryText.Text = BuildSummary(_last);
        if (SelectedGame == game) ShowDetail(game);
    }

    /// <summary>게임이 실행 중이면 안내 창을 띄우고 true. 파일을 건드리는 작업 앞에서 쓴다.</summary>
    private async Task<bool> IsGameRunningAsync(UnrealGame game)
    {
        if (!await Task.Run(() => GameProcess.IsRunning(game.GameExe))) return false;
        await ConfirmDialog.ShowAsync(this, "게임 실행 중", "게임이 실행 중입니다. 종료한 뒤 다시 시도하세요.");
        return true;
    }

    private void SetBusy(bool busy)
    {
        _busy = busy;
        ScanButton.IsEnabled = !busy;
        if (SelectedGame is { } g) UpdateButtons(g);
    }

    // ── 패키지 목록 ─────────────────────────────────────────────

    private async void OnRefreshPackagesClick(object? sender, RoutedEventArgs e)
    {
        if (_closed) return;
        try
        {
            await LoadPackagesAsync(_windowCts.Token);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            if (!_closed) ActionLog.Text = "패키지 목록 새로고침 실패: " + ex.Message;
        }
    }

    private async Task LoadPackagesAsync(CancellationToken ct = default)
    {
        var loadVersion = ++_packageLoadVersion;
        PackageCombo.Items.Clear();
        PackageCombo.PlaceholderText = "(릴리스 목록을 불러오는 중…)";
        List<Ue4ssPackage> packages;
        string? note = null;
        try
        {
            packages = await Ue4ssReleases.FetchAsync(ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            return;
        }
        catch (Exception ex)
        {
            var reason = ex is OperationCanceledException ? "요청 시간 초과" : ex.Message;
            packages = Ue4ssReleases.FromCache();
            note = packages.Count > 0
                ? $"GitHub 에 연결하지 못해 전에 받아 둔 패키지만 보여 줍니다. ({reason})"
                : $"UE4SS 릴리스 목록을 가져오지 못했습니다. 「새로고침」하거나 「로컬 ZIP으로 설치」를 쓰세요. ({reason})";
        }

        if (_closed || ct.IsCancellationRequested || loadVersion != _packageLoadVersion) return;

        PackageCombo.Items.Clear();
        foreach (var p in packages)
            PackageCombo.Items.Add(new ComboBoxItem { Content = p.Label, Tag = p });
        PackageCombo.PlaceholderText = packages.Count > 0 ? "" : "(패키지 없음)";
        if (packages.Count > 0) PackageCombo.SelectedIndex = 0;   // 실험판 기본. 지원 범위가 가장 넓다.
        if (SelectedGame is { } game) SelectMatchingPackage(game);

        if (note is not null) ActionLog.Text = note;
        ShowDetail(SelectedGame);
    }
}
