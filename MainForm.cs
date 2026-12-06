using System.Text;
using ImageClassifier.Models;
using ImageClassifier.Services;

namespace ImageClassifier;

public class MainForm : Form
{
    private readonly ImageClassifierService _classifier = new();
    private readonly ModelTrainer _trainer = new();
    private List<PredictionResult> _lastBatch = new();

    private readonly PictureBox _picture = new()
    {
        SizeMode = PictureBoxSizeMode.Zoom,
        BorderStyle = BorderStyle.FixedSingle,
        Dock = DockStyle.Fill
    };
    private readonly Label _resultLabel = new()
    {
        Text = "Tahmin: -",
        Font = new Font("Segoe UI", 14, FontStyle.Bold),
        AutoSize = true
    };
    private readonly ProgressBar _confidenceBar = new() { Minimum = 0, Maximum = 100, Width = 300 };
    private readonly ListBox _scoreList = new() { Dock = DockStyle.Fill };
    private readonly TextBox _log = new()
    {
        Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Fill
    };
    private readonly Button _btnTrain = new() { Text = "Modeli Eğit...", AutoSize = true };
    private readonly Button _btnLoad = new() { Text = "Model Yükle...", AutoSize = true };
    private readonly Button _btnPick = new() { Text = "Görüntü Seç...", AutoSize = true };
    private readonly Button _btnBatch = new() { Text = "Klasörü Toplu Tahmin Et...", AutoSize = true };
    private readonly Button _btnSave = new() { Text = "Sonuçları CSV Kaydet", AutoSize = true, Enabled = false };

    public MainForm()
    {
        Text = "ML.NET Görüntü Sınıflandırıcı";
        Width = 950; Height = 650;
        StartPosition = FormStartPosition.CenterScreen;

        var buttons = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(6) };
        buttons.Controls.AddRange(new Control[] { _btnTrain, _btnLoad, _btnPick, _btnBatch, _btnSave });

