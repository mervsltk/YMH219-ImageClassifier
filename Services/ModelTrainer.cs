using ImageClassifier.Models;
using Microsoft.ML;
using Microsoft.ML.Vision;

namespace ImageClassifier.Services;

/// <summary>
/// Klasör yapısı: veriSeti/kategoriAdi/*.jpg biçimindeki veri setiyle
/// transfer öğrenme (ResNet V2 50) kullanarak model eğitir ve model.zip olarak kaydeder.
/// </summary>
public class ModelTrainer
{
    private static readonly string[] Extensions = { ".jpg", ".jpeg", ".png" };

    public static string DefaultModelPath =>
        Path.Combine(AppContext.BaseDirectory, "model.zip");

    public void Train(string datasetDir, string modelPath, IProgress<string>? progress = null)
    {
        if (!Directory.Exists(datasetDir))
            throw new DirectoryNotFoundException($"Veri seti klasörü bulunamadı: {datasetDir}");

        var items = LoadImages(datasetDir).ToList();
        var categories = items.Select(i => i.Label).Distinct().ToList();
        if (categories.Count < 2)
            throw new InvalidOperationException("En az iki kategori (alt klasör) gerekli.");

        progress?.Report($"{items.Count} görüntü, {categories.Count} kategori bulundu: {string.Join(", ", categories)}");

        var mlContext = new MLContext(seed: 1);
        IDataView data = mlContext.Data.LoadFromEnumerable(items);
        IDataView shuffled = mlContext.Data.ShuffleRows(data);

        var preprocess = mlContext.Transforms.Conversion
            .MapValueToKey("LabelAsKey", "Label")
            .Append(mlContext.Transforms.LoadRawImageBytes(
                outputColumnName: "Image",
                imageFolder: datasetDir,
                inputColumnName: "ImagePath"));

        IDataView processed = preprocess.Fit(shuffled).Transform(shuffled);

        var split = mlContext.Data.TrainTestSplit(processed, testFraction: 0.2, seed: 1);
        IDataView trainSet = split.TrainSet;
        IDataView testSet = split.TestSet;

        var options = new ImageClassificationTrainer.Options
        {
            FeatureColumnName = "Image",
            LabelColumnName = "LabelAsKey",
            ValidationSet = testSet,
            Arch = ImageClassificationTrainer.Architecture.ResnetV250,
            Epoch = 10,
            BatchSize = 10,
            LearningRate = 0.01f,
            MetricsCallback = m => progress?.Report(m.ToString()),
            TestOnTrainSet = false,
            ReuseTrainSetBottleneckCachedValues = true,
            ReuseValidationSetBottleneckCachedValues = true
        };

        var pipeline = mlContext.MulticlassClassification.Trainers
            .ImageClassification(options)
            .Append(mlContext.Transforms.Conversion.MapKeyToValue("PredictedLabel"));

        progress?.Report("Eğitim başladı (CPU'da birkaç dakika sürebilir)...");
        ITransformer model = pipeline.Fit(trainSet);

        // Doğruluk değerlendirmesi
        var predictions = model.Transform(testSet);
        var metrics = mlContext.MulticlassClassification.Evaluate(predictions, labelColumnName: "LabelAsKey");
        progress?.Report($"Test doğruluğu (MicroAccuracy): {metrics.MicroAccuracy:P2}");

        mlContext.Model.Save(model, trainSet.Schema, modelPath);
        progress?.Report($"Model kaydedildi: {modelPath}");
    }

    private static IEnumerable<ModelInput> LoadImages(string datasetDir)
    {
        foreach (var dir in Directory.GetDirectories(datasetDir))
        {
            string label = Path.GetFileName(dir);
            foreach (var file in Directory.GetFiles(dir))
            {
                if (!Extensions.Contains(Path.GetExtension(file).ToLowerInvariant())) continue;
                yield return new ModelInput
                {
                    // ImagePath, imageFolder'a göre göreli olmalı
                    ImagePath = Path.GetRelativePath(datasetDir, file),
                    Label = label
                };
            }
        }
    }
}
