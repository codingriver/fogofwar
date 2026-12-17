# 纹理来源

两张云纹由固定种子的可平铺噪声生成，分别供迷雾和溶解采样。 生成过程使用数学运算和固定种子，未读取原工程贴图。

使用 Python 和 Pillow 12.1 或较新版本，运行 `python Tools~/generate_package_textures.py` 可重新生成本包贴图。

部分 Shader、材质和 Prefab 的实现源自 `mm-release`。案例字体适用各案例目录中的 SIL Open Font License。
