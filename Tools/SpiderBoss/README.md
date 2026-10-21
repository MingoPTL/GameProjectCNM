# Spider mesh preparation

Run from the repository root with Python, numpy and Pillow:

```powershell
python Tools/SpiderBoss/prepare_spider.py "C:/Users/TUF/Downloads/bossnhen.glb"
```

This recipe targets the supplied single-node, single-primitive GLB, not arbitrary glTF scenes. It applies that source node's X-90-degree rotation and the Unity handedness conversion, reverses winding, converts texture V, normalizes height to 4 m, and clusters position/UV vertices into two LODs. Positions on UV seams share the spatial-cell average. Skin envelopes follow the measured six asymmetrical limb chains and axial/remnant anatomy; five graph-smoothing passes soften transitions before reducing weights to four per vertex.

Outputs go to `Assets/Art/SpiderBoss`; `Rig.json` includes source SHA256 and anatomical joint locations. `SPR1` binary mesh layout is little-endian: 4-byte magic, int32 vertex count/index count, float32 XYZ positions, XYZ normals, UV coordinates, int32 four bone IDs per vertex, float32 four weights per vertex, then int32 triangle indices. `SpiderBossLabBuilder` converts these into native Unity meshes and the prefab. See `SPIDER_BOSS_LAB.md` for controls, limits and validation.

The Unity builder now runs SpiderSixLegMesh after reading SPR1: replaces incomplete rear geometry with copies of the middle pair, remaps weights and derives matching rear joints. Source bytes/recipe remain unmodified. Rebuild both Rig and Lab and Combat Prefab and Arena after re-exporting.
