// 岗位管理控制器（对应 Go 版 post_controller.go）。
namespace RuoYi.Controllers;

using Microsoft.AspNetCore.Mvc;
using RuoYi.Attributes;
using RuoYi.Auth;
using RuoYi.Common;
using RuoYi.Infrastructure;
using RuoYi.Middleware;
using RuoYi.Models;
using RuoYi.Services;

[ApiController]
public sealed class PostController : ControllerBase
{
    [HttpGet("/system/post/list")]
    [RequiresPermission("system:post:list")]
    public async Task<TableData> List([FromQuery] string? postCode, [FromQuery] string? postName,
        [FromQuery] string? status)
    {
        var query = BuildQuery(postCode, postName, status);
        var (rows, total) = await PostService.SelectPostListAsync(query, PageDomain.From(HttpContext));
        return TableData.Of(rows, total);
    }

    [HttpPost("/system/post/export")]
    [RequiresPermission("system:post:export")]
    [OperLog("岗位管理", BusinessTypes.Export)]
    public async Task<FileContentResult> Export([FromQuery] string? postCode, [FromQuery] string? postName,
        [FromQuery] string? status)
    {
        var query = BuildQuery(postCode, postName, status);
        var (rows, _) = await PostService.SelectPostListAsync(query, null);
        return ExcelHelper.ExportFile(PostService.BuildPostExportRows(rows), "Sheet1", "岗位数据");
    }

    [HttpGet("/system/post/optionselect")]
    public async Task<AjaxResult> OptionSelect()
    {
        var posts = await PostService.SelectPostAllAsync();
        return AjaxResult.SuccessData(posts);
    }

    [HttpGet("/system/post/{postId:long}")]
    [RequiresPermission("system:post:query")]
    public async Task<AjaxResult> GetInfo(long postId)
    {
        var post = await PostService.SelectPostByIdAsync(postId);
        return AjaxResult.SuccessData(post);
    }

    [HttpPost("/system/post")]
    [RequiresPermission("system:post:add")]
    [OperLog("岗位管理", BusinessTypes.Insert)]
    [RepeatSubmit(5000)]
    public async Task<AjaxResult> Add([FromBody] SysPost? post)
    {
        if (post is null) throw new BizException("岗位信息不完整");
        var loginUser = RequireLoginUser();
        PostService.ValidatePost(post);
        if (!await PostService.CheckPostNameUniqueAsync(post))
        {
            return AjaxResult.Error("新增岗位'" + post.PostName + "'失败，岗位名称已存在");
        }
        if (!await PostService.CheckPostCodeUniqueAsync(post))
        {
            return AjaxResult.Error("新增岗位'" + post.PostName + "'失败，岗位编码已存在");
        }
        post.CreateBy = loginUser.User!.UserName;
        var rows = await PostService.InsertPostAsync(post);
        return ToAjax(rows);
    }

    [HttpPut("/system/post")]
    [RequiresPermission("system:post:edit")]
    [OperLog("岗位管理", BusinessTypes.Update)]
    [RepeatSubmit(5000)]
    public async Task<AjaxResult> Edit([FromBody] SysPost? post)
    {
        if (post is null) throw new BizException("岗位信息不完整");
        var loginUser = RequireLoginUser();
        PostService.ValidatePost(post);
        if (!await PostService.CheckPostNameUniqueAsync(post))
        {
            return AjaxResult.Error("修改岗位'" + post.PostName + "'失败，岗位名称已存在");
        }
        if (!await PostService.CheckPostCodeUniqueAsync(post))
        {
            return AjaxResult.Error("修改岗位'" + post.PostName + "'失败，岗位编码已存在");
        }
        post.UpdateBy = loginUser.User!.UserName;
        var rows = await PostService.UpdatePostAsync(post);
        return ToAjax(rows);
    }

    [HttpDelete("/system/post/{postIds}")]
    [RequiresPermission("system:post:remove")]
    [OperLog("岗位管理", BusinessTypes.Delete)]
    public async Task<AjaxResult> Remove(string postIds)
    {
        var rows = await PostService.DeletePostByIdsAsync(ParseIds(postIds));
        return ToAjax(rows);
    }

    private LoginUser RequireLoginUser()
    {
        var loginUser = CurrentUser.Require(HttpContext);
        if (loginUser.User is null) throw new BizException("认证失败，无法访问系统资源", 401);
        return loginUser;
    }

    private static SysPost BuildQuery(string? postCode, string? postName, string? status) => new()
    {
        PostCode = postCode ?? "",
        PostName = postName ?? "",
        Status = status
    };

    private static List<long> ParseIds(string? raw) =>
        string.IsNullOrEmpty(raw)
            ? new List<long>()
            : raw.Split(',').Select(s => long.TryParse(s.Trim(), out var id) ? id : 0).Where(id => id > 0).ToList();

    private static AjaxResult ToAjax(int rows) => rows > 0 ? AjaxResult.Success() : AjaxResult.Error("操作失败");
}
