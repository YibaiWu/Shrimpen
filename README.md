<h1 align="center"><img src="docs/mark.svg" alt="" width="42" align="absmiddle"> Shrimpen</h1>

<p align="center">虾鸡观察簿 · 十二只住在 Windows 窗沿上的桌面宠物</p>

<p align="center">
  <a href="https://github.com/YibaiWu/Shrimpen/actions/workflows/windows.yml" title="查看 Windows 自动构建和回归测试"><img src="docs/platform.svg" height="20" alt="Windows x64 · C# · .NET Framework 4.8"></a>
</p>

<p align="center">
  <a href="https://github.com/YibaiWu/Shrimpen/releases/latest/download/Shrimpen.exe"><strong>下载 Windows 版</strong></a> ·
  <a href="https://github.com/YibaiWu/Shrimpen/releases/latest">v0.2.1 版本说明</a> ·
  <a href="https://github.com/YibaiWu/Shrimpen/releases/latest/download/Shrimpen-Demo.mp4">42 秒演示</a> ·
  <a href="README.en.md">English</a>
</p>

<p align="center">
  <img src="docs/perch.gif" width="800" alt="原味虾鸡从任务栏跳上记事本，随窗口平移，加速后滑回任务栏">
  <br><sub>慢慢拖动窗口，它会跟着走。突然加速，它就掉回任务栏了。</sub>
</p>

## 第一次见面

下载并运行 `Shrimpen.exe`，在右页挑一只虾鸡，按住左页照片里的它，拖到桌面。点「跳上窗口」试试上面的动作。要是它跳不上去，先把窗口往下挪一点，给它留出站脚的地方。

| 从观察簿里拖出来 | 跟着键盘学舌 |
| :---: | :---: |
| ![薄荷虾鸡离开照片，在桌面悬停，再被送回书里](docs/album.gif) | ![蛋挞虾鸡头顶依次冒出字母，其中一个变成鸡语](docs/typing.gif) |
| 翻页只会预览。把它拖回书里，就能收好。 | 字母先出现，偶尔变成鸡语。开启鸡鸣后，空格、回车和退格各叫一声。 |

## 多养几只

在观察簿左页点 **放养**，从照片或右页头像里把喜欢的虾鸡逐只拖出来。陪玩时直接拖出第二只也会自动进入放养。每种各一只，最多十二只，头像旁的绿点表示它已经在桌面上。

要收回某一只，把它拖回书里、点它的空照片，或右键选「收回」。点「全部收回」可以把桌面腾空。退出时留在放养模式，下次启动会记得哪些虾鸡在桌面上。

<img src="docs/flock.png" width="800" alt="观察簿显示桌面 12 / 12，十二只虾鸡在演示桌面的任务栏上排成一行">

右键点虾鸡就能调大小和音量。「无重力」让它们停在你放手的位置，「漫游」可以批量选好再上桌。想安静工作时，开启鼠标穿透，按住 <kbd>Alt</kbd> 就能临时抓住它。

## 让谁领唱

在「学舌」里开启「桌面键盘跟随」和「轻声鸡鸣」，桌面上的第一只虾鸡会跟着你打字。再拖出几只，也只有领唱的那只回应。想换一只，右键点它，选 **让它领唱**。领唱回到书里后，留下的虾鸡会接班。

普通字母的叫声有间隔，可以右键调节。单独按下 <kbd>Backspace</kbd>、<kbd>Enter</kbd> 或 <kbd>Space</kbd> 都会立即叫一声，按住不放只算一次。

还不打算运行程序？下载[离线图鉴](https://github.com/YibaiWu/Shrimpen/releases/latest/download/Shrimpen.html)，用浏览器打开就能切换十二个场景、试听叫声，或按章节看演示。

## 运行与隐私

- **环境**　推荐 Windows 10 或 11 x64、.NET Framework 4.8。单文件免安装，界面为简体中文。当前试用版未签名，[版本页](https://github.com/YibaiWu/Shrimpen/releases/latest)提供 SHA-256 校验值。
- **键盘跟随**　默认关闭，鸡鸣也默认关闭。打开跟随后，其他应用中按下的英文字母可能出现在虾鸡头顶。按键在本机处理，不写入日志。部分应用的密码框可能识别不准，输入敏感信息或共享屏幕前请先关闭跟随。
- **退出与重置**　合上观察簿后，虾鸡仍在桌面。左键点托盘图标可以重新打开，右键可以退出。退出后删除程序即可卸载。要重置偏好，请删除 `%LOCALAPPDATA%\ShrimpenYard\quiet-v1.txt`。

## 从源码构建

在 Windows x64 桌面环境用 PowerShell 7 打开仓库根目录。构建脚本使用系统的 .NET Framework 编译器，将图像、动作和声音嵌入程序。

```powershell
.\build.ps1           # 编译并自检 12 只虾鸡和 6 种叫声
.\build\Shrimpen.exe  # 启动
```

运行 `.\build.ps1 -Test` 可以重新编译并执行[回归测试](tests/)。[Windows 自动构建](https://github.com/YibaiWu/Shrimpen/actions/workflows/windows.yml)在主分支和合并请求上运行同一套测试，发布标签还会检查程序版本号。

<details>
<summary><b>实现细节</b> · 窗口跟随、动画缓存和键盘输入</summary>

- [Rails.cs](src/Rails.cs) 按窗口层叠顺序找出能落脚的边缘。[World.cs](src/World.cs) 累积短时间内的位移，决定虾鸡是跟着窗口走，还是失去平衡。测试在 30、60 和 120 Hz 下分别模拟拖动。
- [PetHost.cs](src/PetHost.cs) 用独立的 Win32 分层窗口绘制每只虾鸡。[Actors.cs](src/Actors.cs) 按需解压 1,440 帧桌面动作和 576 帧观察簿动作，复用位图，避免同时加载整套动画。
- [KeyCaps.cs](src/KeyCaps.cs) 负责桌面输入和密码框检查。[AirNotes.cs](src/AirNotes.cs) 最多保留六个字母气泡。[Repeat.cs](src/Repeat.cs) 单独控制叫声间隔，避免打字越快，声音越密。
- [展示页](showcase/)使用 Node.js 20 或更新版本和支持 libwebp 的 FFmpeg。将演示视频放到 `dist/Shrimpen-Demo.mp4`，运行 `node showcase/make.mjs` 生成单文件图鉴。

</details>

[查看观察簿截图](docs/album.png) · [反馈问题](https://github.com/YibaiWu/Shrimpen/issues) · [代码与素材使用说明](NOTICE.md)
