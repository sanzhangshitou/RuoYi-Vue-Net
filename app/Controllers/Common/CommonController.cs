// 通用上传下载（对应 Go 版 common_controller.go / Java 版 CommonController）。
namespace RuoYi.Controllers;

using Microsoft.AspNetCore.Mvc;
using RuoYi.Common;
using RuoYi.Config;
using RuoYi.Infrastructure;

[ApiController]
public sealed class CommonController : ControllerBase
{
    private const string FileDelimiter = ",";

    /// <summary>通用上传请求（单个）（POST /common/upload）。</summary>
    [HttpPost("/common/upload")]
    public async Task<AjaxResult> Upload()
    {
        IFormFile? file;
        try
        {
            file = (await Request.ReadFormAsync()).Files.GetFile("file");
        }
        catch
        {
            return AjaxResult.Error("上传文件不能为空");
        }
        if (file is null)
        {
            return AjaxResult.Error("上传文件不能为空");
        }

        string fileName;
        try
        {
            (fileName, _) = await FileUploadUtil.UploadAsync(file, UploadDir());
        }
        catch (BizException ex)
        {
            return AjaxResult.Error(ex.Message);
        }

        return AjaxResult.Success()
            .With("url", ServerUrl() + fileName)
            .With("fileName", fileName)
            .With("newFileName", FileUploadUtil.Name(fileName))
            .With("originalFilename", file.FileName);
    }

    /// <summary>通用上传请求（多个）（POST /common/uploads）。</summary>
    [HttpPost("/common/uploads")]
    public async Task<AjaxResult> Uploads()
    {
        IFormFileCollection formFiles;
        try
        {
            formFiles = (await Request.ReadFormAsync()).Files;
        }
        catch
        {
            return AjaxResult.Error("上传文件不能为空");
        }

        var files = formFiles.Where(f => f.Name == "files").ToList();
        var urls = new List<string>();
        var fileNames = new List<string>();
        var newFileNames = new List<string>();
        var originalFilenames = new List<string>();

        foreach (var file in files)
        {
            string fileName;
            try
            {
                (fileName, _) = await FileUploadUtil.UploadAsync(file, UploadDir());
            }
            catch (BizException ex)
            {
                return AjaxResult.Error(ex.Message);
            }
            urls.Add(ServerUrl() + fileName);
            fileNames.Add(fileName);
            newFileNames.Add(FileUploadUtil.Name(fileName));
            originalFilenames.Add(file.FileName);
        }

        return AjaxResult.Success()
            .With("urls", string.Join(FileDelimiter, urls))
            .With("fileNames", string.Join(FileDelimiter, fileNames))
            .With("newFileNames", string.Join(FileDelimiter, newFileNames))
            .With("originalFilenames", string.Join(FileDelimiter, originalFilenames));
    }

    /// <summary>通用下载请求（GET /common/download?fileName=&amp;delete=）。</summary>
    [HttpGet("/common/download")]
    public async Task<FileContentResult> Download([FromQuery] string? fileName)
    {
        fileName ??= "";
        if (!FileUploadUtil.CheckAllowDownload(fileName))
        {
            throw new BizException($"文件名称({fileName})非法，不允许下载。");
        }

        // 真实文件名：时间戳 + "_" 之后的部分（对应 realFileName 处理）
        var index = fileName.IndexOf('_');
        var realFileName = DateTimeOffset.Now.ToUnixTimeMilliseconds() + fileName[(index + 1)..];

        var path = DownloadDir() + Path.DirectorySeparatorChar +
                   fileName.Replace('/', Path.DirectorySeparatorChar).TrimStart(Path.DirectorySeparatorChar);
        var bytes = await ReadAllBytesAsync(path);
        SetAttachmentHeader(realFileName);

        // 下载后删除（对应 delete 参数）
        if (Request.Query["delete"].ToString() == "true")
        {
            try
            {
                System.IO.File.Delete(path);
            }
            catch
            {
                // 忽略删除失败
            }
        }

        return new FileContentResult(bytes, "application/octet-stream");
    }

    /// <summary>本地资源通用下载（GET /common/download/resource?resource=）。</summary>
    [HttpGet("/common/download/resource")]
    public async Task<FileContentResult> DownloadResource([FromQuery] string? resource)
    {
        resource ??= "";
        if (!FileUploadUtil.CheckAllowDownload(resource))
        {
            throw new BizException($"资源文件({resource})非法，不允许下载。");
        }

        // 本地资源路径：profile + 去掉 /profile 前缀的资源地址
        var relative = FileUploadUtil.StripPrefix(resource)
            .Replace('/', Path.DirectorySeparatorChar)
            .TrimStart(Path.DirectorySeparatorChar);
        var path = Path.Combine(AppConfig.Current.Ruoyi.Profile, relative);
        var downloadName = FileUploadUtil.Name(path);

        var bytes = await ReadAllBytesAsync(path);
        SetAttachmentHeader(downloadName);
        return new FileContentResult(bytes, "application/octet-stream");
    }

    private static string UploadDir() => Path.Combine(AppConfig.Current.Ruoyi.Profile, "upload");

    private static string DownloadDir() => Path.Combine(AppConfig.Current.Ruoyi.Profile, "download");

    private string ServerUrl() => "http://" + Request.Host.Value;

    /// <summary>设置附件下载响应头（对应 FileUtils.setAttachmentResponseHeader）。</summary>
    private void SetAttachmentHeader(string realFileName)
    {
        var encoded = Uri.EscapeDataString(realFileName);
        Response.Headers["Access-Control-Expose-Headers"] = "Content-Disposition,download-filename";
        Response.Headers["Content-Disposition"] = $"attachment; filename={encoded};filename*=utf-8''{encoded}";
        Response.Headers["download-filename"] = encoded;
        Response.Headers.ContentType = "application/octet-stream";
    }

    private static async Task<byte[]> ReadAllBytesAsync(string path)
    {
        try
        {
            return await System.IO.File.ReadAllBytesAsync(path);
        }
        catch (Exception ex)
        {
            throw new BizException("下载文件失败: " + ex.Message);
        }
    }
}
