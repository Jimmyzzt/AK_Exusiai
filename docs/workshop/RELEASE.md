# 能天使 Mod 发布流程

此页统一维护发布构建、Steam 创意工坊与 GitHub Release 的操作。以后发布流程、核验和回滚说明都更新在这里。本目录只保留最新版中英更新说明。发布前将旧版 changelog 移到 `docs/archive/`，并更新引用。

## 构建发布包

从仓库根目录操作。若同一次发布覆盖两个分支，从同一个 Git 提交构建，检查两份清单的顶层 `version` 一致，并核对实际游戏和 RitsuLib 兼容性。构建脚本输出 DLL、PCK 和 JSON 到 `dist/workshop/public/` 或 `dist/workshop/public-beta-0.114.0/`。

先构建对应分支。若本机安装的是测试版，正式版构建通过 `-GameDataDir` 指向正式版游戏程序集快照，目录中须有 `release_info.json`。上传时直接使用构建产物，两步都无需切换 Steam 分支。

```powershell
./tools/release/build-workshop-variant.ps1 -Branch public -GameDataDir tmp/game-0.111.1
# 若本机已安装目标版本的测试版，可直接构建测试版。
./tools/release/build-workshop-variant.ps1 -Branch public-beta
```

## Steam 创意工坊

在 Windows 上保持 Steam 登录条目所有者账号。正式版（`public`）和测试版（`public-beta`）均可用脚本发布。按本次授权的分支分别检查、上传并核验。

```powershell
./tools/release/upload-workshop.ps1 -Branch public
./tools/release/upload-workshop.ps1 -Branch public -Upload -ChangeNote '这里填写更新说明'
```

第一条只检查本地包、Steam 账号及条目的现有分支范围。第二条向能天使现有条目 `3801483321` 提交正式版文件。

脚本读取 `dist/workshop/public/` 中已构建的包，将最早和最新兼容分支都设为 `public`。它从本地游戏安装读取 Steamworks DLL，无须启动游戏。清单版本来自包内 `AK_Exusiai.json`。手动上传测试版时，选择 `dist/workshop/public-beta-0.114.0/`，并将兼容范围的两端都设为 `public-beta`。

此命令只用于更新已有分支包，保留页面介绍、封面、预览、可见性和工坊依赖。Steam 接受提交后，仍需在工坊查看审核和下发状态。若要回滚，用上一个已验证的对应分支包重新提交。

若 Steam 返回超时，先查工坊变更记录和 Steam 的 `logs/workshop_log.txt`。内容和变更说明可能已经写入，确认后再决定是否重试。

## GitHub Release

在仓库根目录运行：

```powershell
./tools/release/package-github-release.ps1 -Tag v1.3.3
```

`dist/github/v1.3.3/` 会生成两个 ZIP，各只包含 Mod 的 DLL、PCK 和 JSON。文件名标注游戏分支和清单要求的最低游戏版本。玩家只需下载与自己的游戏分支匹配的一份，并单独安装对应的 RitsuLib。

将两个 ZIP 附加到同一个 GitHub Release。也可以在 `gh auth status` 验证登录后，由脚本创建草稿：

```powershell
./tools/release/package-github-release.ps1 -Tag v1.3.3 -UploadDraft -TargetCommit <构建两份包时使用的完整提交 SHA>
```

使用新的发布标签。检查草稿里的目标提交、两个附件及更新说明后，在 GitHub 上发布。构建所用的游戏 DLL 留在本机。
