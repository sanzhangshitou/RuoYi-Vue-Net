// 通知公告控制器（对应 Go 版 notice_controller.go / Java 版 SysNoticeController）。
namespace RuoYi.Controllers;

using Microsoft.AspNetCore.Mvc;
using RuoYi.Attributes;
using RuoYi.Common;
using RuoYi.Middleware;
using RuoYi.Models;
using RuoYi.Services;

[ApiController]
public sealed class NoticeController : ControllerBase
{
    [HttpGet("/system/notice/list")]
    [RequiresPermission("system:notice:list")]
    public async Task<TableData> List([FromQuery] string? noticeTitle, [FromQuery] string? noticeType,
        [FromQuery] string? createBy)
    {
        var list = await NoticeService.SelectNoticeListAsync(
            new SysNotice { NoticeTitle = noticeTitle ?? "", NoticeType = noticeType, CreateBy = createBy },
            Query("params[beginTime]"), Query("params[endTime]"));
        return TableData.Of(Slice(list, PageDomain.From(HttpContext)), list.Count);
    }

    /// <summary>首页顶部公告列表（最多 5 条，带已读标记与未读数）。</summary>
    [HttpGet("/system/notice/listTop")]
    public async Task<AjaxResult> ListTop()
    {
        var loginUser = CurrentUser.Require(HttpContext);
        var list = await NoticeService.SelectNoticeListWithReadStatusAsync(loginUser.UserId, 5);
        var unreadCount = list.Count(n => !n.IsRead);
        return AjaxResult.SuccessData(list).With("unreadCount", unreadCount);
    }

    [HttpPost("/system/notice/markRead")]
    public async Task<AjaxResult> MarkRead([FromQuery] string? noticeId)
    {
        var loginUser = CurrentUser.Require(HttpContext);
        await NoticeService.MarkReadAsync(ParseId(noticeId), loginUser.UserId);
        return AjaxResult.Success();
    }

    [HttpPost("/system/notice/markReadAll")]
    public async Task<AjaxResult> MarkReadAll([FromQuery] string? ids)
    {
        var loginUser = CurrentUser.Require(HttpContext);
        await NoticeService.MarkReadBatchAsync(loginUser.UserId, ParseIds(ids));
        return AjaxResult.Success();
    }

    [HttpGet("/system/notice/readUsers/list")]
    [RequiresPermission("system:notice:list")]
    public async Task<TableData> ReadUsers([FromQuery] string? noticeId, [FromQuery] string? searchValue)
    {
        var list = await NoticeService.SelectReadUsersByNoticeIdAsync(ParseId(noticeId), searchValue);
        return TableData.Of(Slice(list, PageDomain.From(HttpContext)), list.Count);
    }

    [HttpGet("/system/notice/{noticeId}")]
    public async Task<AjaxResult> Get([FromRoute] string noticeId) =>
        AjaxResult.SuccessData(await NoticeService.SelectNoticeByIdAsync(ParseId(noticeId)));

    [HttpPost("/system/notice")]
    [RequiresPermission("system:notice:add")]
    [OperLog("通知公告", BusinessTypes.Insert)]
    [RepeatSubmit(5000)]
    public async Task<AjaxResult> Add([FromBody] SysNotice? body)
    {
        if (body is null) throw new BizException("公告信息不完整");
        body.CreateBy = CurrentUser.Require(HttpContext).User?.UserName;
        return ToAjax(await NoticeService.InsertNoticeAsync(body));
    }

    [HttpPut("/system/notice")]
    [RequiresPermission("system:notice:edit")]
    [OperLog("通知公告", BusinessTypes.Update)]
    [RepeatSubmit(5000)]
    public async Task<AjaxResult> Edit([FromBody] SysNotice? body)
    {
        if (body is null) throw new BizException("公告信息不完整");
        body.UpdateBy = CurrentUser.Require(HttpContext).User?.UserName;
        return ToAjax(await NoticeService.UpdateNoticeAsync(body));
    }

    [HttpDelete("/system/notice/{noticeIds}")]
    [RequiresPermission("system:notice:remove")]
    [OperLog("通知公告", BusinessTypes.Delete)]
    public async Task<AjaxResult> Remove([FromRoute] string noticeIds)
    {
        var ids = ParseIds(noticeIds);
        await NoticeService.DeleteByNoticeIdsAsync(ids);
        return ToAjax(await NoticeService.DeleteNoticeByIdsAsync(ids));
    }

    // ---------------- 辅助 ----------------

    private string? Query(string key) => Request.Query[key].ToString();

    private static AjaxResult ToAjax(int rows) => rows > 0 ? AjaxResult.Success() : AjaxResult.Error("操作失败");

    private static long ParseId(string? raw) => long.TryParse(raw, out var id) ? id : 0;

    private static List<long> ParseIds(string? raw) =>
        (raw ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(p => long.TryParse(p.Trim(), out var id) ? id : (long?)null)
            .Where(id => id.HasValue)
            .Select(id => id!.Value)
            .ToList();

    private static List<T> Slice<T>(List<T> list, PageDomain pd)
    {
        if (!pd.HasPage) return list;
        var start = Math.Min(pd.Offset(), list.Count);
        var end = Math.Min(start + pd.Limit(), list.Count);
        return list.GetRange(start, end - start);
    }
}
