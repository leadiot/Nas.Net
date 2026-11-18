# Nas.Net 上手教程：把旧电脑变成私有云

## 适合谁

有闲置的 Windows / Linux / macOS 机器，想摆脱网盘限速与隐私顾虑，只需文件同步与相册归档即可。

## 一、准备

1. 安装 ASP.NET Core 运行时（.NET 11），默认选项；
2. 解压 `Nas.Web.zip` 到浅目录，如 `D:\Nas`；
3. 检查剩余空间。

## 二、启动

```powershell
cd D:\Nas\Nas.Web
.\Scm.Net.exe
```

Linux / macOS 执行 `dotnet ./Scm.Net.dll`。浏览器打开 `http://localhost:9999`，默认 `admin / 123456`，登录后立即改密码；数据库默认 SQLite。

## 三、首次初始化

启动后系统自动：

1. 建立用户空间 `Nas/<codes>`；
2. 创建 `/Public`、`/Secret`、`/Devices` 三个特殊目录；
3. 扫描运行环境的 `init/nas`，把内容登记为资源并复制到 `/Public`，作为演示数据。

过程幂等：`/Public` 已有内容即跳过。

## 四、接入客户端

运行 `Nas.Wpf.exe` 或安装 Android APK → 填服务端地址 `http://<内网IP>:9999` → 登录并绑定设备 → 选择本地同步目录。网页端可查看所有终端与同步日志。

## 五、数据在哪

- 文件：`Nas/<codes>/Public`（公开）、`Secret`（私密）；
- 元数据：SQLite，记录路径、大小、哈希、时间、所属目录；
- 备份：停服务，整目录拷贝。

## 六、常见坑

| 现象 | 处理 |
| --- | --- |
| 打不开页面 | 端口 9999 被占或防火墙拦截 |
| 大文件失败 | 单文件上限约 5 MB |
| 路径报错 | 目录层级保持浅，系统限 256 字符 |
| 外部设备连不上 | 用内网 IP，别用 localhost |

## 七、二次开发

控制器在 `Scm.Net`，业务在 `Nas.Server`（Sync / Res / Doc 按域分目录），数据层在 `Nas.Dao`。新增依赖前先看根目录的 `Directory.Build.props`（统一框架与选项）与 `Directory.Packages.props`（集中管理包版本，csproj 只写包名）。

## 小结

装运行时、解压、启动；绑设备、选目录。可先到演示站 `http://www.c-scm.net`（admin / 123456）试用再部署。
