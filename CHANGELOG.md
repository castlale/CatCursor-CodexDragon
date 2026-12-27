# 版本说明

## 1.4.0-local.7

基于 [brocketdesign/cat-cursor 的 Windows 工程](https://github.com/brocketdesign/cat-cursor/tree/d85b52bf5a2cacb38d179bf348e74ae5f6b8e441)。

- 为龙娘及其副本加入带重置券的文字、链接、水平、垂直和两种对角缩放光标，操作点随功能标记定位。
- 打字时普通标记可隐藏，文字等功能指针继续提供定位。切换到其他角色或关闭主题时恢复系统功能指针。
- 五种语言更新光标开关名称。离屏检查在五种缩放组合下核对图案、透明边角和点击位置。

## 1.4.0-local.6

仍基于 [brocketdesign/cat-cursor 的同一提交](https://github.com/brocketdesign/cat-cursor/tree/d85b52bf5a2cacb38d179bf348e74ae5f6b8e441)。

- Codex 龙娘及其自定义副本将点击标记换成重置券，沿用原来的显示开关。其他角色保留圆点。
- 点击位置取票面左上角，切换角色或屏幕缩放比例时更新指针。「光标」页随角色显示对应开关名称。
- 增加角色切换、隐藏与系统指针优先级测试，以及 5 种尺寸及缩放组合下的 Windows 光标回读检查。

## 1.4.0-local.5

基于 [brocketdesign/cat-cursor 的 Windows 工程](https://github.com/brocketdesign/cat-cursor/tree/d85b52bf5a2cacb38d179bf348e74ae5f6b8e441)。Cat Cursor 原作者为 brocketdesign。此处版本号只用于社区扩展。

- 新增双足 Codex 龙娘。用同一套关节数据绘制桌宠、缩略图、骨骼和动作特效定位点。支持左右手独立点击、眨眼、发梢、翼和分段尾巴动作。
- 在样式、角色选择和五种语言中加入角色，保留原有角色编号和自定义图片数据。
- 包含本地分支先前的快速跟随调整、高速急停回放测试，以及将音量和全屏状态查询移出绘制线程的修改。对旧版静止黑框问题只验证了特定阻塞场景。
- 仅发布新增源码、接入差异、测试和说明。构建所需的原文件由使用者提供。
