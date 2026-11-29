# RuoYi-Vue-Net

基于 **.NET 11（ASP.NET Core + Dapper + MySqlConnector）** 重写的 [RuoYi-Vue](https://gitee.com/y_project/RuoYi-Vue) 3.9.2 后台管理框架后端。

接口路径、权限标识、数据表结构、返回结构（`{code,msg,data}` / `{code,msg,rows,total}`）与 Java 原版、Go 版保持一致，
可直接对接未修改的 RuoYi-Vue3 前端。

## 技术栈

| 能力 | 实现 |
|---|---|
| Web 框架 | ASP.NET Core 11（Controller 模式、属性路由） |
| 配置 | [DotNetEnv](https://github.com/tonerdo/dotnet-env) 解析 `.env` + 代码默认值 |
| 数据访问 | [Dapper](https://github.com/DapperLib/Dapper) + [MySqlConnector](https://github.com/mysql-net/MySqlConnector)（保留原生 SQL） |
| 缓存 / 会话 | [StackExchange.Redis](https://github.com/StackExchange/StackExchange.Redis) |
| 认证 | JWT（HS512，密钥 = SHA512(secret)）+ Redis 会话 |
| 密码 | [BCrypt.Net-Next](https://github.com/BcryptNet/bcrypt.net)（与 Java BCryptPasswordEncoder 互通） |
| 验证码 | SkiaSharp 绘制（math / char，160×60） |
| Excel | [ClosedXML](https://github.com/ClosedXML/ClosedXML) |
| 日志 | Serilog（控制台 + 按天滚动文件） |

## 目录结构

```
.
├── app/                    # 应用代码
│   ├── Attributes/         # 权限、操作日志、防重复提交注解
│   ├── Auth/               # 登录用户、Token、密码、登录/注册服务
│   ├── Common/             # 统一响应、分页、异常、i18n、ID/HTTP/字符串工具
│   ├── Config/             # 配置模型与 .env 加载
│   ├── Controllers/        # 接口层（Common / Monitor / System）
│   ├── Entities/           # 路由等视图对象
│   ├── Infrastructure/     # DB / Redis / 验证码 / Excel / 文件上传
│   ├── Middleware/         # 异常、CORS、XSS、认证、权限、操作日志、防重
│   ├── Models/             # 数据库实体
│   ├── Repositories/       # 数据访问
│   └── Services/           # 业务逻辑（System / Monitor 子目录）
├── bootstrap/              # 应用入口（Program.cs）
├── config/                 # 应用配置文件（appsettings*.json）
├── docs/                   # 开发约定、迁移进度、接口调试
├── storage/                # 运行产物：logs / upload（已忽略）
├── Properties/             # 启动配置
├── .env.example
├── RuoYi-Vue-Net.csproj
└── README.md
```

## 快速开始

```powershell
dotnet restore
copy .env.example .env      # 修改数据库 / Redis 连接
dotnet run                  # 默认监听 8787（与前端 vite proxy 一致）
```

构建与检查：

```powershell
dotnet build
```

## 配置说明

配置优先级（后者覆盖前者）：

```
代码默认值  →  项目根目录 .env（DotNetEnv，不覆盖已存在环境变量）  →  操作系统环境变量
```

常用配置项见 [.env.example](.env.example)。

## 与 Java / Go 版本的关系

- 接口路径、权限字符串、返回结构、Redis key（`login_tokens:`、`captcha_codes:`、`sys_config:`、`sys_dict:` 等）一致
- 不实现的模块与 Java/Go 当前范围保持一致：代码生成器、Druid 监控、Swagger UI、多数据源、定时任务、服务器监控、缓存监控
- 行为差异与待确认项见 [docs/TODO.md](docs/TODO.md)
