// 字典业务（对应 Go 版 dict_service.go / Java 版 SysDictTypeServiceImpl + SysDictDataServiceImpl + DictUtils）。
namespace RuoYi.Services;

using RuoYi.Auth;
using RuoYi.Common;
using RuoYi.Infrastructure;
using RuoYi.Models;
using RuoYi.Repositories;

public static class DictService
{
    // ---------------- 缓存（对应 DictUtils） ----------------

    private static string CacheKey(string dictType) => TokenService.SysDictKey + dictType;

    /// <summary>根据字典类型查询字典数据（优先读缓存，对应 selectDictDataByType）。</summary>
    public static async Task<List<SysDictData>> SelectDictDataByTypeAsync(string dictType)
    {
        var key = CacheKey(dictType);
        var cached = Cache.GetObject<List<SysDictData>>(key);
        if (cached is not null) return cached;

        var list = await DictRepository.SelectDictDataByTypeAsync(dictType);
        Cache.SetObject(key, list);
        return list;
    }

    /// <summary>重置字典缓存（清空后重新装载全部字典数据，对应 resetDictCache）。</summary>
    public static async Task ResetDictCacheAsync()
    {
        foreach (var key in Cache.Keys(TokenService.SysDictKey + "*")) Cache.Delete(key);

        var list = await DictRepository.SelectDictDataAllAsync();
        foreach (var group in list.GroupBy(d => d.DictType))
        {
            Cache.SetObject(CacheKey(group.Key), group.ToList());
        }
    }

    // ---------------- 字典类型 ----------------

    public static Task<List<SysDictType>> SelectDictTypeListAsync(SysDictType q, string? beginTime, string? endTime) =>
        DictRepository.SelectDictTypeListAsync(q, beginTime, endTime);

    public static Task<List<SysDictType>> SelectDictTypeAllAsync() => DictRepository.SelectDictTypeAllAsync();

    public static Task<SysDictType?> SelectDictTypeByIdAsync(long dictId) =>
        DictRepository.SelectDictTypeByIdAsync(dictId);

    /// <summary>校验字典类型是否唯一（对应 checkDictTypeUnique）。</summary>
    public static async Task<bool> CheckDictTypeUniqueAsync(SysDictType t)
    {
        var existing = await DictRepository.SelectDictTypeByTypeAsync(t.DictType);
        return existing is null || existing.DictId == t.DictId;
    }

    /// <summary>新增字典类型（对应 insertDictType）。</summary>
    public static async Task<int> InsertDictTypeAsync(SysDictType t)
    {
        ValidateDictType(t);
        t.CreateTime = DateTime.Now;
        return await DictRepository.InsertDictTypeAsync(t);
    }

    /// <summary>修改字典类型（类型变更时同步字典数据并刷新缓存，对应 updateDictType）。</summary>
    public static async Task<int> UpdateDictTypeAsync(SysDictType t)
    {
        ValidateDictType(t);
        var old = await DictRepository.SelectDictTypeByIdAsync(t.DictId);
        t.UpdateTime = DateTime.Now;
        var rows = await DictRepository.UpdateDictTypeAsync(t);
        if (old is not null && old.DictType != t.DictType)
        {
            await DictRepository.UpdateDictDataByTypeAsync(t.DictType, old.DictType);
            Cache.Delete(CacheKey(old.DictType));
        }
        Cache.Delete(CacheKey(t.DictType));
        return rows;
    }

    /// <summary>批量删除字典类型（存在字典数据时抛错，对应 deleteDictTypeByIds）。</summary>
    public static async Task DeleteDictTypeByIdsAsync(List<long> dictIds)
    {
        var types = new List<string>();
        foreach (var id in dictIds)
        {
            var t = await DictRepository.SelectDictTypeByIdAsync(id);
            if (t is null) continue;
            if (await DictRepository.CountDictDataByTypeAsync(t.DictType) > 0)
            {
                throw new BizException(t.DictName + "已分配,不能删除");
            }
            types.Add(t.DictType);
        }

        await DictRepository.DeleteDictTypeByIdsAsync(dictIds);
        foreach (var type in types) Cache.Delete(CacheKey(type));
    }

    // ---------------- 字典数据 ----------------

    public static Task<List<SysDictData>> SelectDictDataListAsync(SysDictData q) =>
        DictRepository.SelectDictDataListAsync(q);

    public static Task<SysDictData?> SelectDictDataByIdAsync(long dictCode) =>
        DictRepository.SelectDictDataByIdAsync(dictCode);

    /// <summary>新增字典数据（写入后刷新缓存，对应 insertDictData）。</summary>
    public static async Task<int> InsertDictDataAsync(SysDictData d)
    {
        ValidateDictData(d);
        d.CreateTime = DateTime.Now;
        var rows = await DictRepository.InsertDictDataAsync(d);
        if (rows > 0) Cache.Delete(CacheKey(d.DictType));
        return rows;
    }

