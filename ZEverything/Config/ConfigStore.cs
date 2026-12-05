using System.Text.Json;

namespace ZEverything.Config;

public sealed class AppConfig
{
    public bool TakeoverEnabled { get; set; }
    public int MaxResults { get; set; } = 1000;
    public string LastQuery { get; set; } = string.Empty;
    public double WindowWidth { get; set; } = 940;
    public double WindowHeight { get; set; } = 620;
}

/// <summary>配置只放在程序自身目录，读取失败静默回退到默认值。</summary>
public sealed class ConfigStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    private readonly string _path;

    public ConfigStore(string? directory = null)
    {
        _path = System.IO.Path.Combine(directory ?? AppContext.BaseDirectory, "zeverything_config.json");
    }

    public string Path => _path;

    public AppConfig Load()
    {
        try
        {
            if (!File.Exists(_path))
            {
                return new AppConfig();
            }

            return JsonSerializer.Deserialize<AppConfig>(File.ReadAllText(_path), JsonOptions)
                   ?? new AppConfig();
        }
        catch (Exception)
        {
            return new AppConfig();
        }
    }

    public void Save(AppConfig config)
    {
        try
        {
            File.WriteAllText(_path, JsonSerializer.Serialize(config, JsonOptions));
        }
        catch (Exception)
        {
            // 配置写入失败不应影响搜索主流程。
        }
    }
}
