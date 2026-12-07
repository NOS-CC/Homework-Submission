# Homework-Submission

## **Boids群体行为模拟动画**

### **使用说明**

> 注意使用Unity6

1. 创建场景
2. 创建空物体
3. 将脚本挂载至空物体上
4. 直接运行即可

## **A9:元球系统**

### **使用说明**

1. 创建场景
2. 创建空物体
3. 将脚本挂载至空物体上
4. 直接运行即可

## **A8:基于物理的动画**

### **使用说明**

1. 分别创建场景
2. 创建空物体
3. 将脚本挂载至空物体上
4. 直接运行即可

## **MediaPipe**

### **使用说明**

1. python=3.10
2. opencv-python
3. mediapipe=0.10.9
4. 视频名字应为`input.mp4`
5. 启动程序即可

## **A7:BVH 解析**

### **使用说明**

1. Unity创建空场景
2. 创建空物体命名`BVH_Player`
3. 空物体`scale`属性均修改为 0.5
4. 挂载脚本到空物体上即可
5. 建议摄像机投影改为正交投影，size改为100
6. 直接运行即可

## **Optional:IK**

### **使用说明**

1. Unity创建空场景
2. 创建空物体命名`IK_Root`
3. 挂载项目内脚本到空物体上即可
4. 摄像机投影改为正交投影，size改为7
5. 直接运行即可

## **A5:Deformer**

配置好环境运行即可。

## **A4:Quaternion 演示程序**

### **提交文件构成：**

- A4
  1. `main.cpp`
  2. `Quaternion.exe`

### **文件说明**

- `main.cpp`:源码文件，但是不能直接运行，涉及到 `OpenGL`、`GLFW`、`GLAD`、`Dear ImGUI` 外部库。
- `Quaternion.exe`:可运行版本，左侧为参数面板，右侧为信息面板，中间是Viewport，四元数参数可通过双击修改数值或鼠标点按拖动修改数值。

---

## **A3:Bezier 曲线**

### **提交文件构成：**

- A3
  1. `main.cpp`
  2. `DrawCurve.exe`

### **文件说明**

- `main.cpp`:源码文件，但是不能直接运行，涉及到 `OpenGL`、`GLFW`、`GLAD`、`Dear ImGUI` 外部库。
- `DrawCurve.exe`:可运行版本，内部所有曲线均为代码写死的预制曲线，在程序内通过选中不同曲线，然后在 `Viewport` 里操作控制点来实时修改曲线。右侧有参数可以调整。

---

## **A2:模型的表达-OBJ**

### **提交文件构成：**

- A2
  1. `Model_Display.unitypackage`
  2. `ObjGLViwer.cs`
  3. `ObjParser.cs`
  4. `Pyramid.obj`

### **文件说明**

- `Model_Display.unitypackage`:Unity压缩文件，可以直接下载并导入`unity`打开，内含以下两个脚本。
- `ObjGLViwer.cs`:图形绘制脚本，挂载至主摄像机，并设定OBJ文件路径`（绝对路径）`与基础颜色，进入`Play`模式`Game`视窗便能预览模型。
- `ObjParser.cs`:OBJ模型解析类，服务于图形绘制脚本。
- `Pyramid.obj`:示例OBJ模型，仅含顶点与面。

### **运行方式（二选一）**

1. 下载文件1与文件4，在 `Unity Hub` 中新建 `3D Build-in Pipline` 项目，导入`Unitypackage`，选中摄像机，修改 `ObjGLViwer` 组件中的模型绝对路径，点击 `Play` 按钮，进入 `Game` 视窗浏览。 
2. 下载文件2、文件3、文件4，在 `Unity Hub` 中新建 `3D Build-in Pipline` 项目，选中摄像机，挂载 `ObjGLViwer` 脚本组件，设置模型绝对路径，点击 `Play` 按 钮，进入 `Game` 视窗浏览。
