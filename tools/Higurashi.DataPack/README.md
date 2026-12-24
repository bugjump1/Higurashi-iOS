# 本地章节数据包工具

只在具备相应使用授权的本地环境运行。原游戏文件、预览图、标题表、ZIP 及带内嵌素材的预览网页均放在仓库外。工具不提供素材，不上传文件。这里的 StreamingAssets 指导入后的 GameData 子目录。

## 命令

先用 .NET 9 编译工具。以下命令中的 DataPack.dll 指 Higurashi.DataPack.dll 的实际路径。

```text
dotnet DataPack.dll <PC游戏目录> <输出.zip>
dotnet DataPack.dll upgrade-ui <篇号1至8> <原版.zip> <本章素材目录> <新文件.zip>
dotnet DataPack.dll verify <篇号1至8> <待验证.zip>
python tools/audit_tips_assets.py <八个新版ZIP所在目录> --baseline <八个原包所在目录>
```

- 第一个命令按本机游戏目录重新打包，可能覆盖同名目标。使用干净的输出目录。打出的文件只有在整包字节数和 SHA-256 匹配客户端配置时才可导入。
- `upgrade-ui` 接受本章受信任的旧版 ZIP，只增加 `data/StreamingAssets/MobileUI/` 下的文件。拒绝已存在的输出路径。先检查目录结构、编号和标题归属，再生成临时 ZIP，重新打开核验全部内容后才移动为目标文件。原包保持原样。
- 每次独立构建的容器指纹可能不同。要复现本次候选包需使用相同的原包、逐字节一致的素材和标题文件、相同运行时及压缩实现，并在打包进程设置 `SOURCE_DATE_EPOCH=1798102800`。通过 `verify` 核实最终结果。不要自动把未知包的哈希写入客户端。
- `verify` 校验整包大小和 SHA-256 的配对、清单与内容。Python 审计另行核对原有条目、章节、标题集合、预览图尺寸和变体。核验新发布版本后才更新当前指纹与对应的冒烟断言，保留旧版指纹。

## 本章素材目录

- `tips/titles.json` 使用 UTF-8，顶层为 `Items`，每条包含 `Episode`、`Id`、`Title`。按本章原始 TIPS ID 匹配，不能从零重新编号。
- `tips/tipsNNN_normal.png` 与 `tips/tipsNNN_hover.png` 用于 EP01。其他篇在 tips 与三位编号之间有下划线。
- 仅 EP08 含 `fragments/k_N_normal.png`、`fragments/k_N_hover.png` 及有对应图的 `k_Nna_*`，编号 1 到 52 不补零。另含 `fragment_complete.png`、`fragment_fail.png`、`fragment_recoverable.png`。
- 所有预览图尺寸为 239×150。旧包不包含这些可选资源。旧安装照常启动。首次发布使用含预览图的新版完整 ZIP。