        var right = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5, Padding = new Padding(8) };
        right.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        right.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        right.RowStyles.Add(new RowStyle(SizeType.Percent, 40));
        right.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        right.RowStyles.Add(new RowStyle(SizeType.Percent, 60));
        right.Controls.Add(_resultLabel, 0, 0);
        right.Controls.Add(_confidenceBar, 0, 1);
        right.Controls.Add(_scoreList, 0, 2);
        right.Controls.Add(new Label { Text = "Günlük:", AutoSize = true }, 0, 3);
        right.Controls.Add(_log, 0, 4);

        var split = new SplitContainer { Dock = DockStyle.Fill, SplitterDistance = 480 };
        split.Panel1.Controls.Add(_picture);
        split.Panel2.Controls.Add(right);

        Controls.Add(split);
        Controls.Add(buttons);

        _btnTrain.Click += OnTrainClick;
        _btnLoad.Click += OnLoadClick;
        _btnPick.Click += OnPickClick;
        _btnBatch.Click += OnBatchClick;
        _btnSave.Click += OnSaveClick;
        FormClosed += (_, _) => _classifier.Dispose();

        TryAutoLoadModel();
    }

    private void TryAutoLoadModel()
    {
        if (!File.Exists(ModelTrainer.DefaultModelPath))
        {
            Log("Kayıtlı model yok. 'Modeli Eğit...' ile veri seti klasörünü seçin.");
            return;
        }
        LoadModelSafe(ModelTrainer.DefaultModelPath);
    }

    private void LoadModelSafe(string path)
    {
        try
        {
            _classifier.LoadModel(path);
            Log("Model yüklendi: " + path);
        }
        catch (Exception ex)
        {
            ShowError(ex.Message);
        }
    }

    private async void OnTrainClick(object? sender, EventArgs e)
    {
        using var dlg = new FolderBrowserDialog
        {
            Description = "Her kategorinin ayrı alt klasörde olduğu veri seti klasörünü seçin"
        };
        if (dlg.ShowDialog() != DialogResult.OK) return;

        SetBusy(true);
        var progress = new Progress<string>(Log);
        try
        {
            await Task.Run(() => _trainer.Train(dlg.SelectedPath, ModelTrainer.DefaultModelPath, progress));
            LoadModelSafe(ModelTrainer.DefaultModelPath);
        }
        catch (Exception ex)
        {
            ShowError("Eğitim hatası: " + ex.Message);
        }
        finally
        {
            SetBusy(false);
        }
    }

    private void OnLoadClick(object? sender, EventArgs e)
    {
        using var dlg = new OpenFileDialog { Filter = "ML.NET model (*.zip)|*.zip" };
        if (dlg.ShowDialog() == DialogResult.OK) LoadModelSafe(dlg.FileName);
    }

    private void OnPickClick(object? sender, EventArgs e)
    {
        if (!_classifier.IsModelLoaded) { ShowError("Önce bir model eğitin veya yükleyin."); return; }

        using var dlg = new OpenFileDialog { Filter = "Görüntüler|*.jpg;*.jpeg;*.png" };
        if (dlg.ShowDialog() != DialogResult.OK) return;

        try
        {
            ShowImage(dlg.FileName);
            var result = _classifier.Predict(dlg.FileName);
            ShowResult(result);
        }
        catch (Exception ex)
        {
            ShowError(ex.Message);
        }
    }

    private async void OnBatchClick(object? sender, EventArgs e)
    {
        if (!_classifier.IsModelLoaded) { ShowError("Önce bir model eğitin veya yükleyin."); return; }

        using var dlg = new FolderBrowserDialog { Description = "Görüntülerin bulunduğu klasörü seçin" };
        if (dlg.ShowDialog() != DialogResult.OK) return;

        var files = Directory.GetFiles(dlg.SelectedPath)
            .Where(f => new[] { ".jpg", ".jpeg", ".png" }.Contains(Path.GetExtension(f).ToLowerInvariant()))
            .ToList();
        if (files.Count == 0) { ShowError("Klasörde görüntü bulunamadı."); return; }

        SetBusy(true);
        _lastBatch = new List<PredictionResult>();
        try
        {
            await Task.Run(() =>
            {
                foreach (var f in files)
                {
                    try { _lastBatch.Add(_classifier.Predict(f)); }
                    catch (Exception ex) { BeginInvoke(() => Log($"Atlandı ({Path.GetFileName(f)}): {ex.Message}")); }
                }
            });
            Log($"Toplu tahmin bitti: {_lastBatch.Count}/{files.Count} görüntü.");
            _scoreList.Items.Clear();
            foreach (var r in _lastBatch)
                _scoreList.Items.Add($"{Path.GetFileName(r.FilePath)} → {r.Label} ({r.Confidence:P1})");
            _btnSave.Enabled = _lastBatch.Count > 0;
        }
        finally
        {
            SetBusy(false);
        }
    }

    private void OnSaveClick(object? sender, EventArgs e)
    {
        using var dlg = new SaveFileDialog { Filter = "CSV|*.csv", FileName = "tahminler.csv" };
        if (dlg.ShowDialog() != DialogResult.OK) return;
        try
        {
            var sb = new StringBuilder("Dosya,Tahmin,Guven\n");
            foreach (var r in _lastBatch)
                sb.AppendLine($"\"{Path.GetFileName(r.FilePath)}\",{r.Label},{r.Confidence:F4}");
            File.WriteAllText(dlg.FileName, sb.ToString(), Encoding.UTF8);
            Log("Kaydedildi: " + dlg.FileName);
        }
        catch (Exception ex)
        {
            ShowError("Kaydedilemedi: " + ex.Message);
        }
    }

    private void ShowImage(string path)
    {
        // Dosyayı kilitlememek için bellekten yükle
        using var fs = new FileStream(path, FileMode.Open, FileAccess.Read);
        using var img = Image.FromStream(fs);
        _picture.Image?.Dispose();
        _picture.Image = new Bitmap(img);
    }

    private void ShowResult(PredictionResult r)
    {
        _resultLabel.Text = $"Tahmin: {r.Label}  ({r.Confidence:P1})";
        _confidenceBar.Value = Math.Clamp((int)(r.Confidence * 100), 0, 100);
        _scoreList.Items.Clear();
        foreach (var (label, score) in r.AllScores)
            _scoreList.Items.Add($"{label}: {score:P2}");
    }

    private void SetBusy(bool busy)
    {
        UseWaitCursor = busy;
        foreach (var b in new[] { _btnTrain, _btnLoad, _btnPick, _btnBatch }) b.Enabled = !busy;
    }

    private void Log(string message) =>
        _log.AppendText($"[{DateTime.Now:HH:mm:ss}] {message}{Environment.NewLine}");

    private void ShowError(string message)
    {
        Log("HATA: " + message);
        MessageBox.Show(message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
    }
}
