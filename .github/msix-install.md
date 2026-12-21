# 安装 FinalTick x64

适用于 Windows 10 2004（内部版本 19041）及更新版本的 Windows x64。压缩包中包含 FinalTick 的 MSIX 安装包和自签名公钥证书 `FinalTick.cer`。首次安装前，请确认设备已安装以下运行时。

- .NET Runtime 10.0（Windows x64）。[Microsoft .NET 下载](https://dotnet.microsoft.com/zh-cn/download/dotnet/10.0)
- Windows App Runtime 2.3.1 或更新的 2.x 版本（x64）。[Windows App Runtime 下载](https://learn.microsoft.com/zh-cn/windows/apps/windows-app-sdk/downloads)

1. 从 FinalTick 仓库的 GitHub Actions 下载并解压 `FinalTick-MSIX-x64`。
2. 以管理员身份打开 Windows PowerShell，切换到解压目录，导入同一压缩包内的证书。首次安装和签名证书更换后需要执行这一步。

   ```powershell
   Import-Certificate -FilePath .\FinalTick.cer -CertStoreLocation Cert:\LocalMachine\TrustedPeople
   ```

3. 双击 `FinalTick.App_版本号_x64.msix`，然后选择「安装」。也可以在解压目录执行以下命令。

   ```powershell
   $package = Get-Item -Path .\FinalTick.App_*_x64.msix
   Add-AppxPackage -Path $package.FullName
   ```

4. 从开始菜单打开「FinalTick 考试计时器」。

只导入来自 [FinalTick 官方构建](https://github.com/HickoryTrail/FinalTick/actions/workflows/msix.yml) 的证书。安装后可在 Windows「设置 → 应用」中卸载 FinalTick。若还要移除对此签名证书的信任，在本地计算机证书管理器（`certlm.msc`）的「受信任的人 → 证书」中，按 `FinalTick.cer` 的指纹找到并删除该证书。
