// 个人信息控制器（对应 Go 版 app/Http/Controllers/System/profile_controller.go / Java 版 SysProfileController）。
namespace RuoYi.Controllers;

using Microsoft.AspNetCore.Mvc;
using RuoYi.Attributes;
using RuoYi.Auth;
using RuoYi.Common;
using RuoYi.Config;
using RuoYi.Infrastructure;
using RuoYi.Middleware;
using RuoYi.Models;
using RuoYi.Services;

[ApiController]
public sealed class ProfileController : ControllerBase
{
    [HttpGet("/system/user/profile")]
    public async Task<AjaxResult> Get()
    {
        var loginUser = CurrentUser.Require(HttpContext);
        var user = loginUser.User ?? throw new BizException("认证失败，无法访问系统资源", 401);
        var ajax = AjaxResult.SuccessData(user);
        ajax.With("roleGroup", await UserService.SelectUserRoleGroupAsync(user.UserName));
        ajax.With("postGroup", await UserService.SelectUserPostGroupAsync(user.UserName));
        return ajax;
    }

    [HttpPut("/system/user/profile")]
    [OperLog("个人信息", BusinessTypes.Update)]
    public async Task<AjaxResult> Update([FromBody] SysUser? body)
    {
        if (body is null) throw new BizException("个人信息不完整");
        var loginUser = CurrentUser.Require(HttpContext);
        var currentUser = loginUser.User ?? throw new BizException("认证失败，无法访问系统资源", 401);
        currentUser.NickName = body.NickName;
        currentUser.Email = body.Email;
        currentUser.Phonenumber = body.Phonenumber;
        currentUser.Sex = body.Sex;

        if (!string.IsNullOrEmpty(currentUser.Phonenumber) && !await UserService.CheckPhoneUniqueAsync(currentUser))
        {
            return AjaxResult.Error("修改用户'" + currentUser.UserName + "'失败，手机号码已存在");
        }
        if (!string.IsNullOrEmpty(currentUser.Email) && !await UserService.CheckEmailUniqueAsync(currentUser))
        {
            return AjaxResult.Error("修改用户'" + currentUser.UserName + "'失败，邮箱账号已存在");
        }
        var rows = await UserService.UpdateUserProfileAsync(currentUser);
        if (rows > 0)
        {
            TokenService.RefreshToken(loginUser);
            return AjaxResult.Success();
        }
        return AjaxResult.Error("修改个人信息异常，请联系管理员");
    }

    [HttpPut("/system/user/profile/updatePwd")]
    [OperLog("个人信息", BusinessTypes.Update)]
    public async Task<AjaxResult> UpdatePwd([FromBody] UpdatePwdBody? body)
    {
        if (body is null) throw new BizException("密码信息不完整");
        var loginUser = CurrentUser.Require(HttpContext);
        var user = await UserService.SelectUserByIdAsync(loginUser.UserId);
        if (user is null) throw new BizException("用户不存在");
        if (!PasswordService.Matches(body.OldPassword ?? "", user.Password ?? ""))
        {
            return AjaxResult.Error("修改密码失败，旧密码错误");
        }
        if (PasswordService.Matches(body.NewPassword ?? "", user.Password ?? ""))
        {
            return AjaxResult.Error("新密码不能与旧密码相同");
        }
        var newPassword = PasswordService.EncryptPassword(body.NewPassword ?? "");
        var rows = await UserService.ResetUserPwdAsync(loginUser.UserId, newPassword);
        if (rows > 0)
        {
            if (loginUser.User is not null)
            {
                loginUser.User.PwdUpdateDate = DateTime.Now;
                loginUser.User.Password = newPassword;
            }
            TokenService.RefreshToken(loginUser);
            return AjaxResult.Success();
        }
        return AjaxResult.Error("修改密码异常，请联系管理员");
    }

    [HttpPost("/system/user/profile/avatar")]
    [OperLog("用户头像", BusinessTypes.Update)]
    public async Task<AjaxResult> Avatar()
    {
        var file = Request.Form.Files.GetFile("avatarfile");
        if (file is null)
        {
            return AjaxResult.Error("上传图片异常，请联系管理员");
        }
        var loginUser = CurrentUser.Require(HttpContext);
        var avatarDir = Path.Combine(AppConfig.Current.Ruoyi.Profile, "avatar");
        var (avatar, _) = await FileUploadUtil.UploadAvatarAsync(file, avatarDir);
        var rows = await UserService.UpdateUserAvatarAsync(loginUser.UserId, avatar);
        if (rows > 0)
        {
            var oldAvatar = loginUser.User?.Avatar;
            if (!string.IsNullOrEmpty(oldAvatar))
            {
                var oldPath = AppConfig.Current.Ruoyi.Profile + FileUploadUtil.StripPrefix(oldAvatar);
                if (System.IO.File.Exists(oldPath)) System.IO.File.Delete(oldPath);
            }
            if (loginUser.User is not null) loginUser.User.Avatar = avatar;
            TokenService.RefreshToken(loginUser);
            return AjaxResult.Success().With("imgUrl", avatar);
        }
        return AjaxResult.Error("上传图片异常，请联系管理员");
    }

    public sealed class UpdatePwdBody
    {
        public string? OldPassword { get; set; }
        public string? NewPassword { get; set; }
    }
}
