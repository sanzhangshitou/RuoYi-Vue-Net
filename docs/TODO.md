# RuoYi-Vue-Net 迁移进度与差异记录

目标：把 Go 版 `RuoYi-Vue-Go`（Java RuoYi-Vue 3.9.2 的重写）等价重写为 .NET，
接口契约与前端 RuoYi-Vue3 保持一致（前端不做修改）。

## 已完成

- 基础框架：`bootstrap/Program.cs`（中间件管线、静态资源 `/profile`、Serilog、JSON camelCase）
- 配置：`config` 默认值 → `.env`（DotNetEnv，保留系统环境变量优先级）→ 系统环境变量
- 基础设施：Dapper + MySqlConnector（`Db`）、StackExchange.Redis（`Cache`）、SkiaSharp 验证码、ClosedXML Excel、文件上传
- 统一响应 `AjaxResult` / `TableData` / `BizException`、分页 `PageDomain`、i18n 消息表
- 认证：JWT HS512（密钥 SHA512(secret)）、Redis `login_tokens:`、30 分钟有效期、剩余 20 分钟自动续期、密码错误 5 次锁定 10 分钟、IP 黑名单（`;` 分隔 + `*` + 网段）
- 权限：`[RequiresPermission]`（对应 `@ss.hasPermi`，admin `*:*:*` 绕过，403）、数据权限 SQL 片段 `DataScopeHelper`
- 中间件：全局异常（HTTP 200 + code）、CORS、XSS（JSON body 转义）、认证（401）、权限、操作日志（含失败记录与密码脱敏）、防重复提交
- 接口：登录 / 登出 / 验证码 / getInfo / getRouters / unlockscreen / register
- 系统管理：用户与个人中心、角色、菜单、部门、岗位、字典、参数、公告（含已读）
- 监控：在线用户、操作日志、登录日志
- 通用：上传 / 多文件上传 / 下载 / 资源下载
- Excel 导入导出（用户/角色/岗位/字典类型/字典数据/参数/操作日志/登录日志）

## 联调验证记录（2026-11-28）

临时以 `SERVER_PORT=8788`（避免占用 Go 版的 8787）连接 `.env` 中的远程 MySQL / Redis 实测：

- 认证链路：`captchaImage`（JPEG 裸 base64，160×60）→ 登录签发 219 字符 JWT → `getInfo`（admin/研发部门/`*:*:*`）→ `getRouters`（2 个顶级路由）→ `unlockscreen` → `logout`
- 列表/详情（全部 200）：用户（2）、角色（2）、菜单（85/树 4）、部门（10）、岗位（4）、字典类型（10）/数据（29）、参数（9）、公告（3）、在线用户、操作日志、登录日志
- 响应结构核对：`authRole` = `{user, roles}`、`role/deptTree` = `{depts, checkedKeys}`、`roleMenuTreeselect` = `{menus, checkedKeys}`、`listTop` = `{data, unreadCount}`、`profile` = `{data, roleGroup, postGroup}`、`configKey` 值在 `msg`
- 查询能力：`orderByColumn/isAsc` 排序、`params[beginTime]/endTime` 时间过滤、`userName/dictType/noticeTitle` 模糊过滤均生效
- 写操作往返：参数、字典类型+字典数据、公告 均完成 新增→修改→查询→删除（数据已清理，恢复初始条数）
- 部分更新：`role/changeStatus` 后 `roleSort=2`、联动标记未被重置（与 Go 修复后行为一致）
- 导出：用户/角色/岗位/字典类型/字典数据/参数/操作日志/登录日志/用户导入模板 均返回非空 xlsx（6.4KB~14.5KB）
- 上传：`/common/upload`、`/common/uploads` 返回绝对 `url` 与 `/profile/upload/yyyy/MM/dd/...`，静态访问 200（测试文件已清理）
- 操作日志：成功记录 `status=0`；校验失败记录 `status=1` + `errorMsg`，参数已剔除密码字段
- 异常/越权：无 token 与伪造 token 均返回 `{"code":401,...}`；超管删除保护、唯一性校验文案与 Go 一致

