# Rd桌面整理

[下载安装包](https://github.com/RaymonDaiX/rd-desktop-organizer/releases/download/v1.4.3/RdDesktop-1.4.3-x64-Setup.exe) · [便携版及校验文件](https://github.com/RaymonDaiX/rd-desktop-organizer/releases/latest) · [使用说明](使用说明.md) · [English](README.en.md)

在 Windows 桌面上用可移动、可折叠的分格整理文件、文件夹和快捷方式。收纳和排序只改变布局，原文件保留在原路径。

## 快速开始

1. 下载 **1.4.3** 安装包，或解压便携版并运行 `Rd桌面整理.exe`。支持 Windows 10 1607 及以上和 Windows 11 x64，已内置 .NET 10 运行时。当前版本未签名。
2. 首次运行会按用途为已有桌面项目创建六个分格。之后新增的项目先留在桌面，拖入分格即可收纳。右键选择「放回桌面」即可取出。
3. 从桌面、分格或管理窗口拖出文件，放到微信等接收文件的程序中。拖回桌面空白处可以调整独立图标的位置。

通过托盘菜单切换桌面模式和管理窗口，设置登录自启动。管理窗口支持 **Ctrl+K** 搜索、**F5** 刷新、**Ctrl+Z** 撤销布局调整。重命名和删除到回收站会操作真实文件，布局撤销无法恢复这些操作。

## 分格和外观

- 拖动标题移动分格，拖动边缘按行列缩放。靠近其他分格时自动吸附，按住 Shift 可暂停吸附。
- 悬停时仅展开当前内容显示不全的分格，保持手动折叠的分格原样。
- 支持浅色、深色和跟随系统，以及亚克力、毛玻璃、清透和纯色背景。可以单独设置文件夹颜色、应用图标重绘和背景图。

## 从 Lite 切换

本仓库从 1.4.3 起发布完整版。[原 Lite 源码](https://github.com/RaymonDaiX/rd-desktop-organizer/tree/81167ffc8823c72814371be2964dd712db48ec6d)仍可查看。切换前请关闭 Lite 并取消其自启动，避免两个程序同时控制 Windows 桌面图标层。

完整版使用 `%LOCALAPPDATA%\GridDesk`，不会自动导入 Lite 的 `%LOCALAPPDATA%\GridDeskOpen` 布局。卸载完整版会保留布局和桌面文件。

## 从源码构建

在 Windows x64 上安装 .NET 10 SDK 和 PowerShell 7。在仓库根目录运行以下命令，构建前请退出正在该目录运行的便携版。

```powershell
dotnet run --project tests -c Release
./build.ps1
./installer/build.ps1 -Compiler "C:\Program Files (x86)\NSIS\makensis.exe"
```

第一条命令会将测试创建的临时文件和空文件夹移到回收站。第二条生成根目录中的便携版。最后一步需要 NSIS 3，请按本机安装路径指定编译器，安装包输出至 `dist`。

可选的 `./test-ui.ps1` 会短暂控制鼠标和键盘，截图保存在本机 `tests/output`，可能包含桌面项目名称。

## 许可

[MIT](LICENSE) · [RaymonDaiX](https://github.com/RaymonDaiX) · Raymondaix@outlook.com
