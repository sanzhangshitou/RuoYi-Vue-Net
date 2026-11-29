# 代码约定（模块开发必读）

本文件描述 RuoYi-Vue-Net 的基础设施与写法约定。新增模块时必须遵循，保证各模块风格一致。

## 基础信息

- 目标框架：`net11.0`；Web：ASP.NET Core（Controller 模式，属性路由）
- 数据访问：Dapper + MySqlConnector（**不使用 EF Core**，保留 Go 版原生 SQL 语义）
- 缓存：StackExchange.Redis（封装在 `RuoYi.Infrastructure.Cache`）
- 根命名空间：`RuoYi`；代码统一放在 `app/` 下，命名空间与模块目录对应（`RuoYi.Controllers`、`RuoYi.Services`、`RuoYi.Repositories`、`RuoYi.Models`、`RuoYi.Entities`、`RuoYi.Middleware`、`RuoYi.Infrastructure`、`RuoYi.Common`、`RuoYi.Config`、`RuoYi.Auth`、`RuoYi.Attributes`）

## 响应与异常

```csharp
// 成功（无数据）
return AjaxResult.Success();
// 成功 + data
return AjaxResult.SuccessData(obj);
// 成功 + 自定义 msg（前端读 msg 的场景，如 configKey）
return AjaxResult.SuccessMsgData(value, null); // 或：

// 额外字段（对应 AjaxResult.put）
return AjaxResult.Success().With("token", token).With("roles", roles);

// 表格分页
return TableData.Of(rows, total);

// 业务异常（HTTP 状态仍为 200，body code=500）
throw new BizException("新增用户'xx'失败，登录账号已存在");
// 指定 code（401/403 等）
throw new BizException("没有权限", 403);
```

- `[ApiController]` 的自动 400 已关闭；参数缺失请自行校验并 `throw new BizException(...)`。
- 控制器方法**直接返回 `AjaxResult` / `TableData` / `FileContentResult`**，不要包 `IActionResult`（导出除外）。

## 分页

```csharp
var pd = PageDomain.From(HttpContext); // pageNum/pageSize/orderByColumn/isAsc
var total = await Db.ScalarLongAsync(countSql, param);
var rows = await Db.QueryAsync<T>(listSql + (pd.HasPage ? " limit @limit offset @offset" : ""),
    new { ..., limit = pd.Limit(), offset = pd.Offset() });
return TableData.Of(rows, total);
```

## 数据访问

```csharp
await Db.QueryAsync<Model>("select ...", new { id });
await Db.FirstAsync<Model>("select ... limit 1", new { id });
await Db.ExecuteAsync("update ... set update_time = sysdate() where id = @id", new { id });
await Db.ScalarLongAsync("select count(1) ...", new { id });
```

- 列名使用 snake_case，Dapper 已开启 `MatchNamesWithUnderscores`，自动映射到 PascalCase 属性。
- 时间条件：`date_format(create_time,'%Y%m%d') >= date_format(@beginTime,'%Y%m%d')`，参数从 `params[beginTime]` 读取。
- 动态更新（对应 MyBatis `<if test="x != null">`）请手工拼 `sets`/`args`，不要用 EF。
- 主键回填：`select last_insert_id()`。

## 当前登录用户与权限

```csharp
var loginUser = CurrentUser.Require(HttpContext); // LoginUser
var user = loginUser.User!;                        // SysUser（含 Dept/Roles）
user.IsAdmin()                                     // userId == 1
```

- 接口权限：`[RequiresPermission("system:user:list")]`（多个权限为“任一命中”）
- 操作日志：`[OperLog("用户管理", BusinessTypes.Insert)]`
- 防重复提交：`[RepeatSubmit(5000)]`（仅 POST/PUT/DELETE 生效）
- 数据权限：`DataScopeHelper.BuildDataScope(user, "d", "u")` 返回 ` AND (...)` 片段，拼到列表 SQL 末尾。

## 控制器示例

```csharp
[ApiController]
public sealed class UserController : ControllerBase
{
    [HttpGet("/system/user/list")]
    [RequiresPermission("system:user:list")]
    public async Task<TableData> List([FromQuery] string? userName, [FromQuery] long? deptId)
    {
        // ...
        return TableData.Of(rows, total);
    }

    [HttpPost("/system/user")]
    [RequiresPermission("system:user:add")]
    [OperLog("用户管理", BusinessTypes.Insert)]
    [RepeatSubmit(5000)]
    public async Task<AjaxResult> Add([FromBody] SysUser user)
    {
        // ...
        return AjaxResult.Success();
    }
}
```

路由必须与 Go/Java 完全一致（含 `/system/user/export` 等导出接口）。

## Excel / 上传

```csharp
// 导出：DTO 上标注列
public sealed class UserExportRow
{
    [ExcelColumn("用户序号", 0)] public long UserId { get; set; }
    [ExcelColumn("登录名称", 1)] public string? UserName { get; set; }
}
return ExcelHelper.ExportFile(rows, "Sheet1", "用户数据");

// 导入
var list = ExcelHelper.Import<UserImportRow>(Request.Body, "Sheet1");

// 上传（对应 getUploadPath = profile + "/upload"）
var uploadDir = Path.Combine(AppConfig.Current.Ruoyi.Profile, "upload");
var (url, abs) = await FileUploadUtil.UploadAsync(file, uploadDir);
```

## JSON

- 全局 camelCase，null 字段会输出（与 Java 一致）。
- `SysUser.Password`、`BaseEntity.Params` 已 `[JsonIgnore]`，不要改。
- 布尔字段如需要“false 不输出”，使用 `[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]`。

## 编译与验证

```powershell
dotnet build
```

提交前必须保证 `dotnet build` 无错误（警告尽量清理）。
