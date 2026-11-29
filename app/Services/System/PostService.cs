// 岗位业务（对应 Go 版 app/Services/System/post_service.go）。
namespace RuoYi.Services;

using RuoYi.Common;
using RuoYi.Infrastructure;
using RuoYi.Models;
using RuoYi.Repositories;

public static partial class PostService
{
    /// <summary>查询岗位信息集合（对应 selectPostList）。</summary>
    public static Task<(List<SysPost> Rows, long Total)> SelectPostListAsync(SysPost post, PageDomain? pd) =>
        PostRepository.SelectPostListAsync(post, pd);

    /// <summary>查询所有岗位（对应 selectPostAll）。</summary>
    public static Task<List<SysPost>> SelectPostAllAsync() => PostRepository.SelectPostAllAsync();

    /// <summary>通过岗位ID查询岗位（对应 selectPostById）。</summary>
    public static Task<SysPost?> SelectPostByIdAsync(long postId) => PostRepository.SelectPostByIdAsync(postId);

    /// <summary>校验岗位名称是否唯一（对应 checkPostNameUnique）。</summary>
    public static async Task<bool> CheckPostNameUniqueAsync(SysPost post)
    {
        var postId = post.PostId == 0 ? -1 : post.PostId;
        var info = await PostRepository.CheckPostNameUniqueAsync(post.PostName);
        return info is null || info.PostId == postId;
    }

    /// <summary>校验岗位编码是否唯一（对应 checkPostCodeUnique）。</summary>
    public static async Task<bool> CheckPostCodeUniqueAsync(SysPost post)
    {
        var postId = post.PostId == 0 ? -1 : post.PostId;
        var info = await PostRepository.CheckPostCodeUniqueAsync(post.PostCode);
        return info is null || info.PostId == postId;
    }

    /// <summary>批量删除岗位信息（对应 deletePostByIds）。</summary>
    public static async Task<int> DeletePostByIdsAsync(List<long> postIds)
    {
        foreach (var postId in postIds)
        {
            var post = await SelectPostByIdAsync(postId);
            if (await PostRepository.CountUserPostByIdAsync(postId) > 0)
            {
                throw new BizException((post?.PostName ?? "") + "已分配,不能删除");
            }
        }
        return await PostRepository.DeletePostByIdsAsync(postIds);
    }

    /// <summary>新增保存岗位信息（对应 insertPost）。</summary>
    public static Task<int> InsertPostAsync(SysPost post) => PostRepository.InsertPostAsync(post);

    /// <summary>修改保存岗位信息（对应 updatePost）。</summary>
    public static Task<int> UpdatePostAsync(SysPost post) => PostRepository.UpdatePostAsync(post);

    /// <summary>岗位字段校验（对应 SysPost 上的 Bean Validation 注解）。</summary>
    public static void ValidatePost(SysPost post)
    {
        if (string.IsNullOrEmpty(post.PostCode)) throw new BizException("岗位编码不能为空");
        if (post.PostCode.Length > 64) throw new BizException("岗位编码长度不能超过64个字符");
        if (string.IsNullOrEmpty(post.PostName)) throw new BizException("岗位名称不能为空");
        if (post.PostName.Length > 50) throw new BizException("岗位名称长度不能超过50个字符");
    }

    /// <summary>构建岗位导出数据（对应 BuildPostExportRows，含字典转换）。</summary>
    public static List<PostExportRow> BuildPostExportRows(List<SysPost> list) =>
        list.Select(post => new PostExportRow
        {
            PostId = post.PostId,
            PostCode = post.PostCode,
            PostName = post.PostName,
            PostSort = post.PostSort,
            Status = ConvertPostStatus(post.Status)
        }).ToList();

    private static string ConvertPostStatus(string? status) => status switch
    {
        "0" => "正常",
        "1" => "停用",
        _ => status ?? ""
    };
}

/// <summary>岗位导出行（对应 SysPost 的 @Excel 导出列）。</summary>
public sealed class PostExportRow
{
    [ExcelColumn("岗位序号", 0)] public long PostId { get; set; }
    [ExcelColumn("岗位编码", 1)] public string? PostCode { get; set; }
    [ExcelColumn("岗位名称", 2)] public string? PostName { get; set; }
    [ExcelColumn("岗位排序", 3)] public int PostSort { get; set; }
    [ExcelColumn("状态", 4)] public string? Status { get; set; }
}
