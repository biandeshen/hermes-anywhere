# Hermes Anywhere 中文快速使用指南

## 直接管理当前 Hermes

1. 双击 `publish\HermesAnywhere.exe`。
2. 首次运行时选择“管理已有便携包”。
3. 选择目录 `F:\HermesDesktop-Portable`。
4. 主界面显示“已就绪”后，点击“启动 Hermes”。

管理器会识别该目录中的 `hermes.bat` 和 `Hermes` 文件夹。语言、安装位置、
数据位置和缓存位置保存在管理器旁边的 `config\manager.json`，不会写入
`AppData`。

## 推荐的便携目录结构

```text
HermesDesktop-Portable\
├─ hermes.bat
├─ Hermes\
├─ runtime\
├─ workspace\
├─ downloads\
└─ HermesAnywhere\
   └─ publish\
      ├─ HermesAnywhere.exe
      └─ config\manager.json
```

整个 `HermesDesktop-Portable` 目录可以复制到 U 盘。换电脑或盘符变化后，
再次运行 `HermesAnywhere.exe`；如果界面中的安装目录仍显示旧盘符，重新选择
U 盘上的便携包根目录并点击“保存位置”。

## 两个可执行文件的区别

- `HermesAnywhere.exe`：完整图形管理器，约 68 MB；当前本机直接使用它。
- `HermesAnywhereBootstrap.exe`：约 61 KB；用于下载经过哈希锁定的完整管理器。
  当前 Release 是私有的，未登录且没有仓库权限的电脑暂时不能通过它下载。

## 常用功能

- “启动 Hermes”：运行当前便携包的 `hermes.bat`。
- “修复便携环境”：修复移动后包含旧绝对路径的 Python 虚拟环境。
- “事务式升级 Agent”：先备份，再升级；失败时执行回滚。
- “运行便携性诊断”：用中文分项检查盘符、写权限、剩余空间、启动文件和旧路径，并对异常项给出处理建议。
- “打开数据目录”：查看保存在 `workspace` 下的个人数据。

## 第一次试用建议

首次试用先不要点击安装或升级。依次执行：

1. 选择当前便携包。
2. 确认状态为“已就绪”。
3. 运行“便携性诊断”。
4. 再点击“启动 Hermes”。

诊断报告会自动保存在下载缓存的 `diagnostics` 子目录中。
可在结果窗口点击“复制报告”或“查看报告”。
