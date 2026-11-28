// 参数配置仓储（对应 Go 版 config_repository.go / Java 版 SysConfigMapper 的增删改查）。
namespace RuoYi.Repositories;

using Dapper;
using RuoYi.Infrastructure;
using RuoYi.Models;

public static partial class ConfigRepository
{
    /// <summary>查询参数列表（含模糊条件与创建时间范围）。</summary>
    public static async Task<List<SysConfig>> SelectConfigListAsync(SysConfig q, string? beginTime, string? endTime)
    {
        var sql = "select * from sys_config where 1=1";
        if (!string.IsNullOrEmpty(q.ConfigName)) sql += " and config_name like concat('%', @configName, '%')";
        if (!string.IsNullOrEmpty(q.ConfigType)) sql += " and config_type = @configType";
        if (!string.IsNullOrEmpty(q.ConfigKey)) sql += " and config_key like concat('%', @configKey, '%')";
        if (!string.IsNullOrEmpty(beginTime)) sql += " and date_format(create_time,'%Y%m%d') >= date_format(@beginTime,'%Y%m%d')";
        if (!string.IsNullOrEmpty(endTime)) sql += " and date_format(create_time,'%Y%m%d') <= date_format(@endTime,'%Y%m%d')";
        sql += " order by config_id";
        return await Db.QueryAsync<SysConfig>(sql,
            new { q.ConfigName, q.ConfigType, q.ConfigKey, beginTime, endTime });
    }

    /// <summary>新增参数配置。</summary>
    public static async Task<int> InsertConfigAsync(SysConfig c)
    {
        var rows = await Db.ExecuteAsync("""
            insert into sys_config
                (config_name, config_key, config_value, config_type, create_by, create_time, update_by, update_time, remark)
            values
                (@ConfigName, @ConfigKey, @ConfigValue, @ConfigType, @CreateBy, @CreateTime, @UpdateBy, @UpdateTime, @Remark)
            """, new
        {
            c.ConfigName,
            c.ConfigKey,
            c.ConfigValue,
            c.ConfigType,
            c.CreateBy,
            c.CreateTime,
            c.UpdateBy,
            c.UpdateTime,
            c.Remark
        });
        if (rows > 0) c.ConfigId = await Db.ScalarLongAsync("select last_insert_id()");
        return rows;
    }

    /// <summary>修改参数配置（对应 updateConfig，动态列 + update_time=sysdate()）。</summary>
    public static async Task<int> UpdateConfigAsync(SysConfig c)
    {
        var sets = new List<string>();
        var p = new DynamicParameters();
        p.Add("configId", c.ConfigId);
        if (!string.IsNullOrEmpty(c.ConfigName))
        {
            sets.Add("config_name = @configName");
            p.Add("configName", c.ConfigName);
        }
        if (!string.IsNullOrEmpty(c.ConfigKey))
        {
            sets.Add("config_key = @configKey");
            p.Add("configKey", c.ConfigKey);
        }
        if (!string.IsNullOrEmpty(c.ConfigValue))
        {
            sets.Add("config_value = @configValue");
            p.Add("configValue", c.ConfigValue);
        }
        if (!string.IsNullOrEmpty(c.ConfigType))
        {
            sets.Add("config_type = @configType");
            p.Add("configType", c.ConfigType);
        }
        if (!string.IsNullOrEmpty(c.UpdateBy))
        {
            sets.Add("update_by = @updateBy");
            p.Add("updateBy", c.UpdateBy);
        }
        if (c.Remark is not null)
        {
            sets.Add("remark = @remark");
            p.Add("remark", c.Remark);
        }
        sets.Add("update_time = sysdate()");

        return await Db.ExecuteAsync(
            "update sys_config set " + string.Join(", ", sets) + " where config_id = @configId", p);
    }

    /// <summary>批量删除参数配置。</summary>
    public static Task<int> DeleteConfigByIdsAsync(List<long> ids)
    {
        if (ids.Count == 0) return Task.FromResult(0);
        return Db.ExecuteAsync("delete from sys_config where config_id in @ids", new { ids });
    }

    /// <summary>校验参数键名是否唯一（返回已存在记录，不存在为 null）。</summary>
    public static Task<SysConfig?> CheckConfigKeyUniqueAsync(string configKey) =>
        Db.FirstAsync<SysConfig>(
            "select config_id, config_key, config_name from sys_config where config_key = @configKey limit 1",
            new { configKey });
}
