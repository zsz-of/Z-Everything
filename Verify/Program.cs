using ZEverything.Config;
using ZEverything.Repos;
using ZEverything.Services;

var failures = new List<string>();

void Check(string name, bool condition, string? detail = null)
{
    Console.WriteLine($"{(condition ? "PASS" : "FAIL")}  {name}{(detail is null ? "" : $" — {detail}")}");
    if (!condition)
    {
        failures.Add(name);
    }
}

// 1. 协议 URL 解析
var q1 = SearchUrlParser.Parse("search:query=microsoft&");
Check("解析 query", q1.Text == "microsoft", q1.Text);

var q2 = SearchUrlParser.Parse(@"search:query=seattle&crumb=location:C%3A%5CMyFolder");
Check("解析 crumb=location", q2.ScopePath == @"C:\MyFolder", q2.ScopePath);
Check("拼接 Everything 查询", q2.ToEverythingQuery() == @"seattle path:""C:\MyFolder""", q2.ToEverythingQuery());

var q3 = SearchUrlParser.Parse("search-ms:query=a%20b&crumb=folder:D%3A%5CPics&displayname=Test");
Check("解析 URL 编码与 displayname", q3.Text == "a b" && q3.ScopePath == @"D:\Pics" && q3.DisplayName == "Test");

var q4 = SearchUrlParser.Parse("search:");
Check("空协议 URL", q4.Text.Length == 0 && q4.ScopePath is null);

// 2. 配置读写与损坏回退
var dir = Path.Combine(Path.GetTempPath(), "z-everything_verify_" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(dir);
var store = new ConfigStore(dir);
var config = store.Load();
config.MaxResults = 321;
config.LastQuery = "ext:jpg";
store.Save(config);
var reloaded = new ConfigStore(dir).Load();
Check("配置读写", reloaded.MaxResults == 321 && reloaded.LastQuery == "ext:jpg");
File.WriteAllText(store.Path, "{ broken json");
Check("配置损坏回退默认值", new ConfigStore(dir).Load().MaxResults == 0);

// 3. Everything SDK
var sdk = new EverythingSdk();
Check("SDK 可用", sdk.IsAvailable, sdk.Version);
Check("数据库已加载", sdk.DatabaseLoaded);
try
{
    var results = sdk.Query("ext:exe", 5);
    Check("SDK 查询返回非空路径", results.Count > 0 && results.All(r => !string.IsNullOrWhiteSpace(r.FullPath)), $"{results.Count} 条");

    var folders = sdk.Query("Windows", 200);
    Check("文件夹结果可显示", folders.Any(r => r.IsFolder), $"文件夹 {folders.Count(r => r.IsFolder)} 条 / 共 {folders.Count} 条");
    Check("默认结果数无上限", new ConfigStore(dir).Load().MaxResults == 0);
}
catch (Exception ex)
{
    Check("SDK 查询异常", false, ex.ToString());
}

// 4. WSearch 状态读取
var index = new IndexServiceManager().GetState();
Check("WSearch 状态可读", index.StartState != ZEverything.Models.IndexStartState.Unknown, $"{index.StartState} / {index.RunState}");

// 5. 接管状态（只读）
var protocol = new SearchProtocolStore(Environment.ProcessPath ?? "Z-Everything.exe");
Check("初始未接管", !protocol.IsTakenOver());

// 6. 可选的注册表接管往返测试（会改 HKCU，随后还原）
if (args.Contains("--reg"))
{
    protocol.TakeOver();
    Check("接管后协议指向本程序", protocol.IsTakenOver());
    var takeover = new TakeoverService(new ConfigStore(dir), protocol, new IndexServiceManager());
    Check("接管状态互斥", !takeover.CanEnableIndex);
    protocol.Restore();
    Check("还原后未接管", !protocol.IsTakenOver());
}

Console.WriteLine();
Console.WriteLine(failures.Count == 0 ? "ALL PASS" : $"FAILED: {string.Join(", ", failures)}");
return failures.Count == 0 ? 0 : 1;
