// 在线用户监控（对应 Go 版 online_controller.go / Java 版 SysUserOnlineController）。
namespace RuoYi.Controllers;

using Microsoft.AspNetCore.Mvc;
using RuoYi.Attributes;
using RuoYi.Auth;
using RuoYi.Common;
using RuoYi.Infrastructure;
using RuoYi.Services;

[ApiController]
public sealed class OnlineController : ControllerBase
{
    /// <summary>查询在线用户（GET /monitor/online/list）。</summary>
    [HttpGet("/monitor/online/list")]
    [RequiresPermission("monitor:online:list")]
    public TableData List([FromQuery] string? ipaddr, [FromQuery] string? userName)
    {
        var rows = OnlineUserService.List(ipaddr, userName);
        return TableData.Of(rows, rows.Count);
    }

    /// <summary>强退用户（DELETE /monitor/online/{tokenId}）。</summary>
    [HttpDelete("/monitor/online/{tokenId}")]
    [RequiresPermission("monitor:online:forceLogout")]
    [OperLog("在线用户", BusinessTypes.ForceLogout)]
    public AjaxResult ForceLogout([FromRoute] string tokenId)
    {
        if (string.IsNullOrEmpty(tokenId))
        {
            throw new BizException("会话编号不能为空");
        }
        Cache.Delete(TokenService.LoginTokenKey + tokenId);
        return AjaxResult.Success();
    }
}
