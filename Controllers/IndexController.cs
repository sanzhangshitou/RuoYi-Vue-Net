// 首页（对应 Java 版 SysIndexController.index）。
namespace RuoYi.Controllers;

using Microsoft.AspNetCore.Mvc;
using RuoYi.Common;

[ApiController]
public sealed class IndexController : ControllerBase
{
    [HttpGet("/")]
    public AjaxResult Index() => new() { Code = 200, Msg = "欢迎使用RuoYi后台管理框架" };
}
