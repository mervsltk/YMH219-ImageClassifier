using ImageClassifier.Models;
using Microsoft.ML;
using Microsoft.ML.Data;

namespace ImageClassifier.Services;

/// <summary>Eğitilmiş modeli yükler ve tahmin üretir.</summary>
public class ImageClassifierService : IDisposable
{
    private readonly MLContext _mlContext = new(seed: 1);
    private PredictionEngine<ModelInput, ModelOutput>? _engine;
    private string[] _labels = Array.Empty<string>();

    public bool IsModelLoaded => _engine != null;

    public void LoadModel(string modelPath)
    {
        if (!File.Exists(modelPath))
            throw new FileNotFoundException("Model dosyası bulunamadı. Önce modeli eğitin.", modelPath);

        try
        {
            ITransformer model = _mlContext.Model.Load(modelPath, out _);
            _engine?.Dispose();
            _engine = _mlContext.Model.CreatePredictionEngine<ModelInput, ModelOutput>(model);

            var slotNames = default(VBuffer<ReadOnlyMemory<char>>);
            _engine.OutputSchema["Score"].GetSlotNames(ref slotNames);
            _labels = slotNames.DenseValues().Select(x => x.ToString()).ToArray();
        }
        catch (Exception ex) when (ex is not FileNotFoundException)
        {
            _engine = null;
            throw new InvalidOperationException("Model yüklenemedi: " + ex.Message, ex);
        }
    }

    public PredictionResult Predict(string imagePath)
    {
        if (_engine == null)
            throw new InvalidOperationException("Model yüklenmedi.");
        if (!File.Exists(imagePath))
            throw new FileNotFoundException("Görüntü dosyası bulunamadı.", imagePath);

        byte[] bytes;
        try { bytes = File.ReadAllBytes(imagePath); }
        catch (Exception ex) { throw new IOException("Görüntü okunamadı: " + ex.Message, ex); }

        ModelOutput output = _engine.Predict(new ModelInput { Image = bytes });

        var all = output.Score
            .Select((s, i) => (Label: i < _labels.Length ? _labels[i] : $"Sınıf {i}", Score: s))
            .OrderByDescending(x => x.Score)
            .ToList();

        return new PredictionResult
        {
            FilePath = imagePath,
            Label = output.PredictedLabel,
            Confidence = output.Score.Length > 0 ? output.Score.Max() : 0f,
            AllScores = all
        };
    }

    public void Dispose() => _engine?.Dispose();
}
