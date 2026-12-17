# CodingRiver Fog of War

Unity 2022.3 的持久探索、实时视野和局部开雾组件。包内迷雾材质可用于 Built-in Render Pipeline 和 URP 14 的通用渲染器。

## 探索迷雾

为 UV 覆盖整张地图的 MeshRenderer 指定 `WorldExplorationFog.mat` 或 `CityExplorationFog.mat`，添加 `ExplorationFogRenderer`。也可使用包内同名 Prefab。初始化的 `RectInt` 定义逻辑坐标原点和大小，贴图的左下角对应最小坐标。

```csharp
var mask = fogRenderer.Initialize(new RectInt(-12, -8, 24, 16));
mask.RevealRect(new RectInt(-9, -5, 6, 6));
mask.Apply();
bool explored = mask.IsExplored(new Vector2Int(-6, -4));
```

通过 `RevealCells` 或 `RevealRect` 批量恢复探索记录。矩形右边界和上边界按 Unity `RectInt` 规则排除。组件负责释放通过它生成的遮罩。单独构造 `ExplorationFogMask` 时由调用方释放。

## 实时视野

给覆盖地图的 MeshRenderer 指定 `DynamicVisionFog.mat` 并添加 `DynamicVisionRenderer`。提供世界 XZ 圆心、半径及软边比例。

```csharp
vision.SetSoftness(0.35f);
vision.SetSources(new[] { new CircularVisionSource(player.position, 4f) });
```

先按业务优先级排列，再传入最多五个有效视野源。该值可通过 `DynamicVisionRenderer.Capacity` 查询。

## 临时预览与溶解

`ShowTemporaryReveal(rect, strength)` 只影响画面，`ClearTemporaryReveal()` 清除预览。给第二层 UV 对齐的 MeshRenderer 指定 `FogRevealDissolve.mat` 并添加 `FogRevealDissolve`。开雾时先更新主遮罩，再调用 `Play(mask, rect, seconds)`。两层的 UV 原点和朝向应一致。

在 Package Manager 的 Samples 中导入 **Fog of War Samples**，一次取得「01 世界地图迷雾」「02 大逃杀实时视野」「05 内城开雾与溶解」。在导入目录中打开对应场景，进入 Play Mode 查看中文操作界面。

## 安装

可以从 Package Manager 选择 Add package from disk 并打开本仓库的 `package.json`，也可使用有权限访问的 Git URL。

`https://github.com/codingriver/fogofwar.git#main`
