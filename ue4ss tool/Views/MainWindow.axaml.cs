using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Avalonia.Threading;

namespace ue4ss_tool;

public partial class MainWindow : Window
{
    private ObservableCollection<UnrealGame> _view = new();
    private readonly CancellationTokenSource _windowCts = new();
    private bool _closed;
    private int _packageLoadVersion;
    private ScanResult? _last;
    private bool _busy;
    private bool _isPickerOpen;
    private bool _isAutoDetecting;

    public MainWindow()
    {
        InitializeComponent();
        GameList.ItemsSource = _view;
        Opened += OnOpenedAsync;
        Closed += (_, _) =>
        {
            _closed = true;
            _windowCts.Cancel();
            _windowCts.Dispose();
        };
    }

    private async void OnOpenedAsync(object? sender, EventArgs e)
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
            if (!_closed) ActionLog.Text = "패키지 목록 초기화 실패: " + ex.Message;
        }
    }

    /// <summary>선택된 보기. 값은 ComboBoxItem 의 Tag 에서 읽는다.</summary>
    private GameView SelectedView =>
        (FilterCombo.SelectedItem as ComboBoxItem)?.Tag is GameView v ? v : GameView.AllUnreal;

    private UnrealGame? SelectedGame => GameList.SelectedItem as UnrealGame;

    private Ue4ssPackage? SelectedPackage => (PackageCombo.SelectedItem as ComboBoxItem)?.Tag as Ue4ssPackage;

    // ── 스캔 ────────────────────────────────────────────────────

    private async void OnScanClick(object? sender, RoutedEventArgs e)
    {
        if (_busy || _closed) return;
        _busy = true;
        ScanButton.IsEnabled = false;
        Spinner.IsVisible = true;
        SummaryText.Text = "스캔 중...";
        StatusText.Text = "";
        _view.Clear();

        // 입력된 폴더가 있으면 그것들(세미콜론 등으로 구분), 없으면 자동 감지.
        var typed = RootBox.Text?.Trim();
        List<string>? roots = null;
        if (!string.IsNullOrEmpty(typed))
        {
            roots = typed.Split(new[] { ';', ',', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                         .Where(Directory.Exists)
                         .Distinct(StringComparer.OrdinalIgnoreCase)
                         .ToList();
            if (roots.Count == 0) roots = null;
        }

        try
        {
            if (_closed) return;
            var ct = _windowCts.Token;
            var watch = Stopwatch.StartNew();
            // 폴더마다 화면 갱신을 예약하면 수백 건이 쌓인다. 화면이 아직 못 가져간 문구는 새 문구로 갈아 끼운다.
            string? pending = null;
            var result = await Task.Run(() => UnrealScanner.Scan(roots, msg =>
            {
                if (ct.IsCancellationRequested || Interlocked.Exchange(ref pending, msg) is not null) return;
                Dispatcher.UIThread.Post(() =>
                {
                    var latest = Interlocked.Exchange(ref pending, null);
                    if (!_closed && latest is not null) StatusText.Text = latest;
                });
            }));
            if (_closed) return;
            _last = result;
            ApplyFilter();

            if (result.Roots.Count == 0)
            {
                SummaryText.Text = "스캔할 폴더를 찾지 못했습니다.";
                StatusText.Text = "스캔 폴더에 steamapps\\common 또는 게임 폴더 경로를 지정해 보세요.";
            }
            else
            {
                SummaryText.Text = BuildSummary(result);
                StatusText.Text = BuildStatus(result, watch.Elapsed);
            }
        }
        catch (Exception ex)
        {
            if (!_closed)
            {
                SummaryText.Text = "스캔 중 오류가 발생했습니다.";
                StatusText.Text = ex.Message;
            }
        }
        finally
        {
            _busy = false;
            if (!_closed)
            {
                Spinner.IsVisible = false;
                ScanButton.IsEnabled = true;
            }
        }
    }

    private static string BuildSummary(ScanResult result) =>
        $"언리얼 게임 {result.Games.Count}개 — " +
        $"UE5 {result.CountOf(UnrealGeneration.UE5)} · " +
        $"UE4 {result.CountOf(UnrealGeneration.UE4)} · " +
        $"버전 미확인 {result.CountOf(UnrealGeneration.Unknown)} · " +
        $"UE3 {result.CountOf(UnrealGeneration.UE3)} · " +
        $"UE4SS 설치됨 {result.InstalledCount}";

    private static string BuildStatus(ScanResult result, TimeSpan elapsed)
    {
        var parts = new List<string>
        {
            $"폴더 {result.ScannedFolderCount}개 검사 ({elapsed.TotalSeconds:0.0}초)",
            "스캔 폴더: " + string.Join("  |  ", result.Roots),
        };
        if (result.Warnings.Count > 0)
            parts.Add($"⚠ 읽지 못한 항목 {result.Warnings.Count}개 — 결과가 일부 누락될 수 있습니다");
        return string.Join("   ·   ", parts);
    }

    private void OnFilterChanged(object? sender, SelectionChangedEventArgs e) => ApplyFilter();

    private void ApplyFilter()
    {
        if (_last is null) return;
        var keep = SelectedGame;
        _view = new ObservableCollection<UnrealGame>(UnrealScanner.Filter(_last, SelectedView));
        GameList.ItemsSource = _view;
        if (keep is not null && _view.Contains(keep)) GameList.SelectedItem = keep;
    }

    private async void OnBrowseClick(object? sender, RoutedEventArgs e)
    {
        if (_closed || _isPickerOpen) return;
        _isPickerOpen = true;
        // async void 이므로 예외가 새어 나가면 프로세스가 죽는다. 반드시 여기서 잡는다.
        try
        {
            var folders = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
            {
                Title = "steamapps\\common 폴더 또는 게임 폴더 선택",
                AllowMultiple = false,
            });
            if (_closed) return;
            var path = folders.FirstOrDefault()?.TryGetLocalPath();
            if (!string.IsNullOrEmpty(path)) RootBox.Text = path;
        }
        catch (Exception ex)
        {
            if (!_closed) StatusText.Text = "폴더 선택 실패: " + ex.Message;
        }
        finally
        {
            _isPickerOpen = false;
        }
    }

    private async void OnAddFolderClick(object? sender, RoutedEventArgs e)
    {
        if (_closed || _isPickerOpen) return;
        _isPickerOpen = true;
        try
        {
            var folders = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
            {
                Title = "추가할 폴더(라이브러리 또는 게임 폴더) 선택",
                AllowMultiple = true,
            });
            if (_closed) return;
            var paths = folders.Select(f => f.TryGetLocalPath()).OfType<string>().ToList();
            if (paths.Count == 0) return;

            var existing = (RootBox.Text ?? "")
                .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .ToList();
            foreach (var p in paths)
            {
                if (!existing.Contains(p, StringComparer.OrdinalIgnoreCase)) existing.Add(p);
            }
            RootBox.Text = string.Join("; ", existing);
        }
        catch (Exception ex)
        {
            if (!_closed) StatusText.Text = "폴더 추가 실패: " + ex.Message;
        }
        finally
        {
            _isPickerOpen = false;
        }
    }

    private async void OnAutoClick(object? sender, RoutedEventArgs e)
    {
        if (_closed || _isAutoDetecting) return;
        _isAutoDetecting = true;
        RootBox.Text = "";
        StatusText.Text = "Steam 라이브러리를 찾는 중...";
        try
        {
            var found = await Task.Run(UnrealScanner.FindCommonFolders);
            if (_closed) return;
            StatusText.Text = found.Count > 0
                ? "자동 감지된 폴더: " + string.Join("  |  ", found)
                : "자동 감지 실패 — 폴더를 직접 지정하세요.";
        }
        catch (Exception ex)
        {
            if (!_closed) StatusText.Text = "자동 감지 실패: " + ex.Message;
        }
        finally
        {
            _isAutoDetecting = false;
        }
    }
}
