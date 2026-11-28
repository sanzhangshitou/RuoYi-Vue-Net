// 参数配置仓储（对应 Java 版 SysConfigMapper / Go 版 ConfigRepo）。
namespace RuoYi.Repositories;

using RuoYi.Infrastructure;
using RuoYi.Models;

public static partial class ConfigRepository
{
    public static Task<string?> SelectConfigByKeyAsync(string key) =>
        Db.ScalarStringAsync("select config_value from sys_config where config_key = @key limit 1", new { key });

    public static Task<List<SysConfig>> SelectConfigAllAsync() =>
        Db.QueryAsync<SysConfig>("select * from sys_config order by config_id");

    public static async Task<SysConfig?> SelectConfigByIdAsync(long configId) =>
        await Db.FirstAsync<SysConfig>("select * from sys_config where config_id = @configId", new { configId });
}
