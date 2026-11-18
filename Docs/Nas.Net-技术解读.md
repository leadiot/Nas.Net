# 用一台旧主机，造一座私有云：Nas.Net 架构拆解与工程实践

> 一个基于 .NET 的轻量级私有云存储方案，如何把"闲置硬件 + 自有数据"变成一套可用的家庭级 NAS 服务。

![云空间](../screenshots/wos-30-cloud.png)

## 一、为什么还要再造一个"网盘"

公有云网盘的问题不必多说：限速、广告、会员分级、隐私条款随时变更。而专业 NAS 硬件的门槛又摆在那里——一台四盘位成品机加上硬盘，预算轻松过万。

Nas.Net 的定位很克制：**不造硬件，只做软件**。把服务端跑在你已有的 Windows、Linux 或 macOS 机器上，一台吃灰的旧笔记本、一台工控小主机，就能变成一台私有云服务器。数据留在自己的磁盘上，多端访问、自动同步、照片归档这些能力一个不少。

这个目标决定了它的技术选型：**跨平台、低资源占用、部署即用**。

## 二、技术栈与整体形态

项目基于开源项目 **Scm.Net** 深度开发，整体是一套标准的 ASP.NET Core 服务端：

| 能力 | 选型 |
| --- | --- |
| 运行时 | ASP.NET Core / .NET 11 |
| 数据访问 | SqlSugar（默认 SQLite，可切换其他数据库） |
| 实时通道 | MQTTnet（Broker + Client） |
| 定时任务 | Quartz.NET |
| 日志 | Serilog（配置驱动的 Sink / Enricher） |
| API 文档 | Microsoft.AspNetCore.OpenApi + Scalar |
| 认证 | JWT Bearer |
| 图像处理 | ImageSharp + ImageSharp.Drawing + MetadataExtractor + ONNX Runtime |
| 宿主形态 | Web 服务，同时支持 Windows 服务托管 |

工程被拆成了按职责分层的多个项目：

```
Scm.Net             宿主与 API 层（Program、Startup、Controllers）
Nas.Server          业务域：Sync / Res / Doc / Log / Cfg / App
Nas.Dao             数据访问：DAO 定义、数据库帮助类
Nas.Dto             传输对象：请求/响应模型
Nas.Common          环境抽象：路径、常量、工具
Nas.Image | Nas.Geo 图像、地理等能力模块
Nas.Alipan | Nas.BaiduPan   第三方网盘对接扩展
```

这种"宿主薄、业务厚"的划分有个直接好处：**业务逻辑不依赖 Web 框架**。`Nas.Server` 是一个普通类库，可以单独测试、单独复用；未来要做桌面端或命令行工具，只需要换一个宿主。

## 三、核心设计一：用"虚拟路径"统一存储语义

私有网盘最容易做乱的地方，是"物理磁盘结构"和"业务权限结构"耦合在一起。Nas.Net 的做法是把两者彻底分开：

- 物理层：每个用户/终端在数据目录下有一个 `Nas/<codes>` 根；
- 逻辑层：所有资源用**虚拟绝对路径**表达，例如 `/Public`、`/Secret`、`/Devices`。

特殊目录在初始化时创建，普通目录与文档共用同一张资源表 `SyncResFileDao`，关键字段包括：

```
type        目录 / 文档
path        虚拟绝对路径（唯一标识）
dir_id      所属目录
name/label  显示名
hash        内容指纹
size        大小
modify_time 修改时间
```

文档的 `path` 是带文件名的完整路径，`dir_id` 指向父目录。这个设计让"按路径查重"变成一次索引查询，也天然支持增量同步——客户端上报路径与 mtime/hash，服务端比对后就能判断是新增、修改还是无变化。

最近新增的**初始演示数据**能力，正是这个模型的自然延伸：首次初始化时扫描运行环境的 `init/nas` 目录，递归调用 `AddResDirDao` 建目录、按 `GetFileKind(扩展名)` 推断类型建文档记录，并把物理文件复制到用户的 `Public` 目录。整个过程做了幂等处理——`Public` 下已有记录就跳过，避免用户删掉演示文件后又被反复重建。

## 四、核心设计二：同步、设备与实时通道

同步功能的关键不是"传文件"，而是"让多端对同一份状态达成一致"。

- **设备维度**：每台客户端绑定为一个终端（Terminal），服务端按终端维度记录同步状态，网页端可以统一查看、管理所有设备；
- **实时维度**：内嵌 MQTT Broker，通过 MQTTnet 提供发布/订阅通道，设备上下线、目录变更可以即时推送，而不必依赖客户端轮询；
- **任务维度**：Quartz 承担周期型作业，图片分析等重活则交给 `BackgroundService` 在后台慢慢消化，不阻塞请求线程。

这套组合的价值在于"削峰"：文件同步是突发流量，AI 图像分析是长时任务，二者用不同的执行模型隔离开，互不干扰。

