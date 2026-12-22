[# 奶娃桌宠

奶娃是一款 Windows 桌面宠物，会跟随鼠标视线，随键鼠输入做动作，也会眨眼、做表情和跳舞。右键桌宠或托盘图标可以调整大小、切换趴姿与坐姿、戴眼镜或暂停动作。

## 下载与运行

从 GitHub Releases 下载 `naiwa-desktop-pet-2.9.7-windows-portable.zip`，完整解压后双击 `NaiLongDesktopPet.exe`。请把 `assets` 文件夹留在程序旁边。

## 从源码构建

在装有 .NET Framework 的 64 位 Windows 上，从项目根目录运行 PowerShell。

```powershell
.\build.ps1
```

运行编译结果需要配套的 `assets` 文件夹。可以先把对应版本的便携包解压到其他目录，再用 `-AssetsFrom` 指定含有 `assets` 的目录。

```powershell
.\build.ps1 -AssetsFrom 'D:\Downloads\naiwa-desktop-pet-2.9.7'
.\NaiLongDesktopPet.exe
```

## 本地数据

桌宠通过 Windows 键鼠事件驱动动画。当前代码在本地处理输入，写入本地设置和运行统计。设置路径为 `%APPDATA%\NaiLongDesktopPet\settings.ini`。可以在右键菜单关闭按键气泡。

## 许可

本仓库的程序源码采用 [MIT](LICENSE)。原项目附带的 KuroCat MIT 许可见 [第三方许可](THIRD_PARTY_NOTICES.txt)。角色图、动画和音频随便携包分发，适用各自的素材授权。
](https://github.com/user-attachments/assets/e291a1b2-d8dc-45ac-94e3-957413fc3c63

<h1 align="center">奶娃桌宠</h1>

<p align="center">
  <strong>一只趴在桌面上，陪你敲键盘的 Windows 桌宠。</strong><br>
  你敲一下，它跟着按。光标走到哪儿，它就看向哪儿。闲下来时，还会眨眼、做表情。
</p>

<p align="center">
  <a href="https://github.com/HidosZzz/naiwa-desktop-pet/releases/download/v2.9.7/naiwa-desktop-pet-2.9.7-windows-portable.zip"><strong>下载 Windows 便携版（约 51 MB）</strong></a>
  &nbsp;·&nbsp; <a href="#动作演示">动作演示</a>
  &nbsp;·&nbsp; <a href="#使用方法">使用方法</a>
  &nbsp;·&nbsp; <a href="https://github.com/HidosZzz/naiwa-desktop-pet/releases/tag/v2.9.7">v2.9.7 发布页</a>
</p>

---

## 动作演示

| 跟你一起敲键盘 | 按删除键，它会「嘘」 | 右键，让它跳一段 |
| :---: | :---: | :---: |
| <img src="https://github.com/user-attachments/assets/56850e56-2bb8-4eb3-906c-53098d251a69" width="250" alt="奶娃抬着脚，用手指按下 A 键" /> | <img src="https://github.com/user-attachments/assets/0e6bbbc4-cdb3-436b-a467-74901dbf9a2c" width="250" alt="奶娃一手按删除键，一手在嘴前比出嘘的手势" /> | <img src="https://github.com/user-attachments/assets/705ea348-249b-4ca6-b890-7811cba2496e" width="250" alt="奶娃站起来跳舞" /> |
| 敲键盘、按鼠标时，它会跟着动。 | 按 <kbd>Backspace</kbd> 或 <kbd>Delete</kbd>，看它把手指放到嘴边。 | 选「跳一段舞」看一段，或选「一直跳舞」循环播放。 |

[下载完整宣传片（MP4）](https://github.com/HidosZzz/naiwa-desktop-pet/releases/download/v2.9.7/naiwa-desktop-pet-promo.mp4)

## 使用方法

1. 下载 [v2.9.7 Windows 便携包](https://github.com/HidosZzz/naiwa-desktop-pet/releases/download/v2.9.7/naiwa-desktop-pet-2.9.7-windows-portable.zip)，把整个 ZIP 解压到一个文件夹。
2. 双击 `NaiLongDesktopPet.exe`，让 `assets` 文件夹和程序留在同一目录。
3. 右键奶娃或任务栏通知区域里的图标，即可调大小、切换姿势和眼镜。

| 菜单 | 效果 |
| --- | --- |
| 放下玉足 / 抬起玉足 | 在坐姿和抬脚趴姿之间切换。 |
| 戴上眼镜 / 摘下眼镜 | 切换眼镜，换动作时也会保留当前设置。 |
| 显示按键气泡 | 控制按键名称是否显示在奶娃旁边。 |
| 暂停动作 | 暂停当前动画，再点一次恢复。 |
| 穿透锁定 | 让鼠标点击穿过桌宠。可从托盘图标的右键菜单解除。 |

## 从源码构建

在装有 .NET Framework 的 64 位 Windows 上，从项目根目录运行 PowerShell。

```powershell
.\build.ps1
```

运行编译结果需要配套的 `assets` 文件夹。可以先把对应版本的便携包解压到其他目录，再用 `-AssetsFrom` 指定含有 `assets` 的目录。

```powershell
.\build.ps1 -AssetsFrom 'D:\Downloads\naiwa-desktop-pet-2.9.7'
.\NaiLongDesktopPet.exe
```

## 本地数据

桌宠通过 Windows 键鼠事件驱动动画。当前代码在本地处理输入，写入本地设置和运行统计。设置路径为 `%APPDATA%\NaiLongDesktopPet\settings.ini`。可以在右键菜单关闭按键气泡。

## 许可

本仓库的程序源码采用 [MIT](LICENSE)。原项目附带的 KuroCat MIT 许可见 [第三方许可](THIRD_PARTY_NOTICES.txt)。角色图、动画和音频随便携包分发，适用各自的素材授权。
)