    /// <summary>修改字典数据（写入后刷新缓存，对应 updateDictData）。</summary>
    public static async Task<int> UpdateDictDataAsync(SysDictData d)
    {
        ValidateDictData(d);
        d.UpdateTime = DateTime.Now;
        var old = await DictRepository.SelectDictDataByIdAsync(d.DictCode);
        var rows = await DictRepository.UpdateDictDataAsync(d);
        if (old is not null && old.DictType != d.DictType) Cache.Delete(CacheKey(old.DictType));
        Cache.Delete(CacheKey(d.DictType));
        return rows;
    }

    /// <summary>批量删除字典数据（删除后刷新缓存，对应 deleteDictDataByIds）。</summary>
    public static async Task DeleteDictDataByIdsAsync(List<long> dictCodes)
    {
        var types = new HashSet<string>();
        foreach (var code in dictCodes)
        {
            var d = await DictRepository.SelectDictDataByIdAsync(code);
            if (d is not null) types.Add(d.DictType);
        }

        await DictRepository.DeleteDictDataByIdsAsync(dictCodes);
        foreach (var type in types) Cache.Delete(CacheKey(type));
    }

    // ---------------- 校验 ----------------

    private static void ValidateDictType(SysDictType t)
    {
        if (StringUtil.IsEmpty(t.DictName)) throw new BizException("字典名称不能为空");
        if (StringUtil.IsEmpty(t.DictType)) throw new BizException("字典类型不能为空");
    }

    private static void ValidateDictData(SysDictData d)
    {
        if (StringUtil.IsEmpty(d.DictLabel)) throw new BizException("字典标签不能为空");
        if (StringUtil.IsEmpty(d.DictValue)) throw new BizException("字典键值不能为空");
        if (StringUtil.IsEmpty(d.DictType)) throw new BizException("字典类型不能为空");
    }

    // ---------------- 导出 ----------------

    public sealed class DictTypeExportRow
    {
        [ExcelColumn("字典主键", 0)] public long DictId { get; set; }
        [ExcelColumn("字典名称", 1)] public string? DictName { get; set; }
        [ExcelColumn("字典类型", 2)] public string? DictType { get; set; }
        [ExcelColumn("状态", 3)] public string? Status { get; set; }
        [ExcelColumn("创建者", 4)] public string? CreateBy { get; set; }
        [ExcelColumn("创建时间", 5)] public DateTime? CreateTime { get; set; }
        [ExcelColumn("备注", 6)] public string? Remark { get; set; }
    }

    public sealed class DictDataExportRow
    {
        [ExcelColumn("字典编码", 0)] public long DictCode { get; set; }
        [ExcelColumn("字典排序", 1)] public int DictSort { get; set; }
        [ExcelColumn("字典标签", 2)] public string? DictLabel { get; set; }
        [ExcelColumn("字典键值", 3)] public string? DictValue { get; set; }
        [ExcelColumn("字典类型", 4)] public string? DictType { get; set; }
        [ExcelColumn("样式属性", 5)] public string? CssClass { get; set; }
        [ExcelColumn("表格回显样式", 6)] public string? ListClass { get; set; }
        [ExcelColumn("是否默认", 7)] public string? IsDefault { get; set; }
        [ExcelColumn("状态", 8)] public string? Status { get; set; }
        [ExcelColumn("创建者", 9)] public string? CreateBy { get; set; }
        [ExcelColumn("创建时间", 10)] public DateTime? CreateTime { get; set; }
        [ExcelColumn("备注", 11)] public string? Remark { get; set; }
    }

    public static List<DictTypeExportRow> BuildDictTypeExportRows(List<SysDictType> list) =>
        list.Select(item => new DictTypeExportRow
        {
            DictId = item.DictId,
            DictName = item.DictName,
            DictType = item.DictType,
            Status = DictStatusText(item.Status),
            CreateBy = item.CreateBy,
            CreateTime = item.CreateTime,
            Remark = item.Remark
        }).ToList();

    public static List<DictDataExportRow> BuildDictDataExportRows(List<SysDictData> list) =>
        list.Select(item => new DictDataExportRow
        {
            DictCode = item.DictCode,
            DictSort = item.DictSort,
            DictLabel = item.DictLabel,
            DictValue = item.DictValue,
            DictType = item.DictType,
            CssClass = item.CssClass,
            ListClass = item.ListClass,
            IsDefault = item.IsDefault,
            Status = DictStatusText(item.Status),
            CreateBy = item.CreateBy,
            CreateTime = item.CreateTime,
            Remark = item.Remark
        }).ToList();

    private static string? DictStatusText(string? status) => status switch
    {
        "0" => "正常",
        "1" => "停用",
        _ => status
    };
}
