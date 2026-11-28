// 字典仓储（对应 Go 版 dict_repository.go / Java 版 SysDictTypeMapper + SysDictDataMapper）。
namespace RuoYi.Repositories;

using Dapper;
using RuoYi.Infrastructure;
using RuoYi.Models;

public static class DictRepository
{
    // ---------------- 字典类型 ----------------

    /// <summary>查询字典类型列表（对应 selectDictTypeList）。</summary>
    public static async Task<List<SysDictType>> SelectDictTypeListAsync(SysDictType q, string? beginTime, string? endTime)
    {
        var sql = "select * from sys_dict_type where 1=1";
        if (!string.IsNullOrEmpty(q.DictName)) sql += " and dict_name like concat('%', @dictName, '%')";
        if (!string.IsNullOrEmpty(q.Status)) sql += " and status = @status";
        if (!string.IsNullOrEmpty(q.DictType)) sql += " and dict_type like concat('%', @dictType, '%')";
        if (!string.IsNullOrEmpty(beginTime)) sql += " and date_format(create_time,'%Y%m%d') >= date_format(@beginTime,'%Y%m%d')";
        if (!string.IsNullOrEmpty(endTime)) sql += " and date_format(create_time,'%Y%m%d') <= date_format(@endTime,'%Y%m%d')";
        sql += " order by dict_id";
        return await Db.QueryAsync<SysDictType>(sql, new { q.DictName, q.Status, q.DictType, beginTime, endTime });
    }

    /// <summary>查询所有字典类型（对应 selectDictTypeAll）。</summary>
    public static Task<List<SysDictType>> SelectDictTypeAllAsync() =>
        Db.QueryAsync<SysDictType>("select * from sys_dict_type order by dict_id");

    /// <summary>主键查询字典类型（对应 selectDictTypeById）。</summary>
    public static Task<SysDictType?> SelectDictTypeByIdAsync(long dictId) =>
        Db.FirstAsync<SysDictType>("select * from sys_dict_type where dict_id = @dictId limit 1", new { dictId });

    /// <summary>根据字典类型查询（对应 selectDictTypeByType）。</summary>
    public static Task<SysDictType?> SelectDictTypeByTypeAsync(string dictType) =>
        Db.FirstAsync<SysDictType>("select * from sys_dict_type where dict_type = @dictType limit 1", new { dictType });

    /// <summary>新增字典类型（对应 insertDictType）。</summary>
    public static async Task<int> InsertDictTypeAsync(SysDictType t)
    {
        var rows = await Db.ExecuteAsync("""
            insert into sys_dict_type
                (dict_name, dict_type, status, create_by, create_time, update_by, update_time, remark)
            values
                (@DictName, @DictType, @Status, @CreateBy, @CreateTime, @UpdateBy, @UpdateTime, @Remark)
            """, new
        {
            t.DictName,
            t.DictType,
            t.Status,
            t.CreateBy,
            t.CreateTime,
            t.UpdateBy,
            t.UpdateTime,
            t.Remark
        });
        if (rows > 0) t.DictId = await Db.ScalarLongAsync("select last_insert_id()");
        return rows;
    }

    /// <summary>修改字典类型（对应 updateDictType，动态列 + update_time=sysdate()）。</summary>
    public static async Task<int> UpdateDictTypeAsync(SysDictType t)
    {
        var sets = new List<string>();
        var p = new DynamicParameters();
        p.Add("dictId", t.DictId);
        if (!string.IsNullOrEmpty(t.DictName))
        {
            sets.Add("dict_name = @dictName");
            p.Add("dictName", t.DictName);
        }
        if (!string.IsNullOrEmpty(t.DictType))
        {
            sets.Add("dict_type = @dictType");
            p.Add("dictType", t.DictType);
        }
        if (t.Status is not null)
        {
            sets.Add("status = @status");
            p.Add("status", t.Status);
        }
        if (t.Remark is not null)
        {
            sets.Add("remark = @remark");
            p.Add("remark", t.Remark);
        }
        if (!string.IsNullOrEmpty(t.UpdateBy))
        {
            sets.Add("update_by = @updateBy");
            p.Add("updateBy", t.UpdateBy);
        }
        sets.Add("update_time = sysdate()");

        return await Db.ExecuteAsync(
            "update sys_dict_type set " + string.Join(", ", sets) + " where dict_id = @dictId", p);
    }

    /// <summary>批量删除字典类型（对应 deleteDictTypeByIds）。</summary>
    public static Task<int> DeleteDictTypeByIdsAsync(List<long> ids)
    {
        if (ids.Count == 0) return Task.FromResult(0);
        return Db.ExecuteAsync("delete from sys_dict_type where dict_id in @ids", new { ids });
    }

    // ---------------- 字典数据 ----------------

    /// <summary>查询字典数据列表（对应 selectDictDataList）。</summary>
    public static async Task<List<SysDictData>> SelectDictDataListAsync(SysDictData q)
    {
        var sql = "select * from sys_dict_data where 1=1";
        if (!string.IsNullOrEmpty(q.DictType)) sql += " and dict_type = @dictType";
        if (!string.IsNullOrEmpty(q.DictLabel)) sql += " and dict_label like concat('%', @dictLabel, '%')";
        if (!string.IsNullOrEmpty(q.Status)) sql += " and status = @status";
        sql += " order by dict_sort";
        return await Db.QueryAsync<SysDictData>(sql, new { q.DictType, q.DictLabel, q.Status });
    }

