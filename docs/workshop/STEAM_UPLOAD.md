# Steam 创意工坊分支更新

后续工坊正式版（`public`）默认使用脚本上传，测试版（`public-beta`）仍由维护者手动上传。在 Windows 上保持 Steam 登录条目所有者账号，并在仓库根目录操作。

先构建对应分支。若本机安装的是测试版，正式版构建通过 `-GameDataDir` 指向正式版游戏程序集快照，目录中须有 `release_info.json`。上传时直接使用构建产物，两步都无需切换 Steam 分支。

```powershell
./tools/build-workshop-variant.ps1 -Branch public -GameDataDir tmp/game-0.111.1
# 若本机已安装目标版本的测试版，可直接构建测试版。
./tools/build-workshop-variant.ps1 -Branch public-beta
```

正式版构建完成后，先检查再上传。同一次发布若更新两个分支，核对两份清单的顶层 `version` 一致。

```powershell
./tools/upload-workshop.ps1 -Branch public
./tools/upload-workshop.ps1 -Branch public -Upload -ChangeNote '这里填写更新说明'
```

第一条只检查本地包、Steam 账号及条目的现有分支范围。第二条向能天使现有条目 `3801483321` 提交正式版文件。

脚本读取 `dist/workshop/public/` 中已构建的包，将最早和最新兼容分支都设为 `public`。它从本地游戏安装读取 Steamworks DLL，无须启动游戏。清单版本来自包内 `AK_Exusiai.json`。手动上传测试版时，选择 `dist/workshop/public-beta-0.114.0/`，并将兼容范围的两端都设为 `public-beta`。

此命令只用于更新已有分支包，保留页面介绍、封面、预览、可见性和工坊依赖。Steam 接受提交后，仍需在工坊查看审核和下发状态。若要回滚，用上一个已验证的对应分支包重新提交。

若 Steam 返回超时，先查工坊变更记录和 Steam 的 `logs/workshop_log.txt`。内容和变更说明可能已经写入，确认后再决定是否重试。
