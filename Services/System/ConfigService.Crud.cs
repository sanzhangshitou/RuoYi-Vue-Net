// 参数配置业务（对应 Go 版 config_service.go 的列表/增删改与导出）。
namespace RuoYi.Services;

using RuoYi.Common;
using RuoYi.Infrastructure;
using RuoYi.Models;
using RuoYi.Repositories;

public static partial class ConfigService
{
    public static Task<SysConfig?> SelectConfigByIdAsync(long configId) =>
        ConfigRepository.SelectConfigByIdAsync(configId);

    public static Task<List<SysConfig>> SelectConfigListAsync(SysConfig q, string? beginTime, string? endTime) =>
        ConfigRepository.SelectConfigListAsync(q, beginTime, endTime);

    /// <summary>新增参数配置（对应 insertConfig）。</summary>
    public static async Task<int> InsertConfigAsync(SysConfig c)
    {
        ValidateConfig(c);
        c.CreateTime = DateTime.Now;
        return await ConfigRepository.InsertConfigAsync(c);
    }

    /// <summary>修改参数配置（对应 updateConfig）。</summary>
    public static Task<int> UpdateConfigAsync(SysConfig c)
    {
        ValidateConfig(c);
        return ConfigRepository.UpdateConfigAsync(c);
    }

    public static Task<int> DeleteConfigByIdsAsync(List<long> configIds) =>
        ConfigRepository.DeleteConfigByIdsAsync(configIds);

    /// <summary>校验参数键名是否唯一（对应 checkConfigKeyUnique）。</summary>
    public static async Task<bool> CheckConfigKeyUniqueAsync(SysConfig c)
    {
        var existing = await ConfigRepository.CheckConfigKeyUniqueAsync(c.ConfigKey);
        return existing is null || existing.ConfigId == c.ConfigId;
    }

    private static void ValidateConfig(SysConfig c)
    {
        if (StringUtil.IsEmpty(c.ConfigName)) throw new BizException("参数名称不能为空");
        if (StringUtil.IsEmpty(c.ConfigKey)) throw new BizException("参数键名长度不能为空");
        if (StringUtil.IsEmpty(c.ConfigValue)) throw new BizException("参数键值不能为空");
    }

    // ---------------- 导出 ----------------

    public sealed class ConfigExportRow
    {
        [ExcelColumn("参数主键", 0)] public long ConfigId { get; set; }
        [ExcelColumn("参数名称", 1)] public string? ConfigName { get; set; }
        [ExcelColumn("参数键名", 2)] public string? ConfigKey { get; set; }
        [ExcelColumn("参数键值", 3)] public string? ConfigValue { get; set; }
        [ExcelColumn("系统内置", 4)] public string? ConfigType { get; set; }
        [ExcelColumn("创建者", 5)] public string? CreateBy { get; set; }
        [ExcelColumn("创建时间", 6)] public DateTime? CreateTime { get; set; }
        [ExcelColumn("备注", 7)] public string? Remark { get; set; }
    }

    public static List<ConfigExportRow> BuildConfigExportRows(List<SysConfig> list) =>
        list.Select(item => new ConfigExportRow
        {
            ConfigId = item.ConfigId,
            ConfigName = item.ConfigName,
            ConfigKey = item.ConfigKey,
            ConfigValue = item.ConfigValue,
            ConfigType = item.ConfigType switch
            {
                "Y" => "是",
                "N" => "否",
                _ => item.ConfigType
            },
            CreateBy = item.CreateBy,
            CreateTime = item.CreateTime,
            Remark = item.Remark
        }).ToList();
}
