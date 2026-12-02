using System.Text.Json;

namespace Guardian.Core;

// 保存测速和实际连接结果，排序优先考虑平滑成功率。
public sealed class NodeHistory(string? path = null)
{
    public sealed class Sample
    {
        public double Success { get; set; }
        public double Failure { get; set; }
    }
    private Dictionary<string, Sample> samples = Load(path);
    private static Dictionary<string, Sample> Load(string? path)
    {
        try { return path != null && File.Exists(path) ? JsonSerializer.Deserialize<Dictionary<string, Sample>>(File.ReadAllText(path)) ?? new() : new(); }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException) { return new(); }
    }
    public void Record(string name, bool success)
    {
        if (!samples.TryGetValue(name, out var sample)) samples[name] = sample = new();
        sample.Success = sample.Success * 0.98 + (success ? 1 : 0);
        sample.Failure = sample.Failure * 0.98 + (success ? 0 : 1);
    }
    public double Probability(string name) => samples.TryGetValue(name, out var sample)
        ? (sample.Success + 1) / (sample.Success + sample.Failure + 2) : 0.5;
    public string Label(string name) => samples.TryGetValue(name, out var sample) && sample.Success + sample.Failure >= 3
        ? $"可用率 {Probability(name):P0}" : "样本不足";
    public void Save()
    {
        if (path == null) return;
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path + ".tmp", JsonSerializer.Serialize(samples));
        File.Move(path + ".tmp", path, true);
    }
}
