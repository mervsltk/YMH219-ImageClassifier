namespace ImageClassifier.Models;

/// <summary>Modelin ürettiği ham çıktı.</summary>
public class ModelOutput
{
    public string PredictedLabel { get; set; } = string.Empty;
    public float[] Score { get; set; } = Array.Empty<float>();
}