未实测（后续联调可补）：

- `POST /system/user/importData` 实际导入（仅验证了导入模板导出）
- 个人中心头像上传 `/system/user/profile/avatar`
- 前端页面级联调：需停止 Go 版（占用 8787）后在本项目执行 `dotnet run`

## 与 Java / Go 的已知差异（待确认或后续优化）


1. **ORM 选型**：使用 Dapper 原生 SQL（与 Go 版 raw SQL 语义一致），未引入 EF Core，因此没有迁移文件；表结构以 `database/sql` 初始化脚本为准。
2. **验证码字体**：使用系统 Arial（SkiaSharp），Windows 正常；Linux 容器需安装字体或改为内嵌字体。
3. **时间序列化格式**：System.Text.Json 输出 ISO 8601（`2026-11-28T17:00:00`），Java/Go 为 `yyyy-MM-dd HH:mm:ss`；
   前端 `parseTime` 两者都支持，详情弹窗显示格式略有差异。
4. **null 字段**：保留 null 输出（与 Java 一致），未使用 `omitempty` 语义。
5. **分页实现**：列表 SQL 直接 `limit/offset`（用户/角色/部门/岗位/日志等）；字典/参数/公告在 Go 版是内存分页，.NET 版同样保留“全量查询后切片”以保持一致，数据量大时可改为 SQL 分页。
6. **排序参数**：`orderByColumn/isAsc` 已支持（`PageDomain.OrderBy` 做了列名白名单），与 Go 一致；部分模块仍需按 Go 行为逐个确认默认排序。
7. **参数校验**：手写校验（未引入 FluentValidation），文案与 Java 实体注解一致。
8. **限流**：Go 版有 `RateLimiter` 中间件但未挂载路由，.NET 版暂未提供。
9. **防盗链 Referer**：Go 版仅读取配置未启用，.NET 版同样未实现校验。
10. **验证码关闭时仍生成图片并写 Redis**：与 Go 行为一致（Java 直接返回 `captchaEnabled=false`），如需严格对齐可调整。
11. **在线用户 / 角色权限刷新**：使用 Redis `KEYS` 扫描（与 Go 一致），生产数据量大时建议改 `SCAN`。
12. **导出文件名**：直接使用中文文件名（`Content-Disposition` 未做 RFC5987 编码），Chrome 正常，特殊浏览器可能有差异。
13. **端口**：默认 `8787` 与前端 vite proxy 对齐；与 Go 版不能同时启动（会端口冲突）。
14. **数据库 / Redis**：`.env` 直接复用了 Go 版联调用的远程实例，生产部署需替换。
15. **OpenAPI**：开发环境仅提供 `/openapi/v1.json`，未集成 Swagger UI（Java 版有 springdoc）。
16. **单元测试**：暂未补充 xUnit 测试，后续可为 `DataScopeHelper`、`HttpUtil.IsMatchedIp`、Token 续期等纯逻辑加测试。
17. **操作日志 method 字段**：记录路由模板（与 Go 一致），Java 为 `类.方法`。
18. **公告已读**：`sys_notice_read` 为自定义扩展表，Java 原版无此功能（与 Go 版一致）。

## 与 Java/Go 对齐的接口清单

见 `docs/CONVENTIONS.md` 与各控制器；路径与权限串按 Go 版 `routes/*` 一一映射。

## 后续可做

- [ ] 为纯逻辑补充 xUnit 单元测试
- [ ] 字典/参数/公告改 SQL 分页（若数据量增长）
- [ ] 内嵌验证码字体，保证 Linux 部署一致
- [ ] 统一时间序列化为 `yyyy-MM-dd HH:mm:ss`（自定义 JsonConverter）
- [ ] 在线用户/权限刷新改 `SCAN`
- [ ] 引入统一参数校验库（可选）
