# Codex Dragon for Cat Cursor

**上游项目为 [brocketdesign/cat-cursor](https://github.com/brocketdesign/cat-cursor)**。原版 Cat Cursor 由 brocketdesign 开发。本仓库是 Windows 版的独立社区扩展，固定对接 [d85b52bf5a2cacb38d179bf348e74ae5f6b8e441](https://github.com/brocketdesign/cat-cursor/tree/d85b52bf5a2cacb38d179bf348e74ae5f6b8e441)。未获得上游或 OpenAI 官方背书。

## 使用效果

在「样式」里选择 **Codex 龙娘**。打开动作预览中的「骨骼」，可以查看头、肩、肘、手、髋、膝、翼根和三段尾巴的连接。左右键分别驱动两只手，奔跑带动翅膀和发梢，睡觉时收腿闭眼。切换样式即可回到其他角色。

龙娘及其自定义副本使用金色重置券。选择「自定义… → 光标」，打开「隐藏系统鼠标箭头」和「显示重置券主题光标」。普通光标用票面左上角点击。遇到需要精确定位的控件，重置券会缩小，让出操作位置。

| Windows 指针 | 对准位置 |
| --- | --- |
| 文字选择 | 工字形竖线的中心 |
| 链接 | 小手的食指尖 |
| 水平、垂直和两种对角缩放 | 双向箭头中心 |

切回狐狸等其他角色，普通标记变回圆点，文字、链接和缩放指针恢复系统样式。取消隐藏系统箭头或退出程序，可以恢复原指针方案。等待和禁止操作等指针不变。自行绘制光标的应用可能不使用 Windows 标准指针。

绘制代码使用独立的二维矢量部件。角色沿用 Cat Cursor 的动作时钟、状态和跟随系统。图片样式的兼容字段保留在存档中，早期版本不认识新内置角色，建议切回原有样式再退回旧程序。

## 从已有上游源码构建

需要 Windows 10/11、Python 3.9 或更新版、.NET 8 SDK 及 .NET Framework 4.8 编译依赖。使用自己有权使用的上游源码，目录名按下面的例子放在同一工作目录。也可以把第一个参数换成已有上游检出目录的路径。

```powershell
git clone https://github.com/brocketdesign/cat-cursor.git upstream
git -C upstream checkout --detach d85b52bf5a2cacb38d179bf348e74ae5f6b8e441
git clone https://github.com/castlale/CatCursor-CodexDragon.git extension
python extension/tools/apply.py upstream dragon-build
dotnet build dragon-build/windows -c Release -o dragon-build/app
```

接入工具只用 Python 标准库。它先核对构建所需的原件，再把结果写入一个不存在的新目录。源码路径不合要求、输入不匹配或目标目录已经存在时会停止。选用不同的上游提交可能导致校验失败。

建议先让原程序从托盘退出。首次试用可在一个新的 PowerShell 会话中指定独立的配置目录。

```powershell
$env:CATCURSOR_DIR = Join-Path (Get-Location).Path 'dragon-build/test-profile'
& '.\dragon-build\app\Cat Cursor.exe'
```

这个变量只影响配置目录。应用仍会显示桌宠并使用系统光标。退出托盘程序后关闭试用的 PowerShell 会话即可。要沿用已有角色，请先备份原版配置目录 `%APPDATA%\Cat Cursor`，然后从没有设置该变量的环境中启动。此扩展不会替换安装目录里的程序。

## 离屏测试

以下命令在新的测试子目录中检查角色复制与重载、骨骼叠加、图标、重置券光标热点、17 种动作和连续帧透明度，并写出预览图。光标测试通过 Windows 句柄离屏回读，不会替换系统指针。跟随测试不需要启动桌宠。

```powershell
$env:CATCURSOR_DIR = Join-Path (Get-Location).Path 'dragon-build/check-profile'
dotnet build dragon-build/windows -c Release -p:DragonTest=true -o dragon-build/rig-tests
& '.\dragon-build\rig-tests\DragonTests.exe' 'dragon-build/proof'
dotnet build dragon-build/windows -c Release -p:FollowTest=true -o dragon-build/follow-tests
& '.\dragon-build\follow-tests\FollowTests.exe' preview
```

## 文件与来源

- [DragonRig.cs](windows/DragonRig.cs) 给关节定位，绘制层和骨骼预览共享关节坐标。
- [DragonArt.cs](windows/DragonArt.cs) 用曲线、色块和轮廓绘制部件。[DragonMotion.cs](windows/DragonMotion.cs) 把动作转换为旋转和位移。
- [DragonTicket.cs](windows/DragonTicket.cs) 绘制重置券、文字、手形和各方向缩放提示，并分别标定点击位置。
- [apply.py](tools/apply.py) 根据 [changes.json](changes.json) 把新增代码接入本地上游副本。配方中的数字对是换行规范为 LF 后的原文件字符区间，左闭右开。字符串是插入内容。
- [测试](tests) 包含角色、鼠标跟随和可选的 Windows 浮窗检查。浮窗检查会短暂显示测试窗口。
- [版本说明](CHANGELOG.md) 列出这个扩展对上游行为的改动。

角色造型参考 B 站白龙娘同人创作，包括 [ZipZipPipe 的龙娘设定](https://www.bilibili.com/opus/1238613841710940181)、[四月于谎言的 Q 版演绎](https://www.bilibili.com/video/BV1Gxk1z3ECs/)和 [InhamiRei 的 GPT/Codex 龙娘](https://www.bilibili.com/zh-Hans/video/BV1Dqxh6BEzS/)。相关作品和标识归各自权利人所有。扩展未附原画、截图、视频、声音、原工程、上游二进制或安装包。请单独核对[上游许可情况](https://github.com/brocketdesign/cat-cursor/issues/9)和所需的分发授权。
