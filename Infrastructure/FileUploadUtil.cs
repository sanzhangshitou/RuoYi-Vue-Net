// 文件上传（对应 Java 版 FileUploadUtils/FileUtils / Go 版 fileutil）。
namespace RuoYi.Infrastructure;

using RuoYi.Common;
using RuoYi.Config;

public static class FileUploadUtil
{
    public const long DefaultMaxSize = 50L * 1024 * 1024;
    public const int DefaultFileNameLength = 100;
    public const string ResourcePrefix = "/profile";

    public static readonly string[] DefaultAllowedExtension =
    {
        // 图片
        "bmp", "gif", "jpg", "jpeg", "png",
        // office / 文本
        "doc", "docx", "xls", "xlsx", "ppt", "pptx", "txt",
        // 压缩文件
        "rar", "zip", "gz", "bz2",
        // 视频
        "mp4", "avi", "rmvb",
        // pdf
        "pdf"
    };

    public static readonly string[] ImageExtension = { "bmp", "gif", "jpg", "jpeg", "png" };

    /// <summary>上传文件（对应 FileUploadUtils.upload），返回访问地址与磁盘绝对路径。</summary>
    public static async Task<(string Url, string AbsPath)> UploadAsync(IFormFile file, string baseDir)
    {
        Validate(file, DefaultAllowedExtension);

        var ext = Extension(file.FileName);
        var baseName = Path.GetFileNameWithoutExtension(file.FileName);
        var fileName = $"{DatePath()}/{baseName}_{Ids.SeqId()}.{ext}";
        var absPath = Path.Combine(baseDir, fileName.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(absPath)!);
        await SaveAsync(file, absPath);
        return (AccessPath(baseDir, fileName), absPath);
    }

    /// <summary>上传头像（仅图片、UUID 命名）。</summary>
    public static async Task<(string Url, string AbsPath)> UploadAvatarAsync(IFormFile file, string baseDir)
    {
        Validate(file, ImageExtension);

        var ext = Extension(file.FileName);
        var fileName = $"{DatePath()}/{Ids.NewUuid().Replace("-", "")}.{ext}";
        var absPath = Path.Combine(baseDir, fileName.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(absPath)!);
        await SaveAsync(file, absPath);
        return (AccessPath(baseDir, fileName), absPath);
    }

    private static void Validate(IFormFile file, string[] allowed)
    {
        if (file.FileName.Length > DefaultFileNameLength)
        {
            throw new BizException($"上传的文件名最长{DefaultFileNameLength}个字符");
        }
        if (file.Length > DefaultMaxSize)
        {
            throw new BizException(I18n.Message("upload.exceed.maxSize", DefaultMaxSize / 1024 / 1024));
        }
        var ext = Extension(file.FileName);
        if (!allowed.Contains(ext, StringComparer.OrdinalIgnoreCase))
        {
            throw new BizException($"文件[{file.FileName}]后缀[{ext}]不正确，请上传{string.Join(",", allowed)}格式");
        }
    }

    private static async Task SaveAsync(IFormFile file, string absPath)
    {
        await using var stream = File.Create(absPath);
        await file.CopyToAsync(stream);
    }

    public static string Extension(string filename) => Path.GetExtension(filename).TrimStart('.').ToLowerInvariant();

    public static string DatePath() => DateTime.Now.ToString("yyyy/MM/dd");

    /// <summary>访问路径：/profile + baseDir 相对 profile 的部分 + 文件名。</summary>
    private static string AccessPath(string baseDir, string fileName)
    {
        var root = AppConfig.Current.Ruoyi.Profile.Replace('\\', '/').TrimEnd('/');
        var dir = baseDir.Replace('\\', '/');
        var rel = dir.StartsWith(root, StringComparison.Ordinal) ? dir[root.Length..].Trim('/') : "";
        return rel.Length == 0
            ? $"{ResourcePrefix}/{fileName}"
            : $"{ResourcePrefix}/{rel}/{fileName}";
    }

    /// <summary>校验是否允许下载（对应 FileUtils.checkAllowDownload）。</summary>
    public static bool CheckAllowDownload(string resource)
    {
        if (string.IsNullOrEmpty(resource) || resource.Contains("..")) return false;
        return DefaultAllowedExtension.Contains(Extension(resource), StringComparer.OrdinalIgnoreCase);
    }

    public static string StripPrefix(string resource) =>
        resource.StartsWith(ResourcePrefix, StringComparison.Ordinal) ? resource[ResourcePrefix.Length..] : resource;

    public static string Name(string path) => Path.GetFileName(path);
}