## 五、核心设计三：照片不只是文件

对家庭用户来说，NAS 里最占空间、也最有价值的是照片。Nas.Net 的图像域做得比"存文件"深一层：

- 解析 EXIF 元数据，建立拍摄日期索引（`NasDocImageDateService`）；
- 人脸识别后做分组（`NasDocImageFaceGroupService`），支持按人浏览；
- 自动打标签（`NasDocImageTagService`），配合 ONNX Runtime 在本地推理，**不上传云端**；
- 分析任务由 `ImageAnalysisBackgroundService` 异步消费，避免阻塞上传。

这条链路的设计思路值得借鉴：把"存储"和"计算"解耦——上传只管落盘建档，识别与分析走后台队列，前端看到的是渐进增强的结果，而不是"上传卡住等 AI"。

## 六、工程化：那些不显眼但决定项目能走多远的细节

一个项目能不能长期维护，往往不取决于功能多少，而取决于工程规范。这套仓库在依赖治理上做了几件正确的事：

**1. 公共编译属性集中管理**

根目录的 `Directory.Build.props` 统一了 `TargetFramework`、`ImplicitUsings`、`Nullable`，各 csproj 只声明差异项。新增项目不会因为漏写 TFM 而"特立独行"。

**2. 中央包版本管理**

`Directory.Packages.props` 打开 `ManagePackageVersionsCentrally`，所有 NuGet 版本集中声明，csproj 里只写包名。同时开启 `CentralPackageTransitivePinningEnabled`，把传递依赖也钉死：

```xml
<PackageVersion Include="Microsoft.IdentityModel.Tokens" Version="8.19.2" />
```

这一条解决的是一类经典事故：`SqlSugarCore` 传递引入的 `Microsoft.Data.SqlClient` 依赖了旧版 IdentityModel，而业务库是按新版编译的，构建时就出现 `MSB3277`——"两个版本的同一个程序集，MSBuild 挑了个错的"。让高版本显式胜出，冲突才真正消失。

**3. 依赖既有减法，也有加法**

清理阶段做减法很痛快：删掉编译期未使用的程序集引用、废弃的 `Mvc.Core 2.3.14`（改用 `FrameworkReference`）、空转的 NuGet 包。但更有价值的是**加法**：用二进制 AssemblyRef 扫描反查"编译时不用、运行期必需"的依赖，补上了 AlibabaCloud SDK、MetadataExtractor、CsvHelper 这类只在反射扫描时才暴露的缺失程序集。

这类问题的典型症状就是 `ReflectionTypeLoadException`——启动即崩，日志里只有一句"找不到文件"。提前用工具把依赖图对齐，比线上排障便宜得多。

## 七、上手体验

部署路径被刻意做得很短：

1. 安装 ASP.NET Core 运行时；
2. 解压发布包（Windows 下就是 `Nas.Web.zip`）；
3. 运行 `Scm.Net.exe`（Windows）或 `dotnet ./Scm.Net.dll`（Linux/macOS）；
4. 浏览器访问 `http://localhost:9999`，默认账号 `admin / 123456`。

数据库默认用 SQLite，零安装；需要更高并发时可以切到其他数据库。服务端也可以注册为 Windows 服务，开机自启，真正做到"部署完就不用管"。

客户端覆盖 Windows（WPF 桌面端）与 Android，设备绑定后即可选择同步目录，支持实时双向同步、增量传输与选择性同步。

## 八、坦诚的边界

一篇负责任的技术介绍，也要说清现状：

- 目前单个文件同步上限约 5 MB，超大文件与完整断点续传仍在完善；
- 服务端与客户端路径深度受操作系统 256 字符限制；
- 测试工程尚未体系化（建议后续切换为 xUnit 并纳入 CI）；
- 部分能力依赖外部程序集（`Libs` 目录），长期看更适合迁移到内部 NuGet 源。

这些都是"正在路上"的问题，而不是设计缺陷——项目本身仍处于快速迭代阶段。

## 九、适合谁

- **想摆脱公有云限速与隐私顾虑的个人用户**：一台旧电脑 + 一块硬盘即可起步；
- **需要多端同步的小团队**：多用户、权限、日志、设备管理都已具备；
- **.NET 技术栈的学习者**：这是一个结构完整、分层清晰、依赖治理规范的实战项目，比大多数"CRUD 脚手架"更值得读。

项目的价值不在于功能堆得多满，而在于它用一套朴素但自洽的模型——**虚拟路径统一存储、DAO 承载状态、MQTT 承载实时、后台服务承载计算**——把一个复杂系统拆成了可以独立演进的部分。对于想自己动手搭一座私有云的开发者来说，这是一个不错的起点。

---

*项目地址：Nas.Net（基于 Scm.Net 深度开发）；在线演示：http://www.c-scm.net ，账号 admin / 123456。*
