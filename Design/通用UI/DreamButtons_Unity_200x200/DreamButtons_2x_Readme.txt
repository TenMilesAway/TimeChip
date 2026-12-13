《时间筹码》九宫格按钮 2×

19 张 200 × 200 RGBA 空白底图，按原造型重新采样渲染。包外层的预览和局部对比图无需导入。

首次导入：把 DreamButtons_2x 文件夹连同 .meta 放入 Assets。新版用了独立 GUID，可与旧版并存。把 Image 的 Source Image 改成新版 Normal，Image Type 选 Sliced，Fill Center 开，Pixels Per Unit Multiplier = 1。保留原 RectTransform 的宽高，用 Width / Height 调整，不用整体 Scale 拉长。
Button 的 Transition 使用 Sprite Swap 时，记得同时换上同色的 Highlighted、Pressed 和通用 Disabled，避免操作时切回旧图。Selected 可复用 Highlighted。

原位升级：如需保留已有 Prefab 引用，先备份，只替换原目录同名 PNG，保留项目原 .meta 和 GUID。然后将 PPU 从 100 改成 200，Sprite Editor 里上下左右 Border 从 32 改成 64 并 Apply。不要用本包的新 .meta 覆盖项目已有 .meta。

手动复核：Sprite (2D and UI) / Single / Full Rect；200 PPU；四边各 64 像素；Bilinear；不生成 Mip Maps；Compression None。图集和目标平台不要额外降采样，导入尺寸应为 200 × 200。
预览文字不在按钮中。局部对比为两版天空蓝高亮态右下角在相同显示尺寸下的双线性放大模拟，并非设备截图。
