# CodingRiver Fog of War

适用于世界地图、省份探索、大逃杀实时视野和内城开雾的 Unity 渲染组件。项目提供探索格子、视野源和解锁区域，组件负责更新遮罩与渲染效果。探索进度由项目保存，载入时可从存档恢复遮罩。

- UPM 包 ID 为 `com.codingriver.fogofwar`，当前版本为 `0.1.0`。
- Unity 版本基线为 `2022.3`。演示场景已有 Built-in Render Pipeline 和 URP 14.0.12 通用渲染器的验证记录。
- C# 命名空间与运行时程序集均为 `CodingRiver.FogOfWar`，可独立安装。

## 安装

在 Unity 打开 **Window → Package Manager**，选择 **+ → Add package from git URL…**，输入以下地址。私有仓库需要当前 Git 客户端具备读取权限。团队需要固定版本时，可以把 `#main` 改为 `#` 加目标提交 SHA。

```text
https://github.com/codingriver/fogofwar.git#main
```

已有本地仓库时，选择 **+ → Add package from disk…** 并打开包根目录的 `package.json`。

## 运行样例

在 Package Manager 选中 **CodingRiver Fog of War**，从 **Samples** 导入 **Fog of War Samples**。一次导入即包含以下三个场景。到 `Assets/Samples/CodingRiver Fog of War/0.1.0/Fog of War Samples` 打开对应的 `.unity` 文件，进入 Play Mode 后按中文界面操作。

| 场景 | 可体验的功能 |
| --- | --- |
| [01_WorldFogExploration](Samples~/01_WorldFogExploration/README.md) | 逐个解锁省份、从已有进度重建探索遮罩、重置探索 |
| [02_BattleRoyaleVision](Samples~/02_BattleRoyaleVision/README.md) | 调整移动视野源的数量与半径、暂停移动、清空视野 |
| [05_CityFogReveal](Samples~/05_CityFogReveal/README.md) | 预览街区、解锁并触发局部溶解、重置探索 |

## 探索迷雾

为覆盖地图的 `MeshRenderer` 指定 `WorldExplorationFog.mat` 或 `CityExplorationFog.mat`，添加 `ExplorationFogRenderer`，也可从包内同名 Prefab 开始。让网格 UV 覆盖 `[0, 1]`，左下角对应 `RectInt` 的最小格子坐标。初始化后批量修改格子，再调用 `Apply()` 上传遮罩。

```csharp
var mask = fogRenderer.Initialize(new RectInt(-12, -8, 24, 16));
mask.RevealRect(new RectInt(-9, -5, 6, 6));
mask.Apply();
bool explored = mask.IsExplored(new Vector2Int(-6, -4));
```

通过 `RevealCells` 或 `RevealRect` 批量恢复探索记录。`RectInt` 包含左、下边界，右、上边界为开区间。`Initialize` 返回的遮罩由组件管理，重新初始化时会释放旧遮罩。单独构造的 `ExplorationFogMask` 由调用方 `Dispose()`。

## 实时视野

给覆盖地图的 `MeshRenderer` 指定 `DynamicVisionFog.mat` 并添加 `DynamicVisionRenderer`。视野源使用世界 XZ 坐标与世界单位半径。单位移动时重新提交视野源。

```csharp
vision.SetSoftness(0.35f);
vision.SetSources(new[] { new CircularVisionSource(player.position, 4f) });
```

提交前按业务优先级排序。`SetSources` 取前五个有效视野源并返回实际采用的数量。通过 `DynamicVisionRenderer.Capacity` 查询上限，通过 `ClearSources()` 移除当前视野。

## 临时预览与溶解

调用 `ShowTemporaryReveal(rect, strength)` 可预览开雾，探索状态由遮罩单独维护。调用 `ClearTemporaryReveal()` 清除预览。

为第二层 `MeshRenderer` 指定 `FogRevealDissolve.mat` 并添加 `FogRevealDissolve`。两层应使用一致的 UV 原点和朝向。确认解锁时清除预览，调用 `mask.RevealRect(rect)` 和 `mask.Apply()`，紧接着调用 `dissolve.Play(mask, rect, seconds)`。溶解使用最近一次 `Apply()` 前后的遮罩来过渡。

## 从旧包 ID 迁移

用 `com.codingriver.fogofwar` 替换项目清单中的 `com.codingriver.fog-of-war` 依赖，并更新脚本或工具内硬编码的 `Packages/` 路径。此次包 ID 改名保留了资源 GUID。若从更早的资源重命名前版本迁移，可对照[资产迁移表](Documentation~/AssetMigration.json)核查资源路径、GUID 和脚本类型。

## 资源来源

两张云纹由固定种子的噪声生成。生成方式、部分 Shader、材质和 Prefab 的来源，以及样例字体的 SIL Open Font License 见[纹理与资源来源说明](Documentation~/TextureProvenance.md)。版本记录见 [CHANGELOG](CHANGELOG.md)。
