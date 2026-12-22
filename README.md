# 奶娃桌宠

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