    /// <summary>主键查询字典数据（对应 selectDictDataById）。</summary>
    public static Task<SysDictData?> SelectDictDataByIdAsync(long dictCode) =>
        Db.FirstAsync<SysDictData>("select * from sys_dict_data where dict_code = @dictCode limit 1", new { dictCode });

    /// <summary>根据字典类型查询正常状态数据（对应 selectDictDataByType）。</summary>
    public static Task<List<SysDictData>> SelectDictDataByTypeAsync(string dictType) =>
        Db.QueryAsync<SysDictData>(
            "select * from sys_dict_data where status = '0' and dict_type = @dictType order by dict_sort",
            new { dictType });

    /// <summary>查询全部字典数据（用于装载缓存，对应 selectDictDataAll）。</summary>
    public static Task<List<SysDictData>> SelectDictDataAllAsync() =>
        Db.QueryAsync<SysDictData>("select * from sys_dict_data order by dict_sort");

    /// <summary>新增字典数据（对应 insertDictData）。</summary>
    public static async Task<int> InsertDictDataAsync(SysDictData d)
    {
        var rows = await Db.ExecuteAsync("""
            insert into sys_dict_data
                (dict_sort, dict_label, dict_value, dict_type, css_class, list_class, is_default, status,
                 create_by, create_time, update_by, update_time, remark)
            values
                (@DictSort, @DictLabel, @DictValue, @DictType, @CssClass, @ListClass, @IsDefault, @Status,
                 @CreateBy, @CreateTime, @UpdateBy, @UpdateTime, @Remark)
            """, new
        {
            d.DictSort,
            d.DictLabel,
            d.DictValue,
            d.DictType,
            d.CssClass,
            d.ListClass,
            d.IsDefault,
            d.Status,
            d.CreateBy,
            d.CreateTime,
            d.UpdateBy,
            d.UpdateTime,
            d.Remark
        });
        if (rows > 0) d.DictCode = await Db.ScalarLongAsync("select last_insert_id()");
        return rows;
    }

    /// <summary>修改字典数据（对应 updateDictData，动态列 + update_time=sysdate()）。</summary>
    public static async Task<int> UpdateDictDataAsync(SysDictData d)
    {
        var sets = new List<string>();
        var p = new DynamicParameters();
        p.Add("dictCode", d.DictCode);
        sets.Add("dict_sort = @dictSort");
        p.Add("dictSort", d.DictSort);
        if (!string.IsNullOrEmpty(d.DictLabel))
        {
            sets.Add("dict_label = @dictLabel");
            p.Add("dictLabel", d.DictLabel);
        }
        if (!string.IsNullOrEmpty(d.DictValue))
        {
            sets.Add("dict_value = @dictValue");
            p.Add("dictValue", d.DictValue);
        }
        if (!string.IsNullOrEmpty(d.DictType))
        {
            sets.Add("dict_type = @dictType");
            p.Add("dictType", d.DictType);
        }
        if (d.CssClass is not null)
        {
            sets.Add("css_class = @cssClass");
            p.Add("cssClass", d.CssClass);
        }
        if (d.ListClass is not null)
        {
            sets.Add("list_class = @listClass");
            p.Add("listClass", d.ListClass);
        }
        if (!string.IsNullOrEmpty(d.IsDefault))
        {
            sets.Add("is_default = @isDefault");
            p.Add("isDefault", d.IsDefault);
        }
        if (d.Status is not null)
        {
            sets.Add("status = @status");
            p.Add("status", d.Status);
        }
        if (d.Remark is not null)
        {
            sets.Add("remark = @remark");
            p.Add("remark", d.Remark);
        }
        if (!string.IsNullOrEmpty(d.UpdateBy))
        {
            sets.Add("update_by = @updateBy");
            p.Add("updateBy", d.UpdateBy);
        }
        sets.Add("update_time = sysdate()");

        return await Db.ExecuteAsync(
            "update sys_dict_data set " + string.Join(", ", sets) + " where dict_code = @dictCode", p);
    }

    /// <summary>批量删除字典数据（对应 deleteDictDataByIds）。</summary>
    public static Task<int> DeleteDictDataByIdsAsync(List<long> ids)
    {
        if (ids.Count == 0) return Task.FromResult(0);
        return Db.ExecuteAsync("delete from sys_dict_data where dict_code in @ids", new { ids });
    }

    /// <summary>统计字典类型下的数据量（对应 countDictDataByType）。</summary>
    public static Task<long> CountDictDataByTypeAsync(string dictType) =>
        Db.ScalarLongAsync("select count(1) from sys_dict_data where dict_type = @dictType", new { dictType });

    /// <summary>字典类型变更时同步字典数据（对应 updateDictDataType）。</summary>
    public static Task<int> UpdateDictDataByTypeAsync(string newType, string oldType) =>
        Db.ExecuteAsync("update sys_dict_data set dict_type = @newType where dict_type = @oldType",
            new { newType, oldType });
}
