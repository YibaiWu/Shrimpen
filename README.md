<p align="center">
  <img src="docs/cover.png" alt="虾鸡观察簿 Shrimpen，十二只住在照片里的桌面宠物" width="100%">
</p>

<p align="center">
  <a href="https://github.com/YibaiWu/Shrimpen/releases/download/v0.1.0/Shrimpen.exe"><b>下载 Windows 桌宠</b></a>　·　
  <a href="https://github.com/YibaiWu/Shrimpen/releases/download/v0.1.0/Shrimpen.html"><b>下载可试听的图鉴</b></a>　·　
  <a href="https://github.com/YibaiWu/Shrimpen/releases/download/v0.1.0/Shrimpen-Demo.mp4"><b>42 秒演示</b></a>　·　
  <a href="https://github.com/YibaiWu/Shrimpen/archive/refs/tags/v0.1.0.zip">源码 ZIP</a>
</p>

## 从照片里拎一只回家

选一只喜欢的虾鸡，按住左页照片里的它，拖到桌面上。慢慢挪动它脚下的窗口，看看它能站多久。想收回去时，把它放回观察簿就好。

第一次玩，建议先下载 **Shrimpen.html** 用浏览器打开。点头像能换场景，点照片能听叫声。下方四个时间点可以直接跳到对应的演示片段，离线也能看。

<p align="center">
  <img src="docs/album.png" width="850" alt="观察簿里的白钻虾鸡，以及图鉴、设置、学舌和大小滑块">
</p>

| 想做什么 | 怎么玩 |
| --- | --- |
| 让它安静陪着 | 选「安静」，虾鸡在任务栏附近活动。开启鼠标穿透后，按住 Alt 可以临时抓它。 |
| 带几只出来散步 | 选「漫游」，挑好成员再应用。只翻图鉴不会把虾鸡放出来。 |
| 把它留在屏幕一角 | 切到「无重力」，拖到喜欢的位置再松手。右键点虾鸡可以把大小调到 40% 至 400%。 |
| 试试学舌 | 在「学舌」里试打几个字母。开启鸡鸣后，空格和回车各叫一声。鼠标和滚轮不会触发。 |
| 收工 | 合上观察簿后桌宠仍在。左键点托盘图标重新打开，右键可以暂时隐藏、清理动画缓存或退出。 |

## 下载与运行

在 [版本页](https://github.com/YibaiWu/Shrimpen/releases/latest) 下载 `Shrimpen.exe`，双击运行。推荐 Windows 10 或 11 的 64 位版本，安装 .NET Framework 4.8。程序免安装，素材和叫声都包含在文件里。当前试用版没有数字签名，版本页提供了 SHA-256 校验值。

**桌面键盘跟随和鸡鸣默认关闭。** 开启键盘跟随后，在其他应用里敲下的英文字母可能显示在虾鸡头顶。程序只在本机处理按键，不保存输入记录。部分应用的密码框可能识别不准，输入敏感内容、录屏或共享屏幕前请关闭键盘跟随。

退出后可以直接删除程序。要重置大小、位置和其他偏好，退出后删除 `%LOCALAPPDATA%\ShrimpenYard\quiet-v1.txt`。

## 从源码运行

在 Windows x64 交互式桌面中打开 PowerShell 7，进入仓库根目录。

```powershell
# 编译单文件程序，并自检十二只虾鸡和六种叫声
.\build.ps1

# 重新编译，并测试窗口跟随、拖拽、缩放、图鉴和键盘交互
.\build.ps1 -Test

# 启动刚刚编译的程序
.\build\Shrimpen.exe
```

- [src](src/) 包含 C#、Windows Forms 和原生透明窗口代码。
- [assets](assets/) 包含动画包、观察簿、场景、头像和音效。编译使用系统自带的 .NET Framework 编译器，无需重新生成素材。
- [tests](tests/) 包含交互回归测试和演示用的离屏绘制代码。测试输出留在 `build` 目录。
- [showcase](showcase/) 包含展示页模板。安装 Node.js 20 以上版本和带 libwebp 的 FFmpeg，把版本页的演示视频保存到 `dist/Shrimpen-Demo.mp4`，执行 `node showcase/make.mjs` 即可生成 `dist/Shrimpen.html`。

## 素材说明

角色以项目提供的照片和截图为参考制作，部分原图的作者和再分发授权还待核对。薄荷、爆米花、观察簿底图和场景使用生成图像。六种叫声与演示配乐由项目合成。演示使用程序离屏绘制和预设交互。当前版本用于私人试用和交流，公开发布前请先核实素材授权。
