# 潮汐营地 · TidalCamp 设计调研

核查日期为 2026 年 12 月 28 日（北京时间）。以下依据公开榜单、游戏说明和维护记录，未安装或运行同类项目。

## 本周榜单快照

核查时，[美国 App Store 的 iPhone 免费益智游戏榜](https://apps.apple.com/us/iphone/charts/7012?chart=top-free)中，Meowdoku! 排第 2，Block Blast! 排第 7。这次即时排名为方格益智方向提供选题参考，不能代表整周排名或树与帐篷类游戏的销量。

## 同类项目

- **[Daybook](https://github.com/joebywan/daybook)** 的 [Tents 指南](https://knowhowit.com.au/daybook/guide/tents/)把提示拆成寻找线索、解释原因和展示落点。玩家可以先读原因再自行落子。触屏要用双击或长按搭帐篷，桌面版可把操作说明直接放在棋盘旁。项目于 2026-12-26（UTC）发布 [1.55.459](https://github.com/joebywan/daybook/releases/tag/v1.55.459)，对应[提交 94b5af5](https://github.com/joebywan/daybook/commit/94b5af5c5b26cd90c1cc8aa795907a59ed231b55)。维护者也在[界面反馈 #525](https://github.com/joebywan/daybook/issues/525)提出次日回复。这条反馈涉及合集中的另一款谜题，能说明项目仍有维护，无法据此判断 Tents 的更新频率。
- **[Pitkil 的 Trees & Tents](https://github.com/Pitkil/tents-and-trees)** 说明了 10 关从 5×5 到 9×9 的难度变化，并把帐篷冲突与行列计数分开显示。十关适合快速入门，反复练习的范围有限。可查到 2026 年 9 月的[双语界面提交 a26efc6](https://github.com/Pitkil/tents-and-trees/commit/a26efc675442dfcf139793952dc46bb013a8b753)。核查时尚无 [GitHub Release](https://github.com/Pitkil/tents-and-trees/releases)，[PR 列表](https://github.com/Pitkil/tents-and-trees/pulls)为空，持续维护情况无法确认。

## 海岸棋盘的设计取舍

1. **区分潮池和排除标记。** 潮池是固定地形，玩家标出的空地则是可以撤销的推理记录。建议用不同轮廓区分两者，让玩家一眼看出哪些格子还能修改。
2. **明确配对规则。** [传统规则说明](https://www.chiark.greenend.org.uk/~sgtatham/puzzles/doc/tents.html)允许帐篷紧邻多棵树，但每顶帐篷只能分配给一棵相邻的树。即使行列数字都满足，也要确认所有树和帐篷可以一一配对。帐篷之间连角也不能接触。
3. **按落点核查原创关卡。** 同一组帐篷位置若有两种合法配对，玩家看到的仍是同一个解。验证时应分别检查位置是否唯一、配对是否存在，以及潮池是否始终无法搭帐篷。

## 1.3 试摆检查

2026 年 12 月 29 日（北京时间）复核 [Daybook](https://github.com/joebywan/daybook)、[1.55.459](https://github.com/joebywan/daybook/releases/tag/v1.55.459) 和[反馈 #525](https://github.com/joebywan/daybook/issues/525)。上文已有版本和回复时间。本轮无法直接读取独立的帐篷指南，未核实它是否提供保留所有排除标记的试摆检查。没有下载代码或素材。

看完提示再解题会失去自己寻找下一步的机会。这里让玩家自己决定是否检查，在副本上只判断当前摆法能否补全。先检查帐篷间距、已放数量和现有配对，再把已放帐篷当成必选、排除格当成禁选，枚举行列候选并完成树木配对。界面只显示结论。采用副本之前不保存试摆落子，使用检查会立即记录本次使用辅助。
