// 通知公告业务（对应 Go 版 notice_service.go / Java 版 SysNoticeServiceImpl + SysNoticeReadServiceImpl）。
namespace RuoYi.Services;

using System.Text;
using RuoYi.Common;
using RuoYi.Models;
using RuoYi.Repositories;

public static class NoticeService
{
    // ---------------- 公告 ----------------

    public static Task<List<SysNotice>> SelectNoticeListAsync(SysNotice q, string? beginTime, string? endTime) =>
        NoticeRepository.SelectNoticeListAsync(q, beginTime, endTime);

    public static Task<SysNotice?> SelectNoticeByIdAsync(long noticeId) =>
        NoticeRepository.SelectNoticeByIdAsync(noticeId);

    /// <summary>新增公告（对应 insertNotice）。</summary>
    public static async Task<int> InsertNoticeAsync(SysNotice n)
    {
        ValidateNotice(n);
        n.CreateTime = DateTime.Now;
        return await NoticeRepository.InsertNoticeAsync(n);
    }

    /// <summary>修改公告（对应 updateNotice）。</summary>
    public static Task<int> UpdateNoticeAsync(SysNotice n)
    {
        ValidateNotice(n);
        return NoticeRepository.UpdateNoticeAsync(n);
    }

    /// <summary>批量删除公告（对应 deleteNoticeByIds，返回删除条数）。</summary>
    public static async Task<int> DeleteNoticeByIdsAsync(List<long> noticeIds)
    {
        await NoticeRepository.DeleteNoticeByIdsAsync(noticeIds);
        return noticeIds.Count;
    }

    private static void ValidateNotice(SysNotice n)
    {
        if (StringUtil.IsEmpty(n.NoticeTitle)) throw new BizException("公告标题不能为空");
        if (n.NoticeTitle.EnumerateRunes().Count() > 50) throw new BizException("公告标题不能超过50个字符");
    }

    // ---------------- 公告已读 ----------------

    /// <summary>标记已读（对应 markRead）。</summary>
    public static Task MarkReadAsync(long noticeId, long userId) =>
        NoticeRepository.InsertNoticeReadAsync(noticeId, userId);

    /// <summary>批量标记已读（对应 markReadBatch）。</summary>
    public static Task MarkReadBatchAsync(long userId, List<long> noticeIds) =>
        NoticeRepository.InsertNoticeReadBatchAsync(userId, noticeIds);

    public static Task<long> SelectUnreadCountAsync(long userId) => NoticeRepository.SelectUnreadCountAsync(userId);

    /// <summary>查询带已读状态的公告列表（对应 selectNoticeListWithReadStatus）。</summary>
    public static Task<List<SysNotice>> SelectNoticeListWithReadStatusAsync(long userId, int limit) =>
        NoticeRepository.SelectNoticeListWithReadStatusAsync(userId, limit);

    /// <summary>查询已阅读公告的用户列表（对应 selectReadUsersByNoticeId）。</summary>
    public static Task<List<NoticeRepository.NoticeReadUserRow>> SelectReadUsersByNoticeIdAsync(
        long noticeId, string? searchValue) =>
        NoticeRepository.SelectReadUsersByNoticeIdAsync(noticeId, searchValue);

    /// <summary>删除公告时清理已读记录（对应 deleteByNoticeIds）。</summary>
    public static Task DeleteByNoticeIdsAsync(List<long> noticeIds) =>
        NoticeRepository.DeleteByNoticeIdsAsync(noticeIds);
}
