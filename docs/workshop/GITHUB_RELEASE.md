# GitHub Release 双版本发布

用同一个 Git 提交分别运行 `tools/build-workshop-variant.ps1 -Branch public` 和 `tools/build-workshop-variant.ps1 -Branch public-beta`。两次构建各用对应版本的本地游戏程序集，需要时用 `-GameDataDir` 指定快照。发布前检查两份包的实际游戏兼容性与 RitsuLib 依赖。

正式版 v0.111.1 构建输出为 `dist/workshop/public/`，测试版 v0.114.0 构建输出为 `dist/workshop/public-beta-0.114.0/`。旧测试版目录不参与打包。

在仓库根目录运行：

```powershell
./tools/package-github-release.ps1 -Tag v1.3
```

`dist/github/v1.3/` 会生成两个 ZIP，各只包含 Mod 的 DLL、PCK 和 JSON。文件名标注游戏分支和清单要求的最低游戏版本。玩家只需下载与自己的游戏分支匹配的一份，并单独安装对应的 RitsuLib。

将两个 ZIP 附加到同一个 GitHub Release。也可以在 `gh auth status` 验证登录后，由脚本创建草稿：

```powershell
./tools/package-github-release.ps1 -Tag v1.3 -UploadDraft -TargetCommit <构建两份包时使用的完整提交 SHA>
```

使用新的发布标签。检查草稿里的目标提交、两个附件及更新说明后，在 GitHub 上发布。构建所用的游戏 DLL 留在本机。
