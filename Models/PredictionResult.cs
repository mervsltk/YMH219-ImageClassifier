namespace ImageClassifier.Models;

/// <summary>Arayüzde gösterilecek, yorumlanmış tahmin sonucu.</summary>
public class PredictionResult
{
    public string FilePath { get; init; } = string.Empty;
    public string Label { get; init; } = string.Empty;
    public float Confidence { get; init; }
    public IReadOnlyList<(string Label, float Score)> AllScores { get; init; }
        = Array.Empty<(string, float)>();
}
