# Mage Attack Unity Setup

这个目录是一套 Unity 2D 像素法师攻击动效实现。当前环境没有 Unity 可执行文件，也没有聊天图片对应的本地 PNG，所以项目里放好了脚本和一键生成工具。

## 使用步骤

1. 把 GPT 生成的 sprite sheet 保存到：

```text
Assets/Art/MageAttackSource.png
```

2. 如果已经是透明背景 PNG，也可以直接保存到：

```text
Assets/Art/MageAttack.png
```

3. 用 Unity 打开 `MageAttackUnity` 文件夹。
4. 在顶部菜单点击：

```text
Tools > Mage Attack > Setup From Sprite Sheet
```

这个工具会自动完成：

- 如果存在 `MageAttackSource.png`，先把接近纯黑的背景转成透明背景并生成 `MageAttack.png`
- 把 `MageAttack.png` 按 4 x 4 切成 16 帧
- 设置 `Point` 过滤、关闭压缩和 mipmap
- 创建 `Mage_Attack.anim`
- 创建 `Mage_Idle.anim`
- 创建 `Mage.controller`
- 创建 `Assets/Prefabs/Mage_Player.prefab`
- 在攻击动画第 10 帧添加 `SpawnMagicProjectile` 动画事件

## 快速去背景抠图

如果你有一张带纯色或接近纯色背景的图片，可以直接在 Unity 里快速抠图：

1. 在 Project 面板选中 PNG/JPG 图片。
2. 点击顶部菜单：

```text
Tools > Image Cutout > Remove Background From Selected Texture
```

也可以右键图片选择：

```text
Quick Remove Background
```

工具会根据图片四边自动识别背景，只移除和边缘连通的背景区域，并在原图同目录生成 `文件名_Cutout.png`。生成的图片会自动设置成 Sprite、透明背景、无压缩，适合直接拖进场景或继续切 sprite sheet。

## 运行

把 `Assets/Prefabs/Mage_Player.prefab` 拖进场景，进入 Play Mode 后按 `J` 播放攻击。

如果要发射魔法弹，把你的魔法弹 prefab 拖到 `MageAttackEvents.projectilePrefab`，再把 `FirePoint` 拖到 `firePoint`。

## 素材要求

这张图按你发来的版本看是 4 列 x 4 行。如果原图是 `1280 x 1280`，每帧就是 `320 x 320`。工具会自动用图片宽高除以 4 来切帧，所以其他等比例尺寸也可以。

最好使用透明背景 PNG。黑底 PNG 也能切，但游戏里会出现黑色方块，不建议直接用。
